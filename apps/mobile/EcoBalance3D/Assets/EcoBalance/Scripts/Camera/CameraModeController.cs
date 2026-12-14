// [AI-GENERATED] Cursor (Grok 4.7) - reviewed by Yande
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Family / whole-map / other-species camera modes on top of <see cref="TerrainCameraController"/>.
/// Builds its own button bar at runtime; only appears once a terrain camera exists in the scene.
/// Camera only: never reads or writes simulation or story state.
/// </summary>
public enum CameraMode { Free, Family, Ecosystem, OtherSpecies }

public class CameraModeController : MonoBehaviour
{
    public static CameraModeController Instance { get; private set; }

    /// <summary>Optional family list from SCRUM-379 (main animal first). Null = filter AnimalBrain.All by MainSpecies.</summary>
    public static Func<IReadOnlyList<Transform>> FamilySource;

    /// <summary>Species the player follows; Other Species watches the counterpart.</summary>
    public static string MainSpecies = "BlueSheep";

    public CameraMode Mode { get; private set; } = CameraMode.Free;
    public event Action<CameraMode> ModeChanged;

    /// <summary>Lead animal for Family / Other Species follow (null in Ecosystem / Free without a lead).</summary>
    public Transform Lead => lead;

    const float GroupRadius = 30f;
    const int MaxCompanions = 6;
    const float BaseFollowDistance = 30f;   // M3 feedback: camera pulled back to show surroundings (was 12)

    TerrainCameraController cam;
    Transform anchor;
    Transform lead;
    IReadOnlyList<Transform> activeList;
    int observedIndex;
    int familyIndex;   // Free: which sheep the sheep button is on (tap again = next)
    bool followArmed;



    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("[CameraModeController]");
        DontDestroyOnLoad(go);
        go.AddComponent<CameraModeController>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureAnchor();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene _, LoadSceneMode __)
    {
        cam = null;
        lead = null;
        activeList = null;
        followArmed = false;
        sideButtons = null;
        nextSideLookup = 0f;
        Mode = CameraMode.Free;
        RefreshHighlights();
        UseFamilyStory();
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5)
    // Shumin's 27 Nov Guided HUD has its own camera buttons on the left edge (Overview / Sheep / Leopard).
    // When they are in the scene they drive the modes and the code-built top bar stays hidden.
    Transform[] sideButtons;   // Overview, Sheep, Leopard
    float nextSideLookup;
    static readonly string[] SideButtonNames = { "OverviewCameraButton", "SheepCameraButton", "LeopardCameraButton" };

    bool HookSideButtons()
    {
        if (sideButtons != null) return true;
        if (Time.unscaledTime < nextSideLookup) return false;
        nextSideLookup = Time.unscaledTime + 0.1f;   // the HUD scene loads after the simulation; look often so they never flash
        var found = new Transform[3];
        for (int s = 0; s < SceneManager.sceneCount; s++)
        {
            var scene = SceneManager.GetSceneAt(s);
            if (!scene.isLoaded) continue;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < 3; i++)
                        if (found[i] == null && t.name == SideButtonNames[i]) found[i] = t;
        }
        // Both HUD scenes (Guided and Free) hold the three buttons; edit them there in Unity.
        if (found[0] == null || found[1] == null || found[2] == null) return false;
        sideButtons = found;
        Hook(found[0], () => SetMode(CameraMode.Ecosystem));
        // Fixed roles: top = whole map, middle = always your family (Miloy or Snowy), bottom = the other species.
        Hook(found[1], () => SetMode(CameraMode.Family));
        Hook(found[2], () => SetMode(CameraMode.OtherSpecies));
        // All three came with the same mountain picture: middle shows your animal, bottom the other one.
        bool snowy = MainSpecies == "SnowLeopard";
        SimHud.SetIcon(found[1].Find("Image"), SimHud.AnimalIcon(snowy));
        SimHud.SetIcon(found[2].Find("Image"), SimHud.AnimalIcon(!snowy));
        foreach (var t in found) t.SetAsLastSibling();   // in front of the mascot; hidden anyway while a card is open
        // Shumin's buttons sit in the HUD canvas; lift them over the mascot's spotlight (90).
        foreach (var t in found)
            {
                if (!t.TryGetComponent(out Canvas c)) c = t.gameObject.AddComponent<Canvas>();
                c.overrideSorting = true;
                c.sortingOrder = 92;
                if (!t.TryGetComponent(out GraphicRaycaster _)) t.gameObject.AddComponent<GraphicRaycaster>();
            }
        RefreshHighlights();
        return true;
    }

    static void Hook(Transform t, UnityEngine.Events.UnityAction action)
    {
        if (!t.TryGetComponent(out Button b)) b = t.gameObject.AddComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
    }

    void SetSideVisible(bool on)
    {
        if (sideButtons == null) return;
        foreach (var t in sideButtons)
            if (t != null && t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
        // The mascot moves itself to the front each time it talks: keep the three buttons in front of it.
        if (on && sideButtons[0] != null)
        {
            var parent = sideButtons[0].parent;
            if (parent != null && sideButtons[2].GetSiblingIndex() != parent.childCount - 1)
                foreach (var t in sideButtons) if (t != null && t.parent == parent) t.SetAsLastSibling();
        }
    }

    // SCRUM-380 + SCRUM-384: in Guided, "Follow" is the chosen story's named family (Miloy or Snowy, main animal
    // first) and "Watch" is the other species. Free mode has no family, so it falls back to the whole species.
    static readonly List<Transform> familyScratch = new List<Transform>(8);

    void UseFamilyStory()
    {
        // Free has no story: the middle button is always the sheep, the bottom the leopards.
        bool snowy = ScreenFlow.GuidedMode && FamilyManager.SelectedStory == FamilyStory.SnowLeopard;
        MainSpecies = snowy ? "SnowLeopard" : "BlueSheep";
        FamilySource = FamilyTransforms;
    }

    static IReadOnlyList<Transform> FamilyTransforms()
    {
        if (!FamilyManager.Ready) return null;
        familyScratch.Clear();
        var main = FamilyManager.MainAnimal;
        if (main != null) familyScratch.Add(main.transform);
        foreach (var m in FamilyManager.Members)
            if (m != null && m != main && m.IsAlive) familyScratch.Add(m.transform);
        return familyScratch;
    }

    public void SetMode(CameraMode mode)
    {
        if (mode == CameraMode.Free) return;
        if (cam == null) return;

        bool cycleOther = mode == CameraMode.OtherSpecies && Mode == CameraMode.OtherSpecies;
        if (cycleOther) observedIndex++;
        // 28 Nov: in Free (no family story) tapping the sheep button again also moves on to the next sheep;
        // Guided keeps following the story's family.
        bool cycleFamily = !ScreenFlow.GuidedMode && mode == CameraMode.Family && Mode == CameraMode.Family;
        if (cycleFamily) familyIndex++;

        if (mode == CameraMode.Ecosystem)
        {
            ApplyEcosystem();
            return;
        }

        var list = mode == CameraMode.Family ? BuildFamilyList() : BuildOtherSpeciesList();
        if (list == null || list.Count == 0)
        {
            ApplyEcosystem();
            return;
        }

        activeList = list;
        if (cycleOther || cycleFamily || !IsAlive(lead) || !ListContains(list, lead))
            lead = PickLead(list, mode == CameraMode.OtherSpecies ? observedIndex : (ScreenFlow.GuidedMode ? 0 : familyIndex));

        if (!IsAlive(lead))
        {
            ApplyEcosystem();
            return;
        }

        Mode = mode;
        EnsureAnchor();
        UpdateAnchorPose(rebindFollow: true);
        RefreshHighlights();
        ModeChanged?.Invoke(Mode);
    }

    void Update()
    {
        if (cam == null)
        {
            cam = FindAnyObjectByType<TerrainCameraController>();
            if (cam == null)
            {
                if (HookSideButtons()) SetSideVisible(false);   // Shumin's buttons start visible in her scene
                return;
            }
        }

        // Hide the view bar while a Guided card is up (intro, chapter, event): it was drawn over them.
        // PopupOpen is static and can stay true after leaving Guided mid-card, so only trust it in Guided.
        // Free mode has no family story, so no view bar there (the player moves the camera freely).
        bool popup = ScreenFlow.GuidedMode && ((GuidedChallenge.PopupOpen && !GuidedChallenge.MissionSearching) || GuidedChallenge.IntroPending);   // nothing before Start; back while a mission asks the player to find things
        // Guided, or Free once its HUD is up (28 Nov: Free gets the same three side buttons, sandbox).
        bool show = (ScreenFlow.GuidedMode || (SimHud.Active && !ConfigurationScreen.Open)) && !ScreenFlow.JournalOpen && !ScreenFlow.LeaveOpen
                    && !popup && !SimHud.InspectionOpen;   // the view bar covered the inspection card's title
        HookSideButtons();
        SetSideVisible(show);
        if (!show) return;

        HandleHotkeys();

        // Animal tap (or DramaDirector / Mascot Follow) during Ecosystem leaves Free with no button lit.
        if (Mode == CameraMode.Ecosystem && cam.FollowTarget != null)
        {
            Mode = CameraMode.Free;
            RefreshHighlights();
            ModeChanged?.Invoke(Mode);
            return;
        }

        if (Mode == CameraMode.Family || Mode == CameraMode.OtherSpecies)
        {
            if (followArmed && cam.FollowTarget != anchor)
            {
                Mode = CameraMode.Free;
                followArmed = false;
                lead = null;
                activeList = null;
                RefreshHighlights();
                ModeChanged?.Invoke(Mode);
                return;
            }

            if (!IsAlive(lead))
            {
                if (activeList == null || CountAlive(activeList) == 0)
                {
                    ApplyEcosystem();
                    return;
                }
                lead = PickLead(activeList, Mode == CameraMode.OtherSpecies ? observedIndex : (ScreenFlow.GuidedMode ? 0 : familyIndex));
                if (!IsAlive(lead))
                {
                    ApplyEcosystem();
                    return;
                }
                UpdateAnchorPose(rebindFollow: false);
            }
            else
            {
                UpdateAnchorPose(rebindFollow: false);
            }
        }
    }

    void HandleHotkeys()
    {
        var kb = Keyboard.current;
        if (kb == null || !Debug.isDebugBuild) return;   // Editor and Development builds only (tablets use the camera buttons)
        // 7/8/9 (not 1/2/3: those are the test demo keys in SimulationHotkeys). Numpad 1/2/3 still work.
        if (kb.digit7Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) SetMode(CameraMode.Family);
        if (kb.digit8Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) SetMode(CameraMode.Ecosystem);
        if (kb.digit9Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) SetMode(CameraMode.OtherSpecies);
    }

    void ApplyEcosystem()
    {
        Mode = CameraMode.Ecosystem;
        followArmed = false;
        lead = null;
        activeList = null;
        cam.FrameOverview();
        RefreshHighlights();
        ModeChanged?.Invoke(Mode);
    }

    void EnsureAnchor()
    {
        if (anchor != null) return;
        var go = new GameObject("[CameraModeAnchor]");
        go.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(go);
        anchor = go.transform;
    }

    void UpdateAnchorPose(bool rebindFollow)
    {
        if (anchor == null || !IsAlive(lead) || activeList == null) return;

        var members = new List<Transform>(MaxCompanions + 1) { lead };
        var scored = new List<(Transform t, float d)>();
        Vector3 leadPos = lead.position;
        for (int i = 0; i < activeList.Count; i++)
        {
            var t = activeList[i];
            if (!IsAlive(t) || t == lead) continue;
            float d = Vector3.Distance(leadPos, t.position);
            if (d <= GroupRadius) scored.Add((t, d));
        }
        scored.Sort((a, b) => a.d.CompareTo(b.d));
        for (int i = 0; i < scored.Count && members.Count < MaxCompanions + 1; i++)
            members.Add(scored[i].t);

        Vector3 centroid = Vector3.zero;
        for (int i = 0; i < members.Count; i++) centroid += members[i].position;
        centroid /= members.Count;

        float maxSpread = 0f;
        for (int i = 0; i < members.Count; i++)
            maxSpread = Mathf.Max(maxSpread, Vector3.Distance(centroid, members[i].position));

        anchor.position = centroid;
        anchor.rotation = Quaternion.Euler(0f, lead.eulerAngles.y, 0f);

        if (rebindFollow)
        {
            cam.StopFollowing();
            cam.Follow(anchor, BaseFollowDistance + maxSpread * 1.2f);
            followArmed = true;
        }
    }

    IReadOnlyList<Transform> BuildFamilyList()
    {
        if (FamilySource != null)
        {
            var fromHook = FamilySource();
            if (fromHook != null && fromHook.Count > 0) return fromHook;   // null/empty (Free mode, family not formed): fall back below
        }
        return CollectSpecies(MainSpecies, matchMain: true);
    }

    IReadOnlyList<Transform> BuildOtherSpeciesList()
    {
        string main = Normalize(MainSpecies);
        if (main == "bluesheep") return CollectSpecies("SnowLeopard", matchMain: true);
        if (main == "snowleopard") return CollectSpecies("BlueSheep", matchMain: true);
        return CollectSpecies(MainSpecies, matchMain: false);
    }

    List<Transform> CollectSpecies(string species, bool matchMain)
    {
        string want = Normalize(species);
        var list = new List<Transform>();
        foreach (var brain in AnimalBrain.All)
        {
            if (brain == null || !brain.isActiveAndEnabled) continue;
            if (brain.species_data == null) continue;
            string name = Normalize(brain.species_data.speciesName);
            bool isMatch = name == want;
            if (matchMain ? !isMatch : isMatch) continue;
            var root = brain.GetComponentInParent<EcoEntity>()?.transform ?? brain.transform;
            if (root != null) list.Add(root);
        }
        return list;
    }

    static Transform PickLead(IReadOnlyList<Transform> list, int index)
    {
        if (list == null || list.Count == 0) return null;
        int start = ((index % list.Count) + list.Count) % list.Count;
        for (int i = 0; i < list.Count; i++)
        {
            var t = list[(start + i) % list.Count];
            if (IsAlive(t)) return t;
        }
        return null;
    }

    static int CountAlive(IReadOnlyList<Transform> list)
    {
        int n = 0;
        for (int i = 0; i < list.Count; i++) if (IsAlive(list[i])) n++;
        return n;
    }

    static bool ListContains(IReadOnlyList<Transform> list, Transform t)
    {
        if (t == null || list == null) return false;
        for (int i = 0; i < list.Count; i++) if (list[i] == t) return true;
        return false;
    }

    static bool IsAlive(Transform t) => t != null && t.gameObject.activeInHierarchy;

    static string Normalize(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var chars = new char[s.Length];
        int n = 0;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == ' ' || c == '_') continue;
            chars[n++] = char.ToLowerInvariant(c);
        }
        return new string(chars, 0, n);
    }

    void RefreshHighlights()
    {
        if (sideButtons != null)
        {
            // Chosen view: full colour; the other two a little faded.
            bool[] on = { Mode == CameraMode.Ecosystem, Mode == CameraMode.Family, Mode == CameraMode.OtherSpecies };
            for (int i = 0; i < 3; i++)
                if (sideButtons[i] != null && sideButtons[i].TryGetComponent(out Image img))
                    img.color = on[i] ? Color.white : new Color(1f, 1f, 1f, 0.6f);
        }
    }
}
