using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Triggered when the small bin fills up. Completes when the bin is emptied into the big bin.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Distractions/Empty Bin Distraction", fileName = "Distraction_EmptyBin")]
    public class EmptyBinDistraction : DistractionEventDefinition
    {
        public override bool CanStart(DistractionContext context) => context.trashBin != null && context.trashBin.IsFull;

        public override bool Begin(DistractionContext context, ActiveDistraction active)
        {
            if (context.trashBin == null) return false;
            DistractionToken.Attach(context.trashBin.gameObject, context.manager, active);
            active.target = context.trashBin.gameObject;
            return true;
        }
    }
}
