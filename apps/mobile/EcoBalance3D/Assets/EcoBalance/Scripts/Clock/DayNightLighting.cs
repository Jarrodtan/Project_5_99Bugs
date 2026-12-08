using UnityEngine;

/// <summary>
/// Drives the directional light (and Unity Procedural Skybox sun disk) from <see cref="IClockProvider"/>.
/// Night tints the same disk cool so it reads as the moon. No custom sun/moon meshes.
/// Personal prototype — not Feature Plan / T04 until approved.
/// </summary>
public class DayNightLighting : MonoBehaviour
{
    [Tooltip("Clock hub for colours and intensity.")]
    [SerializeField]
    ClockConfig config;

    [Tooltip("Must implement IClockProvider (usually ClockService).")]
    [SerializeField]
    MonoBehaviour providerBehaviour;

    [Tooltip("Scene directional light to rotate and tint (drives the skybox sun disk).")]
    [SerializeField]
    Light directionalLight;

    IClockProvider _provider;

    void Awake()
    {
        _provider = providerBehaviour as IClockProvider;
        if (config != null)
            config.EnsureDefaults();
    }

    void LateUpdate()
    {
        if (config == null || _provider == null)
            return;

        var time = Mathf.Clamp01(_provider.TimeOfDay01);
        var sunAngle = (time - config.dialZeroTimeOfDay) * 360f;

        // One 0..1 "night" value (0 = day, 1 = night) that every part below uses. It follows the CLOCK:
        // through the evening it slowly moves to the night look, so by sunset it is already night lighting,
        // and after sunrise it slowly returns to day (holiday feedback: dusk should ease into night, not switch).
        _night = Mathf.MoveTowards(_night, NightFromClock(time * 24f), Time.unscaledDeltaTime / nightFadeSeconds);
        float n = Mathf.SmoothStep(0f, 1f, _night);

        if (directionalLight != null)
        {
            // Day light = the sun; night light = a moon half a circle round, shining down (the sun is under the
            // ground at night and lit nothing). The light swaps direction only at the dimmest middle of the fade.
            // By sunset the light is already the soft night light, so the swap from sun to moon is not visible.
            float lightAngle = _provider.IsDaytime ? sunAngle : sunAngle + 180f;
            directionalLight.transform.rotation = Quaternion.Euler(lightAngle, config.lightYawDegrees, 0f);

            var dayColour = config.sunColorOverDay.Evaluate(time);
            var colour = Color.Lerp(dayColour, Color.Lerp(dayColour, nightTint, 0.5f), n);
            float baseI = config.sunIntensityOverDay.Evaluate(time) * WeatherVisualController.SunScale;   // rain dims, heatwave brightens
            float dayI = baseI;
            float nightI = Mathf.Max(baseI * config.moonIntensity, nightMinimum);   // M3 feedback: night never pitch black
            float intensity = Mathf.Lerp(dayI, nightI, n);

            directionalLight.color = colour;
            directionalLight.intensity = intensity;
            _sunNow = intensity;
        }

        var ambient = config.ambientColorOverDay.Evaluate(time);
        // Dawn and dusk count as day but their ambient is a dark brown-blue, so shadowed slopes went black.
        // Keep a neutral minimum all day; at night blend towards the moon-blue minimum.
        var dayFloor = new Color(dayAmbient, dayAmbient, dayAmbient);
        var floor = Color.Lerp(dayFloor, nightTint * nightAmbient, n);
        ambient = new Color(Mathf.Max(ambient.r, floor.r), Mathf.Max(ambient.g, floor.g), Mathf.Max(ambient.b, floor.b), ambient.a);
        // Flat ambient also lights the shadow side, so sheep look pale blue at night instead of black.
        // (With Skybox/Gradient ambient mode Unity ignores ambientLight, which is why animals went dark.)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;

        NightGrade();
        FocusGlow();
    }

    // Night "focus glow": a soft moon-blue light above whatever is in the middle of the screen, so the
    // animals you are looking at stay clear at night (the way games light the area around the player).
    Light _glow;

    void FocusGlow()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (_glow == null)
        {
            _glow = new GameObject("NightFocusGlow").AddComponent<Light>();
            _glow.type = LightType.Point;
            _glow.shadows = LightShadows.None;   // cheap on phones
        }
        _glow.color = Color.Lerp(Color.white, nightTint, 0.4f);
        _glow.range = glowRange;
        // Full at night; a little in the day too, so an animal in a mountain shadow never looks black.
        _glow.intensity = glowIntensity * Mathf.Lerp(dayGlow, 1f, _night);
        _glow.enabled = _glow.intensity > 0.01f;
        if (!_glow.enabled) return;

        // Put it above the ground point in the centre of the screen; if the ray hits nothing, in front of the camera.
        var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 focus = Physics.Raycast(ray, out var hit, 2000f) ? hit.point : ray.origin + ray.direction * 40f;
        _glow.transform.position = focus + Vector3.up * glowHeight;
    }

    [Header("Night focus glow (centre of the screen)")]
    [SerializeField, Range(0f, 20f)] float glowIntensity = 6f;
    [SerializeField, Range(5f, 200f)] float glowRange = 70f;
    [SerializeField, Range(1f, 50f)] float glowHeight = 12f;
    [Tooltip("Share of the glow kept in the daytime (0 = night only). Lights animals standing in mountain shadow.")]
    [SerializeField, Range(0f, 1f)] float dayGlow = 0.3f;

    // Night "look" the way cosy games do it (Animal Crossing, Stardew): the screen turns blue and a bit
    // less colourful, but stays bright enough to see. Done on the camera's colour grading, because the
    // ACES filmic grade (RealisticLook) pushes dark scenes to black whatever the light says.
    UnityEngine.Rendering.Universal.ColorAdjustments _grade;
    float _dayExposure, _daySaturation, _night, _dim, _sunNow = 1f;

    [Tooltip("Daytime sun weaker than this (dawn, dusk, rain) gets extra exposure.")]
    [SerializeField, Range(0.1f, 2f)] float dimSunThreshold = 0.9f;
    [Tooltip("Most extra exposure on a dim day (at a very weak sun).")]
    [SerializeField, Range(0f, 2f)] float dimExposure = 1.0f;
    bool _gradeSearched;

    void NightGrade()
    {
        if (!_gradeSearched)
        {
            _gradeSearched = true;
            var vol = FindFirstObjectByType<UnityEngine.Rendering.Volume>();
            if (vol != null && vol.isGlobal && vol.profile.TryGet(out _grade))
            {
                _dayExposure = _grade.postExposure.overrideState ? _grade.postExposure.value : 0f;
                _daySaturation = _grade.saturation.overrideState ? _grade.saturation.value : 0f;
            }
        }
        if (_grade == null) return;

        // _night is faded in LateUpdate (nightFadeSeconds).
        // Daytime "dim" lift: dawn, dusk and rain clouds make the sun weak (rain = 55%), and the day looked
        // darker than the night. Below dimSunThreshold, raise exposure smoothly (no blue: it is still day).
        float dimTarget = Mathf.Clamp01((dimSunThreshold - _sunNow) / dimSunThreshold) * (1f - _night);   // the night lift takes over at dusk, no double boost
        _dim = Mathf.MoveTowards(_dim, dimTarget, Time.unscaledDeltaTime / 3f);
        _grade.postExposure.Override(_dayExposure + nightExposure * _night + dimExposure * _dim);
        _grade.saturation.Override(Mathf.Lerp(_daySaturation, -35f, _night));
        _grade.colorFilter.Override(Color.Lerp(Color.white, nightFilter, _night));
    }

    [Tooltip("Extra camera exposure at night (0 = none). Raise if night is too dark.")]
    [SerializeField, Range(0f, 2f)] float nightExposure = 1.1f;
    [Tooltip("Screen colour filter at night (moonlight blue).")]
    [SerializeField] Color nightFilter = new Color(0.70f, 0.80f, 1f);

    [Tooltip("Lowest ambient brightness at any time of day, so shadows and dawn/dusk never go black.")]
    [SerializeField, Range(0f, 1f)] float dayAmbient = 0.4f;

    [Tooltip("Game hours before sunset that the evening starts moving to the night look.")]
    [SerializeField, Range(0f, 6f)] float duskHours = 2.5f;
    [Tooltip("Game hours after sunrise that the morning takes to return to the day look.")]
    [SerializeField, Range(0f, 6f)] float dawnHours = 1.5f;
    [Tooltip("Real seconds to catch up if the clock jumps (e.g. a loaded save). Normal play follows the clock.")]
    [SerializeField, Range(0.1f, 10f)] float nightFadeSeconds = 1f;

    /// <summary>0 in the day, 1 at night; eases up during the last duskHours before sunset and down during the first dawnHours after sunrise.</summary>
    float NightFromClock(float hour)
    {
        float rise = config.sunriseHour, set = config.sunsetHour;
        if (hour < rise || hour >= set) return 1f;
        if (dawnHours > 0f && hour < rise + dawnHours) return 1f - (hour - rise) / dawnHours;
        if (duskHours > 0f && hour > set - duskHours) return (hour - (set - duskHours)) / duskHours;
        return 0f;
    }

    [Header("Night (M3 feedback: too dark)")]
    [Tooltip("Moonlight colour at night.")]
    [SerializeField] Color nightTint = new Color(0.62f, 0.72f, 0.95f);
    [Tooltip("Lowest moonlight intensity at night (0 = pitch black).")]
    [SerializeField, Range(0f, 1f)] float nightMinimum = 0.6f;
    [Tooltip("Lowest ambient brightness at night, so shadow sides are not black.")]
    [SerializeField, Range(0f, 1f)] float nightAmbient = 0.85f;
}
