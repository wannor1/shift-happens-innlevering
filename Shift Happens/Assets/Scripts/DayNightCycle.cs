using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public class DayNightCycle : MonoBehaviour
{
    [Header("Clock")]
    [SerializeField, Range(0f, 23.99f)] private float startHour = 8f;
    [SerializeField, Min(0.1f)] private float dayLengthInMinutes = 20f;
    [SerializeField] private bool timeRunning = true;

    [Header("Sun and fill light")]
    [SerializeField] private Light sun;
    [SerializeField] private Light fillLight;
    [SerializeField] private float sunDirection = -30f;
    [SerializeField, Min(0f)] private float sunIntensity = 1.2f;
    [SerializeField, Min(0f)] private float dayFillIntensity = 0.35f;
    [SerializeField, Min(0f)] private float nightFillIntensity = 0.06f;
    [SerializeField] private Color daylightColor = new Color(1f, 0.95f, 0.86f);
    [SerializeField] private Color sunsetColor = new Color(1f, 0.48f, 0.22f);
    [SerializeField] private Color nightColor = new Color(0.35f, 0.45f, 0.7f);

    [Header("Environment")]
    [SerializeField] private Color dayAmbientColor = new Color(0.65f, 0.72f, 0.8f);
    [SerializeField] private Color nightAmbientColor = new Color(0.055f, 0.075f, 0.12f);
    [SerializeField, Min(0f)] private float daySkyExposure = 1.1f;
    [SerializeField, Min(0f)] private float nightSkyExposure = 0.08f;

    private GameClock clock;
    private Material originalSkybox;
    private Material runtimeSkybox;
    private Light originalSun;
    private LightState originalSunState;
    private LightState originalFillState;
    private AmbientMode originalAmbientMode;
    private Color originalAmbientSky;
    private Color originalAmbientEquator;
    private Color originalAmbientGround;
    private float originalReflectionIntensity;
    private bool lightingCaptured;

    public double Hour => clock != null ? clock.Hour : startHour;
    public int DayNumber => clock != null ? clock.DayNumber : 1;
    public int MinuteOfDay => clock != null ? clock.MinuteOfDay : (int)(startHour * 60f);
    public bool IsNight => Hour < 6d || Hour >= 18d;

    public void RestoreTime(int day, double hour)
    {
        clock.Restore(day, hour);
        ApplyLighting();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void SetTestTime(double hour)
    {
        if (clock == null) return;
        clock.SetHour(hour);
        ApplyLighting();
    }
#endif

    private void OnEnable()
    {
        if (sun == null || sun.type != LightType.Directional)
        {
            Debug.LogError("DayNightCycle mangler et retningslys som sol.", this);
            enabled = false;
            return;
        }

        // Beholder tiden ved av/på, men starter en ny spilløkt ved startHour.
        if (clock == null)
        {
            clock = new GameClock(startHour);
        }

        CaptureLighting();
        ApplyLighting();
    }

    private void Update()
    {
        // Følger spillets tidsfart, slik at en framtidig pause også stopper døgnet.
        if (timeRunning)
        {
            clock.Advance(Time.deltaTime, Mathf.Max(0.1f, dayLengthInMinutes));
        }

        ApplyLighting();
    }

    private void CaptureLighting()
    {
        // Tar vare på scenelyset før spilløkten gjør midlertidige endringer.
        originalSun = RenderSettings.sun;
        originalSunState = new LightState(sun);
        originalFillState = new LightState(fillLight);
        originalAmbientMode = RenderSettings.ambientMode;
        originalAmbientSky = RenderSettings.ambientSkyColor;
        originalAmbientEquator = RenderSettings.ambientEquatorColor;
        originalAmbientGround = RenderSettings.ambientGroundColor;
        originalReflectionIntensity = RenderSettings.reflectionIntensity;
        originalSkybox = RenderSettings.skybox;
        lightingCaptured = true;

        // En egen materialkopi lar himmelen endres uten å endre skybox-ressursen.
        if (originalSkybox != null)
        {
            runtimeSkybox = new Material(originalSkybox);
            runtimeSkybox.name = "Day Night Sky (Runtime)";
            runtimeSkybox.hideFlags = HideFlags.DontSave;
            RenderSettings.skybox = runtimeSkybox;
        }

        sun.useColorTemperature = false;
        if (fillLight != null)
        {
            fillLight.useColorTemperature = false;
        }

        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
    }

    private void ApplyLighting()
    {
        // Solen står opp klokken 06, er høyest klokken 12 og går ned klokken 18.
        float sunAngle = (float)(Hour / 24d * 360d) - 90f;
        sun.transform.rotation = Quaternion.Euler(sunAngle, sunDirection, 0f);
        float sunHeight = Vector3.Dot(-sun.transform.forward, Vector3.up);

        // Myke overganger gir skumring rundt horisonten og varmt lys ved solnedgang.
        float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.3f, sunHeight));
        float directLight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.4f, sunHeight));
        float sunWarmth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.65f, sunHeight));
        sun.intensity = sunIntensity * directLight;
        sun.color = Color.Lerp(sunsetColor, daylightColor, sunWarmth);

        // Svakt blått utfyllingslys gjør omgivelsene lesbare også om natten.
        if (fillLight != null)
        {
            fillLight.intensity = Mathf.Lerp(nightFillIntensity, dayFillIntensity, daylight);
            fillLight.color = Color.Lerp(nightColor, daylightColor, daylight);
        }

        Color ambient = Color.Lerp(nightAmbientColor, dayAmbientColor, daylight);
        RenderSettings.ambientSkyColor = ambient;
        RenderSettings.ambientEquatorColor = ambient * 0.8f;
        RenderSettings.ambientGroundColor = ambient * 0.45f;
        RenderSettings.reflectionIntensity = Mathf.Lerp(0.08f, 1f, daylight);

        // Den eksisterende procedural-skyboxen følger solretningen og får lavere eksponering om natten.
        if (runtimeSkybox != null && runtimeSkybox.HasProperty("_Exposure"))
        {
            runtimeSkybox.SetFloat("_Exposure", Mathf.Lerp(nightSkyExposure, daySkyExposure, daylight));
        }
    }

    private void OnDisable()
    {
        if (!lightingCaptured)
        {
            return;
        }

        // Gjenoppretter scenens lys når syklusen eller spilløkten avsluttes.
        originalSunState.Restore();
        originalFillState.Restore();
        RenderSettings.sun = originalSun;
        RenderSettings.ambientMode = originalAmbientMode;
        RenderSettings.ambientSkyColor = originalAmbientSky;
        RenderSettings.ambientEquatorColor = originalAmbientEquator;
        RenderSettings.ambientGroundColor = originalAmbientGround;
        RenderSettings.reflectionIntensity = originalReflectionIntensity;
        RenderSettings.skybox = originalSkybox;
        if (runtimeSkybox != null)
        {
            Destroy(runtimeSkybox);
        }

        lightingCaptured = false;
    }

    private struct LightState
    {
        private readonly Light light;
        private readonly Quaternion rotation;
        private readonly Color color;
        private readonly float intensity;
        private readonly bool useColorTemperature;

        public LightState(Light source)
        {
            light = source;
            rotation = source != null ? source.transform.rotation : Quaternion.identity;
            color = source != null ? source.color : Color.white;
            intensity = source != null ? source.intensity : 0f;
            useColorTemperature = source != null && source.useColorTemperature;
        }

        public void Restore()
        {
            if (light == null)
            {
                return;
            }

            light.transform.rotation = rotation;
            light.color = color;
            light.intensity = intensity;
            light.useColorTemperature = useColorTemperature;
        }
    }
}
