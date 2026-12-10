using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal sealed class DifficultyMenuView
{
    private static readonly string[] OptionIds = { "Easy", "Normal", "Hard" };
    private static readonly Color Gold = new Color32(221, 182, 109, 255);
    private static readonly Color Trim = new Color32(114, 104, 77, 255);
    private readonly Image[] borders = new Image[OptionIds.Length];
    private readonly Text[] markers = new Text[OptionIds.Length];
    private int selected;

    public DifficultyMenuView(Transform root, int current, bool campaign)
    {
        for (int i = 0; i < OptionIds.Length; i++)
        {
            string id = OptionIds[i];
            borders[i] = root.Find(id + " Border").GetComponent<Image>();
            markers[i] = root.Find(id + "/Selected").GetComponent<Text>();
            int healthPercent = Mathf.RoundToInt(GuiRunRules.HealthMultiplierForDifficulty(i) * 100);
            root.Find(id + "/Enemy Health").GetComponent<Text>().text = $"Máu địch  {healthPercent}%";
        }

        if (!campaign)
            root.Find("Confirm/Caption").GetComponent<Text>().text = "VÀO TRẬN";

        Select(current);
    }

    public void Bind(Action<string, UnityAction> hook, Action<int> confirm)
    {
        for (int i = 0; i < OptionIds.Length; i++)
        {
            int index = i;
            hook(OptionIds[i], () => Select(index));
        }
        hook("Confirm", () => confirm(selected));
    }

    private void Select(int index)
    {
        selected = Mathf.Clamp(index, 0, OptionIds.Length - 1);
        for (int i = 0; i < OptionIds.Length; i++)
        {
            bool active = i == selected;
            borders[i].color = active ? Gold : Trim;
            markers[i].gameObject.SetActive(active);
        }
    }
}
