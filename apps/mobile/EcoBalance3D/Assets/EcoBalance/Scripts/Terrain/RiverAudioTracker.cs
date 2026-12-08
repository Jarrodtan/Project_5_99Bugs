using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Put this on an EMPTY GameObject (not the camera) that also has an AudioSource with your river clip.
/// The object slides along the river to the point nearest the AudioListener, so the sound gets
/// louder as you approach the water and fades to silence as you move away.
/// <summary>
/// River sound: slides an AudioSource along the river to the point nearest the listener, so it gets louder near water.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class RiverAudioTracker : MonoBehaviour
{
    [Header("Find the river")]
    public string waterNameContains = "Water Patch";
    public int samplePointsPerPatch = 80;      // how many points of each patch mesh to track

    [Header("3D sound")]
    public float minDistance = 2f;             // full volume inside this distance
    public float maxDistance = 40f;            // silent beyond this distance
    [Range(0f, 1f)] public float volume = 1f;
    public float followSpeed = 80f;            // how fast the sound slides along the river (units/sec)

    [Header("Debug")]
    public bool debugLog = true;               // turn off once it works

    AudioSource source;
    Transform listener;
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Renderer> fallbackRenderers = new List<Renderer>();
    Vector3 target;
    bool hasTarget;
    float nextDebugTime;
    float lastVolume = -1f, nextVolumeCheck;
    static readonly Unity.Profiling.ProfilerMarker VolumeMarker = new Unity.Profiling.ProfilerMarker("River.Volume");
    static readonly Unity.Profiling.ProfilerMarker MoveMarker = new Unity.Profiling.ProfilerMarker("River.Move");

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;              // fully 3D
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;   // reaches true silence at maxDistance
        source.minDistance = minDistance;
        source.maxDistance = maxDistance;
        source.volume = volume;
        source.mute = false;
    }

    void Start()
    {
        if (source.clip == null)
            Debug.LogWarning("[RIVER AUDIO] The AudioSource has no clip assigned.", this);

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // 1. Wait for an AudioListener (normally on the Main Camera)
        while (listener == null)
        {
            AudioListener l = FindAnyObjectByType<AudioListener>();
            if (l != null) listener = l.transform;
            else yield return new WaitForSeconds(0.5f);
        }

        // 2. The river is spawned by script, so keep looking until the patches exist
        while (points.Count == 0 && fallbackRenderers.Count == 0)
        {
            FindWater();
            if (points.Count == 0 && fallbackRenderers.Count == 0)
                yield return new WaitForSeconds(2f);
        }

        if (debugLog)
            Debug.Log($"[RIVER AUDIO] Found water: {points.Count} sample points (+{fallbackRenderers.Count} unreadable patches). Listener is on '{listener.name}'.");

        if (source.clip != null && !source.isPlaying)
            source.Play();

        // 3. Keep the sound on the nearest river point
        float refindAt = Time.unscaledTime + 10f;
        while (true)
        {
            // Water that appears later (lakes, side streams, online river data) joins in.
            if (Time.unscaledTime >= refindAt) { refindAt = Time.unscaledTime + 10f; FindWater(); }
            // The camera hands its AudioListener to an "ears" point on the ground: always use the enabled one.
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.isActiveAndEnabled) { listener = l.transform; break; }
            UpdateTarget();
            yield return new WaitForSeconds(0.2f);
        }
    }

    void Update()
    {
        // Holiday (frame spikes): setting AudioSource.volume every frame made Unity load the 6 MB river clip on the
        // main thread (SoundManager.LoadFMODSound, 300-470 ms freezes). Only touch it when the Sounds slider changed.
        // Still froze after that, so each step has its own Profiler marker: the next CULPRIT line names the slow one.
        using (VolumeMarker.Auto())
        {
            if (Time.unscaledTime >= nextVolumeCheck)
            {
                nextVolumeCheck = Time.unscaledTime + 0.5f;
                // Holiday (Free start): silent while the map loads and on the setup menu; only music plays there.
                float v = AudioPrefs.WorldSoundsMuted ? 0f : volume * AudioPrefs.Sounds;
                if (source != null && !Mathf.Approximately(v, lastVolume)) { source.volume = v; lastVolume = v; }
            }
        }
        using (MoveMarker.Auto())
        {
            if (hasTarget && (transform.position - target).sqrMagnitude > 0.01f)
                transform.position = Vector3.MoveTowards(transform.position, target, followSpeed * Time.deltaTime);
        }
    }

    void FindWater()
    {
        points.Clear();
        fallbackRenderers.Clear();

        // [AI-GENERATED] Claude Code (Claude Opus 5.5): M3 - every kind of water makes sound, not only the main river's
        // drinking spots: the traced river, its glacier side streams, lakes and painted streams. Points every ~4 units,
        // so there are no silent gaps along a long river.
        AddLine(HimalayaRiver.Path);
        foreach (var t in HimalayaRiver.Tributaries) AddLine(t);
        // Holiday (frame spikes): ran every 10 s and listed every Transform in the scene TWICE (thousands of grass
        // tufts and rocks). One pass now.
        foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            string n = t.name;
            if (n.StartsWith("Lake") || n.StartsWith("Stream") || n.StartsWith("Glacier stream"))
                foreach (var r in t.GetComponentsInChildren<Renderer>()) fallbackRenderers.Add(r);

            if (!n.Contains(waterNameContains)) continue;

            MeshFilter mf = t.GetComponent<MeshFilter>();
            Mesh m = mf != null ? mf.sharedMesh : null;

            if (m != null && m.isReadable && m.vertexCount > 0)
            {
                // Use the real mesh points (patch objects often sit at 0,0,0 with world-space vertices)
                Vector3[] v = m.vertices;
                int step = Mathf.Max(1, v.Length / Mathf.Max(1, samplePointsPerPatch));
                for (int i = 0; i < v.Length; i += step)
                    points.Add(t.TransformPoint(v[i]));
            }
            else
            {
                Renderer r = t.GetComponent<Renderer>();
                if (r != null) fallbackRenderers.Add(r);
                else points.Add(t.position);
            }
        }
    }

    void AddLine(List<Vector3> line)
    {
        if (line == null) return;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(line[i], line[i + 1]) / 4f));
            for (int k = 0; k < steps; k++) points.Add(Vector3.Lerp(line[i], line[i + 1], k / (float)steps));
        }
        if (line.Count > 0) points.Add(line[line.Count - 1]);
    }

    void UpdateTarget()
    {
        if (listener == null)
        {
            AudioListener l = FindAnyObjectByType<AudioListener>();
            if (l == null) return;
            listener = l.transform;
        }

        Vector3 p = listener.position;
        float bestSqr = float.MaxValue;
        Vector3 best = transform.position;

        for (int i = 0; i < points.Count; i++)
        {
            float d = (points[i] - p).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = points[i]; }
        }

        for (int i = 0; i < fallbackRenderers.Count; i++)
        {
            if (fallbackRenderers[i] == null) continue;
            Vector3 c = fallbackRenderers[i].bounds.ClosestPoint(p);
            float d = (c - p).sqrMagnitude;
            if (d < bestSqr) { bestSqr = d; best = c; }
        }

        if (bestSqr == float.MaxValue) return;

        target = best;
        hasTarget = true;

        if (debugLog && Time.time > nextDebugTime)
        {
            nextDebugTime = Time.time + 5f;
            Debug.Log($"[RIVER AUDIO] Nearest water is {Mathf.Sqrt(bestSqr):F1} units away (silent beyond {maxDistance}). Playing: {source.isPlaying}");
        }
    }
}
