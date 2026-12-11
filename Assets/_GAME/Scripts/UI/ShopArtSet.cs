using UnityEngine;
[CreateAssetMenu(menuName="Tower Defense/Shop Art Set")]
public sealed class ShopArtSet : ScriptableObject
{
    public Sprite board, header, itemCard, previewFrame, descriptionPanel;
    public Sprite button, selectedButton, counter;
    public Sprite blueCurrency, premiumCurrency;
    public Sprite backButton, closeButton;
    public Sprite[] rarityRibbons;
    public Sprite[] skinIcons;
    public Sprite[] enemySkinIcons;
}
