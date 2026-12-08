using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class CampaignStageDetails : MonoBehaviour
{
    public const string SceneName = "CampaignStageDetails";

    [Serializable]
    private sealed class Stage
    {
        public string sceneName;
        public string title;
        [TextArea] public string mission;
        public string terrain;
        [TextArea] public string tactics;
        public Texture preview;
    }

    [Serializable]
    private sealed class Page
    {
        public Button tab;
        public GameObject highlight;
        public GameObject content;
    }

    [SerializeField] private Stage[] stages;
    [SerializeField] private Page[] pages;
    [SerializeField] private Text stageNumber, stageTitle, mission, terrain, tactics, difficulty, bestStars, nextStage;
    [SerializeField] private RawImage preview;
    [SerializeField] private Image[] ratingStars;
    [SerializeField] private Button playButton;

    private static string requestedScene;
    private static readonly string[] DifficultyNames = { "Dễ", "Thường", "Khó" };
    private static readonly Color InactivePaper = new Color(.82f, .79f, .72f);
    private static readonly Color EmptyStar = new Color(.41f, .38f, .31f, .65f);
    private int stageIndex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSelection() => requestedScene = null;

    public static bool Open(string levelScene)
    {
        if (!GuiNavigation.Go(SceneName))
            return false;

        requestedScene = levelScene;
        return true;
    }

    private void Awake()
    {
        int index = Array.FindIndex(stages, stage => stage.sceneName == requestedScene);
        stageIndex = index >= 0 && CampaignMapProgress.IsUnlocked(index, stages[index].sceneName) ? index : 0;
        requestedScene = null;
    }

    private void OnEnable()
    {
        PlayerProgress.Changed += Refresh;
        Refresh();
        ShowPage(0);
    }

    private void OnDisable() => PlayerProgress.Changed -= Refresh;

    public void SelectPage(int index)
    {
        if (index < 0 || index >= pages.Length)
            return;

        if (pages[index].content.activeSelf)
            return;

        ShowPage(index);
        GuiAudio.Click();
    }

    private void ShowPage(int index)
    {
        for (int i = 0; i < pages.Length; i++)
        {
            bool selected = i == index;
            pages[i].content.SetActive(selected);
            pages[i].highlight.SetActive(selected);
            pages[i].tab.targetGraphic.color = selected ? Color.white : InactivePaper;
        }
    }

    private void Refresh()
    {
        var stage = stages[stageIndex];
        int count = PlayerProgress.Stars(stage.sceneName);
        stageNumber.text = $"MÀN {stageIndex + 1:00}";
        stageTitle.text = stage.title;
        mission.text = stage.mission;
        terrain.text = stage.terrain;
        tactics.text = stage.tactics;
        preview.texture = stage.preview;
        difficulty.text = DifficultyNames[Mathf.Clamp(PlayerProgress.Data.difficulty, 0, DifficultyNames.Length - 1)];
        bestStars.text = $"{count}/{CampaignMapProgress.MaxStarsPerStage} sao";
        for (int i = 0; i < ratingStars.Length; i++)
            ratingStars[i].color = i < count ? Color.white : EmptyStar;

        if (stageIndex + 1 == stages.Length)
            nextStage.text = "Đây là màn cuối của chiến dịch.";
        else
        {
            var next = stages[stageIndex + 1];
            nextStage.text = CampaignMapProgress.IsUnlocked(stageIndex + 1, next.sceneName)
                ? $"Màn tiếp theo đã mở: {next.title}."
                : $"Thắng trận để mở {next.title}.";
        }
        playButton.interactable = CampaignMapProgress.IsUnlocked(stageIndex, stage.sceneName)
            && Application.CanStreamedLevelBeLoaded(stage.sceneName);
    }

    public void ReturnToMap()
    {
        if (GuiNavigation.Go(CampaignMapProgress.SceneName))
            GuiAudio.Click();
    }

    public void PlayStage()
    {
        if (playButton.interactable && GuiNavigation.Go(stages[stageIndex].sceneName, useCampaignGate: true))
        {
            GuiNavigation.ReturnScene = CampaignMapProgress.SceneName;
            GuiAudio.Click();
        }
    }
}
