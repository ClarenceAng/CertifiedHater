using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Joke interactables (window, posters, door) that just pop a funny notification.</summary>
    public class FlavorInteractable : InteractableBase
    {
        [SerializeField] string notificationTitle = "HMM";
        [SerializeField, TextArea] string[] messages = new string[0];
        [SerializeField] int reputationReward;
        [SerializeField] float cooldown = 4f;

        int index;
        float lastUse = -100f;

        public override bool CanInteract() => Time.time - lastUse >= cooldown;

        protected override void OnInteract()
        {
            lastUse = Time.time;
            if (messages == null || messages.Length == 0) return;
            NotificationManager.Show(notificationTitle, messages[index % messages.Length], NotificationType.Info);
            index++;
            if (reputationReward != 0 && ScoreManager.Instance != null) ScoreManager.Instance.ChangeReputation(reputationReward);
        }
    }
}
