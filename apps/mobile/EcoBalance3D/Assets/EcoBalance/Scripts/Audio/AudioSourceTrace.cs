using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dev tool, not for the final build. Put it on any object in the simulation scene, press Play, and every time an
/// AudioSource starts playing, the Console shows which object it is on, its clip, its volume and whether it is muted.
/// When you hear a sheep call, the last "[AUDIO TRACE]" or "[ALARM CALL]" line before it names the source.
/// Note: sounds played with PlayOneShot may not show up here (the alarm call logs itself instead).
/// </summary>
public class AudioSourceTrace : MonoBehaviour
{
    [Tooltip("Objects whose name contains one of these are not logged (the always-on loops).")]
    public string[] ignore = { "River", "Music_", "BGM", "AudioManager", "MascotVoice", "UIClick", "Rain" };

    HashSet<AudioSource> playing = new HashSet<AudioSource>();
    float nextCheck;

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.1f;

        var now = new HashSet<AudioSource>();
        foreach (var s in FindObjectsByType<AudioSource>())
        {
            if (!s.isPlaying) continue;
            now.Add(s);
            if (playing.Contains(s) || Ignored(s.gameObject.name)) continue;

            Debug.Log($"[AUDIO TRACE] {Time.time:F1}s '{s.gameObject.name}' (root: {s.transform.root.name}) | clip: {(s.clip ? s.clip.name : "none")} | volume {s.volume:F2} | mute {s.mute}", s.gameObject);
        }
        playing = now;
    }

    bool Ignored(string objectName)
    {
        foreach (var part in ignore)
            if (!string.IsNullOrEmpty(part) && objectName.Contains(part)) return true;
        return false;
    }
}
