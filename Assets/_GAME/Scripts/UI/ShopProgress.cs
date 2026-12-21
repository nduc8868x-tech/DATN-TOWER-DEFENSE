using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Local shop preview economy. Separate from in-battle gold and campaign progress.</summary>
public static class ShopProgress
{
    public const string SaveKey = "DATN.Shop.v1";
    [Serializable] public sealed class Entry { public string id; public int quantity; }
    [Serializable] public sealed class Equipment { public string slot, item; }
    [Serializable] public sealed class Save
    {
        public int version = 1, crystals = 1250, gems = 480;
        public List<Entry> inventory = new List<Entry>();
        public List<Equipment> equipment = new List<Equipment>();
    }
    static Save data;
    [Serializable] private sealed class WalletRow { public string currency_id; public long balance; }
    [Serializable] private sealed class InventoryRow { public string item_id; public int quantity; }
    [Serializable] private sealed class EquipmentRow { public string equipment_slot, item_id; }
    [Serializable] private sealed class WalletRows { public WalletRow[] items; }
    [Serializable] private sealed class InventoryRows { public InventoryRow[] items; }
    [Serializable] private sealed class EquipmentRows { public EquipmentRow[] items; }
    static int cloudCrystals, cloudGems;
    static readonly Dictionary<string,int> cloudInventory = new Dictionary<string,int>();
    static readonly Dictionary<string,string> cloudEquipment = new Dictionary<string,string>();
    static bool cloudLoaded;
    public static Save Data { get { if (data == null) Reload(); return data; } }
    public static bool CloudLoaded => cloudLoaded;
    public static int Crystals => SupabaseAuthClient.HasSession ? (cloudLoaded ? cloudCrystals : 0) : Data.crystals;
    public static int Gems => SupabaseAuthClient.HasSession ? (cloudLoaded ? cloudGems : 0) : Data.gems;
    public static void ClearCloudCache(){cloudLoaded=false;cloudInventory.Clear();cloudEquipment.Clear();cloudCrystals=cloudGems=0;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { data = null; cloudLoaded = false; cloudInventory.Clear(); cloudEquipment.Clear(); }
    public static void Reload()
    {
        try { data = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(SaveKey, "")); } catch { data = null; }
        if (data == null) data = new Save();
        if (data.inventory == null) data.inventory = new List<Entry>();
        if (data.equipment == null) data.equipment = new List<Equipment>();
        data.crystals = Mathf.Max(0, data.crystals); data.gems = Mathf.Max(0, data.gems);
    }
    static void Store() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data)); PlayerPrefs.Save(); }
    public static int Quantity(string id) => Mathf.Max(0, Data.inventory.Find(x => x.id == id)?.quantity ?? 0);
    public static bool Owned(string id) => SupabaseAuthClient.HasSession
        ? cloudLoaded && cloudInventory.TryGetValue(id, out int q) && q > 0
        : Quantity(id) > 0;
    public static int OwnedQuantity(string id) => SupabaseAuthClient.HasSession
        ? cloudLoaded && cloudInventory.TryGetValue(id, out int q) ? Mathf.Max(0,q) : 0
        : Quantity(id);
    public static bool Equipped(ShopItem item) => SupabaseAuthClient.HasSession
        ? cloudLoaded && cloudEquipment.TryGetValue(item.equipmentSlot, out string equipped) && equipped == item.id
        : Data.equipment.Exists(x => x.slot == item.equipmentSlot && x.item == item.id);

    public static void RefreshCloud(Action<bool,string> complete = null)
    {
        if (!SupabaseAuthClient.HasSession) { cloudLoaded = false; complete?.Invoke(false,"Đăng nhập để đồng bộ cửa hàng."); return; }
        ClearCloudCache();
        SupabaseGameDataClient.LoadWallet((walletOk,walletJson) =>
        {
            if (!walletOk) { complete?.Invoke(false,walletJson); return; }
            SupabaseGameDataClient.LoadInventory((inventoryOk,inventoryJson) =>
            {
                if (!inventoryOk) { complete?.Invoke(false,inventoryJson); return; }
                SupabaseGameDataClient.LoadEquipment((equipmentOk,equipmentJson) =>
                {
                    if (!equipmentOk) { complete?.Invoke(false,equipmentJson); return; }
                    try
                    {
                        var wallets = JsonUtility.FromJson<WalletRows>(WrapArray(walletJson));
                        var inventory = JsonUtility.FromJson<InventoryRows>(WrapArray(inventoryJson));
                        var equipment = JsonUtility.FromJson<EquipmentRows>(WrapArray(equipmentJson));
                        cloudCrystals=cloudGems=0;cloudInventory.Clear();cloudEquipment.Clear();
                        if(wallets?.items!=null)foreach(var row in wallets.items){int balance=row.balance<=0?0:row.balance>=int.MaxValue?int.MaxValue:(int)row.balance;if(row.currency_id=="crystals")cloudCrystals=balance;if(row.currency_id=="gems")cloudGems=balance;}
                        if(inventory?.items!=null)foreach(var row in inventory.items)cloudInventory[row.item_id]=row.quantity;
                        if(equipment?.items!=null)foreach(var row in equipment.items)cloudEquipment[row.equipment_slot]=row.item_id;
                        cloudLoaded=true; complete?.Invoke(true,"");
                    }
                    catch(Exception e){complete?.Invoke(false,"Không đọc được dữ liệu shop: "+e.Message);}
                });
            });
        });
    }
    static string WrapArray(string json) => "{\"items\":"+(string.IsNullOrEmpty(json)?"[]":json)+"}";

    public static void PurchaseOnline(ShopItem item, Action<bool,string> complete)
    {
        SupabaseGameDataClient.Purchase(item.id,(ok,message)=>{if(!ok){complete?.Invoke(false,message);return;}RefreshCloud((loaded,error)=>complete?.Invoke(loaded,loaded?"":error));});
    }
    public static void EquipOnline(ShopItem item, Action<bool,string> complete)
    {
        SupabaseGameDataClient.Equip(item.id,(ok,message)=>{if(!ok){complete?.Invoke(false,message);return;}RefreshCloud((loaded,error)=>complete?.Invoke(loaded,loaded?"":error));});
    }
    public static void UseOnline(ShopItem item, Action<bool,string> complete)
    {
        SupabaseGameDataClient.Consume(item.id,(ok,message)=>{if(!ok){complete?.Invoke(false,message);return;}RefreshCloud((loaded,error)=>complete?.Invoke(loaded,loaded?"":error));});
    }
    public static bool Purchase(ShopItem item, out string error)
    {
        error = "";
        if (item == null || item.price < 0) { error = "Vật phẩm không hợp lệ."; return false; }
        if (!item.Consumable && Quantity(item.id) > 0) { error = "Bạn đã sở hữu vật phẩm này."; return false; }
        int balance = item.premium ? Data.gems : Data.crystals;
        if (balance < item.price) { error = "Không đủ " + (item.premium ? "kim cương" : "tinh thể xanh") + "."; return false; }
        var entry = Data.inventory.Find(x => x.id == item.id);
        if (entry != null && entry.quantity == int.MaxValue) { error = "Kho vật phẩm đã đầy."; return false; }
        if (item.premium) Data.gems -= item.price; else Data.crystals -= item.price;
        if (entry == null) Data.inventory.Add(new Entry { id = item.id, quantity = 1 }); else entry.quantity++;
        Store(); return true;
    }
    public static bool Equip(ShopItem item)
    {
        if (item == null || item.Consumable || Quantity(item.id) < 1 || string.IsNullOrEmpty(item.equipmentSlot)) return false;
        var slot = Data.equipment.Find(x => x.slot == item.equipmentSlot);
        if (slot == null) Data.equipment.Add(new Equipment { slot = item.equipmentSlot, item = item.id }); else slot.item = item.id;
        Store(); return true;
    }
    // UI integration only: applying consumable effects to battles is a separate gameplay step.
    public static bool Use(ShopItem item)
    {
        if (item == null || !item.Consumable || Quantity(item.id) < 1) return false;
        Data.inventory.Find(x => x.id == item.id).quantity--; Store(); return true;
    }
    public static bool AddTestGems(int amount)
    {
        if (amount <= 0 || Data.gems > int.MaxValue - amount) return false;
        Data.gems += amount; Store(); return true;
    }
}
