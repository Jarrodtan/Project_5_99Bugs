using UnityEngine;

/// <summary>
/// Remembers which animal the player tapped. Shumin's inspection panel (SimHud) shows it; this script has no UI.
/// Holiday cleanup: the old M2 grey card (name / hunger / action / fun-fact texts) was removed from the scene,
/// it was hidden every frame anyway. Name kept so camera, missions and thoughts keep working unchanged.
/// </summary>
public class AnimalInfoUI : MonoBehaviour
{
    public static AnimalInfoUI Instance { get; private set; }

    /// <summary>While a Guided "find and tap" objective runs, a tap is the answer, not an inspection.</summary>
    public static bool Suppressed;

    [Header("Sound (pop when an animal is picked)")]
    public AudioClip popSound;
    [Range(0f, 1f)] public float popVolume = 1f;
    [Tooltip("Optional: the AudioManager's SFX source, so its volume setting applies.")]
    public AudioSource sfxSource;
    AudioSource uiAudio;

    AnimalBrain selectedAnimal;
    public AnimalBrain SelectedAnimal => selectedAnimal;

    void Awake()
    {
        Instance = this;
        Suppressed = false;   // a new scene never starts with taps blocked
        uiAudio = sfxSource;
        if (uiAudio == null)
        {
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false;
            uiAudio.spatialBlend = 0f;
        }
    }

    void Update()
    {
        if (selectedAnimal == null) return;
        // Esc clears the pick, and a caught animal is dropped.
        var kb = Debug.isDebugBuild ? UnityEngine.InputSystem.Keyboard.current : null;   // Esc: Editor and Development builds only
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || selectedAnimal.IsCaught) HidePanel();
    }

    public void ShowAnimal(AnimalBrain animal)
    {
        if (animal == null || Suppressed) return;
        selectedAnimal = animal;
        if (popSound != null && uiAudio != null) uiAudio.PlayOneShot(popSound, popVolume * AudioPrefs.Sounds);   // every tap, as before
    }

    /// <summary>Clears the pick (name kept from the old card).</summary>
    public void HidePanel() => selectedAnimal = null;
}
