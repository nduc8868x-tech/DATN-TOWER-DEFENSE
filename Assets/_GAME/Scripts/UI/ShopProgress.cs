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
    public static Save Data { get { if (data == null) Reload(); return data; } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => data = null;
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
    public static bool Equipped(ShopItem item) => Data.equipment.Exists(x => x.slot == item.equipmentSlot && x.item == item.id);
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
