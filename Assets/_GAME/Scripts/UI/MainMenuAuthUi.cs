using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>MainMenu authentication UI backed by Supabase when configured, with a local-only preview fallback.</summary>
public sealed class MainMenuAuthUi : MonoBehaviour
{
    [Serializable] private sealed class CloudProfileRow { public string display_name,rename_available_at; public int avatar_id; }
    [Serializable] private sealed class CloudProfileRows { public CloudProfileRow[] items; }
    private const string SessionKey = "DATN.AuthPreview.LoggedIn";
    // Local UI prototype only. Replace with the backend auth provider before any online release.
    private const string DemoUsername = "admin";
    private const string DemoPassword = "123456";
    private enum Page { Login, Register, Forgot, Verify, Reset, Done, Account, Logout }
    public static bool IsLoggedIn => !PlayerProgress.Data.signedOut && (SupabaseAuthClient.HasSession ||
        (SupabaseAuthClient.LocalDemoEnabled && PlayerPrefs.GetInt(SessionKey, 0) == 1));
    public static void ClearSession()
    {
        PlayerPrefs.DeleteKey(SessionKey);
        PlayerPrefs.Save();
        if (Application.isPlaying && SupabaseAuthClient.HasSession) SupabaseAuthClient.Ensure().SignOut(null);
    }

    private TdGuiTheme theme;
    private SupabaseAuthClient authClient;
    private RectTransform veil, board;
    private Button sign;
    private Text signLabel;
    private Text status;
    private InputField nameField, emailField, passwordField, confirmField, codeField;
    private string pendingEmail = "", pendingName = "";
    private bool resetting;
    private Page page;

    private void Start()
    {
        authClient = SupabaseAuthClient.Ensure();
        theme = Resources.Load<TdGuiTheme>("TdGuiTheme");
        Transform signTransform = null;
        foreach (var candidate in GetComponentsInChildren<RectTransform>(true))
            if (candidate.name == "Player Name Sign") { signTransform = candidate; break; }
        if (!signTransform) { Debug.LogError("MainMenu auth: Player Name Sign not found.", this); return; }
        signLabel = signTransform.Find("Player Name")?.GetComponent<Text>();
        var signImage = signTransform.GetComponent<Image>();
        signImage.raycastTarget = true;
        sign = signTransform.GetComponent<Button>() ?? signTransform.gameObject.AddComponent<Button>();
        sign.targetGraphic = signImage;
        sign.onClick.AddListener(OpenFromSign);
        BuildOverlay();
        PlayerProgress.Changed += RefreshSign;
        RefreshSign();
    }

    private void OnDestroy()
    {
        if (sign) sign.onClick.RemoveListener(OpenFromSign);
        PlayerProgress.Changed -= RefreshSign;
    }

    private void Update()
    {
        if (!veil) return;
        string notice = authClient.TakeSessionNotice();
        if (!string.IsNullOrEmpty(notice))
        {
            Open(Page.Login);
            ShowStatus(notice);
        }
        if (veil.gameObject.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
    }

    private void RefreshSign()
    {
        if (signLabel) signLabel.text = IsLoggedIn ? PlayerProgress.DisplayName : "Đăng nhập";
    }

    private void BuildOverlay()
    {
        veil = Rect(transform, "Authentication Overlay", Vector2.zero, Vector2.zero);
        veil.anchorMin = Vector2.zero;
        veil.anchorMax = Vector2.one;
        veil.offsetMin = veil.offsetMax = Vector2.zero;
        var shade = veil.gameObject.AddComponent<Image>();
        shade.color = new Color(.06f, .07f, .04f, .70f);
        shade.raycastTarget = true;
        var outside = veil.gameObject.AddComponent<Button>();
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);

        board = Rect(veil, "Auth Panel", new Vector2(780, 900), Vector2.zero);
        var panel = board.gameObject.AddComponent<Image>();
        panel.color = new Color(.20f, .15f, .10f, .97f);
        panel.raycastTarget = true;
        var panelHit = board.gameObject.AddComponent<Button>();
        panelHit.transition = Selectable.Transition.None;
        var border = board.gameObject.AddComponent<Outline>();
        border.effectColor = new Color(.78f, .66f, .43f, .75f);
        border.effectDistance = new Vector2(3, -3);
        veil.gameObject.SetActive(false);
    }

    public void ShowLogin()
    {
        GuiAudio.Click();
        Open(Page.Login);
    }

    private void OpenFromSign()
    {
        if (!IsLoggedIn) { ShowLogin(); return; }
        GuiAudio.Click();
        Open(Page.Account);
    }
    private void Open(Page next)
    {
        page = next;
        veil.gameObject.SetActive(true);
        for (int i = board.childCount - 1; i >= 0; i--) Destroy(board.GetChild(i).gameObject);
        nameField = emailField = passwordField = confirmField = codeField = null;
        string title = next == Page.Login || next == Page.Register ? "CHÀO MỪNG CHỈ HUY" :
            next == Page.Forgot ? "QUÊN MẬT KHẨU" : next == Page.Verify ? "XÁC MINH EMAIL" :
            next == Page.Reset ? "MẬT KHẨU MỚI" : next == Page.Done ? "ĐÃ ĐỔI MẬT KHẨU" :
            next == Page.Account ? "TÀI KHOẢN CHỈ HUY" : "ĐĂNG XUẤT?";
        Label("Heading", title, new Vector2(690, 72), new Vector2(-5, 384), 42, GameTypography.Role.Display);
        WoodButton("Close", "×", new Vector2(74, 65), new Vector2(336, 386), Close, 42);

        if (next == Page.Login || next == Page.Register)
        {
            TextButton("Login Tab", "Đăng nhập", new Vector2(-235, 288), () => Open(Page.Login), next == Page.Login);
            TextButton("Register Tab", "Đăng ký", new Vector2(-40, 288), () => Open(Page.Register), next == Page.Register);
            var line = Rect(board, "Tab Divider", new Vector2(680, 2), new Vector2(0, 249));
            line.gameObject.AddComponent<Image>().color = new Color(.67f, .55f, .34f, .65f);
        }

        switch (next)
        {
            case Page.Login:
                emailField = Field("Email", "Email hoặc tài khoản", "admin hoặc chihuy@email.com", 158, InputField.ContentType.Standard, pendingEmail);
                passwordField = Field("Password", "Mật khẩu", "Nhập mật khẩu", 29, InputField.ContentType.Password);
                WoodButton("Login", "ĐĂNG NHẬP", new Vector2(250, 75), new Vector2(195, -110), Login);
                TextButton("Forgot", "Quên mật khẩu?", new Vector2(-240, -211), () => Open(Page.Forgot));
                Label("Demo Hint", SupabaseAuthClient.LocalDemoEnabled
                    ? "Tài khoản thử: admin  ·  Mật khẩu: 123456"
                    : "Tài khoản online: đăng nhập bằng email đã xác minh", new Vector2(680, 45), new Vector2(0, -275), 20);
                WoodButton("Demo", "VÀO NHANH TÀI KHOẢN THỬ", new Vector2(420, 73), new Vector2(115, -360), DemoLogin, 27);
                if (!SupabaseAuthClient.LocalDemoEnabled) board.Find("Demo")?.gameObject.SetActive(false);
                break;
            case Page.Register:
                nameField = Field("Name", "Tên chỉ huy", "Ví dụ: Ranger_07", 179);
                emailField = Field("Email", "Email", "chihuy@email.com", 74, InputField.ContentType.EmailAddress, pendingEmail);
                passwordField = Field("Password", "Mật khẩu", "Ít nhất 8 ký tự", -31, InputField.ContentType.Password);
                confirmField = Field("Confirm", "Xác nhận mật khẩu", "Nhập lại mật khẩu", -136, InputField.ContentType.Password);
                WoodButton("Register", "ĐĂNG KÝ", new Vector2(250, 76), new Vector2(205, -322), Register);
                break;
            case Page.Forgot:
                Label("Intro", "Nhập email để nhận mã đặt lại mật khẩu.", new Vector2(650, 65), new Vector2(-5, 230), 27);
                emailField = Field("Email", "Email tài khoản", "chihuy@email.com", 100, InputField.ContentType.EmailAddress, pendingEmail);
                WoodButton("Send Code", "GỬI MÃ", new Vector2(250, 76), new Vector2(190, -55), BeginPasswordReset);
                TextButton("Back to Login", "Quay lại đăng nhập", new Vector2(-200, -175), () => Open(Page.Login));
                break;
            case Page.Verify:
                Label("Intro", "Mã xác minh đã gửi đến " + pendingEmail, new Vector2(660, 75), new Vector2(0, 220), 26);
                codeField = Field("Code", "Mã xác minh", "6 chữ số", 78, InputField.ContentType.IntegerNumber);
                Label("Preview Note", SupabaseAuthClient.IsConfigured ? "Nhập mã 6 chữ số vừa nhận trong email." : "Bản thử local: nhập mã bất kỳ để xem tiếp.", new Vector2(665, 70), new Vector2(0, -68), 21);
                WoodButton("Verify", "XÁC NHẬN", new Vector2(260, 76), new Vector2(180, -188), Verify);
                TextButton("Resend", "Gửi lại mã", new Vector2(-245, -190), ResendCode);
                break;
            case Page.Reset:
                passwordField = Field("New Password", "Mật khẩu mới", "Ít nhất 8 ký tự", 174, InputField.ContentType.Password);
                confirmField = Field("Confirm", "Xác nhận mật khẩu mới", "Nhập lại mật khẩu mới", 42, InputField.ContentType.Password);
                WoodButton("Save Password", "LƯU MẬT KHẨU", new Vector2(330, 76), new Vector2(155, -132), SaveNewPassword);
                break;
            case Page.Done:
                Label("Success", "Mật khẩu đã được đặt lại. Hãy đăng nhập lại.", new Vector2(650, 100), new Vector2(0, 165), 30);
                WoodButton("Back to Login", "ĐĂNG NHẬP LẠI", new Vector2(340, 78), new Vector2(0, -95), () => Open(Page.Login));
                break;
            case Page.Account:
                Label("Player Name", PlayerProgress.DisplayName, new Vector2(640, 85), new Vector2(0, 155), 42, GameTypography.Role.Display);
                Label("Player Email", PlayerProgress.Data.email, new Vector2(640, 70), new Vector2(0, 65), 27);
                WoodButton("Change Password", "ĐỔI MẬT KHẨU", new Vector2(320, 75), new Vector2(0, -105), () => StartPasswordReset(PlayerProgress.Data.email));
                WoodButton("Logout", "ĐĂNG XUẤT", new Vector2(300, 75), new Vector2(0, -230), () => Open(Page.Logout));
                break;
            case Page.Logout:
                Label("Logout Question", "Bạn muốn đăng xuất khỏi tài khoản này?", new Vector2(650, 100), new Vector2(0, 145), 30);
                WoodButton("Cancel", "HỦY", new Vector2(235, 75), new Vector2(-150, -135), () => Open(Page.Account));
                WoodButton("Confirm Logout", "ĐĂNG XUẤT", new Vector2(280, 75), new Vector2(170, -135), Logout);
                break;
        }
        status = Label("Status", "", new Vector2(680, 65), new Vector2(0, -422), 21);
        status.color = new Color(1f, .75f, .59f);
        EventSystem.current?.SetSelectedGameObject(null);
    }

    private string EmailOrDemo() => string.IsNullOrWhiteSpace(emailField?.text) ? "admin@example.test" : emailField.text.Trim();
    private void Login()
    {
        string username = (emailField?.text ?? "").Trim();
        string password = passwordField?.text ?? "";
        if (SupabaseAuthClient.LocalDemoEnabled &&
            string.Equals(username, DemoUsername, StringComparison.OrdinalIgnoreCase) && password == DemoPassword)
        {
            pendingEmail = "admin@example.test";
            FinishLogin(DemoUsername, true);
            return;
        }
        if (!SupabaseAuthClient.IsConfigured)
        {
            ShowStatus(SupabaseAuthClient.LocalDemoEnabled
                ? "Thông tin chưa đúng. Bản thử hiện dùng admin / 123456."
                : "Chưa cấu hình máy chủ đăng nhập.");
            return;
        }
        if (!username.Contains("@")) { ShowStatus("Đăng nhập online cần dùng email đã đăng ký."); return; }
        ShowStatus("Đang đăng nhập...");
        authClient.SignIn(username, password, (ok, message) =>
        {
            if (!ok) { ShowStatus(message); return; }
            pendingEmail = SupabaseAuthClient.CurrentEmail;
            string displayName = string.IsNullOrWhiteSpace(SupabaseAuthClient.CurrentDisplayName)
                ? pendingEmail.Split('@')[0] : SupabaseAuthClient.CurrentDisplayName;
            FinishLogin(displayName, false);
        });
    }
    private void DemoLogin()
    {
        if (!SupabaseAuthClient.LocalDemoEnabled) { ShowStatus("Tài khoản thử chỉ dùng khi chưa cấu hình backend."); return; }
        pendingEmail = "admin@example.test";
        FinishLogin(DemoUsername, true);
    }
    private void Register()
    {
        pendingEmail = EmailOrDemo();
        pendingName = string.IsNullOrWhiteSpace(nameField.text) ? "Chỉ huy" : nameField.text.Trim();
        if (confirmField.text != passwordField.text) { ShowStatus("Hai mật khẩu chưa khớp."); return; }
        if (passwordField.text.Length < 8) { ShowStatus("Mật khẩu cần ít nhất 8 ký tự."); return; }
        if (!pendingEmail.Contains("@")) { ShowStatus("Nhập địa chỉ email hợp lệ."); return; }
        resetting = false;
        if (!SupabaseAuthClient.IsConfigured)
        {
            Open(Page.Verify);
            return;
        }
        ShowStatus("Đang tạo tài khoản...");
        authClient.SignUp(pendingEmail, passwordField.text, pendingName, (ok, message) =>
        {
            if (!ok) { ShowStatus(message); return; }
            if (SupabaseAuthClient.HasSession) FinishLogin(pendingName, false);
            else Open(Page.Verify);
        });
    }
    private void Verify()
    {
        if (!SupabaseAuthClient.IsConfigured)
        {
            if (resetting) Open(Page.Reset); else FinishLogin(pendingName, true);
            return;
        }
        string code = (codeField?.text ?? "").Trim();
        if (code.Length < 6) { ShowStatus("Nhập mã xác minh 6 chữ số trong email."); return; }
        ShowStatus("Đang xác minh...");
        authClient.VerifyEmail(pendingEmail, code, resetting ? "recovery" : "signup", (ok, message) =>
        {
            if (!ok) { ShowStatus(message); return; }
            if (resetting) Open(Page.Reset);
            else FinishLogin(string.IsNullOrWhiteSpace(SupabaseAuthClient.CurrentDisplayName) ? pendingName : SupabaseAuthClient.CurrentDisplayName, false);
        });
    }
    private void FinishLogin(string name, bool localDemo)
    {
        PlayerProgress.Data.profileName = name;
        PlayerProgress.Data.email = pendingEmail;
        PlayerProgress.Data.signedOut = false;
        if (localDemo)
        {
            authClient.SignOut(null);
            PlayerPrefs.SetInt(SessionKey, 1);
        }
        else PlayerPrefs.DeleteKey(SessionKey);
        PlayerProgress.Store();
        RefreshSign();
        if (!localDemo && SupabaseAuthClient.HasSession)
        {
            SupabaseGameDataClient.SetPresence("online", (ok, message) => { if (!ok) Debug.LogWarning("Could not update player presence: " + message, this); });
            SupabaseGameDataClient.LoadCampaignProgress((progressOk, progressJson) =>
            {
                if (!progressOk) { Debug.LogWarning("Could not load cloud campaign progress: " + progressJson); return; }
                SupabaseGameDataClient.LoadCampaignRuns((runsOk, runsJson) =>
                {
                    if (runsOk) PlayerProgress.MergeCloudCampaign(progressJson, runsJson);
                    else Debug.LogWarning("Could not load cloud campaign history: " + runsJson);
                });
            });
            SupabaseGameDataClient.LoadMyProfile((ok, json) =>
            {
                if (!ok) { Debug.LogWarning("Could not load cloud profile: " + json, this); return; }
                try
                {
                    var rows = JsonUtility.FromJson<CloudProfileRows>("{\"items\":" + json + "}");
                    if (rows?.items != null && rows.items.Length > 0)
                    {
                        var profile = rows.items[0];
                        PlayerProgress.ApplyCloudProfile(profile.display_name, profile.avatar_id, profile.rename_available_at);
                        if (this) RefreshSign();
                    }
                }
                catch (Exception e) { Debug.LogWarning("Could not parse cloud profile: " + e.Message, this); }
            });
        }
        Close();
    }
    private void BeginPasswordReset()
    {
        StartPasswordReset(EmailOrDemo());
    }
    private void StartPasswordReset(string email)
    {
        pendingEmail = (email ?? "").Trim();
        resetting = true;
        if (!SupabaseAuthClient.IsConfigured) { Open(Page.Verify); return; }
        if (!pendingEmail.Contains("@")) { ShowStatus("Nhập email tài khoản trước."); return; }
        ShowStatus("Đang gửi mã khôi phục...");
        authClient.RequestPasswordReset(pendingEmail, (ok, message) =>
        {
            if (!ok) { ShowStatus(message); return; }
            Open(Page.Verify);
        });
    }
    private void ResendCode()
    {
        if (!SupabaseAuthClient.IsConfigured) { ShowStatus("Đã gửi lại mã thử."); return; }
        ShowStatus("Đang gửi lại mã...");
        if (resetting)
            authClient.RequestPasswordReset(pendingEmail, (ok, message) => ShowStatus(ok ? "Đã gửi lại mã khôi phục." : message));
        else
            authClient.ResendEmailCode(pendingEmail, "signup", (ok, message) => ShowStatus(ok ? "Đã gửi lại mã xác minh." : message));
    }
    private void SaveNewPassword()
    {
        if (passwordField.text.Length < 8) { ShowStatus("Mật khẩu cần ít nhất 8 ký tự."); return; }
        if (confirmField.text != passwordField.text) { ShowStatus("Hai mật khẩu chưa khớp."); return; }
        if (!SupabaseAuthClient.IsConfigured) { Open(Page.Done); return; }
        ShowStatus("Đang cập nhật mật khẩu...");
        authClient.UpdatePassword(passwordField.text, (ok, message) =>
        {
            if (!ok) { ShowStatus(message); return; }
            PlayerPrefs.DeleteKey(SessionKey);
            authClient.SignOut((_, __) =>
            {
                PlayerProgress.SignOut();
                Open(Page.Done);
            });
        });
    }
    private void Logout()
    {
        if (SupabaseAuthClient.HasSession)
        {
            ShowStatus("Đang đăng xuất...");
            authClient.SignOut((_, __) => FinishLogout());
        }
        else FinishLogout();
    }
    private void FinishLogout() { PlayerProgress.SignOut(); pendingName = pendingEmail = ""; RefreshSign(); Close(); }
    private void Close() { if (veil) veil.gameObject.SetActive(false); EventSystem.current?.SetSelectedGameObject(null); }
    private void ShowStatus(string message) { if (status) status.text = message; }

    private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }
    private Text Label(string name, string value, Vector2 size, Vector2 position, int fontSize, GameTypography.Role role = GameTypography.Role.Body)
    {
        var rect = Rect(board, name, size, position);
        var text = rect.gameObject.AddComponent<Text>();
        text.text = value;
        text.font = role == GameTypography.Role.Display ? GameTypography.Display : GameTypography.Body;
        text.fontSize = fontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, .88f, .68f);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(17, fontSize - 9);
        text.resizeTextMaxSize = fontSize;
        text.raycastTarget = false;
        var typography = rect.gameObject.AddComponent<GameTypography>();
        typography.role = role;
        return text;
    }
    private void WoodButton(string name, string caption, Vector2 size, Vector2 position, Action action, int fontSize = 30)
    {
        var rect = Rect(board, name, size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = theme ? theme.Get("shop/button_empty") : null;
        image.color = image.sprite ? Color.white : new Color(.38f, .23f, .12f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { GuiAudio.Click(); action(); });
        var text = Label(name + " Label", caption, size - new Vector2(24, 12), position, fontSize, GameTypography.Role.Display);
        text.transform.SetParent(rect, false);
        text.rectTransform.anchoredPosition = Vector2.zero;
    }
    private void TextButton(string name, string caption, Vector2 position, Action action, bool selected = false)
    {
        var rect = Rect(board, name, new Vector2(215, 58), position);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = selected ? new Color(.72f, .46f, .18f, .28f) : new Color(0, 0, 0, .001f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => { GuiAudio.Click(); action(); });
        var label = Label(name + " Label", caption, new Vector2(207, 56), Vector2.zero, 27);
        label.transform.SetParent(rect, false);
        label.rectTransform.anchoredPosition = Vector2.zero;
    }
    private InputField Field(string id, string caption, string hint, float labelY,
        InputField.ContentType content = InputField.ContentType.Standard, string initial = "")
    {
        var heading = Label(id + " Label", caption, new Vector2(650, 40), new Vector2(-5, labelY), 25);
        heading.alignment = TextAnchor.MiddleLeft;
        var rect = Rect(board, id + " Field", new Vector2(665, 70), new Vector2(0, labelY - 63));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.12f, .17f, .13f, 1f);
        var input = rect.gameObject.AddComponent<InputField>();
        input.targetGraphic = image;
        input.contentType = content;
        var valueRect = Rect(rect, "Text", new Vector2(625, 62), Vector2.zero);
        var value = valueRect.gameObject.AddComponent<Text>();
        value.font = GameTypography.Body;
        value.fontSize = 27;
        value.color = new Color(.98f, .95f, .86f);
        value.alignment = TextAnchor.MiddleLeft;
        value.supportRichText = false;
        valueRect.gameObject.AddComponent<GameTypography>().role = GameTypography.Role.Body;
        var hintRect = Rect(rect, "Placeholder", new Vector2(625, 62), Vector2.zero);
        var placeholder = hintRect.gameObject.AddComponent<Text>();
        placeholder.font = GameTypography.Body;
        placeholder.fontSize = 25;
        placeholder.fontStyle = FontStyle.Italic;
        placeholder.color = new Color(.62f, .61f, .54f);
        placeholder.alignment = TextAnchor.MiddleLeft;
        placeholder.text = hint;
        input.textComponent = value;
        input.placeholder = placeholder;
        input.text = initial;
        return input;
    }
}
