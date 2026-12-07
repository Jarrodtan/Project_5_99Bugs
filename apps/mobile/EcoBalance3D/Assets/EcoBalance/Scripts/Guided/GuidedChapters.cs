// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SCRUM-374 Chapter flow: the 20-day Guided run is one ecological year in four seasonal chapters
/// (Summer, Autumn, Winter, Spring; 24 days each, matching <see cref="SeasonWeather.daysPerSeason"/>).
/// At each new season the run pauses on a chapter card that shows what carried over from the last
/// chapter (sheep, leopards, grass, family losses). The story can end early through
/// <see cref="EndStoryEarly"/>, e.g. when the family's main animal dies (Zhi Jie's FamilyManager).
/// </summary>
public partial class GuidedChallenge
{
    public const int ChapterCount = 4;
    public const int DaysPerChapter = ChallengeDays / ChapterCount;   // 24

    static (string title, string text)[] Chapters => new (string title, string text)[]   // a property: text is read when used (StoryText)
    {
        (StoryText.Get("GuidedChapters.chapter_summer", "Chapter 1: Summer"), StoryText.Get("GuidedChapters.grass_is_growing_and_the", "Grass is growing and the family is together. Help them grow strong before the cold comes.")),
        (StoryText.Get("GuidedChapters.chapter_autumn", "Chapter 2: Autumn"), StoryText.Get("GuidedChapters.days_are_getting_shorter_the", "Days are getting shorter. The grass is drying out, so food gets harder to find.")),
        (StoryText.Get("GuidedChapters.chapter_winter", "Chapter 3: Winter"), StoryText.Get("GuidedChapters.snow_covers_the_mountain_every", "Snow covers the mountain. Every animal must fight to stay warm and fed.")),
        (StoryText.Get("GuidedChapters.chapter_spring", "Chapter 4: Spring"), StoryText.Get("GuidedChapters.the_snow_melts_and_new", "The snow melts and new life arrives. Can the family make it through the year?")),
    };

    /// <summary>1-based chapter for the current day.</summary>
    public static int CurrentChapter { get; private set; } = 1;

    /// <summary>Set by <see cref="EndStoryEarly"/>; the run finishes on the next frame.</summary>
    public static string StoryOverReason { get; private set; }

    /// <summary>End the Guided story now (e.g. the main animal died). Safe to call more than once.</summary>
    public static void EndStoryEarly(string reason)
    {
        if (string.IsNullOrEmpty(StoryOverReason)) StoryOverReason = reason;
    }

    // What the last chapter card saw, so the next one can show what changed.
    struct ChapterSnapshot { public int sheep, leopards; public float grass; }
    readonly List<ChapterSnapshot> snapshots = new List<ChapterSnapshot>();

    GameObject chapterPanel;
    TextMeshProUGUI chapterTitle, chapterText;
    bool chapterOpen;

    static int ChapterForDay(int day) => Mathf.Clamp((day - 1) / DaysPerChapter + 1, 1, ChapterCount);

    void ResetChapters()
    {
        CurrentChapter = 1;
        StoryOverReason = null;   // statics survive Play without a domain reload
        snapshots.Clear();
        ResetFires();   // SCRUM-390
        ResetPlanting();
    }

    ChapterSnapshot Snapshot() => new ChapterSnapshot { sheep = Sheep, leopards = Leopards, grass = Vegetation };

    /// <summary>Called from Update once the intro is done. True while a chapter card is open or just opened.</summary>
    bool UpdateChapters(int day)
    {
        if (chapterOpen) return true;
        if (snapshots.Count == 0) snapshots.Add(Snapshot());   // chapter 1 starts when the intro closes
        int ch = ChapterForDay(day);
        if (ch <= CurrentChapter || showing || ScreenFlow.JournalOpen) return false;   // 28 Nov: the chapter card waits for the Field Journal (it paused the run under it)
        CurrentChapter = ch;
        ShowChapter(ch);
        return true;
    }

    void ShowChapter(int ch)
    {
        chapterOpen = true;
        PopupOpen = true;
        if (speed != null) speed.Pause();
        Mascot.Hide();

        var before = snapshots[snapshots.Count - 1];
        var now = Snapshot();
        snapshots.Add(now);

        var (title, text) = Chapters[ch - 1];
        var prev = Chapters[ch - 2].title.Substring(Chapters[ch - 2].title.IndexOf(':') + 2);
        string recap =
            $"<b>Since {prev}</b>\n" +
            StoryText.Format("GuidedChapters.blue_sheep", "Blue Sheep: {0} → {1}{2}\n", before.sheep, now.sheep, Change(now.sheep - before.sheep)) +
            StoryText.Format("GuidedChapters.snow_leopards", "Snow Leopards: {0} → {1}{2}\n", before.leopards, now.leopards, Change(now.leopards - before.leopards)) +
            $"Grass: {before.grass:0}% → {now.grass:0}%" + FireRecap() + PlantRecap();
        HideSideUiNow();
        if (ShowChapterOnShuminCard(ch, text, recap)) return;   // holiday: same card as Chapter 1
        chapterTitle.text = title;
        chapterText.text = $"{text}\n\n{recap}";
        chapterPanel.SetActive(true);
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): holiday, every chapter uses Shu Min's chapter card (IntroPanel in
    // GuidedExploration) with the research doc's text (Seasonal Chapters & Narrative > In-game Text), per story.
    // The code card is only a fallback without her scene.
    static string[] SheepIntro => StoryText.Lines(
        ("Chapter1.SheepIntro", "Summer has arrived in the Himalayan Highlands! The weather is warmer and fresh grass is growing. Miloy and his herd begin exploring the highlands, a home they share with many other animals."),
        ("Chapter2.SheepIntro", "Autumn has arrived in the Himalayan Highlands, and the weather is becoming cooler. Miloy and his herd must prepare for Winter as fresh grass becomes harder to find."),
        ("Chapter3.SheepIntro", "Winter has arrived, covering the highlands in snow and bringing colder weather. Miloy and his herd must search for food and survive through the coldest season of the year."),
        ("Chapter4.SheepIntro", "Spring has arrived, bringing warmer weather as fresh grass begins to grow again. Miloy and the animals of the highlands have a chance to recover after the long Winter."));
    static string[] SheepGoal => StoryText.Lines(
        ("Chapter1.SheepGoal", "Discover what Miloy and his herd need to survive the Summer."),
        ("Chapter2.SheepGoal", "Help Miloy and his herd prepare for the colder months ahead."),
        ("Chapter3.SheepGoal", "Explore how Miloy survives when food becomes harder to find."),
        ("Chapter4.SheepGoal", "Discover how Miloy and the highlands recover after Winter."));
    static string[] LeopardIntro => StoryText.Lines(
        ("Chapter1.LeopardIntro", "Summer has arrived in the Himalayan Highlands, bringing warmer weather and new life. Snowy and her sibling begin exploring their home while their mother searches for food."),
        ("Chapter2.LeopardIntro", "Autumn has arrived, and the highlands are becoming cooler. Snowy continues to grow as her family prepares for the colder months ahead."),
        ("Chapter3.LeopardIntro", "Winter has arrived, covering the highlands in snow. Snowy's family faces new challenges as they search for food and try to survive the cold."),
        ("Chapter4.LeopardIntro", "Spring has arrived, bringing warmer weather and new growth to the highlands. As the ecosystem begins to change, Snowy's family faces new opportunities and challenges."));
    static string[] LeopardGoal => StoryText.Lines(
        ("Chapter1.LeopardGoal", "Discover how Snowy and her family depend on each other and the highlands."),
        ("Chapter2.LeopardGoal", "Explore how Snowy's growth and prey availability affect her survival."),
        ("Chapter3.LeopardGoal", "Help Snowy face the challenges of surviving through Winter."),
        ("Chapter4.LeopardGoal", "Discover how changes in the ecosystem affect Snowy's future survival."));
    GameObject chapterBlocker;

    /// <summary>Puts chapter <paramref name="ch"/>'s doc text on Shu Min's card (also used for Chapter 1 at the start).</summary>
    void FillShuminChapterCard(int ch)
    {
        if (introPanel == null) return;
        bool leopard = FamilyManager.SelectedStory == FamilyStory.SnowLeopard;
        int i = Mathf.Clamp(ch, 1, ChapterCount) - 1;
        string season = Chapters[i].title.Substring(Chapters[i].title.IndexOf(':') + 2);
        SetText(Find(introPanel, "ChapterHeader"), "IntroTxt", $"Chapter {ch} · {season}");
        SetText(introPanel, "SeasonHeaderTxt", StoryText.Format("GuidedChapters.in_the_highlands", "{0} in the Highlands", season));
        SetText(introPanel, "IntroSeasonTxt", (leopard ? LeopardIntro : SheepIntro)[i]);
        SetText(introPanel, "GoalTxt", (leopard ? LeopardGoal : SheepGoal)[i]);
    }

    bool ShowChapterOnShuminCard(int ch, string text, string recap)
    {
        if (introPanel == null) return false;
        FillShuminChapterCard(ch);
        SetText(Find(introPanel, "StartBtn"), "Text (TMP)", StoryText.Get("GuidedChapters.continue", "Continue"));
        OnClick(introPanel, "StartBtn", CloseChapter);
        chapterBlocker = IntroBlocker();
        SimHud.SetWeatherVisible(false);
        introPanel.gameObject.SetActive(true);
        return true;
    }

    static string Change(int d) => d > 0 ? $"  <color=#2E8B57>(+{d})</color>" : d < 0 ? $"  <color=#C0392B>({d})</color>" : "";

    void CloseChapter()
    {
        if (chapterBlocker != null)
        {
            if (introPanel != null) introPanel.gameObject.SetActive(false);
            Destroy(chapterBlocker); chapterBlocker = null;
            SimHud.SetWeatherVisible(true); SetTerrainEditVisible(true);
        }
        chapterPanel.SetActive(false);
        chapterOpen = false;
        PopupOpen = false;
        quietUntil = Time.unscaledTime + QuietSecondsBetweenEvents;
        if (speed != null) speed.Play();
        DramaDirector.Announce(Chapters[CurrentChapter - 1].title);
    }

    public const string ChapterPrefab = "UI/ChapterCard";

    // Holiday: the season / chapter card is a prefab designers can edit (Resources/UI/ChapterCard); see UiPrefab.
    void BuildChapterUI(Transform root)
    {
        chapterPanel = UiPrefab.LoadOrBuild(ChapterPrefab, root, BuildChapterCard);
        chapterTitle = UiPrefab.Part<TextMeshProUGUI>(chapterPanel, "ChapterTitle");
        chapterText = UiPrefab.Part<TextMeshProUGUI>(chapterPanel, "ChapterText");
        UiPrefab.OnClick(chapterPanel, "Continue", CloseChapter);
        chapterPanel.SetActive(false);
    }

    /// <summary>Default chapter card. Parts: ChapterTitle, ChapterText, Continue (button).</summary>
    public static GameObject BuildChapterCard(Transform root)
    {
        var panel = Dim(root, "ChapterCard");
        var card = Box(panel.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f), new Color(0.97f, 0.97f, 0.95f, 1f));
        Label(card.transform, "", 60f, new Color(0.12f, 0.16f, 0.2f), 60f, 40f, 620f, TextAlignmentOptions.Top).name = "ChapterTitle";
        Label(card.transform, "", 36f, new Color(0.2f, 0.24f, 0.28f), 80f, 150f, 170f, TextAlignmentOptions.Top).name = "ChapterText";
        var b = Box(card.transform, "Continue", new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(330f, 100f), new Color(0.3f, 0.62f, 0.38f), new Vector2(0.5f, 0f));
        b.AddComponent<Button>();
        Label(b.transform, StoryText.Get("GuidedChapters.continue", "Continue"), 36f, Color.white);
        ScreenFlow.StyleLikeShumin(card, null);   // cream card, brown edge, Chewy font, Shu Min's green button
        return panel;
    }
}
