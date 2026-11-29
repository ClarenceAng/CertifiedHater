using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Links a world object to the distraction it belongs to. The object calls CompleteOn() when done.</summary>
    public class DistractionToken : MonoBehaviour
    {
        DistractionManager manager;
        ActiveDistraction active;

        public static void Attach(GameObject go, DistractionManager manager, ActiveDistraction active)
        {
            var token = go.AddComponent<DistractionToken>();
            token.manager = manager;
            token.active = active;
        }

        /// <summary>Complete every distraction attached to this object (no-op if none).</summary>
        public static void CompleteOn(GameObject go)
        {
            if (go == null) return;
            foreach (var token in go.GetComponents<DistractionToken>())
            {
                if (token.manager != null && token.active != null) token.manager.Complete(token.active);
                Destroy(token);
            }
        }

        public static void Detach(GameObject go, ActiveDistraction active)
        {
            if (go == null) return;
            foreach (var token in go.GetComponents<DistractionToken>())
                if (token.active == active) Destroy(token);
        }
    }
}
