using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives FieldJournalScene. The scene's existing objects are found by NAME, the same way as SimHud,
/// so it can be restyled freely as long as these names stay: JournalPanel (the page; its children are
/// the Ecosystem page), HeaderTxt / SubTxt (fonts copied for the new pages), HeaderTxt_02 (kept on every
/// page), EcosystemBtn / InvestigationBtn / ObservationBtn / DYKBtn (tabs), PreviousBtn / NextBtn (page through tabs).
/// Adds three pages in code:
///   Investigations (wireframes 04/05): every case, locked ones with their clue, unlocked ones with what happened.
///   Observations (wireframe 06): the population graph of the run going on now (it keeps moving while the
///     journal is open), or of the last run, with numbered "What we noticed" notes pinned on it and, in Free
///     Exploration, the clue of a case still to find. Two views: Animals (how many of each) and Food &amp; Water
///     (grass and water left, grass eaten and water drunk in the last day, famine and thirst levels, with
///     "eaten today" tiles and green-to-red famine / thirst meters next to it).
///   Did You Know? (wireframe 02): fun facts about the animals.
/// Opens on Observations inside a run, on the discovered case from the popup, otherwise on Ecosystem.
/// Attached by <see cref="ScreenFlow"/> when the scene loads; BackBtn is wired there.
/// </summary>
public class FieldJournalScreen : MonoBehaviour
{
    public enum Page { Ecosystem, Investigations, Observations, Facts, Runs}
    const int PageCount = 5;

    static Page? requestedPage;
    static string requestedCaseKey;

    // My Runs
    GameObject runsPage;
    List<MyRuns> pastRuns = new();      // newest first
    int selectedRun;
    RectTransform runsContent;
    TextMeshProUGUI runsSub, runTitle, runBody;
    PopulationGraph runGraph;
    TextMeshProUGUI starsHint;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { requestedPage = null; requestedCaseKey = null; }   // domain reload is off

    /// <summary>Open on <paramref name="page"/> (and that case) next time the journal loads. Used by the discovery popup.</summary>
    public static void Request(Page page, string caseKey = null)
    {
        requestedPage = page;
        requestedCaseKey = caseKey;
    }

    public static void Attach(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Canvas>() == null) continue;
            if (root.GetComponent<FieldJournalScreen>() == null) root.AddComponent<FieldJournalScreen>();
            return;
        }
    }

    // Colours of the Guided popups / journal mock-up.
    static Color Ink = new(0.12f, 0.16f, 0.2f);
    static Color Body = new(0.2f, 0.24f, 0.28f);
    static Color Muted = new(0.45f, 0.5f, 0.54f);
    static Color Row = new(0.96f, 0.9f, 0.77f);
    static Color RowSelected = new(0.84f, 0.91f, 0.74f);
    static Color Card = new(0.98f, 0.94f, 0.84f);
    static Color Green = new(0.3f, 0.62f, 0.38f);
    static Color Blue = new(0.28f, 0.5f, 0.75f);
    static Color Orange = new(0.85f, 0.51f, 0.17f);
    static Color Grey = new(0.62f, 0.64f, 0.66f);
    static Color TabSelected = new(0.84f, 0.91f, 0.74f);

    // Did You Know? facts. Placeholders built from the facts already in the game (inspection panel) plus
    // well-known ones; replace with the research set DY01-DY10 (SCRUM-18) when it is written.
    /// <summary>
    /// Did You Know? facts: the Google Doc's "Did You Know" tab, DY01-DY10 (wording in StoryText.json, keys DY01..DY10).
    /// Order matters: [0] Snow Leopard, [1] Blue Sheep (used by <see cref="NextFactFor"/>), [2] Himalayan Highlands.
    /// </summary>
    static (string title, Color color, string[] facts)[] FactCards => new (string title, Color color, string[] facts)[]   // a property: text is read when used (StoryText)
    {
        (StoryText.Get("FieldJournalScreen.snow_leopard", "Snow Leopard"), Orange, new[]
        {
            StoryText.Get("DidYouKnow.DY05", "Snow Leopards use their long, fluffy tails to balance on rocky mountains!"),
            StoryText.Get("DidYouKnow.DY06", "Snow Leopards usually live alone, except when mothers are caring for their cubs!"),
            StoryText.Get("DidYouKnow.DY07", "Snow Leopards have thick fur that helps keep them warm in cold mountain habitats!"),
            StoryText.Get("DidYouKnow.DY08", "Snow Leopards have large, furry paws that help them walk across snow!"),
        }),
        (StoryText.Get("FieldJournalScreen.blue_sheep", "Blue Sheep"), Blue, new[]
        {
            StoryText.Get("DidYouKnow.DY01", "Blue Sheep are also called bharal!"),
            StoryText.Get("DidYouKnow.DY02", "Blue Sheep often live in groups, helping them stay alert for danger!"),
            StoryText.Get("DidYouKnow.DY03", "Blue Sheep are excellent climbers and can move across steep, rocky mountain slopes."),
            StoryText.Get("DidYouKnow.DY04", "Blue Sheep aren't actually bright blue! Their greyish coats can have a bluish tint."),
        }),
        (StoryText.Get("FieldJournalInfo.title", "Himalayan Highlands"), Green, new[]
        {
            StoryText.Get("DidYouKnow.DY09", "Some animals live high in the mountains, where the air is thinner and the weather can be very cold!"),
            StoryText.Get("DidYouKnow.DY10", "Mountain animals have special body features and behaviours that help them survive in difficult habitats!"),
        }),
    };

    // The animal card's "Did you know?" line: the next fact for that species each time an animal is
    // tapped, so tapping sheep after sheep (or leopard after leopard) shows different facts.
    static readonly Dictionary<bool, int> nextFact = new();

    /// <summary>Next fun fact for this species (cycles through its Did You Know? card).</summary>
    public static string NextFactFor(bool predator)
    {
        var facts = FactCards[predator ? 0 : 1].facts;
        nextFact.TryGetValue(predator, out int i);
        nextFact[predator] = (i + 1) % facts.Length;
        return facts[i % facts.Length];
    }

    // ---------- Holiday: look, editable in the Inspector (FieldJournalScene > the object with this script) ----------
    [Header("Colours (edit in the Inspector)")]
    [SerializeField] Color ink = new(0.12f, 0.16f, 0.2f);
    [SerializeField] Color body = new(0.2f, 0.24f, 0.28f);
    [SerializeField] Color muted = new(0.45f, 0.5f, 0.54f);
    [Tooltip("List rows (cases, runs) and small buttons")] [SerializeField] Color row = new(0.96f, 0.9f, 0.77f);
    [Tooltip("Selected row and selected side tab")] [SerializeField] Color rowSelected = new(0.84f, 0.91f, 0.74f);
    [Tooltip("Big cards (case detail, graph, facts)")] [SerializeField] Color card = new(0.98f, 0.94f, 0.84f);
    [SerializeField] Color green = new(0.3f, 0.62f, 0.38f);
    [SerializeField] Color blue = new(0.28f, 0.5f, 0.75f);
    [SerializeField] Color orange = new(0.85f, 0.51f, 0.17f);
    [SerializeField] Color grey = new(0.62f, 0.64f, 0.66f);
    [Tooltip("Thin edge round every card, like the Ecosystem tiles")] [SerializeField] Color edge = new(0.55f, 0.42f, 0.25f, 0.6f);
    [Header("Ecosystem page")]
    [Tooltip("Ecosystem cards that open an info page; the others are Coming Soon (dimmed, not tappable)")]
    [SerializeField] string[] openEcosystems = { "EcosystemCard_01" };
    [Range(0f, 1f)] [SerializeField] float comingSoonAlpha = 0.55f;
    static Color Edge = new(0.55f, 0.42f, 0.25f, 0.6f);

    void Awake()
    {
        Ink = ink; Body = body; Muted = muted; Row = row; RowSelected = rowSelected; Card = card;
        Green = green; Blue = blue; Orange = orange; Grey = grey; TabSelected = rowSelected; Edge = edge;
    }

    readonly Dictionary<string, Transform> byName = new();
    RectTransform panel;
    TextMeshProUGUI headerTemplate, subTemplate;
    Sprite roundSprite;
    readonly List<GameObject> ecosystemPage = new();
    GameObject investigationsPage, observationsPage, factsPage;
    readonly Dictionary<Page, (Image image, Color normal)> tabs = new();
    readonly Dictionary<Page, string> titles = new()
    {
        { Page.Ecosystem, "Ecosystem" }, { Page.Investigations, "Investigation" },
        { Page.Observations, "Observations" }, { Page.Facts, "Did You Know?" },   // StoryText wording set in Start (Unity forbids loading files in field initializers)
    };
    Page current;
    TextMeshProUGUI previousCaption, nextCaption;
    GameObject newBadge;

    // Investigations
    FieldJournalCases cases;
    CaseSeenTracker seen;
    int selected = -1;
    RectTransform listContent;
    TextMeshProUGUI invSub, detailPill, detailTitle, detailBody;
    Image detailPillBg;
    GameObject graphLink;

    // Observations
    PopulationGraph graph;
    TextMeshProUGUI obsSub, summary;
    List<ObservationNote> shownNotes = new();
    // Play / Pause and speed for the run behind the journal, which keeps running while the journal is open.
    SimulationSpeedController liveSpeed;
    Image playBg;
    TextMeshProUGUI playLabel, speedLabel;
    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5): the Food & Water view
    bool foodView;
    Image animalsTab, foodTab;
    TextMeshProUGUI animalsTabLabel, foodTabLabel;
    GameObject foodWidgets;
    TextMeshProUGUI grassTileValue, grassTileFoot, waterTileValue, waterTileFoot;
    Meter famineMeter, thirstMeter;

    sealed class Meter
    {
        public TextMeshProUGUI band;
        public RectTransform needle;
        public RingDotGraphic needleDot;
        public float left, width;
    }
    // [AI-GENERATED END]

    /// <summary>A Free Exploration run is open behind the journal, so locked cases can still be found in it.</summary>
    static bool InFreeRun => FieldJournalObservations.IsLive && !FieldJournalObservations.WasGuided;

    void Start()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            string key = t.name.Trim().Trim('\'').Trim();
            if (!byName.ContainsKey(key)) byName[key] = t;
        }
        titles[Page.Observations] = StoryText.Get("FieldJournalScreen.observations", "Observations");
        titles[Page.Facts] = StoryText.Get("FieldJournalScreen.did_you_know", "Did You Know?");
        panel = Find("JournalPanel") as RectTransform;
        if (panel == null)
        {
            Debug.LogWarning("[FieldJournalScreen] No JournalPanel in the Field Journal scene; pages not added.", this);
            return;
        }
        headerTemplate = Find("HeaderTxt")?.GetComponent<TextMeshProUGUI>();
        subTemplate = Find("SubTxt")?.GetComponent<TextMeshProUGUI>();
        // Cards use the tab buttons' white sprite: JournalPanel's own "Background" sprite is grey and made them look muddy.
        var tabImage = Find("EcosystemBtn")?.GetComponent<Image>();
        roundSprite = tabImage != null && tabImage.sprite != null ? tabImage.sprite : panel.GetComponent<Image>()?.sprite;

        foreach (Transform child in panel)
            if (child.name != "HeaderTxt_02") ecosystemPage.Add(child.gameObject);

        cases = FieldJournalCases.Find();
        seen = CaseSeenTracker.ForDevice();
        seen.Prune(cases.Journal);
        if (cases.Detector != null) cases.Detector.CaseUnlocked += OnCaseUnlocked;

        // Tabs first: their labels name the pages, so Previous / Next say the same words.
        Tab("EcosystemBtn", Page.Ecosystem);
        Tab("InvestigationBtn", Page.Investigations);
        Tab("ObservationBtn", Page.Observations);
        Tab("DYKBtn", Page.Facts);
        Tab("RunsBtn", Page.Runs);
        Wire("PreviousBtn", () => Show(Previous(current)));
        Wire("NextBtn", () => Show(Next(current)));
        // The arrows are blank squares in the scene: label them with the page they lead to.
        previousCaption = ButtonCaption.Ensure(Find("PreviousBtn")?.GetComponent<Button>(), "", 30f);
        nextCaption = ButtonCaption.Ensure(Find("NextBtn")?.GetComponent<Button>(), "", 30f);
        newBadge = Badge(Find("InvestigationBtn"));

        WireEcosystemCards();
        BuildInvestigations();
        BuildObservations();
        BuildFacts();
        BuildRuns();      // new

        selected = cases.PickInitial(seen, requestedCaseKey);
        // Inside a run the journal is mostly for watching that run, so open on its graph.
        Show(requestedPage ?? (FieldJournalObservations.IsLive ? Page.Observations : Page.Ecosystem));
        requestedPage = null;
        requestedCaseKey = null;
    }

    void OnDestroy()
    {
        if (cases?.Detector != null) cases.Detector.CaseUnlocked -= OnCaseUnlocked;
    }

    void OnCaseUnlocked(InvestigationCase _)
    {
        RefreshInvestigations();
        RefreshBadge();
    }

    public void Show(Page page)
    {
        current = page;
        foreach (var go in ecosystemPage) if (go != null) go.SetActive(page == Page.Ecosystem);
        if (infoPage != null) infoPage.SetActive(false);
        if (investigationsPage != null) investigationsPage.SetActive(page == Page.Investigations);
        if (observationsPage != null) observationsPage.SetActive(page == Page.Observations);
        if (runsPage != null) runsPage.SetActive(page == Page.Runs);
        if (factsPage != null) factsPage.SetActive(page == Page.Facts);
        foreach (var kv in tabs) kv.Value.image.color = kv.Key == page ? TabSelected : kv.Value.normal;
        if (previousCaption != null) previousCaption.text = $"<size=220%>‹</size>\n{titles[Previous(page)]}";
        if (nextCaption != null) nextCaption.text = $"<size=220%>›</size>\n{titles[Next(page)]}";
        if (page == Page.Investigations) RefreshInvestigations();
        if (page == Page.Runs) RefreshRuns();
        RefreshBadge();
    }

    static Page Previous(Page p) => (Page)(((int)p + PageCount - 1) % PageCount);
    static Page Next(Page p) => (Page)(((int)p + 1) % PageCount);

    // "NEW" on the Investigation tab while a discovered case hasn't been read.
    void RefreshBadge()
    {
        if (newBadge == null || cases == null) return;
        bool any = false;
        foreach (var c in cases.Cases)
            if (c != null && seen.IsNew(cases.Journal, c.Key)) { any = true; break; }
        newBadge.SetActive(any);
    }

    // ---------- Holiday: Ecosystem cards + Himalayan Highlands info (Google Doc: Field Journal > Species & Ecosystem Information) ----------
    // Rule: what looks like a button is a button. The open ecosystem's card is a Button (opens its info page);
    // Coming Soon cards are dimmed and ignore taps. All wording is in StoryText.json (FieldJournalInfo.*).
    GameObject infoPage;

    void WireEcosystemCards()
    {
        for (int i = 1; i <= 8; i++)
        {
            var t = Find($"EcosystemCard_0{i}");
            if (t == null) continue;
            bool open = System.Array.IndexOf(openEcosystems, t.name) >= 0;
            if (!t.TryGetComponent(out CanvasGroup g)) g = t.gameObject.AddComponent<CanvasGroup>();   // not ??: Unity "missing" objects are not real null
            g.alpha = open ? 1f : comingSoonAlpha;
            g.blocksRaycasts = open;
            if (!open) continue;
            if (!t.TryGetComponent(out Button btn)) btn = t.gameObject.AddComponent<Button>();
            if (t.TryGetComponent(out Image img)) btn.targetGraphic = img;
            Rewire(btn, ShowHimalayaInfo);
        }
        BuildHimalayaInfo();
    }

    /// <summary>Holiday fix: Back on the Himalayan Highlands page used to close the whole journal (it looked like
    /// there was no way back). Now Back first returns to the Ecosystem cards; true when it did that.</summary>
    public static bool BackInside()
    {
        var j = FindAnyObjectByType<FieldJournalScreen>();
        if (j == null || j.infoPage == null || !j.infoPage.activeSelf) return false;
        j.Show(Page.Ecosystem);
        return true;
    }

    void ShowHimalayaInfo()
    {
        foreach (var go in ecosystemPage) if (go != null) go.SetActive(false);
        if (infoPage != null) infoPage.SetActive(true);
    }

    /// <summary>
    /// Himalayan Highlands page, laid out like the doc's wireframe "Field Journal Ecosystem": left page = the
    /// ecosystem's name, a short description and "Explore this ecosystem" rows (Blue Sheep, Snow Leopard,
    /// Vegetation, Water); right page = the tapped entry: name, scientific name, Quick Facts and About.
    /// The categories are the doc's Field Journal "Species Information" table. All words: StoryText.json,
    /// keys FieldJournalInfo.&lt;entry&gt;.&lt;field&gt;. To go back, tap the Ecosystem tab (as in the wireframe).
    /// </summary>
    void BuildHimalayaInfo()
    {
        infoPage = PageRoot("HimalayaInfoPage");
        var p = infoPage.transform;
        Header(p, StoryText.Get("FieldJournalInfo.title", "Himalayan Highlands"));
        Sub(p, StoryText.Get("FieldJournalInfo.sub", "A cold and mountainous region with alpine grasslands, rocky terrain and deep snow. It is home to wildlife adapted to high mountains."));

        // Right page: the selected entry.
        var detail = Box(p, "InfoDetail", RightPage, PageSize, Card);
        var name = Text(detail, "", 56f, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(name.rectTransform, new Vector2(56f, -44f), new Vector2(868f, 76f));
        var latin = Text(detail, "", 32f, Muted, FontStyles.Italic, TextAlignmentOptions.TopLeft);
        Place(latin.rectTransform, new Vector2(56f, -118f), new Vector2(868f, 44f));
        var factsBox = Box(detail, "QuickFacts", Vector2.zero, Vector2.zero, Row);
        Place(factsBox, new Vector2(56f, -180f), new Vector2(868f, 380f));
        var facts = Text(factsBox, "", 32f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Fill(facts.rectTransform); facts.rectTransform.offsetMin = new Vector2(28f, 20f); facts.rectTransform.offsetMax = new Vector2(-28f, -20f);
        var about = Text(detail, "", 32f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(about.rectTransform, new Vector2(56f, -580f), new Vector2(868f, 260f));

        string[] ids = { "sheep", "leopard", "plants", "water" };
        var rows = new List<Image>();
        void ShowEntry(int k)
        {
            string id = ids[k], key = "FieldJournalInfo." + id + ".";
            name.text = StoryText.Get(key + "name", Defaults[id][0]);
            latin.text = StoryText.Get(key + "latin", Defaults[id][1]);
            string L(string field, int d) => $"<b>{StoryText.Get("FieldJournalInfo.label." + field, Labels[field])}:</b> {StoryText.Get(key + field, Defaults[id][d])}";
            facts.text = $"<b>{StoryText.Get("FieldJournalInfo.quick_facts", "Quick Facts")}</b>\n{L("habitat", 2)}\n{L("diet", 3)}\n{L("role", 4)}\n{L("group", 5)}\n{L("activity", 6)}";
            about.text = $"<b>{StoryText.Get("FieldJournalInfo.about", "About")}</b>\n{StoryText.Get(key + "about", Defaults[id][7])}";
            for (int r = 0; r < rows.Count; r++) rows[r].color = r == k ? RowSelected : Row;
        }

        var label = Text(p, StoryText.Get("FieldJournalInfo.explore", "Explore this ecosystem"), 40f, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(label.rectTransform, new Vector2(LeftPage.x - PageSize.x / 2f, LeftPage.y + PageSize.y / 2f), new Vector2(PageSize.x, 60f), center: true);
        // Holiday fix: nothing on this page said how to get back to the ecosystem cards. A small link on the right of
        // the "Explore this ecosystem" line does it (Back and the Ecosystem tab do the same).
        var back = Text(p, StoryText.Get("FieldJournalInfo.all_ecosystems", "‹ All Ecosystems"), 32f, Green, FontStyles.Bold, TextAlignmentOptions.TopRight);
        Place(back.rectTransform, new Vector2(LeftPage.x - PageSize.x / 2f, LeftPage.y + PageSize.y / 2f), new Vector2(PageSize.x, 60f), center: true);
        back.raycastTarget = true;
        back.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(Page.Ecosystem));
        for (int k = 0; k < ids.Length; k++)
        {
            int e = k;
            rows.Add(ListRow(p, k, StoryText.Get("FieldJournalInfo." + ids[k] + ".name", Defaults[ids[k]][0]),
                                 StoryText.Get("FieldJournalInfo." + ids[k] + ".row", Defaults[ids[k]][8]), () => ShowEntry(e), top: 80f));
        }
        ShowEntry(0);
    }

    static readonly Dictionary<string, string> Labels = new()
    {
        { "habitat", "Habitat" }, { "diet", "Diet" }, { "role", "Role" }, { "group", "Group behaviour" }, { "activity", "Activity" },
    };

    // Fallback words (the real ones are in StoryText.json): name, scientific name, habitat, diet, role, group, activity, about, row line.
    // Sources: the doc's Field Journal "Species Information" table, Did You Know DY01-DY10 and the Simulation Logic tab.
    static readonly Dictionary<string, string[]> Defaults = new()
    {
        { "sheep", new[] { "Blue Sheep", "Pseudois nayaur (also called bharal)", "Steep, rocky grassy mountain slopes", "Grass and small plants", "Herbivore: it eats plants, and is food for Snow Leopards",
            "Lives in herds that watch out for danger together", "Grazes in the day and rests on rocky ledges",
            "Blue Sheep are well adapted to cold, high mountains. They eat the grass, and they are the Snow Leopard's main food. Too many sheep can eat the grass faster than it grows back.",
            "Learn about the mountain grazer" } },
        { "leopard", new[] { "Snow Leopard", "Panthera uncia", "Cold, rocky mountains", "Mostly Blue Sheep", "Carnivore: a predator that hunts other animals",
            "Usually lives alone, except mothers with cubs", "Hunts mostly at dawn and dusk",
            "Snow Leopards hide among the rocks, creep close and then pounce. By hunting Blue Sheep they keep the herd from growing too big, which gives the grass time to grow back.",
            "Learn about the hidden hunter" } },
        { "plants", new[] { "Vegetation", "Alpine grasses and shrubs", "Meadows and slopes between the rocks", "Makes its own food from sunlight and water", "Producer: the start of the food chain",
            "Grows in patches that need time to recover", "Grows most in summer, rests under winter snow",
            "Grass feeds the Blue Sheep. When too many sheep graze in one place the grass gets eaten faster than it can grow back.",
            "Learn about the food that starts it all" } },
        { "water", new[] { "Water", "Rivers, streams and melted snow", "Valleys between the mountains", "Every animal needs it to live", "A resource that all living things share",
            "Animals gather here, so it can be a risky place", "Rivers flow all year; more water when snow melts",
            "Every animal in the Highlands needs water. Animals that cannot reach water get thirsty, and thirsty animals become weak.",
            "Learn why every animal needs it" } },
    };

    // ---------- Holiday: shared book layout (doc wireframes: list on the left page, details on the right page) ----------
    /// <summary>Centre of the left page's list area (same as the Investigations case list).</summary>
    static readonly Vector2 LeftPage = new(-640f, -60f);
    /// <summary>Centre of the right page's detail card (same as the Investigations case detail).</summary>
    static readonly Vector2 RightPage = new(450f, -60f);
    /// <summary>Size of each page's area.</summary>
    static readonly Vector2 PageSize = new(980f, 880f);
    /// <summary>Sticky-note yellow for the Did You Know notes (doc wireframe).</summary>
    static readonly Color NoteColour = new(1f, 0.95f, 0.62f);

    /// <summary>
    /// One tappable row on the left page: title, a short line and a "›" so it reads as a button (it is one).
    /// </summary>
    /// <param name="parent">The page.</param>
    /// <param name="index">0 = top row.</param>
    /// <param name="title">Bold first line.</param>
    /// <param name="line">Small second line.</param>
    /// <param name="onTap">What the row opens on the right page.</param>
    /// <param name="top">Space above the first row (room for a label).</param>
    /// <returns>The row's background, so the caller can colour the selected row.</returns>
    Image ListRow(Transform parent, int index, string title, string line, UnityAction onTap, float top = 0f)
    {
        const float h = 150f, gap = 20f;
        var row = Box(parent, $"Row_{index + 1}", Vector2.zero, Vector2.zero, Row);
        Place(row, new Vector2(LeftPage.x - PageSize.x / 2f, LeftPage.y + PageSize.y / 2f - top - index * (h + gap) - h / 2f), new Vector2(PageSize.x, h), center: true);
        var btn = row.gameObject.AddComponent<Button>();
        btn.targetGraphic = row.GetComponent<Image>();
        btn.onClick.AddListener(onTap);

        var t = Text(row, title, 40f, Ink, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
        t.rectTransform.anchorMin = new Vector2(0f, 0.5f); t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = new Vector2(40f, 0f); t.rectTransform.offsetMax = new Vector2(-110f, -14f);
        var l = Text(row, line, 28f, Muted, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        l.rectTransform.offsetMin = new Vector2(40f, 14f); l.rectTransform.offsetMax = new Vector2(-110f, 0f);
        var arrow = Text(row, "›", 80f, Ink, FontStyles.Bold, TextAlignmentOptions.Center);
        arrow.rectTransform.anchorMin = new Vector2(1f, 0f); arrow.rectTransform.anchorMax = Vector2.one;
        arrow.rectTransform.offsetMin = new Vector2(-100f, 0f); arrow.rectTransform.offsetMax = new Vector2(-20f, 0f);
        return row.GetComponent<Image>();
    }

    // ---------- Investigations ----------

    void BuildInvestigations()
    {
        investigationsPage = PageRoot("InvestigationsPage");
        var p = investigationsPage.transform;
        Header(p, StoryText.Get("FieldJournalScreen.investigations", "Investigations"));
        invSub = Sub(p, "");

        // Left: scrolling list of cases.
        // Cards end above the PreviousBtn / NextBtn squares in the bottom corners.
        var view = Box(p, "CaseList", new Vector2(-640f, -60f), new Vector2(980f, 880f), new Color(1f, 1f, 1f, 0f));
        view.gameObject.AddComponent<RectMask2D>();
        listContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        listContent.SetParent(view, false);
        listContent.anchorMin = new Vector2(0f, 1f); listContent.anchorMax = Vector2.one; listContent.pivot = new Vector2(0.5f, 1f);
        listContent.sizeDelta = Vector2.zero;
        var v = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 20f; v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        listContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = listContent; scroll.viewport = view; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        // Right: the selected case.
        var detail = Box(p, "CaseDetail", new Vector2(450f, -60f), new Vector2(980f, 880f), Card);
        detailPillBg = Box(detail, "StatusPill", Vector2.zero, new Vector2(240f, 56f), Grey).GetComponent<Image>();
        var pill = (RectTransform)detailPillBg.transform;
        pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(0f, 1f);
        pill.anchoredPosition = new Vector2(56f, -56f);
        detailPill = Text(pill, "", 28f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        Fill(detailPill.rectTransform);
        detailTitle = Text(detail, "", 56f, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(detailTitle.rectTransform, new Vector2(56f, -140f), new Vector2(868f, 150f));
        detailBody = Text(detail, "", 38f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(detailBody.rectTransform, new Vector2(56f, -310f), new Vector2(868f, 420f));

        // From a solved case to the graph of the run where it happened.
        var link = Box(detail, "SeeGraphBtn", Vector2.zero, new Vector2(440f, 90f), Blue);
        link.anchorMin = link.anchorMax = link.pivot = new Vector2(0f, 0f);
        link.anchoredPosition = new Vector2(56f, 48f);
        link.gameObject.AddComponent<Button>().onClick.AddListener(() => Show(Page.Observations));
        Fill(Text(link, StoryText.Get("FieldJournalScreen.see_it_on_the_graph", "See it on the graph  ›"), 34f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center).rectTransform);
        graphLink = link.gameObject;
    }

    void RefreshInvestigations()
    {
        if (listContent == null) return;
        int total = cases.Cases.Count, found = cases.UnlockedCount;
        string findMore = InFreeRun ? StoryText.Get("FieldJournalScreen.keep_watching_this_run_to", "Keep watching this run to find the rest.") : StoryText.Get("FieldJournalScreen.play_free_exploration_to_find", "Play Free Exploration to find the rest.");
        invSub.text = total == 0 ? StoryText.Get("FieldJournalScreen.no_investigations_yet", "No investigations yet.")
            : found == total ? StoryText.Format("FieldJournalScreen.all_cases_solved", "All {0} cases solved. Great detective work!", total)
            : found == 0 ? StoryText.Format("FieldJournalScreen.cases_to_discover", "{0} cases to discover. Read a clue, then watch what happens to the animals.", total)
            : StoryText.Format("FieldJournalScreen.of_cases_discovered", "{0} of {1} cases discovered. {2}", found, total, findMore);

        foreach (Transform c in listContent) { c.gameObject.SetActive(false); Destroy(c.gameObject); }   // Destroy waits for the frame end
        for (int i = 0; i < total; i++) CaseRow(i);
        ShowDetail();
    }

    void CaseRow(int index)
    {
        var c = cases.Cases[index];
        bool open = cases.IsUnlocked(c);
        bool isNew = seen.IsNew(cases.Journal, c.Key);

        int i = index;
        var (label, color) = isNew ? (StoryText.Get("FieldJournalScreen.new", "NEW"), Orange) : open ? (StoryText.Get("FieldJournalScreen.solved", "SOLVED"), Green) : (StoryText.Get("FieldJournalScreen.locked", "LOCKED"), Grey);
        MakeRow(listContent, $"Case_{index + 1}", index == selected, () => Select(i),
            open ? StoryText.Format("FieldJournalScreen.discovery_row", "{0}: {1}", c.Key, c.title) : StoryText.Format("FieldJournalScreen.discovery_row_locked", "{0}: ???", c.Key),
            open ? Ink : Muted,
            open ? StoryText.Get("FieldJournalScreen.discovered_tap_to_read_what", "Discovered. Tap to read what happened.") : StoryText.Get("FieldJournalScreen.not_discovered_yet_tap_for", "Not discovered yet. Tap for a clue."),
            label, color);
    }

    // ---------- List rows (Investigations, My Runs): one prefab, Resources/UI/JournalRow ----------
    // Design edits the row's look in Unity (size, sprite, fonts, where Title / Sub / Pill sit); keep the part names.
    // Code copies it once per case / run and fills the words; row and pill colours are the state colours set on
    // this screen in the Inspector (row, rowSelected, green, orange, grey).
    public const string RowPrefab = "UI/JournalRow";

    void MakeRow(Transform parent, string name, bool isSelected, UnityEngine.Events.UnityAction onTap,
                 string title, Color titleColor, string sub, string pill, Color pillColor)
    {
        var row = UiPrefab.LoadOrBuild(RowPrefab, parent, BuildRow);
        row.name = name;
        var bg = row.GetComponent<Image>();
        if (bg != null) bg.color = isSelected ? RowSelected : Row;
        UiPrefab.GetOrAdd<Button>(row).onClick.AddListener(onTap);
        var t = UiPrefab.Part<TMP_Text>(row, "Title"); if (t != null) { t.text = title; t.color = titleColor; }
        var s2 = UiPrefab.Part<TMP_Text>(row, "Sub"); if (s2 != null) { s2.text = sub; s2.color = Muted; }
        var p = UiPrefab.Part<Image>(row, "Pill"); if (p != null) p.color = pillColor;
        var pt = UiPrefab.Part<TMP_Text>(row, "PillText"); if (pt != null) pt.text = pill;
    }

    /// <summary>Default row look (EcoBalance > Content > Regenerate UI Prefabs, or when the prefab is missing).</summary>
    public static GameObject BuildRow(Transform parent)
    {
        var font = ScreenFlow.ShuminFont("Playpen");
        TextMeshProUGUI T(Transform p, string n, float size, FontStyles style, TextAlignmentOptions align, Color c)
        {
            var t = new GameObject(n, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.transform.SetParent(p, false);
            if (font != null) t.font = font;
            t.fontSize = size; t.fontStyle = style; t.alignment = align; t.color = c;
            ScreenFlow.UseRealBold(t);
            t.raycastTarget = false; t.richText = true;
            t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.55f;
            return t;
        }
        var go = new GameObject("JournalRow", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = 150f;
        var rounded = RoundedSprite.Get();
        var img = go.GetComponent<Image>();
        img.color = Row;
        if (rounded != null) { img.sprite = rounded; img.type = Image.Type.Sliced; }
        var o = go.AddComponent<Outline>(); o.effectColor = Edge; o.effectDistance = new Vector2(2f, -2f);

        var title = T(go.transform, "Title", 40f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Ink);
        title.rectTransform.anchorMin = Vector2.zero; title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = new Vector2(40f, 50f); title.rectTransform.offsetMax = new Vector2(-230f, -16f);
        var sub = T(go.transform, "Sub", 28f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, Muted);
        sub.rectTransform.anchorMin = Vector2.zero; sub.rectTransform.anchorMax = new Vector2(1f, 0f);
        sub.rectTransform.pivot = new Vector2(0.5f, 0f);
        sub.rectTransform.offsetMin = new Vector2(40f, 16f); sub.rectTransform.offsetMax = new Vector2(-230f, 60f);

        var pill = new GameObject("Pill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        pill.SetParent(go.transform, false);
        pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(1f, 0.5f);
        pill.anchoredPosition = new Vector2(-32f, 0f);
        pill.sizeDelta = new Vector2(180f, 56f);
        var pimg = pill.GetComponent<Image>(); pimg.color = Green;
        if (rounded != null) { pimg.sprite = rounded; pimg.type = Image.Type.Sliced; }
        var pt = T(pill, "PillText", 28f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
        Fill(pt.rectTransform);
        return go;
    }

    void Select(int index)
    {
        selected = index;
        RefreshInvestigations();
    }

    void ShowDetail()
    {
        graphLink.SetActive(false);
        if (selected < 0 || selected >= cases.Cases.Count)
        {
            detailPillBg.gameObject.SetActive(false);
            detailTitle.text = StoryText.Get("FieldJournalScreen.no_cases_yet", "No cases yet");
            detailBody.text = StoryText.Get("FieldJournalScreen.investigation_cases_will_appear_here", "Investigation cases will appear here.");
            return;
        }
        var c = cases.Cases[selected];
        bool open = cases.IsUnlocked(c);
        bool wasNew = seen.IsNew(cases.Journal, c.Key);
        detailPillBg.gameObject.SetActive(true);
        detailPillBg.color = wasNew ? Orange : open ? Green : Grey;
        detailPill.text = wasNew ? StoryText.Get("FieldJournalScreen.new_bang", "NEW!") : open ? StoryText.Get("FieldJournalScreen.solved", "SOLVED") : StoryText.Get("FieldJournalScreen.locked", "LOCKED");

        if (open)
        {
            detailTitle.text = c.title;
            detailBody.text = StoryText.Format("FieldJournalScreen.what_happened", "<b>What happened?</b>\n{0}", c.explanation);
            graphLink.SetActive(FieldJournalObservations.HasData && FieldJournalObservations.UnlockedInShownRun(c.Key));
            if (wasNew)
            {
                // Reading it clears the NEW tag (for the list next time, the tab badge and queued popups).
                seen.MarkSeen(c.Key);
                RefreshBadge();
            }
        }
        else
        {
            detailTitle.text = StoryText.Format("FieldJournalScreen.discovery_row_locked", "{0}: ???", c.Key);
            string how = InFreeRun
                ? StoryText.Get("FieldJournalScreen.keep_the_simulation_running_and", "Keep the simulation running and watch what happens to the animals. This case unlocks when it happens.")
                : StoryText.Get("FieldJournalScreen.play_free_exploration_and_watch", "Play Free Exploration and watch what happens to the animals. This case unlocks when it happens.");
            detailBody.text = $"<b>Clue</b>\n{c.hint}\n\n<color=#73808A>{how}</color>";
        }
    }

    // ---------- Observations ----------

    void BuildObservations()
    {
        observationsPage = PageRoot("ObservationsPage");
        var p = observationsPage.transform;
        Header(p, StoryText.Get("FieldJournalScreen.observations", "Observations"));
        obsSub = Sub(p, "");

        var graphBox = Box(p, "GraphCard", new Vector2(-500f, -60f), new Vector2(1260f, 880f), Card);
        bool hasFood = FieldJournalObservations.FoodSeries != null;
        if (hasFood)
        {
            // Two views of the same run: the animals, and the food and water they need.
            animalsTab = ViewTab(graphBox, "AnimalsViewBtn", "Animals", 24f, false, out animalsTabLabel);
            foodTab = ViewTab(graphBox, "FoodWaterViewBtn", StoryText.Get("FieldJournalScreen.food_water", "Food & Water"), 24f + 330f, true, out foodTabLabel);
        }
        var inner = new GameObject("Inner", typeof(RectTransform)).GetComponent<RectTransform>();
        inner.SetParent(graphBox, false);
        inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
        inner.offsetMin = new Vector2(24f, 16f); inner.offsetMax = new Vector2(-24f, hasFood ? -112f : -24f);
        graph = PopulationGraph.Create(inner, subTemplate != null ? subTemplate.font : null);
        graph.textColor = Body;
        graph.pillSprite = RoundedSprite.Get();

        var side = Box(p, "SummaryCard", new Vector2(550f, -60f), new Vector2(780f, 880f), Card);
        summary = Text(side, "", 30f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);   // first text in the card (tests read it)
        if (hasFood) BuildFoodWidgets(side);

        // Inside a run: let the player run it from here and watch the lines move, at any speed.
        liveSpeed = FieldJournalObservations.IsLive ? FindAnyObjectByType<SimulationSpeedController>() : null;
        PlaceSummary();
        if (liveSpeed != null)
        {
            playBg = RunButton(side, "GraphPlayBtn", 36f, Green, () =>
            {
                if (liveSpeed.IsRunning) liveSpeed.Pause(); else liveSpeed.Play();
                RefreshRunControls();
            }, out playLabel).GetComponent<Image>();
            RunButton(side, "GraphSpeedBtn", 228f, Blue, () => { liveSpeed.CycleSpeed(); RefreshRunControls(); }, out speedLabel);
            RefreshRunControls();
        }

        // The run going on now, or the last one (kept after leaving it). The notes are worked out on every
        // redraw, so the numbered pins on the graph and the list next to it always match.
        graph.MarkerSource = NoteMarkers;
        graph.Redrawn += RefreshSummary;
        ShowView(false);
    }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5)
    /// <summary>Animals (counts) or Food &amp; Water (grass, water, eaten, drunk, famine and thirst levels, all in %).</summary>
    public void ShowView(bool food)
    {
        foodView = food && FieldJournalObservations.FoodSeries != null;
        graph.valueSuffix = foodView ? "%" : "";
        graph.minAxisMax = foodView ? 100f : 0f;
        graph.Bind(FieldJournalObservations.History, foodView ? FieldJournalObservations.FoodSeries : FieldJournalObservations.Series, FieldJournalObservations.Days);
        if (animalsTab != null)
        {
            animalsTab.color = foodView ? Row : Green;
            foodTab.color = foodView ? Green : Row;
            animalsTabLabel.color = foodView ? Body : Color.white;
            foodTabLabel.color = foodView ? Color.white : Body;
        }
        if (foodWidgets != null) foodWidgets.SetActive(foodView);
        PlaceSummary();
    }

    public bool FoodViewShown => foodView;

    static void Round(RectTransform box)
    {
        if (box != null && box.TryGetComponent(out Image img)) { img.sprite = RoundedSprite.Get(); img.type = Image.Type.Sliced; }
    }

    /// <summary>Notes listed in the Food &amp; Water view (less room under the tiles and meters).</summary>
    public const int FoodViewNotes = 3;

    // Food & Water: the summary text goes under the tiles and meters.
    void PlaceSummary()
    {
        float top = foodView ? 452f : 36f;
        float bottom = liveSpeed != null ? 160f : 36f;
        Place(summary.rectTransform, new Vector2(36f, -top), new Vector2(708f, 880f - top - bottom));
    }

    Image ViewTab(Transform card, string name, string text, float x, bool food, out TextMeshProUGUI label)
    {
        var b = Box(card, name, Vector2.zero, new Vector2(310f, 72f), Row);
        b.anchorMin = b.anchorMax = b.pivot = new Vector2(0f, 1f);
        b.anchoredPosition = new Vector2(x, -22f);
        Round(b);
        b.gameObject.AddComponent<Button>().onClick.AddListener(() => ShowView(food));
        label = Text(b, text, 32f, Body, FontStyles.Bold, TextAlignmentOptions.Center);
        Fill(label.rectTransform);
        return b.GetComponent<Image>();
    }

    // Two "eaten in the last day" tiles, then the famine and thirst meters (green = full, red = starving).
    void BuildFoodWidgets(Transform card)
    {
        var root = new GameObject("FoodWaterWidgets", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(card, false);
        Fill(root);
        foodWidgets = root.gameObject;

        Tile(root, "GrassTile", 36f, FoodWater.GrassColor, StoryText.Get("FieldJournalScreen.of_the_grass_eaten_today", "of the grass eaten today"), out grassTileValue, out grassTileFoot);
        Tile(root, "WaterTile", 402f, FoodWater.WaterColor, StoryText.Get("FieldJournalScreen.of_the_water_drunk_today", "of the water drunk today"), out waterTileValue, out waterTileFoot);
        famineMeter = MeterRow(root, "FamineMeter", StoryText.Get("FieldJournalScreen.famine_level", "Famine level"), 214f, StoryText.Get("FieldJournalScreen.well_fed", "Well fed"), StoryText.Get("FieldJournalScreen.starving", "Starving"));
        thirstMeter = MeterRow(root, "ThirstMeter", StoryText.Get("FieldJournalScreen.thirst_level", "Thirst level"), 334f, StoryText.Get("FieldJournalScreen.not_thirsty", "Not thirsty"), StoryText.Get("FieldJournalScreen.very_thirsty", "Very thirsty"));
        foodWidgets.SetActive(false);
    }

    void Tile(Transform parent, string name, float x, Color color, string caption, out TextMeshProUGUI value, out TextMeshProUGUI foot)
    {
        var tint = Color.Lerp(color, Color.white, 0.86f);
        var tile = Box(parent, name, Vector2.zero, new Vector2(342f, 160f), tint);
        Round(tile);
        tile.anchorMin = tile.anchorMax = tile.pivot = new Vector2(0f, 1f);
        tile.anchoredPosition = new Vector2(x, -30f);
        var stripe = Box(tile, "Stripe", Vector2.zero, new Vector2(12f, 0f), color);
        stripe.anchorMin = Vector2.zero; stripe.anchorMax = new Vector2(0f, 1f); stripe.pivot = new Vector2(0f, 0.5f);
        stripe.offsetMin = new Vector2(14f, 18f); stripe.offsetMax = new Vector2(26f, -18f);
        value = Text(tile, "-", 60f, color, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(value.rectTransform, new Vector2(42f, -10f), new Vector2(290f, 70f));
        var cap = Text(tile, caption, 24f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(cap.rectTransform, new Vector2(42f, -78f), new Vector2(290f, 36f));
        foot = Text(tile, "", 22f, Muted, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(foot.rectTransform, new Vector2(42f, -116f), new Vector2(290f, 32f));
    }

    Meter MeterRow(Transform parent, string name, string title, float top, string low, string high)
    {
        var m = new Meter { left = 36f, width = 708f };
        var t = Text(parent, $"<b>{title}</b>", 30f, Ink, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
        t.name = name + "Title";
        Place(t.rectTransform, new Vector2(m.left, -top), new Vector2(m.width, 44f));
        m.band = Text(parent, "", 30f, Ink, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
        m.band.name = name + "Band";
        Place(m.band.rectTransform, new Vector2(m.left, -top), new Vector2(m.width, 44f));

        // Rounded track (the card sprite as a mask) with the green-to-red gradient inside it.
        var track = Box(parent, name, Vector2.zero, new Vector2(m.width, 30f), Color.white);
        track.anchorMin = track.anchorMax = track.pivot = new Vector2(0f, 1f);
        track.anchoredPosition = new Vector2(m.left, -(top + 52f));
        track.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        var bar = new GameObject("Gradient", typeof(RectTransform)).AddComponent<GradientBarGraphic>();
        bar.transform.SetParent(track, false);
        bar.raycastTarget = false;
        Fill(bar.rectTransform);

        var endsLeft = Text(parent, low, 22f, Muted, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(endsLeft.rectTransform, new Vector2(m.left, -(top + 86f)), new Vector2(m.width, 28f));
        var endsRight = Text(parent, high, 22f, Muted, FontStyles.Normal, TextAlignmentOptions.TopRight);
        Place(endsRight.rectTransform, new Vector2(m.left, -(top + 86f)), new Vector2(m.width, 28f));

        // Needle: a ringed dot sitting on the bar at the current level.
        m.needleDot = new GameObject(name + "Needle", typeof(RectTransform)).AddComponent<RingDotGraphic>();
        m.needleDot.transform.SetParent(parent, false);
        m.needleDot.raycastTarget = false;
        m.needleDot.color = Color.white;
        m.needle = m.needleDot.rectTransform;
        m.needle.anchorMin = m.needle.anchorMax = new Vector2(0f, 1f);
        m.needle.pivot = new Vector2(0.5f, 0.5f);
        m.needle.sizeDelta = new Vector2(44f, 44f);
        m.needle.anchoredPosition = new Vector2(m.left, -(top + 67f));
        m.needle.gameObject.SetActive(false);
        return m;
    }

    static void SetMeter(Meter m, PopulationHistory.Sample s, string key, System.Func<float, (string label, Color color)> band)
    {
        if (m == null) return;
        bool has = s != null && s.Has(key);
        m.needle.gameObject.SetActive(has);
        if (!has)
        {
            bool noneLeft = s != null && s.Has(FoodWater.Animals) && s.Get(FoodWater.Animals) < 0.5f;
            m.band.text = noneLeft ? StoryText.Get("FieldJournalScreen.color_a_no_animals_left", "<color=#73808A>No animals left</color>") : StoryText.Get("FieldJournalScreen.color_a_waiting_for_the", "<color=#73808A>Waiting for the animals...</color>");
            return;
        }
        float level = Mathf.Clamp(s.Get(key), 0f, 100f);
        var (label, color) = band(level);
        m.band.text = $"<color=#{Hex(color)}>{label}</color>  <color=#73808A>{level:0}%</color>";
        m.needleDot.ring = color;
        m.needleDot.SetVerticesDirty();
        var pos = m.needle.anchoredPosition;
        m.needle.anchoredPosition = new Vector2(m.left + m.width * level / 100f, pos.y);
    }

    static void SetTile(TextMeshProUGUI value, TextMeshProUGUI foot, PopulationHistory.Sample s, string perDayKey, string totalKey, string verb)
    {
        if (value == null) return;
        if (s == null || !s.Has(perDayKey)) { value.text = "-"; foot.text = ""; return; }
        value.text = $"{s.Get(perDayKey):0}%";
        float total = s.Get(totalKey);
        foot.text = (verb == "eaten" ? StoryText.Format("FieldJournalScreen.patches_eaten", "{0} full patches eaten so far", FoodWater.Amount(total)) : StoryText.Format("FieldJournalScreen.pools_drunk", "{0} full pools {1} so far", FoodWater.Amount(total), verb));
    }

    void RefreshFoodWidgets(PopulationHistory.Sample latest)
    {
        if (foodWidgets == null) return;
        SetTile(grassTileValue, grassTileFoot, latest, FoodWater.GrassEaten, FoodWater.GrassEatenTotal, "eaten");
        SetTile(waterTileValue, waterTileFoot, latest, FoodWater.WaterDrunk, FoodWater.WaterDrunkTotal, "drunk");
        SetMeter(famineMeter, latest, FoodWater.Famine, FoodWater.FamineBand);
        SetMeter(thirstMeter, latest, FoodWater.Thirst, FoodWater.ThirstBand);
    }
    // [AI-GENERATED END]

    RectTransform RunButton(Transform card, string name, float x, Color color, UnityAction onClick, out TextMeshProUGUI label)
    {
        var b = Box(card, name, Vector2.zero, new Vector2(176f, 96f), color);
        b.anchorMin = b.anchorMax = b.pivot = Vector2.zero;
        b.anchoredPosition = new Vector2(x, 36f);
        b.gameObject.AddComponent<Button>().onClick.AddListener(onClick);
        label = Text(b, "", 34f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        Fill(label.rectTransform);
        return b;
    }

    // Also run every frame: the run can stop or change speed elsewhere (the Leave box, a Guided popup...).
    void RefreshRunControls()
    {
        if (liveSpeed == null || playLabel == null) return;
        bool running = liveSpeed.IsRunning;
        string play = running ? "Pause" : "Play";
        if (playLabel.text != play) playLabel.text = play;
        playBg.color = running ? Orange : Green;
        string speed = $"Speed {liveSpeed.CurrentSpeed:0}x";
        if (speedLabel.text != speed) speedLabel.text = speed;
    }

    void Update()
    {
        if (current == Page.Observations) RefreshRunControls();
    }

    IReadOnlyList<PopulationGraph.Marker> NoteMarkers()
    {
        // Notes come from both views' lines, so they stay the same whichever view is open, and "the grass ran
        // out" can point at the Blue Sheep line (and the famine level at the grass).
        var noteSeries = FieldJournalObservations.FoodSeries != null ? FieldJournalObservations.AllSeries : (IReadOnlyList<PopulationSeries>)graph.Series;
        var all = ObservationNotes.Find(graph.History, noteSeries, FieldJournalObservations.CasesFoundInShownRun);
        // Food & Water has the tiles and meters above the text: the newest few notes keep it big enough to read.
        int max = foodView ? FoodViewNotes : ObservationNotes.MaxShown;
        shownNotes = all.Count > max ? all.GetRange(all.Count - max, max) : all;
        var markers = new List<PopulationGraph.Marker>(shownNotes.Count);
        for (int i = 0; i < shownNotes.Count; i++)
        {
            // Notes on the same day share one pin ("1,2") instead of printing over each other.
            int last = markers.Count - 1;
            if (last >= 0 && markers[last].Index == shownNotes[i].Index)
            {
                var m = markers[last];
                m.Label += $",{i + 1}";
                markers[last] = m;
                continue;
            }
            markers.Add(new PopulationGraph.Marker { Index = shownNotes[i].Index, Label = (i + 1).ToString(), Color = shownNotes[i].Color });
        }
        return markers;
    }

    void RefreshSummary()
    {
        var h = graph.History;
        bool live = FieldJournalObservations.IsLive;
        RefreshFoodWidgets(h != null && h.Count > 0 ? h.Latest : null);
        if (h == null || h.Count == 0)
        {
            obsSub.text = foodView ? StoryText.Get("FieldJournalScreen.how_much_food_and_water", "How much food and water there is, and how hungry the animals are.") : StoryText.Get("FieldJournalScreen.how_each_animal_s_number", "How each animal's number changes over time.");
            summary.text = StoryText.Get("FieldJournalScreen.b_nothing_observed_yet_b", "<b>Nothing observed yet</b>\n\nStart an exploration and the journal records how many animals there are every day, ")
                           + StoryText.Get("FieldJournalScreen.how_much_grass_and_water", "how much grass and water they use, then writes down what it notices.");
            return;
        }
        var first = h[0];
        var last = h.Latest;
        string day = graph.TimeLabel(last.Tick);
        string mode = FieldJournalObservations.WasGuided ? StoryText.Get("FieldJournalScreen.guided_exploration", "Guided Exploration") : StoryText.Get("FieldJournalScreen.free_exploration", "Free Exploration");
        obsSub.text = (live ? StoryText.Format("FieldJournalScreen.this_run_so_far", "This {0} run so far.", mode) : StoryText.Format("FieldJournalScreen.your_last_run_up_to", "Your last {0} run, up to {1}.", mode, day))
                      + StoryText.Get("FieldJournalScreen.the_numbers_on_the_graph", " The numbers on the graph match the notes. Tap a name to show or hide its line.");

        // Right now: one line per animal (and per resource line that is switched on).
        // A long or fast run fills the history and its oldest days are dropped: compare with the first day still kept.
        string since = h.Count >= h.Capacity ? StoryText.Format("FieldJournalScreen.since", "since {0}", graph.TimeLabel(first.Tick)) : StoryText.Get("FieldJournalScreen.since_the_start", "since the start");
        var sb = new StringBuilder();
        sb.Append("<b>").Append(live ? "Right now" : StoryText.Get("FieldJournalScreen.at_the_end", "At the end")).Append(" · ").Append(day).Append("</b>\n");
        if (foodView) AppendFoodNow(sb, h, last, since);
        else
            foreach (var s in graph.Series)
            {
                if (s.IsResource && !s.Visible) continue;
                float now = last.Get(s.Key), change = now - first.Get(s.Key);
                string trend = Mathf.Abs(change) < 0.5f ? StoryText.Format("FieldJournalScreen.no_change", "no change {0}", since)
                    : change > 0 ? $"up {change:0} {since}" : $"down {-change:0} {since}";
                sb.Append("<color=#").Append(Hex(s.Color)).Append("><b>").Append(s.Label).Append("</b></color>  ")
                  .Append("<b>").Append(now.ToString("0")).Append("</b>  <color=#73808A>").Append(trend).Append("</color>\n");
            }

        // What we noticed: the numbered notes, oldest first, same numbers as the pins on the graph.
        sb.Append(StoryText.Get("FieldJournalScreen.b_what_we_noticed_b", "\n<b>What we noticed</b>\n"));
        if (shownNotes.Count == 0)
            sb.Append(StoryText.Get("FieldJournalScreen.color_a_nothing_big_yet", "<color=#73808A>Nothing big yet. "))
              .Append(live ? StoryText.Get("FieldJournalScreen.keep_the_simulation_running_notes", "Keep the simulation running: notes appear here when an animal's number changes a lot.")
                           : StoryText.Get("FieldJournalScreen.nothing_changed_much_in_that", "Nothing changed much in that run."))
              .Append("</color>\n");
        for (int i = 0; i < shownNotes.Count; i++)
        {
            var note = shownNotes[i];
            sb.Append("<color=#").Append(Hex(note.Color)).Append("><b>").Append(i + 1).Append("</b></color>  ")
              .Append("<color=#73808A>").Append(graph.TimeLabel(note.Tick)).Append(" · </color>")
              .Append(note.Text).Append('\n');
        }

        // In Free Exploration the graph is how cases are found: show what to watch for next.
        var clue = InFreeRun && !foodView ? NextClue() : null;   // the clue is on the Animals view
        if (clue != null) sb.Append(StoryText.Get("FieldJournalScreen.clue_to_watch", "\n<b>Clue to watch for</b>\n")).Append(clue).Append('\n');
        summary.text = sb.ToString().TrimEnd();
    }


    // ---------- My Runs ----------

    void BuildRuns()
    {
        runsPage = PageRoot("RunsPage");
        var p = runsPage.transform;
        Header(p, StoryText.Get("FieldJournalScreen.my_runs", "My Runs"));
        runsSub = Sub(p, "");

        // Left: scrolling list of saved runs (same setup as the case list).
        var view = Box(p, "RunList", new Vector2(-640f, -60f), new Vector2(980f, 880f), new Color(1f, 1f, 1f, 0f));
        view.gameObject.AddComponent<RectMask2D>();
        runsContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
        runsContent.SetParent(view, false);
        runsContent.anchorMin = new Vector2(0f, 1f); runsContent.anchorMax = Vector2.one; runsContent.pivot = new Vector2(0.5f, 1f);
        runsContent.sizeDelta = Vector2.zero;
        var v = runsContent.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = 20f; v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        runsContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = runsContent; scroll.viewport = view; scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        // Right: the selected run.
        var detail = Box(p, "RunDetail", new Vector2(450f, -60f), new Vector2(980f, 880f), Card);
        runTitle = Text(detail, "", 52f, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(runTitle.rectTransform, new Vector2(56f, -40f), new Vector2(868f, 80f));

        var holder = new GameObject("RunGraph", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(detail, false);
        Place(holder, new Vector2(30f, -120f), new Vector2(920f, 380f));
        runGraph = PopulationGraph.Create(holder, subTemplate != null ? subTemplate.font : null);
        runGraph.labelSize = UiStyle.Current.graphLabelSize * 0.87f;   // My Runs graph is smaller
        runGraph.textColor = Body;
        runGraph.pillSprite = RoundedSprite.Get();
        runGraph.emptyMessage = StoryText.Get("FieldJournalScreen.this_run_has_no_saved", "This run has no saved days.");

        runBody = Text(detail, "", 36f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(runBody.rectTransform, new Vector2(56f, -510f), new Vector2(868f, 270f));

        starsHint = Text(detail,
            StoryText.Get("FieldJournalScreen.how_to_earn_stars", "<b>How to earn stars</b>\n") +
            StoryText.Format("FieldJournalScreen.star_last_days_stars_both", "1 star: last {0} days  ·  2 stars: both animals still alive at the end  ·  3 stars: last all {1} days", RunRewards.SeasonDays, RunRewards.FullRunDays),
            28f, Muted, FontStyles.Normal, TextAlignmentOptions.TopLeft);
        Place(starsHint.rectTransform, new Vector2(56f, -790f), new Vector2(868f, 80f));
    }

    void RefreshRuns()
    {
        if (runsContent == null) return;
        pastRuns = RunHist.Load().runs;
        pastRuns.Reverse();                                   // newest first
        selectedRun = Mathf.Clamp(selectedRun, 0, Mathf.Max(0, pastRuns.Count - 1));

        runsSub.text = pastRuns.Count == 0
            ? StoryText.Get("FieldJournalScreen.no_runs_saved_yet_finish", "No runs saved yet. Finish a run and it will show up here.")
            : StoryText.Format("FieldJournalScreen.your_last_runs_tap_one", "Your last {0} runs. Tap one to see how it went.", pastRuns.Count);

        // The longest run gets the BEST tag (the newest one if there is a tie).
        int best = -1;
        for (int i = 0; i < pastRuns.Count; i++)
            if (best < 0 || pastRuns[i].days_survived > pastRuns[best].days_survived) best = i;

        foreach (Transform c in runsContent) { c.gameObject.SetActive(false); Destroy(c.gameObject); }
        for (int i = 0; i < pastRuns.Count; i++) RunRow(i, i == best);
        ShowRunDetail();
    }

    static string RunDate(MyRuns r) =>
        System.DateTime.TryParse(r.start, out var dt)
            ? dt.ToString("d MMM, HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            : r.id;

    void RunRow(int index, bool isBest)
    {
        var r = pastRuns[index];
        int i = index;
        MakeRow(runsContent, $"Run_{index + 1}", index == selectedRun, () => { selectedRun = i; RefreshRuns(); },
            RunDate(r), Ink,
            StoryText.Format("FieldJournalScreen.lasted_days", "{0} · lasted {1} days", r.mode, r.days_survived),
            isBest ? StoryText.Get("FieldJournalScreen.best", "BEST") : StoryText.Format("FieldJournalScreen.stars", "{0} / 3 stars", r.stars),
            isBest ? Orange : Green);
    }

    void ShowRunDetail()
    {
        if (pastRuns.Count == 0)
        {
            runTitle.text = StoryText.Get("FieldJournalScreen.no_runs_yet", "No runs yet");
            runBody.text = StoryText.Get("FieldJournalScreen.play_an_exploration_when_you", "Play an exploration. When you leave it, the run is saved here so you can compare it next time.");
            runGraph.gameObject.SetActive(false);
            return;
        }
        runGraph.gameObject.SetActive(true);
        var r = pastRuns[selectedRun];
        var before = selectedRun + 1 < pastRuns.Count ? pastRuns[selectedRun + 1] : null;   // the run just before this one

        runTitle.text = $"{RunDate(r)} · {r.mode}";
        DrawRunGraph(r);

        var sb = new StringBuilder();
        sb.Append("<b>").Append(CompareRuns(r, before)).Append("</b>\n\n");
        sb.Append(OutcomeText(r.outcome)).Append("\n\n");
        sb.Append(StoryText.Get("FieldJournalScreen.most_blue_sheep", "Most blue sheep: ")).Append(r.peaksheep).Append('\n');
        sb.Append(StoryText.Get("FieldJournalScreen.most_snow_leopards", "Most snow leopards: ")).Append(r.peakleopard).Append('\n');
        sb.Append(StoryText.Get("FieldJournalScreen.at_the_end_2", "At the end: ")).Append(r.endsheep).Append(" sheep, ").Append(r.endleopard).Append(" leopards, ").Append(r.endtrees).Append(" trees");
        if (r.cases != null && r.cases.Count > 0) sb.Append(StoryText.Get("FieldJournalScreen.cases_found", "\nCases found: ")).Append(r.cases.Count);
        runBody.text = sb.ToString();
    }

    static string CompareRuns(MyRuns now, MyRuns before)
    {
        if (before == null) return StoryText.Get("FieldJournalScreen.this_was_your_first_saved", "This was your first saved run. Come back and beat it!");
        int diff = now.days_survived - before.days_survived;
        string head = StoryText.Format("FieldJournalScreen.run_before_days_this_run", "Run before: {0} days. This run: {1} days.", before.days_survived, now.days_survived);
        return diff > 0 ? StoryText.Format("FieldJournalScreen.you_lasted_days_longer", "{0}\nYou lasted {1} days longer!", head, diff)
             : diff < 0 ? StoryText.Format("FieldJournalScreen.so_close_can_you_beat", "{0}\nSo close! Can you beat {1} days?", head, before.days_survived)
             : StoryText.Format("FieldJournalScreen.same_as_last_time_try", "{0}\nSame as last time. Try something different!", head);
    }

    static string OutcomeText(string outcome) => outcome switch
    {
        "BothSurvived" => StoryText.Get("FieldJournalScreen.both_animals_made_it_to", "Both animals made it to the end!"),
        "SheepDied" => StoryText.Get("FieldJournalScreen.the_blue_sheep_ran_out", "The blue sheep ran out. What could help them next time?"),
        "LeopardDied" => StoryText.Get("FieldJournalScreen.the_snow_leopards_ran_out", "The snow leopards ran out. What could help them next time?"),
        _ => ""
    };

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): the saved run on the same live graph as Observations, so it
    // draws itself in, can be explored with a finger, and each line can be shown / hidden with its name chip.
    void DrawRunGraph(MyRuns r)
    {
        var (history, days) = RunHistory(r);
        runGraph.Bind(history, new[]
        {
            new PopulationSeries { Key = "Trees", Label = StoryText.Get("FieldJournalScreen.trees", "Trees"), Color = Green, Visible = false, IsResource = true },
            new PopulationSeries { Key = "BlueSheep", Label = StoryText.Get("FieldJournalScreen.blue_sheep", "Blue Sheep"), Color = Blue, Visible = true },
            new PopulationSeries { Key = "SnowLeopard", Label = StoryText.Get("FieldJournalScreen.snow_leopards", "Snow Leopards"), Color = Orange, Visible = true },
        }, days);
    }

    /// <summary>A saved run's numbers as a history the graph can draw (one sample per saved point).</summary>
    public static (PopulationHistory history, Dictionary<int, int> days) RunHistory(MyRuns r)
    {
        int n = Mathf.Max(r.sheep?.Count ?? 0, Mathf.Max(r.leopard?.Count ?? 0, r.trees?.Count ?? 0));
        var history = new PopulationHistory(Mathf.Max(1, n));
        var days = new Dictionary<int, int>();
        static int At(List<int> list, int i) => list != null && list.Count > 0 ? list[Mathf.Min(i, list.Count - 1)] : 0;
        for (int i = 0; i < n; i++)
        {
            int tick = r.t != null && i < r.t.Count ? r.t[i] : i;
            if (i > 0 && tick <= history[history.Count - 1].Tick) tick = history[history.Count - 1].Tick + 1;   // ticks must grow
            history.Add(tick, new Dictionary<string, float> { ["BlueSheep"] = At(r.sheep, i), ["SnowLeopard"] = At(r.leopard, i), ["Trees"] = At(r.trees, i) });
            if (r.days != null && i < r.days.Count) days[tick] = r.days[i];
        }
        return (history, days);
    }

    // The clue of the first case not found yet (the one selected on the Investigations page if it is locked).
    string NextClue()
    {
        if (cases == null || cases.Cases.Count == 0) return null;
        if (selected >= 0 && selected < cases.Cases.Count && !cases.IsUnlocked(cases.Cases[selected]))
            return cases.Cases[selected].hint;
        foreach (var c in cases.Cases)
            if (!cases.IsUnlocked(c) && !string.IsNullOrWhiteSpace(c.hint)) return c.hint;
        return null;
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): Food & Water "right now": grass and water left with their
    // trend, and a warning line when animals are starving or have no water right now.
    void AppendFoodNow(StringBuilder sb, PopulationHistory h, PopulationHistory.Sample last, string since)
    {
        foreach (var s in FieldJournalObservations.FoodSeries)
        {
            if (!s.IsResource || !last.Has(s.Key)) continue;
            int from = 0;
            while (from < h.Count && !h[from].Has(s.Key)) from++;
            float now = last.Get(s.Key), change = now - h[from].Get(s.Key);
            string trend = Mathf.Abs(change) < 0.5f ? StoryText.Format("FieldJournalScreen.no_change", "no change {0}", since)
                : change > 0 ? $"up {change:0}% {since}" : $"down {-change:0}% {since}";
            sb.Append("<color=#").Append(Hex(s.Color)).Append("><b>").Append(s.Label).Append(" left</b></color>  ")
              .Append("<b>").Append(now.ToString("0")).Append("%</b>  <color=#73808A>").Append(trend).Append("</color>\n");
        }
        int starving = Mathf.RoundToInt(last.Get(FoodWater.Starving)), parched = Mathf.RoundToInt(last.Get(FoodWater.Dehydrated));
        string warn = Hex(FoodWater.FamineColor);
        if (starving > 0) sb.Append("<color=#").Append(warn).Append("><b>").Append(starving).Append(starving == 1 ? StoryText.Get("FieldJournalScreen.animal_is", " animal is") : StoryText.Get("FieldJournalScreen.animals_are", " animals are")).Append(StoryText.Get("FieldJournalScreen.starving_now", " starving right now!</b></color>\n"));
        if (parched > 0) sb.Append("<color=#").Append(warn).Append("><b>").Append(parched).Append(parched == 1 ? StoryText.Get("FieldJournalScreen.animal_is", " animal is") : StoryText.Get("FieldJournalScreen.animals_are", " animals are")).Append(StoryText.Get("FieldJournalScreen.out_of_water", " out of water and getting weak!</b></color>\n"));
        if (last.Has(FoodWater.Animals) && last.Get(FoodWater.Animals) < 0.5f) sb.Append(StoryText.Get("FieldJournalScreen.color_a_no_animals_are", "<color=#73808A>No animals are left to eat or drink.</color>\n"));
    }

    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    // ---------- Did You Know? ----------

    /// <summary>
    /// Did You Know? page, laid out like the doc's wireframe: left page = a row per topic with "›";
    /// right page = the topic's name and its facts as notes. Same list / detail layout as Investigations.
    /// </summary>
    void BuildFacts()
    {
        factsPage = PageRoot("FactsPage");
        var p = factsPage.transform;
        Header(p, StoryText.Get("FieldJournalScreen.fun_facts", "Fun Facts"));
        Sub(p, StoryText.Get("FieldJournalScreen.fun_facts_sub", "Discover amazing facts about the animals, plants and environment in the Himalayan Highlands."));

        var detail = Box(p, "FactDetail", RightPage, PageSize, Card);
        var title = Text(detail, "", 56f, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
        Place(title.rectTransform, new Vector2(56f, -50f), new Vector2(868f, 80f));
        var notes = new GameObject("Notes", typeof(RectTransform)).GetComponent<RectTransform>();
        notes.SetParent(detail, false);
        Place(notes, new Vector2(56f, -150f), new Vector2(868f, 680f));
        var grid = notes.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(420f, 320f); grid.spacing = new Vector2(28f, 28f);

        var rows = new List<(Image bg, int index)>();
        void ShowTopic(int k)
        {
            var (name, color, facts) = FactCards[k];
            title.text = name; title.color = color;
            foreach (Transform c in notes) Destroy(c.gameObject);
            foreach (var f in facts)
            {
                var note = Box(notes, "Note", Vector2.zero, Vector2.zero, NoteColour);
                var t = Text(note, f, 32f, Body, FontStyles.Normal, TextAlignmentOptions.TopLeft);
                Fill(t.rectTransform); t.rectTransform.offsetMin = new Vector2(24f, 20f); t.rectTransform.offsetMax = new Vector2(-24f, -20f);
            }
            foreach (var (bg, idx) in rows) bg.color = idx == k ? RowSelected : Row;
        }

        // Left: Blue Sheep, Snow Leopard, Himalayan Highlands (doc order)
        int[] order = { 1, 0, 2 };
        for (int n = 0; n < order.Length; n++)
        {
            int k = order[n];
            var row = ListRow(p, n, FactCards[k].title, StoryText.Get("FieldJournalScreen.learn_facts_about", "Learn interesting facts"), () => ShowTopic(k));
            rows.Add((row, k));
        }
        ShowTopic(1);
    }

    // ---------- Scene wiring ----------

    Transform Find(string name) => byName.TryGetValue(name, out var t) ? t : null;

    void Tab(string buttonName, Page page)
    {
        var t = Find(buttonName);
        if (t == null || !t.TryGetComponent(out Button b)) return;
        // Holiday: side tabs use the journal's cream (they were plain white); selected = cream-green.
        if (b.TryGetComponent(out Image img)) { img.color = Row; tabs[page] = (img, Row); }
        var label = b.GetComponentInChildren<TMP_Text>(true);
        if (label != null && !string.IsNullOrWhiteSpace(label.text))
            titles[page] = label.text.Replace("\n", " ").Replace("\r", " ")
                               .Trim().Trim('\'', '"').Replace(" Facts", "").Trim();
        Rewire(b, () => Show(page));
    }

    void Wire(string buttonName, UnityAction action)
    {
        var t = Find(buttonName);
        if (t != null && t.TryGetComponent(out Button b)) Rewire(b, action);
    }

    // Same as ScreenFlow: a fresh click list (old Inspector actions don't always switch off) (UIClickSound adds the click sound).
    static void Rewire(Button b, UnityAction action)
    {
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
    }

    // Small orange "NEW" tag on the top-right corner of a tab.
    GameObject Badge(Transform tab)
    {
        if (tab == null) return null;
        var badge = Box(tab, "NewBadge", Vector2.zero, new Vector2(96f, 44f), Orange);
        badge.anchorMin = badge.anchorMax = Vector2.one;
        badge.pivot = new Vector2(0.75f, 0.6f);
        badge.anchoredPosition = Vector2.zero;
        Fill(Text(badge, StoryText.Get("FieldJournalScreen.new", "NEW"), 26f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center).rectTransform);
        badge.gameObject.SetActive(false);
        return badge.gameObject;
    }

    // ---------- Building blocks ----------

    // A page covering JournalPanel; children use the same centre-based positions as the Ecosystem page.
    GameObject PageRoot(string name)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(panel, false);
        Fill(rt);
        rt.gameObject.SetActive(false);
        return rt.gameObject;
    }

    void Header(Transform parent, string text)
    {
        TextMeshProUGUI t;
        if (headerTemplate != null) t = Instantiate(headerTemplate, parent);
        else { t = Text(parent, "", 64f, Ink, FontStyles.Bold, TextAlignmentOptions.Left); Place(t.rectTransform, new Vector2(-1015f, 500f), new Vector2(671f, 83f), center: true); }
        t.name = "HeaderTxt";
        t.text = text;
        t.alignment = TextAlignmentOptions.Left;   // holiday: every page's heading starts at the same left edge
    }

    TextMeshProUGUI Sub(Transform parent, string text)
    {
        TextMeshProUGUI t;
        if (subTemplate != null) t = Instantiate(subTemplate, parent);
        else { t = Text(parent, "", 32f, Body, FontStyles.Normal, TextAlignmentOptions.Left); Place(t.rectTransform, new Vector2(236f, 490f), new Vector2(549f, 62f), center: true); }
        t.name = "SubTxt";
        t.text = text;
        // Wider than the original subtitle box so the progress line fits on one or two lines.
        var rt = t.rectTransform;
        rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 860f), Mathf.Max(rt.sizeDelta.y, 90f));
        t.enableAutoSizing = true;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = t.fontSize * 0.6f;
        return t;
    }

    RectTransform Box(Transform parent, string name, Vector2 center, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        // holiday: thin brown edge on solid boxes, like the Ecosystem tiles and the journal frame
        if (color.a > 0.5f) { var o = go.AddComponent<Outline>(); o.effectColor = Edge; o.effectDistance = new Vector2(2f, -2f); }
        if (roundSprite != null) { img.sprite = roundSprite; img.type = Image.Type.Sliced; }
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = center;
        rt.sizeDelta = size;
        return rt;
    }

    TextMeshProUGUI Text(Transform parent, string text, float size, Color color, FontStyles style, TextAlignmentOptions align)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        if (subTemplate != null) t.font = subTemplate.font;
        t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style; t.alignment = align;
        ScreenFlow.UseRealBold(t);   // real Playpen Bold, not fake bold, so it matches the rest of the game
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.richText = true;
        t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = size * 0.55f;
        return t;
    }

    // Top-left anchored box inside a card (or centre-based when center is true).
    static void Place(RectTransform rt, Vector2 pos, Vector2 size, bool center = false)
    {
        rt.anchorMin = rt.anchorMax = center ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
        rt.pivot = center ? new Vector2(0f, 0.5f) : new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
