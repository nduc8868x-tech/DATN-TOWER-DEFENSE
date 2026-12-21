using System;
using UnityEngine;

/// <summary>
/// Authenticated client surface for player-owned game data. Authorization and writes are enforced
/// by Postgres RLS/RPC; this component never contains a secret/service-role key.
/// </summary>
public static class SupabaseGameDataClient
{
    [Serializable] private sealed class ItemRequest { public string p_item_id; public string p_request_id; }
    [Serializable] private sealed class RenameRequest { public string p_display_name; }
    [Serializable] private sealed class CampaignRequest
    {
        public string p_client_run_id, p_level_id, p_outcome, p_ended_at;
        public int p_difficulty, p_stars, p_lives;
    }
    [Serializable] private sealed class FriendSearchRequest { public string p_query; }
    [Serializable] private sealed class FriendRequest { public string p_recipient; }
    [Serializable] private sealed class FriendResponse { public string p_request; public bool p_accept; }
    [Serializable] private sealed class PresenceRequest { public string p_status; }
    [Serializable] private sealed class AvatarRequest { public int p_avatar; }
    [Serializable] private sealed class EquipRequest { public string p_item_id; }
    [Serializable] private sealed class DirectRequest { public string p_friend; }
    [Serializable] private sealed class SendMessageRequest { public string p_conversation, p_body; }
    [Serializable] private sealed class ConversationRequest { public string p_conversation; }
    [Serializable] private sealed class BlockRequest { public string p_target; }
    [Serializable] private sealed class LeaderboardRequest { public string p_season; public int p_limit,p_offset; }
    [Serializable] private sealed class EmptyRequest { }

    public static bool Available => SupabaseAuthClient.HasSession;

    public static void LoadWallet(Action<bool, string> complete) =>
        Get("wallets?select=currency_id,balance", complete);

    public static void LoadInventory(Action<bool, string> complete) =>
        Get("player_inventory?select=item_id,quantity", complete);

    public static void LoadCampaignProgress(Action<bool,string> complete) =>
        Get("campaign_progress?select=level_id,difficulty,best_stars,best_lives,updated_at", complete);

    public static void LoadCampaignRuns(Action<bool,string> complete) =>
        Get("campaign_runs?select=level_id,difficulty,outcome,stars,lives_remaining,ended_at&order=ended_at.desc&limit=40", complete);

    public static void LoadEquipment(Action<bool, string> complete) =>
        Get("player_equipment?select=equipment_slot,item_id", complete);

    public static void LoadCatalog(Action<bool, string> complete) =>
        SupabaseAuthClient.Ensure().ApiRequest("/rest/v1/shop_catalog?select=item_id,title,kind,rarity,equipment_slot,currency_id,price,catalog_version&active=eq.true&order=item_id.asc", "GET", "", complete);

    public static void LoadMyProfile(Action<bool,string> complete) =>
        SupabaseAuthClient.Ensure().ApiRequest("/rest/v1/player_profiles?select=user_id,display_name,avatar_id,rename_available_at&user_id=eq."+SupabaseAuthClient.CurrentUserId, "GET", "", complete);

    public static void LoadFriends(Action<bool,string> complete) => Call("list_friends", new EmptyRequest(), complete);
    public static void LoadFriendRequests(Action<bool,string> complete) => Call("list_friend_requests", new EmptyRequest(), complete);
    public static void LoadLeaderboard(string seasonId,int limit,int offset,Action<bool,string> complete) =>
        Call("list_leaderboard",new LeaderboardRequest{p_season=seasonId,p_limit=Mathf.Clamp(limit,1,100),p_offset=Mathf.Max(0,offset)},complete);

    public static void Purchase(string itemId, Action<bool, string> complete) =>
        Call("shop_purchase", new ItemRequest { p_item_id = itemId, p_request_id = Guid.NewGuid().ToString() }, complete);

    public static void Equip(string itemId, Action<bool, string> complete) =>
        Call("shop_equip", new EquipRequest { p_item_id = itemId }, complete);

    public static void Consume(string itemId, Action<bool, string> complete) =>
        Call("shop_consume", new ItemRequest { p_item_id = itemId, p_request_id = Guid.NewGuid().ToString() }, complete);

    public static void Rename(string displayName, Action<bool, string> complete) =>
        Call("rename_player", new RenameRequest { p_display_name = displayName }, complete);

    public static void SetAvatar(int avatarId, Action<bool, string> complete) =>
        Call("set_avatar_id", new AvatarRequest { p_avatar = avatarId }, complete);

    public static void SaveCampaignRun(string levelId, int difficulty, bool won, int stars, int lives, Action<bool, string> complete)
    {
        Call("save_campaign_run", new CampaignRequest {
            p_client_run_id = Guid.NewGuid().ToString(), p_level_id = levelId,
            p_difficulty = Mathf.Clamp(difficulty, 0, 2), p_outcome = won ? "win" : "loss",
            p_stars = Mathf.Clamp(stars, 0, 3), p_lives = Mathf.Max(0, lives), p_ended_at = DateTime.UtcNow.ToString("o")
        }, complete);
    }

    public static void SearchPlayers(string query, Action<bool, string> complete) =>
        Call("search_players", new FriendSearchRequest { p_query = query }, complete);

    public static void SendFriendRequest(string recipientId, Action<bool, string> complete) =>
        Call("send_friend_request", new FriendRequest { p_recipient = recipientId }, complete);

    public static void RespondFriendRequest(string requestId, bool accept, Action<bool, string> complete) =>
        Call("respond_friend_request", new FriendResponse { p_request = requestId, p_accept = accept }, complete);

    public static void OpenDirectConversation(string friendId, Action<bool, string> complete) =>
        Call("open_direct_conversation", new DirectRequest { p_friend = friendId }, complete);

    public static void SetPresence(string status, Action<bool, string> complete = null) =>
        Call("update_presence", new PresenceRequest { p_status = status }, complete);

    public static void MarkConversationRead(string conversationId,Action<bool,string> complete=null) =>
        Call("mark_conversation_read",new ConversationRequest{p_conversation=conversationId},complete);

    public static void BlockPlayer(string userId,Action<bool,string> complete=null) =>
        Call("block_player",new BlockRequest{p_target=userId},complete);

    public static void GetMessages(string conversationId, int limit, Action<bool, string> complete)
    {
        if (!Guid.TryParse(conversationId, out _)) { complete?.Invoke(false, "Hội thoại không hợp lệ."); return; }
        int safeLimit = Mathf.Clamp(limit, 1, 100);
        Get("messages?select=message_id,conversation_id,sender_id,body,created_at&conversation_id=eq." + conversationId +
            "&moderation_state=eq.visible&order=created_at.desc&limit=" + safeLimit, complete);
    }

    public static void SendMessage(string conversationId, string body, Action<bool, string> complete)
    {
        if (!Guid.TryParse(conversationId, out _)) { complete?.Invoke(false, "Hội thoại không hợp lệ."); return; }
        string trimmed = (body ?? "").Trim();
        if (trimmed.Length < 1 || trimmed.Length > 1000) { complete?.Invoke(false, "Tin nhắn cần từ 1 đến 1000 ký tự."); return; }
        Call("send_game_message", new SendMessageRequest { p_conversation = conversationId, p_body = trimmed }, complete);
    }

    private static void Get(string path, Action<bool, string> complete) =>
        SupabaseAuthClient.Ensure().ApiRequest("/rest/v1/" + path, "GET", "", complete);

    private static void Call(string name, object body, Action<bool, string> complete) =>
        SupabaseAuthClient.Ensure().Rpc(name, JsonUtility.ToJson(body), complete);
}
