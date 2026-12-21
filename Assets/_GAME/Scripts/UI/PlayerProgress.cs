using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

public static class PlayerProgress
{
    [Serializable] private sealed class CloudProgressRow { public string level_id; public int difficulty,best_stars,best_lives; }
    [Serializable] private sealed class CloudProgressRows { public CloudProgressRow[] items; }
    [Serializable] private sealed class CloudRunRow { public string level_id,outcome,ended_at; public int difficulty,stars,lives_remaining; }
    [Serializable] private sealed class CloudRunRows { public CloudRunRow[] items; }
    public const string SaveKey="DATN.PlayerProgress.v1";
    private const string InGameNameKey = "RankedLocal.LastName";
    public const string GuestName = "admim123";
    private static readonly long RenameInterval = TimeSpan.FromDays(30).Ticks;
    [Serializable] public sealed class Result { public string scene; public int stars; }
    [Serializable] public sealed class CampaignRun
    {
        public string scene;
        public int stars, lives, difficulty;
        public long endedAt;
    }
    [Serializable] public sealed class Save
    {
        public int version=1;
        public bool signedOut;
        public string firstName="",lastName="",email="";
        public string profileName = "";
        public long renamedAt;
        public int avatar;
        public float music=.6f,sound=.8f;
        public int difficulty=1,quality=-1;
        public List<Result> results=new List<Result>();
        public List<CampaignRun> campaignRuns = new List<CampaignRun>();
    }
    private static Save data;
    public static Save Data { get { if(data==null)Reload();return data; } }
    public static event Action Changed;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){data=null;Changed=null;}
    public static void Reload()
    {
        try { data=JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey,"")); } catch { data=null; }
        if(data==null)data=new Save();if(data.results==null)data.results=new List<Result>();
        if (data.campaignRuns == null) data.campaignRuns = new List<CampaignRun>();
        data.difficulty=Mathf.Clamp(data.difficulty,0,2);
        data.music=Mathf.Clamp01(data.music);data.sound=Mathf.Clamp01(data.sound);
    }
    public static void Store(){PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(Data));PlayerPrefs.Save();Changed?.Invoke();}
    public static string ActivePlayerName
    {
        get
        {
            return Data.signedOut ? "" : SavedPlayerName;
        }
    }

    private static string SavedPlayerName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Data.profileName)) return Data.profileName;
            string name = PlayerPrefs.GetString(InGameNameKey).Trim();
            return name.Length > 0 ? name : (Data.lastName + " " + Data.firstName).Trim();
        }
    }

    public static string DisplayName => ActivePlayerName.Length > 0 ? ActivePlayerName : GuestName;
    public static bool HasProfileName => !Data.signedOut && !string.IsNullOrWhiteSpace(Data.profileName);
    public static DateTime RenameAvailableAt => Data.renamedAt > 0 && Data.renamedAt <= DateTime.MaxValue.Ticks - RenameInterval
        ? new DateTime(Data.renamedAt + RenameInterval, DateTimeKind.Utc) : DateTime.MinValue;

    public static bool CanRenameTo(string proposedName, out string name, out string error)
    {
        name = (proposedName ?? "").Trim().Normalize(NormalizationForm.FormC);
        if (DateTime.UtcNow < RenameAvailableAt)
            error = $"Có thể đổi tên từ {RenameAvailableAt.ToLocalTime():dd/MM/yyyy HH:mm}.";
        else if (name.Length < 3 || name.Length > 20 || !Regex.IsMatch(name, @"^[\p{L}\p{N}_ -]+$"))
            error = "Tên cần 3–20 ký tự. Dùng chữ, số, khoảng trắng, gạch ngang hoặc gạch dưới.";
        else if (string.Equals(name, DisplayName, StringComparison.Ordinal))
            error = "Nhập tên khác với tên hiện tại.";
        else
            error = "";
        return error.Length == 0;
    }

    public static bool TryRename(string proposedName, out string error)
    {
        if (!CanRenameTo(proposedName, out string name, out error)) return false;
        if (!TowerDefense.Ranked.RankedLadder.TryRename(SavedPlayerName, name, out error)) return false;
        Data.profileName = name;
        Data.renamedAt = DateTime.UtcNow.Ticks;
        RememberInGameName(name);
        return true;
    }

    public static void RecordCampaignRun(string scene, int lives, bool won)
    {
        if (scene.Length != 7 || !scene.StartsWith("Level", StringComparison.Ordinal) ||
            !int.TryParse(scene.Substring(5), out int level) || level < 1 || level > 9) return;

        Data.campaignRuns.Insert(0, new CampaignRun {
            scene = scene, lives = lives, difficulty = GuiRunRules.Difficulty,
            stars = won ? StarsForLives(lives) : 0, endedAt = DateTime.UtcNow.Ticks
        });
        if (Data.campaignRuns.Count > 40) Data.campaignRuns.RemoveRange(40, Data.campaignRuns.Count - 40);
        Store();
        if (SupabaseAuthClient.HasSession)
        {
            int runStars = won ? StarsForLives(lives) : 0;
            SupabaseGameDataClient.SaveCampaignRun(scene, GuiRunRules.Difficulty, won, runStars, lives,
                (ok, message) => { if (!ok) Debug.LogWarning("Cloud campaign save failed: " + message); });
        }
    }

    public static void RememberInGameName(string name)
    {
        PlayerPrefs.SetString(InGameNameKey, name);
        Data.signedOut = false;
        Store();
    }

    /// <summary>Updates the local cache after the authenticated rename RPC succeeds.</summary>
    public static void ApplyCloudRename(string name)
    {
        Data.profileName = name;
        Data.renamedAt = DateTime.UtcNow.Ticks;
        RememberInGameName(name);
    }

    public static void ApplyCloudProfile(string name, int avatar, string renameAvailableAt)
    {
        if (!string.IsNullOrWhiteSpace(name)) Data.profileName = name;
        if (avatar >= 0 && avatar <= 9) Data.avatar = avatar;
        if (DateTime.TryParse(renameAvailableAt, null, System.Globalization.DateTimeStyles.AdjustToUniversal, out DateTime available))
        {
            long previous = available.ToUniversalTime().Ticks - RenameInterval;
            Data.renamedAt = Math.Max(0, previous);
        }
        PlayerPrefs.SetString(InGameNameKey, Data.profileName);
        Store();
    }

    public static void MergeCloudCampaign(string progressJson, string runsJson)
    {
        try
        {
            var progress=JsonUtility.FromJson<CloudProgressRows>("{\"items\":"+progressJson+"}");
            if(progress?.items!=null)foreach(var row in progress.items)
            {
                var existing=Data.results.Find(r=>r.scene==row.level_id);
                if(existing==null)Data.results.Add(new Result{scene=row.level_id,stars=Mathf.Clamp(row.best_stars,0,3)});
                else existing.stars=Mathf.Max(existing.stars,Mathf.Clamp(row.best_stars,0,3));
            }
            var runs=JsonUtility.FromJson<CloudRunRows>("{\"items\":"+runsJson+"}");
            if(runs?.items!=null)foreach(var row in runs.items)
            {
                if(!DateTime.TryParse(row.ended_at,null,System.Globalization.DateTimeStyles.AdjustToUniversal,out DateTime ended))continue;
                long ticks=ended.ToUniversalTime().Ticks;
                bool duplicate=Data.campaignRuns.Exists(r=>r.scene==row.level_id&&r.difficulty==row.difficulty&&r.endedAt==ticks);
                if(!duplicate)Data.campaignRuns.Add(new CampaignRun{scene=row.level_id,difficulty=row.difficulty,stars=row.stars,lives=row.lives_remaining,endedAt=ticks});
            }
            Data.campaignRuns.Sort((a,b)=>b.endedAt.CompareTo(a.endedAt));
            if(Data.campaignRuns.Count>40)Data.campaignRuns.RemoveRange(40,Data.campaignRuns.Count-40);
            Store();
        }
        catch(Exception error){Debug.LogWarning("Could not merge cloud campaign save: "+error.Message);}
    }

    public static void SignOut()
    {
        MainMenuAuthUi.ClearSession();
        PlayerPrefs.DeleteKey(InGameNameKey);
        Data.signedOut = true;
        Store();
    }
    public static int Stars(string scene){foreach(var r in Data.results)if(r.scene==scene)return Mathf.Clamp(r.stars,0,3);return 0;}
    public static bool IsUnlocked(int number)=>number<=1||Stars("Level"+(number-1).ToString("00"))>0;
    public static int TotalStars
    {
        get { int total=0;foreach(var r in Data.results)total+=Mathf.Clamp(r.stars,0,3);return Mathf.Max(0,total); }
    }
    public static int StarsForLives(int lives) => lives <= 0 ? 0 : lives >= 20 ? 3 : lives > 15 ? 2 : 1;
    public static int Award(string scene,int lives,int startingLives)
    {
        int stars=StarsForLives(lives);
        if(stars==0)return 0;
        Result found=null;foreach(var r in Data.results)if(r.scene==scene){found=r;break;}
        if(found==null){found=new Result{scene=scene};Data.results.Add(found);}
        if(stars>found.stars){found.stars=stars;Store();}return stars;
    }
}

// Difficulty is captured once at restart for a consistent match.
public static class GuiRunRules
{
    public static int Difficulty {get;private set;}=1;
    public static float EnemyHealthMultiplier=>HealthMultiplierForDifficulty(Difficulty);
    public static float HealthMultiplierForDifficulty(int difficulty)=>difficulty==0?.8f:difficulty==2?1.3f:1f;
    public static void Capture(){Difficulty=PlayerProgress.Data.difficulty;}
}
