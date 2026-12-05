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

        if (directionalLight != null)
        {
            directionalLight.transform.rotation = Quaternion.Euler(sunAngle, config.lightYawDegrees, 0f);
            var colour = config.sunColorOverDay.Evaluate(time);
            var intensity = config.sunIntensityOverDay.Evaluate(time);
            if (!_provider.IsDaytime)
            {
                intensity *= config.moonIntensity;
                // M3 feedback "night too dark": cool moonlight that never drops below nightMinimum.
                colour = Color.Lerp(colour, nightTint, 0.5f);
                intensity = Mathf.Max(intensity, nightMinimum);
            }

            directionalLight.color = colour;
            directionalLight.intensity = intensity * WeatherVisualController.SunScale;   // dimmer under rain clouds, brighter in a heatwave
        }

        var ambient = config.ambientColorOverDay.Evaluate(time);
        if (!_provider.IsDaytime)
        {
            // Lift night ambient so animals and grass stay readable on a phone screen.
            var floor = nightTint * nightAmbient;
            ambient = new Color(Mathf.Max(ambient.r, floor.r), Mathf.Max(ambient.g, floor.g), Mathf.Max(ambient.b, floor.b), ambient.a);
        }
        // Flat ambient also lights the shadow side, so sheep look pale blue at night instead of black.
        // (With Skybox/Gradient ambient mode Unity ignores ambientLight, which is why animals went dark.)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
    }

    [Header("Night (M3 feedback: too dark)")]
    [Tooltip("Moonlight colour at night.")]
    [SerializeField] Color nightTint = new Color(0.62f, 0.72f, 0.95f);
    [Tooltip("Lowest moonlight intensity at night (0 = pitch black).")]
    [SerializeField, Range(0f, 1f)] float nightMinimum = 0.45f;
    [Tooltip("Lowest ambient brightness at night, so shadow sides are not black.")]
    [SerializeField, Range(0f, 1f)] float nightAmbient = 0.55f;
}
