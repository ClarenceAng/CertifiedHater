namespace CertifiedHater
{
    /// <summary>The gaming chair: sit down at the desk.</summary>
    public class ChairInteractable : InteractableBase
    {
        public override string GetPrompt()
        {
            var p = PlayerController.Instance;
            if (p == null || !p.IsFreeRoam) return null;
            return "Sit down";
        }

        public override bool CanInteract() => PlayerController.Instance != null && PlayerController.Instance.CanSit;

        protected override void OnInteract() => PlayerController.Instance.SitDown(false);
    }
}
