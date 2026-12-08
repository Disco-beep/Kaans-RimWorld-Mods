using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PullUpAChair
{
    public class CompProperties_ChairLock : CompProperties
    {
        public CompProperties_ChairLock()
        {
            compClass = typeof(CompChairLock);
        }
    }

    [StaticConstructorOnStartup]
    public static class PullChairTextures
    {
        public static readonly Texture2D LockChairIcon =
            ContentFinder<Texture2D>.Get("UI/PullUpAChair/Icon_LockChair", reportFailure: false) ?? BaseContent.BadTex;
    }

    public class CompChairLock : ThingComp
    {
        public bool locked;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref locked, "puc_locked", false);
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction != null && parent.Faction != Faction.OfPlayer) yield break;

            yield return new Command_Toggle
            {
                defaultLabel = "PUC_LockChairLabel".Translate(),
                defaultDesc = "PUC_LockChairDesc".Translate(),
                icon = PullChairTextures.LockChairIcon,
                isActive = () => locked,
                toggleAction = () => locked = !locked
            };
        }

        public override string CompInspectStringExtra()
        {
            return locked ? "PUC_ChairLockedInspect".Translate().ToString() : null;
        }
    }
}
