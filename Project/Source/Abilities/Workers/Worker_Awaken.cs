using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_Awaken : KaynAbilityWorker
    {
        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            return target.Thing is Pawn p && p.RaceProps.Humanlike;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn targetPawn)) return;

            var hediffDef = HediffDef.Named(CompKayn.AwakenedHediffDefName);
            if (!targetPawn.health.hediffSet.HasHediff(hediffDef))
            {
                targetPawn.health.AddHediff(hediffDef);
                KaynVFX.SpawnShadowBurst(targetPawn.Position, targetPawn.Map, 1.8f, 10, true, KaynVFX.ShadowPurple);
                KaynVFX.PlaySound("PsychicPulseGlobal", targetPawn.Position, targetPawn.Map);
                Messages.Message("Kayn_Awaken_Message".Translate(targetPawn.LabelShort), targetPawn, MessageTypeDefOf.PositiveEvent);
                MoteMaker.ThrowText(targetPawn.DrawPos, targetPawn.Map, "Kayn_Awaken_Mote".Translate(), UnityEngine.Color.magenta);
            }
        }
    }
}
