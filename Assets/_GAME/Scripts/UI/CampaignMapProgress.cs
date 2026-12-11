using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CampaignMapProgress : MonoBehaviour
{
    public const string SceneName = "CampaignMap";
    internal const int MaxStarsPerStage = 3;

    [Serializable]
    private sealed class StageRating
    {
        public string sceneName;
        public GameObject row;
        public Image[] stars;
        public RawImage flag;
        public Button button;
    }

    [SerializeField] private StageRating[] ratings;
    [SerializeField] private Text totalStars;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Texture unlockedFlag;
    [SerializeField] private Texture lockedFlag;

    private static readonly Color EmptyStarColor = new Color(0.37f, 0.35f, 0.32f, 0.75f);
    private UnityAction[] stageActions;

    private void OnEnable()
    {
        PlayerProgress.Changed += Refresh;
        mainMenuButton.onClick.AddListener(ReturnToMainMenu);
        stageActions = new UnityAction[ratings.Length];
        for (int i = 0; i < ratings.Length; i++)
        {
            int index = i;
            stageActions[i] = () => OpenStage(index);
            ratings[i].button.onClick.AddListener(stageActions[i]);
        }
        Refresh();
    }

    private void OnDisable()
    {
        PlayerProgress.Changed -= Refresh;
        mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        for (int i = 0; i < ratings.Length; i++)
            ratings[i].button.onClick.RemoveListener(stageActions[i]);
    }

    internal static bool IsUnlocked(int index, string levelScene) =>
        PlayerProgress.Stars(levelScene) > 0 || PlayerProgress.IsUnlocked(index + 1);

    private void Refresh()
    {
        int earned = 0;
        for (int i = 0; i < ratings.Length; i++)
        {
            var rating = ratings[i];
            int stars = PlayerProgress.Stars(rating.sceneName);
            bool unlocked = IsUnlocked(i, rating.sceneName);
            earned += stars;

            rating.flag.texture = unlocked ? unlockedFlag : lockedFlag;
            rating.button.interactable = unlocked;
            rating.row.SetActive(stars > 0);
            for (int j = 0; j < rating.stars.Length; j++)
                rating.stars[j].color = j < stars ? Color.white : EmptyStarColor;
        }
        totalStars.text = $"{earned}/{ratings.Length * MaxStarsPerStage}";
    }

    private void OpenStage(int index)
    {
        string levelScene = ratings[index].sceneName;
        if (IsUnlocked(index, levelScene) && CampaignStageDetails.Open(levelScene))
            GuiAudio.Click();
    }

    private void ReturnToMainMenu()
    {
        if (GuiNavigation.Go(GuiNavigation.CampaignReturnScene))
            GuiAudio.Click();
    }
}
