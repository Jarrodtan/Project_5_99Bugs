using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A blue sheep's warning call. Real blue sheep are not known for chatting all day; the call that is documented
/// is a sharp whistle / sneeze-like alarm when a predator is spotted. AnimalBrain calls <see cref="Call"/> the
/// moment this animal first sees a predator, so the sound means something to the player ("the herd is warned").
/// Add this to the blue sheep prefab and assign short whistle or snort clips.
/// It is separate from AnimalAudio (which handles the occasional routine calls) and has its own cooldowns,
/// so one sheep warns and the herd does not all shout at once.
/// </summary>
public class AnimalAlarmCall : MonoBehaviour
{
    [Header("Clips")]
    [Tooltip("Short, sharp whistles or sneeze-like snorts. One is picked at random.")]
    public AudioClip[] alarm;

    [Header("How often")]
    [Tooltip("Same herd id as this animal's AnimalAudio, so a herd only warns once at a time.")]
    public string herdId = "Sheep";
    [Tooltip("Real seconds before THIS sheep can warn again.")]
    public float personalCooldown = 60f;
    [Tooltip("Real seconds between warnings anywhere in the same herd.")]
    public float herdCooldown = 30f;
    [Tooltip("AnimalBrain asks for a warning each time the predator is seen at a new spot. A request only counts as a fresh " +
             "encounter if this sheep has not asked for this many seconds, so one snow leopard nearby is one warning, not many.")]
    public float encounterGapSeconds = 45f;
    [Tooltip("Log each warning to the Console, so you can tell it apart from AnimalAudio's routine calls.")]
    public bool debugLog = true;

    [Header("Banner")]
    [Tooltip("Caption shown in the drama banner when this sheep warns the herd (child-friendly).")]
    public string caption = "A blue sheep spotted a snow leopard and whistled to warn the herd!";

    [Header("Sound")]
    public Vector2 volumeRange = new Vector2(0.55f, 0.75f);   // gentle: this is for young children
    public Vector2 pitchRange = new Vector2(0.95f, 1.08f);
    [Tooltip("Not played when the listener is further away than this.")]
    public float maxDistance = 70f;

    static readonly Dictionary<string, float> nextHerdCall = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => nextHerdCall.Clear();

    AudioSource source;
    SimulationSpeedController sim;
    float lastCall = -999f;
    float lastTrigger = -999f;

    /// <summary>Plays one warning call, if the cooldowns, distance and sim state allow it.</summary>
    public void Call()
    {
        if (alarm == null || alarm.Length == 0) return;

        // Every request counts as "the predator is still around", even if a later check blocks the sound.
        float quiet = Time.time - lastTrigger;
        lastTrigger = Time.time;
        if (quiet < encounterGapSeconds) return;
        if (AudioPrefs.WorldSoundsMuted) return;                       // before Start (setup menu, intro)
        if (Time.time < lastCall + personalCooldown) return;
        if (nextHerdCall.TryGetValue(herdId, out float next) && Time.time < next) return;

        if (sim == null) sim = FindAnyObjectByType<SimulationSpeedController>();
        if (sim != null && !sim.IsRunning) return;                     // paused

        Transform ears = null;
        foreach (var l in FindObjectsByType<AudioListener>())
            if (l.isActiveAndEnabled) { ears = l.transform; break; }
        if (ears == null) return;
        if ((ears.position - transform.position).sqrMagnitude > maxDistance * maxDistance) return;

        if (source == null) source = MakeSource();
        source.pitch = Random.Range(pitchRange.x, pitchRange.y);
        AudioClip clip = alarm[Random.Range(0, alarm.Length)];
        source.PlayOneShot(clip, Random.Range(volumeRange.x, volumeRange.y) * AudioPrefs.Sounds);
        if (debugLog)
            Debug.Log($"[ALARM CALL] {name} warned the herd with '{clip.name}' ({Time.time - lastCall:F0}s since its last warning)", gameObject);

        lastCall = Time.time;
        nextHerdCall[herdId] = Time.time + herdCooldown;

        // A caption in the top banner (its Watch button flies the camera to this sheep).
        DramaDirector.Report(DramaDirector.Moment.Alarm, transform, StoryText.Get("AnimalAlarmCall.warning", caption));
    }

    // A 3D source of its own, so AnimalAudio's rules for its source (muted, one call at a time) don't apply to it.
    AudioSource MakeSource()
    {
        var go = new GameObject("AlarmAudio");
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 1f;
        s.dopplerLevel = 0f;
        s.maxDistance = maxDistance;
        s.rolloffMode = AudioRolloffMode.Custom;
        s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.25f, 0.65f), new Keyframe(0.5f, 0.3f),
            new Keyframe(0.75f, 0.1f), new Keyframe(1f, 0f)));
        return s;
    }
}
