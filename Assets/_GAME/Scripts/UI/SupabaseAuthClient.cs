using System;
using System.Collections;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

/// <summary>Supabase Auth and game API adapter. Unity uses a publishable key and player JWTs.</summary>
public sealed class SupabaseAuthClient : MonoBehaviour
{
    private const string RpcPath = "/rest/v1/rpc/";
    private const string LocalLogoutPath = "/auth/v1/logout?scope=local";
    private const string SessionEnded = "Phiên đăng nhập đã kết thúc. Vui lòng đăng nhập lại.";
    private const string SessionInUse = "Tài khoản đang được dùng trên thiết bị khác. Hãy đăng xuất ở đó rồi thử lại.";
    private const float HeartbeatInterval = 20f;

    [Serializable] private sealed class ProjectConfig
    {
        public string projectUrl;
        public string publishableKey;
        public bool enableLocalDemo = true;
    }
    [Serializable] private sealed class Credentials { public string email; public string password; }
    [Serializable] private sealed class SignUpBody
    {
        public string email;
        public string password;
        public UserData data;
    }
    [Serializable] private sealed class UserData { public string display_name; }
    [Serializable] private sealed class VerifyBody { public string email; public string token; public string type; }
    [Serializable] private sealed class EmailBody { public string email; }
    [Serializable] private sealed class ResendBody { public string email; public string type; }
    [Serializable] private sealed class RefreshBody { public string refresh_token; }
    [Serializable] private sealed class PasswordBody { public string password; }
    [Serializable] private sealed class AuthResponse
    {
        public string access_token;
        public string refresh_token;
        public SupabaseUser user;
    }
    [Serializable] private sealed class SupabaseUser
    {
        public string id;
        public string email;
        public UserMetadata user_metadata;
    }
    [Serializable] private sealed class UserMetadata { public string display_name; }
    [Serializable] private sealed class AuthError
    {
        public string msg;
        public string message;
        public string error;
        public string error_description;
        public string code;
    }

    private sealed class GameSession
    {
        public AuthResponse auth;
        public double expiresAt;
        public double nextHeartbeat;
        public double nextPresence;
        public bool refreshing;
        public bool renewing;
    }

    private sealed class Reply
    {
        public bool ok;
        public long status;
        public string body;
        public string error;
        public bool inactive;
    }

    private static SupabaseAuthClient instance;
    private ProjectConfig config;
    private GameSession session;
    private string recoveryToken;
    private string sessionNotice;
    private bool configured;
    private bool signingIn;
    private int authAttempt;

    public static bool HasSession => instance && instance.session != null;
    public static string CurrentEmail => instance ? instance.session?.auth.user?.email ?? "" : "";
    public static string CurrentDisplayName => instance ? instance.session?.auth.user?.user_metadata?.display_name ?? "" : "";
    public static string CurrentUserId => instance ? instance.session?.auth.user?.id ?? "" : "";
    public static bool IsConfigured => instance && instance.configured;
    public static bool LocalDemoEnabled => !instance || (instance.config != null && instance.config.enableLocalDemo);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    public static SupabaseAuthClient Ensure()
    {
        if (instance) return instance;
        var host = new GameObject("Supabase Auth Client");
        return host.AddComponent<SupabaseAuthClient>();
    }

    private void Awake()
    {
        if (instance && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        TextAsset source = Resources.Load<TextAsset>("SupabaseProjectConfig");
        if (source)
        {
            try { config = JsonUtility.FromJson<ProjectConfig>(source.text); }
            catch (ArgumentException error) { Debug.LogError("Supabase config JSON is invalid: " + error.Message, this); }
        }
        if (config == null) config = new ProjectConfig();
        string url = (config.projectUrl ?? "").Trim().TrimEnd('/');
        configured = Uri.TryCreate(url, UriKind.Absolute, out Uri parsed) &&
            (parsed.Scheme == Uri.UriSchemeHttps || parsed.IsLoopback) &&
            !string.IsNullOrWhiteSpace(config.publishableKey);
        config.projectUrl = url;
    }

    private void Update()
    {
        var active = session;
        if (active == null) return;
        double now = Time.realtimeSinceStartupAsDouble;
        if (now >= active.expiresAt)
        {
            EndExpiredSession(active);
            return;
        }
        if (!active.renewing && now >= active.nextHeartbeat)
            StartCoroutine(RenewSession(active));
        if (now >= active.nextPresence)
        {
            active.nextPresence = now + 45;
            SupabaseGameDataClient.SetPresence("online");
        }
    }

    public string TakeSessionNotice()
    {
        string message = sessionNotice;
        sessionNotice = null;
        return message;
    }

    public void SignIn(string email, string password, Action<bool, string> complete)
    {
        var body = JsonUtility.ToJson(new Credentials { email = email, password = password });
        BeginSession("/auth/v1/token?grant_type=password", body, false, complete);
    }

    public void SignUp(string email, string password, string displayName, Action<bool, string> complete)
    {
        var body = JsonUtility.ToJson(new SignUpBody {
            email = email, password = password, data = new UserData { display_name = displayName }
        });
        BeginSession("/auth/v1/signup", body, true, complete);
    }

    public void VerifyEmail(string email, string code, string type, Action<bool, string> complete)
    {
        var body = JsonUtility.ToJson(new VerifyBody { email = email, token = code, type = type });
        if (type == "recovery")
            StartCoroutine(VerifyRecovery(body, complete));
        else
            BeginSession("/auth/v1/verify", body, false, complete);
    }

    public void ResendEmailCode(string email, string type, Action<bool, string> complete)
    {
        var body = JsonUtility.ToJson(new ResendBody { email = email, type = type });
        StartCoroutine(Send("/auth/v1/resend", "POST", body, null, result => Complete(result, complete)));
    }

    public void RequestPasswordReset(string email, Action<bool, string> complete)
    {
        recoveryToken = null;
        var body = JsonUtility.ToJson(new EmailBody { email = email });
        StartCoroutine(Send("/auth/v1/recover", "POST", body, null, result => Complete(result, complete)));
    }

    public void UpdatePassword(string password, Action<bool, string> complete)
    {
        if (string.IsNullOrEmpty(recoveryToken))
        {
            complete?.Invoke(false, "Hãy xác minh lại mã khôi phục.");
            return;
        }
        var body = JsonUtility.ToJson(new PasswordBody { password = password });
        StartCoroutine(Send("/auth/v1/user", "PUT", body, recoveryToken, result => Complete(result, complete)));
    }

    public void SignOut(Action<bool, string> complete)
    {
        authAttempt++;
        string activeToken = session?.auth.access_token;
        string resetToken = recoveryToken;
        recoveryToken = null;
        ClearSession();
        StartCoroutine(SignOutRoutine(activeToken, resetToken, complete));
    }

    public void ApiRequest(string path, string method, string json, Action<bool, string> complete)
    {
        var active = session;
        if (active == null) { complete?.Invoke(false, SessionEnded); return; }
        StartCoroutine(SendWithSession(active, path, method, json, result => Complete(result, complete)));
    }

    public void Rpc(string functionName, string json, Action<bool, string> complete)
    {
        if (string.IsNullOrWhiteSpace(functionName) || functionName.IndexOfAny(new[] { '/', '?', '&' }) >= 0)
        { complete?.Invoke(false, "Tên thao tác không hợp lệ."); return; }
        ApiRequest(RpcPath + functionName, "POST", json, complete);
    }

    private void BeginSession(string path, string body, bool otpPendingAllowed, Action<bool, string> complete)
    {
        if (signingIn || session != null)
        {
            complete?.Invoke(false, signingIn ? "Đang kiểm tra phiên đăng nhập." : "Hãy đăng xuất trước khi đổi tài khoản.");
            return;
        }
        signingIn = true;
        StartCoroutine(ClaimSession(path, body, otpPendingAllowed, ++authAttempt, complete));
    }

    private IEnumerator ClaimSession(string path, string body, bool otpPendingAllowed, int attempt, Action<bool, string> complete)
    {
        Reply authentication = null;
        yield return Send(path, "POST", body, null, result => authentication = result);
        AuthResponse candidate = authentication.ok ? ReadJson<AuthResponse>(authentication.body) : null;
        string token = candidate?.access_token;
        if (string.IsNullOrEmpty(token))
        {
            signingIn = false;
            if (attempt != authAttempt) yield break;
            if (!authentication.ok) Complete(authentication, complete);
            else complete?.Invoke(otpPendingAllowed && candidate != null, otpPendingAllowed ? "" : SessionEnded);
            yield break;
        }

        Reply claim = null;
        double requestedAt = Time.realtimeSinceStartupAsDouble;
        if (attempt == authAttempt && !string.IsNullOrEmpty(candidate.user?.id) && !string.IsNullOrEmpty(candidate.refresh_token))
            yield return Send(RpcPath + "claim_game_session", "POST", "{}", token, result => claim = result);
        int seconds = LeaseSeconds(claim);
        double expiresAt = requestedAt + seconds;
        if (attempt != authAttempt || seconds <= 0 || Time.realtimeSinceStartupAsDouble >= expiresAt)
        {
            // Only revoke the staged Supabase session. A default/global logout would eject the player already in game.
            yield return Send(LocalLogoutPath, "POST", "{}", token, null);
            signingIn = false;
            if (attempt != authAttempt) yield break;
            string message = claim?.ok == true && claim.body.Trim() == "0" ? SessionInUse : claim?.error;
            complete?.Invoke(false, string.IsNullOrEmpty(message) ? SessionEnded : message);
            yield break;
        }

        session = new GameSession
        {
            auth = candidate,
            expiresAt = expiresAt,
            nextHeartbeat = requestedAt + HeartbeatInterval,
            nextPresence = requestedAt + 45
        };
        recoveryToken = null;
        signingIn = false;
        complete?.Invoke(true, "");
    }

    private IEnumerator VerifyRecovery(string body, Action<bool, string> complete)
    {
        int attempt = authAttempt;
        Reply reply = null;
        yield return Send("/auth/v1/verify", "POST", body, null, result => reply = result);
        if (attempt != authAttempt) yield break;
        if (!reply.ok) { Complete(reply, complete); yield break; }
        recoveryToken = ReadJson<AuthResponse>(reply.body)?.access_token;
        bool verified = !string.IsNullOrEmpty(recoveryToken);
        complete?.Invoke(verified, verified ? "" : "Không xác minh được phiên khôi phục.");
    }

    private IEnumerator SignOutRoutine(string activeToken, string resetToken, Action<bool, string> complete)
    {
        Reply logout = null;
        if (!string.IsNullOrEmpty(activeToken))
        {
            // Revoking this Auth session also removes its lease by foreign key.
            yield return Send(LocalLogoutPath, "POST", "{}", activeToken, result => logout = result);
            if (!logout.ok && logout.status != 401)
                yield return Send(RpcPath + "release_game_session", "POST", "{}", activeToken, null);
        }
        if (!string.IsNullOrEmpty(resetToken))
            yield return Send(LocalLogoutPath, "POST", "{}", resetToken, result => logout = result);
        if (logout == null || logout.ok) complete?.Invoke(true, "");
        else Complete(logout, complete);
    }

    private IEnumerator RenewSession(GameSession active)
    {
        active.renewing = true;
        double requestedAt = Time.realtimeSinceStartupAsDouble;
        Reply renewed = null;
        yield return SendWithSession(active, RpcPath + "renew_game_session", "POST", "{}", result => renewed = result);
        active.renewing = false;
        if (session != active) yield break;

        int seconds = LeaseSeconds(renewed);
        if (seconds > 0)
        {
            active.expiresAt = requestedAt + seconds;
            active.nextHeartbeat = requestedAt + HeartbeatInterval;
        }
        else if (renewed.ok)
        {
            EndExpiredSession(active);
        }
        else
        {
            // Keep the last confirmed expiry while retrying a transient connection failure.
            active.nextHeartbeat = Time.realtimeSinceStartupAsDouble + 5;
        }
    }

    private IEnumerator SendWithSession(GameSession active, string path, string method, string json, Action<Reply> complete)
    {
        if (session != active) { complete(EndedReply()); yield break; }
        var credentials = active.auth;
        Reply reply = null;
        yield return Send(path, method, json, credentials.access_token, result => reply = result);
        if (session != active) { complete(EndedReply()); yield break; }

        if (reply.status == 401)
        {
            yield return RefreshSession(active, credentials);
            if (session != active) { complete(EndedReply()); yield break; }
            if (active.auth != credentials)
                yield return Send(path, method, json, active.auth.access_token, result => reply = result);
        }
        if (session != active) { complete(EndedReply()); yield break; }
        if (reply.inactive) EndExpiredSession(active);
        complete(reply);
    }

    private IEnumerator RefreshSession(GameSession active, AuthResponse credentials)
    {
        if (active.refreshing)
        {
            while (session == active && active.refreshing) yield return null;
            yield break;
        }

        if (active.auth != credentials) yield break;
        active.refreshing = true;
        var body = JsonUtility.ToJson(new RefreshBody { refresh_token = credentials.refresh_token });
        Reply refresh = null;
        yield return Send("/auth/v1/token?grant_type=refresh_token", "POST", body, null, result => refresh = result);
        active.refreshing = false;
        if (session != active) yield break;
        if (refresh.ok)
        {
            var updated = ReadJson<AuthResponse>(refresh.body);
            if (updated != null && !string.IsNullOrEmpty(updated.access_token) &&
                !string.IsNullOrEmpty(updated.refresh_token) && updated.user?.id == credentials.user?.id)
                active.auth = updated;
            else EndExpiredSession(active);
        }
        else if (refresh.status == 400 || refresh.status == 401 || refresh.status == 403)
        {
            EndExpiredSession(active);
        }
    }

    private void EndExpiredSession(GameSession active)
    {
        if (session != active) return;
        SignOut(null);
        sessionNotice = SessionEnded;
        PlayerProgress.SignOut();
        TowerDefense.Ranked.RankedSession.Current?.Cancel();
        StartCoroutine(ReturnToLogin());
    }

    private static IEnumerator ReturnToLogin()
    {
        while (GuiNavigation.Loading) yield return null;
        if (SceneManager.GetActiveScene().name == "MainMenu") yield break;
        Time.timeScale = 1f;
        GuiNavigation.Go("MainMenu");
    }

    private void ClearSession()
    {
        if (session == null) return;
        session = null;
        ShopProgress.ClearCloudCache();
    }

    private IEnumerator Send(string path, string method, string json, string token, Action<Reply> completed)
    {
        if (!configured)
        {
            completed?.Invoke(new Reply { error = "Chưa cấu hình máy chủ đăng nhập." });
            yield break;
        }
        Reply reply;
        using (var request = new UnityWebRequest(config.projectUrl + path, method))
        {
            if (method != "GET" && method != "HEAD")
            {
                byte[] payload = Encoding.UTF8.GetBytes(string.IsNullOrEmpty(json) ? "{}" : json);
                request.uploadHandler = new UploadHandlerRaw(payload);
                request.SetRequestHeader("Content-Type", "application/json");
            }
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("apikey", config.publishableKey);
            if (!string.IsNullOrEmpty(token)) request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = 20;
            yield return request.SendWebRequest();

            reply = new Reply { ok = request.result == UnityWebRequest.Result.Success, status = request.responseCode, body = request.downloadHandler.text };
            if (!reply.ok)
            {
                var error = ReadJson<AuthError>(reply.body);
                reply.inactive = reply.status == 403 && error?.code == "PT403" && error.message == "game_session_inactive";
                reply.error = FriendlyError(reply.status, error);
            }
        }
        completed?.Invoke(reply);
    }

    private static int LeaseSeconds(Reply reply) =>
        reply != null && reply.ok && int.TryParse(reply.body, NumberStyles.None, CultureInfo.InvariantCulture, out int seconds)
            ? seconds : 0;

    private static T ReadJson<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonUtility.FromJson<T>(json); }
        catch (ArgumentException) { return null; }
    }

    private static Reply EndedReply() => new Reply { error = SessionEnded };

    private static void Complete(Reply reply, Action<bool, string> complete) =>
        complete?.Invoke(reply.ok, reply.ok ? reply.body : reply.error);

    private static string FriendlyError(long status, AuthError error)
    {
        if (status == 0) return "Không kết nối được máy chủ. Kiểm tra mạng và thử lại.";
        if (status == 429) return "Thao tác quá nhanh. Vui lòng đợi rồi thử lại.";
        if (error?.code == "PGRST202") return "Máy chủ chưa cập nhật kiểm tra phiên đăng nhập.";
        if (error?.code == "PT403" && error.message == "game_session_inactive") return SessionEnded;
        if (error?.code == "invalid_credentials" ||
            string.Equals(error?.msg, "Invalid login credentials", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(error?.message, "Invalid login credentials", StringComparison.OrdinalIgnoreCase))
            return "Email hoặc mật khẩu chưa đúng. Chưa có tài khoản? Chọn Đăng ký.";
        if (error?.code == "email_not_confirmed")
            return "Email chưa được xác minh. Kiểm tra thư xác minh rồi đăng nhập lại.";
        string message = error?.msg ?? error?.message ?? error?.error_description ?? error?.error;
        return string.IsNullOrEmpty(message) ? "Yêu cầu thất bại (" + status + ")." : message;
    }
}
