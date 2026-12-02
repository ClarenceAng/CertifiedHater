using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Looping world sound (computer fan, rain outside) that respects the SFX volume setting.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbientLoop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float baseVolume = 0.3f;
        [Tooltip("Optional: scales volume over the day (x = normalized time 0..1).")]
        [SerializeField] AnimationCurve volumeOverDay = AnimationCurve.Constant(0f, 1f, 1f);

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = true;
            if (!source.isPlaying && source.clip != null) source.Play();
        }

        void Update()
        {
            float t = TimeManager.Instance != null ? TimeManager.Instance.Normalized : 1f;
            source.volume = baseVolume * GameSettings.SfxVolume * volumeOverDay.Evaluate(t);
        }
    }
}
