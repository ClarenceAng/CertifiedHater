namespace CertifiedHater
{
    /// <summary>The bed: go to sleep and end the day early.</summary>
    public class BedInteractable : InteractableBase
    {
        public override string GetPrompt() => "Sleep (end the day)";

        protected override void OnInteract()
        {
            if (GameManager.Instance != null) GameManager.Instance.RequestSleep();
        }
    }
}
