using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    public AudioMixer MainMixer;
    public AudioMixerSnapshot menu;
    public AudioMixerSnapshot simu;

    public AudioSource bgm;
    public AudioSource ambience;
    public AudioSource sfx;

    public void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Start()
    {
        AudioPrefs.Apply();   // saved Music / Sound Effects volumes on the BGM, ambience and click sources
        if (menu != null)
        {
            menu.TransitionTo(2.0f);
        }
    }

    public void SwitchToSimu()
    {
        if (simu != null)
        {
            simu.TransitionTo(2.0f);
        }
        if (ambience != null && !ambience.isPlaying)
        {
            ambience.Play();
        }
    }

    public void PlayUIClick(AudioClip click)
    {
        if (sfx != null && click != null)
        {
            sfx.PlayOneShot(click);
        }
    }

    public void Play3DSound(AudioSource source, AudioClip clip)
    {
        if (source != null && clip != null)
        {
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(clip);
        }
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
    // Holiday: sounds pause while the game is "not running". Before the run starts (Free setup, Guided intro):
    // sound effects and ambience pause, the mascot voice may still talk. On the Back (leave) screen: sound effects
    // AND the mascot voice pause. Music always keeps playing (the BGM source, a mixer group named Music/BGM, or a
    // source named Music...). Paused sounds resume where they stopped. SimHud calls MenuPause every frame.
    static readonly HashSet<AudioSource> paused = new HashSet<AudioSource>();
    static float nextScan;

    /// <summary>
    /// Holiday: "ducking", as in most games and apps. While the mascot voice is talking, music and sound effects
    /// fade down to <see cref="DuckLevel"/> of their volume so the line is easy to hear, and fade back up after.
    /// The player's own Music / Sounds sliders still apply on top. Called every frame from <see cref="MenuPause"/>.
    /// </summary>
    /// <remarks>Each source's own volume is remembered; if other code changes it (a slider), the new value is kept.</remarks>
    public static float DuckLevel = 0.35f;
    /// <summary>Seconds to fade down or back up.</summary>
    public static float DuckFadeSeconds = 0.4f;
    static float duck = 1f;
    static AudioSource[] duckSources;
    static float nextDuckScan;
    static readonly Dictionary<AudioSource, (float baseVol, float lastSet)> ducked = new Dictionary<AudioSource, (float, float)>();

    static void Duck()
    {
        var voice = Mascot.VoiceSource;
        float target = voice != null && voice.isPlaying ? DuckLevel : 1f;
        duck = Mathf.MoveTowards(duck, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, DuckFadeSeconds));
        if (duck >= 0.999f && ducked.Count == 0) return;
        // Holiday (lag): searching every AudioSource each frame while the mascot talks was costly; refresh twice a second.
        if (duckSources == null || Time.unscaledTime >= nextDuckScan)
        {
            nextDuckScan = Time.unscaledTime + 0.5f;
            duckSources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        }
        foreach (var src in duckSources)
        {
            if (src == null || src == voice) continue;
            if (!ducked.TryGetValue(src, out var v) || !Mathf.Approximately(src.volume, v.lastSet)) v = (src.volume, src.volume);   // new source, or its volume was changed elsewhere
            float set = v.baseVol * duck;
            src.volume = set;
            ducked[src] = (v.baseVol, set);
        }
        if (duck >= 0.999f) ducked.Clear();   // fully back up: stop tracking
    }

    /// <summary>Pauses / resumes sounds for the menu states (see the comment above) and runs the voice ducking.</summary>
    /// <param name="beforeStart">The run has not started yet (Free setup, Guided intro).</param>
    /// <param name="leaveOpen">The pause (Leave) screen is open.</param>
    public static void MenuPause(bool beforeStart, bool leaveOpen)
    {
        Duck();
        bool pauseVoice = leaveOpen;
        bool active = beforeStart || leaveOpen;
        if (!active)
        {
            if (paused.Count > 0) { foreach (var s in paused) if (s != null) s.UnPause(); paused.Clear(); }
            return;
        }
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.2f;
        var voice = Mascot.VoiceSource;
        foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
        {
            if (s == null || !s.isPlaying || IsMusic(s)) continue;
            if (s == voice && !pauseVoice) continue;
            s.Pause();
            paused.Add(s);
        }
        // Voice was allowed before Start but the Leave screen opened: pause it too (handled above on the next scan).
    }

    static bool IsMusic(AudioSource s)
    {
        var m = AudioManager.Instance;
        if (m != null && s == m.bgm) return true;
        if (s.name.StartsWith("Music")) return true;   // AmbientAudio's in-world music sources (Music_0, Music_1)
        var g = s.outputAudioMixerGroup;
        if (g == null) return false;
        string n = g.name.ToLowerInvariant();
        return n.Contains("music") || n.Contains("bgm");
    }
}
