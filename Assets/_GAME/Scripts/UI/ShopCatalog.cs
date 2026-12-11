using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Tower Defense/Shop Catalog")]
public sealed class ShopCatalog : ScriptableObject
{
    public ShopItem[] items = Array.Empty<ShopItem>();
    public ShopItem Find(string id) => Array.Find(items, x => x.id == id);
}

[Serializable]
public sealed class ShopItem
{
    public string id, title, description, rarity = "COMMON", equipmentSlot;
    [Range(0, 2)] public int category;
    [Min(0)] public int price;
    public bool premium;
    public Sprite icon;
    public bool Consumable => category == 2;
}
