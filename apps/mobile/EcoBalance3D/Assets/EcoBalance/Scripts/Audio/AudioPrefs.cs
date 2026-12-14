using UnityEngine;

/// <summary>
/// Three saved volumes (0-1) from the Sound box: Music (BGM), Voice (mascot VO) and Sounds (animals,
/// river, ambience, buttons). The master volume stays at 1; each source uses its own slider.
/// </summary>
public static class AudioPrefs
{
    const string MusicKey = "EcoBalance.Volume.Music", VoiceKey = "EcoBalance.Volume.Voice", SoundsKey = "EcoBalance.Volume.Sounds";
    const string OldKey = "EcoBalance.Volume";   // the one slider before M3: used as the start value for all three

    static float Get(string key) => PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat(OldKey, 1f));

    // Holiday (frame spikes): River and Ambient audio read these every frame, and each read went to PlayerPrefs
    // (the Windows registry), which now and then stalled the game for 300-500 ms. Read once, then kept in memory;
    // a slider change still saves to PlayerPrefs.
    static float music = -1f, voice = -1f, sounds = -1f;
    public static float Music { get => music >= 0f ? music : music = Get(MusicKey); set { music = value; PlayerPrefs.SetFloat(MusicKey, value); Apply(); } }
    public static float Voice { get => voice >= 0f ? voice : voice = Get(VoiceKey); set { voice = value; PlayerPrefs.SetFloat(VoiceKey, value); Apply(); } }
    public static float Sounds { get => sounds >= 0f ? sounds : sounds = Get(SoundsKey); set { sounds = value; PlayerPrefs.SetFloat(SoundsKey, value); Apply(); } }

    /// <summary>Holiday (Free start): while the map loads and the Free setup menu is open, only the music plays.
    /// The world's own sounds (river, animal calls, rain, ambience) wait until Start.</summary>
    public static bool WorldSoundsMuted => ConfigurationScreen.Open || LoadingOverlay.Active;

    // M3 feedback "SFX too loud": quieter mix under the player's sliders (1 = the audio team's original level).
    const float SfxMix = 0.6f, AmbienceMix = 0.8f;

    static AudioManager baseFor;
    static float baseBgm = 1f, baseAmb = 1f, baseSfx = 1f;

    /// <summary>Pushes the volumes to the sources that keep playing (music, ambience, UI clicks, mascot).</summary>
    public static void Apply()
    {
        AudioListener.volume = 1f;
        var am = AudioManager.Instance;
        if (am != null)
        {
            if (baseFor != am)   // remember the audio team's own mix once, then scale it
            {
                baseFor = am;
                baseBgm = am.bgm != null ? am.bgm.volume : 1f;
                baseAmb = am.ambience != null ? am.ambience.volume : 1f;
                baseSfx = am.sfx != null ? am.sfx.volume : 1f;
            }
            if (am.bgm != null) am.bgm.volume = baseBgm * Music;
            if (am.ambience != null) am.ambience.volume = baseAmb * Sounds * AmbienceMix;
            if (am.sfx != null) am.sfx.volume = baseSfx * Sounds * SfxMix;
        }
        Mascot.ApplyVoiceVolume();
    }
}
