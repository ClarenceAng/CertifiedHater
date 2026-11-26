namespace CertifiedHater
{
    /// <summary>The monitor: sit down (if standing) and use the computer.</summary>
    public class ComputerInteractable : InteractableBase
    {
        public override string GetPrompt()
        {
            var inv = InventoryManager.Instance;
            if (inv != null && inv.HandsFull) return "Use computer (hands full - E on a bin, or Q to put it back)";
            return "Use computer";
        }

        public override bool CanInteract()
        {
            var p = PlayerController.Instance;
            var inv = InventoryManager.Instance;
            if (p == null || (inv != null && (inv.HandsFull || inv.IsBusy))) return false;
            return p.IsFreeRoam || p.IsSeated;
        }

        protected override void OnInteract()
        {
            AudioManager.Play(SfxId.ComputerOpen);
            PlayerController.Instance.EnterComputer();
        }
    }
}
