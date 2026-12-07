using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaansLivingSkills
{
    public class StatPart_LivingSkills : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !pawn.RaceProps.Humanlike) return;
            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return;

            comp.GetStatContribution(parentStat, out float offset, out float factor);
            if (!Mathf.Approximately(offset, 0f)) val += offset;
            if (!Mathf.Approximately(factor, 1f)) val *= factor;
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing || !(req.Thing is Pawn pawn) || !pawn.RaceProps.Humanlike) return null;
            CompLivingSkills comp = pawn.GetComp<CompLivingSkills>();
            if (comp == null) return null;

            List<string> labels = new List<string>(2);
            comp.GetStatContribution(parentStat, out float offset, out float factor, labels);
            if (labels.Count == 0) return null;

            string src = "LS_StatSource".Translate(string.Join(", ", labels));
            string line = "";
            if (!Mathf.Approximately(offset, 0f))
            {
                string sign = offset > 0f ? "+" : "";
                line = $"{src}: {sign}{offset:F2}";
            }
            if (!Mathf.Approximately(factor, 1f))
            {
                string fStr = $"{src}: x{factor:P0}";
                line = string.IsNullOrEmpty(line) ? fStr : (line + "\n" + fStr);
            }
            return string.IsNullOrEmpty(line) ? null : line;
        }
    }
}
