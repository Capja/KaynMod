using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_ToggleInvisibility : KaynAbilityWorker
    {
        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (target.Thing is Pawn p)
            {
                if (p == caster) return true;
                return p.Faction != null && p.Faction == caster.Faction;
            }
            return false;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn targetPawn)) return;

            var invisDef = HediffDef.Named("Kayn_Invisibility");
            Hediff current = targetPawn.health.hediffSet.GetFirstHediffOfDef(invisDef);

            if (current != null)
            {
                targetPawn.health.RemoveHediff(current);
                KaynVFX.SpawnMist(targetPawn.Position, targetPawn.Map, KaynVFX.ShadowIndigo, 5, 1.0f);
                MoteMaker.ThrowText(targetPawn.DrawPos, targetPawn.Map, "Kayn_Invis_OffMote".Translate(), UnityEngine.Color.gray);
                Messages.Message("Kayn_Invis_OffMessage".Translate(targetPawn.LabelShort), targetPawn, MessageTypeDefOf.NeutralEvent);
            }
            else
            {
                targetPawn.health.AddHediff(invisDef);
                KaynVFX.SpawnMist(targetPawn.Position, targetPawn.Map, KaynVFX.ShadowCyan, 6, 1.1f);
                MoteMaker.ThrowText(targetPawn.DrawPos, targetPawn.Map, "Kayn_Invis_OnMote".Translate(), UnityEngine.Color.cyan);
                Messages.Message("Kayn_Invis_OnMessage".Translate(targetPawn.LabelShort), targetPawn, MessageTypeDefOf.PositiveEvent);
            }
        }
    }
}
