using RimWorld;
using Verse;

namespace GymExpansion
{
    public class IngestionOutcomeDoer_GymSupplement : IngestionOutcomeDoer
    {
        public string supplementKind = "Protein";

        protected override void DoIngestionOutcomeSpecial(Pawn pawn, Thing ingested, int ingestedCount)
        {
            if (pawn == null) return;
            CompPhysique phys = pawn.GetComp<CompPhysique>();
            if (phys == null) return;

            for (int i = 0; i < ingestedCount; i++)
            {
                phys.ApplySupplementEffect(supplementKind);
            }
        }
    }
}
