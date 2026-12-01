using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Constant rotation (ceiling fan, figurine turntable).</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] Vector3 degreesPerSecond = new Vector3(0f, 120f, 0f);

        void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
