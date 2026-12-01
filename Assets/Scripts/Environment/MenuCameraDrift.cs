using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Slow cinematic sway for the main menu camera.</summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [SerializeField] float yawAmplitude = 6f;
        [SerializeField] float pitchAmplitude = 2f;
        [SerializeField] float speed = 0.12f;

        Quaternion baseRotation;
        Vector3 basePosition;

        void Awake()
        {
            baseRotation = transform.rotation;
            basePosition = transform.position;
        }

        void Update()
        {
            float t = Time.unscaledTime * speed;
            transform.rotation = baseRotation * Quaternion.Euler(Mathf.Sin(t * 0.7f) * pitchAmplitude, Mathf.Sin(t) * yawAmplitude, 0f);
            transform.position = basePosition + new Vector3(Mathf.Sin(t * 0.5f) * 0.15f, Mathf.Sin(t * 0.9f) * 0.04f, 0f);
        }
    }
}
