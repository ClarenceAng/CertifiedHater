using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Drives the sun, ambient light, window sky colour and room lamps from the in-game clock:
    /// bright morning, warm afternoon, dim evening, dark night lit mostly by the monitor.
    /// </summary>
    public class DayNightController : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] Light sun;
        [SerializeField] Renderer[] skyRenderers = new Renderer[0];
        [SerializeField] Renderer[] skylineRenderers = new Renderer[0];
        [SerializeField] Light ceilingLight;
        [SerializeField] Light deskLamp;
        [SerializeField] Light monitorLight;
        [SerializeField] Renderer[] lampBulbRenderers = new Renderer[0];
        [SerializeField] Material bulbMaterial;
        [Tooltip("Preview time (0 = 8 AM, 1 = midnight) used when no TimeManager exists, e.g. in the main menu.")]
        [SerializeField, Range(0f, 1f)] float previewTime = 0.9f;

        [SerializeField] Gradient sunColor = MakeGradient(
            (0f, new Color(1f, 0.93f, 0.82f)), (0.25f, new Color(1f, 0.98f, 0.94f)), (0.5f, new Color(1f, 0.86f, 0.65f)),
            (0.64f, new Color(1f, 0.55f, 0.3f)), (0.72f, new Color(0.8f, 0.35f, 0.35f)), (1f, new Color(0.3f, 0.35f, 0.6f)));
        [SerializeField] AnimationCurve sunIntensity = new AnimationCurve(
            new Keyframe(0f, 1.5f), new Keyframe(0.3f, 1.8f), new Keyframe(0.55f, 1.3f), new Keyframe(0.66f, 0.6f), new Keyframe(0.72f, 0f), new Keyframe(1f, 0f));
        [SerializeField] Gradient ambientColor = MakeGradient(
            (0f, new Color(0.56f, 0.58f, 0.64f)), (0.3f, new Color(0.6f, 0.6f, 0.62f)), (0.55f, new Color(0.55f, 0.47f, 0.42f)),
            (0.68f, new Color(0.3f, 0.24f, 0.3f)), (0.78f, new Color(0.1f, 0.09f, 0.16f)), (1f, new Color(0.05f, 0.05f, 0.1f)));
        [SerializeField] Gradient skyColor = MakeGradient(
            (0f, new Color(0.62f, 0.82f, 1f)), (0.3f, new Color(0.45f, 0.7f, 1f)), (0.55f, new Color(0.95f, 0.75f, 0.5f)),
            (0.65f, new Color(1f, 0.45f, 0.35f)), (0.72f, new Color(0.45f, 0.2f, 0.45f)), (0.8f, new Color(0.07f, 0.07f, 0.2f)), (1f, new Color(0.02f, 0.02f, 0.07f)));
        [SerializeField] Gradient skylineTint = MakeGradient(
            (0f, new Color(0.55f, 0.6f, 0.7f)), (0.5f, new Color(0.6f, 0.5f, 0.45f)), (0.68f, new Color(0.35f, 0.25f, 0.35f)),
            (0.8f, new Color(0.9f, 0.85f, 0.6f)), (1f, new Color(1f, 0.9f, 0.6f)));
        [SerializeField] AnimationCurve ceilingLightCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.58f, 0f), new Keyframe(0.65f, 1f), new Keyframe(0.86f, 1f), new Keyframe(0.9f, 0f), new Keyframe(1f, 0f));
        [SerializeField] AnimationCurve deskLampCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.55f, 0f), new Keyframe(0.62f, 1f), new Keyframe(1f, 1f));
        [SerializeField] AnimationCurve monitorCurve = new AnimationCurve(
            new Keyframe(0f, 0.6f), new Keyframe(0.6f, 0.8f), new Keyframe(0.85f, 1.4f), new Keyframe(1f, 1.6f));

        float ceilingBase = 1f, deskBase = 1f, monitorBase = 1f;
        MaterialPropertyBlock block;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (ceilingLight != null) ceilingBase = ceilingLight.intensity;
            if (deskLamp != null) deskBase = deskLamp.intensity;
            if (monitorLight != null) monitorBase = monitorLight.intensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            Apply(CurrentTime());
        }

        float CurrentTime() => TimeManager.Instance != null ? TimeManager.Instance.Normalized : previewTime;

        void LateUpdate()
        {
            Apply(CurrentTime());
        }

        void Apply(float t)
        {
            float hour = 8f + 16f * t;
            if (sun != null)
            {
                // Sun arc from ~6 AM (east) to ~7:30 PM (west)
                float dayT = Mathf.InverseLerp(6f, 19.5f, hour);
                float elevation = Mathf.Sin(dayT * Mathf.PI) * 55f + 4f;
                float azimuth = Mathf.Lerp(70f, 290f, dayT);
                sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);
                sun.color = sunColor.Evaluate(t);
                sun.intensity = sunIntensity.Evaluate(t);
                sun.enabled = sun.intensity > 0.01f;
            }

            RenderSettings.ambientLight = ambientColor.Evaluate(t);
            SetColor(skyRenderers, skyColor.Evaluate(t));
            SetColor(skylineRenderers, skylineTint.Evaluate(t));

            float ceiling = ceilingLightCurve.Evaluate(t);
            if (ceilingLight != null)
            {
                ceilingLight.intensity = ceilingBase * ceiling;
                ceilingLight.enabled = ceiling > 0.01f;
            }
            float desk = deskLampCurve.Evaluate(t);
            if (deskLamp != null)
            {
                deskLamp.intensity = deskBase * desk;
                deskLamp.enabled = desk > 0.01f;
            }
            if (monitorLight != null) monitorLight.intensity = monitorBase * monitorCurve.Evaluate(t);

            float bulb = Mathf.Max(ceiling, desk);
            SetBulbColor(Color.Lerp(new Color(0.8f, 0.78f, 0.7f), new Color(2.5f, 2.2f, 1.6f), bulb));
        }

        /// <summary>Only tint the material slots that use the bulb material (lamps also have metal parts).</summary>
        void SetBulbColor(Color c)
        {
            if (lampBulbRenderers == null || bulbMaterial == null) return;
            foreach (var r in lampBulbRenderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != bulbMaterial) continue;
                    r.GetPropertyBlock(block, i);
                    block.SetColor(BaseColorId, c);
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        void SetColor(Renderer[] renderers, Color c)
        {
            if (renderers == null) return;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                r.SetPropertyBlock(block);
            }
        }

        static Gradient MakeGradient(params (float time, Color color)[] keys)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++) ck[i] = new GradientColorKey(keys[i].color, keys[i].time);
            g.SetKeys(ck, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }
}
