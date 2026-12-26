using System.Collections.Generic;
using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_HealWounds : KaynAbilityWorker
    {
        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            return target.Thing is Pawn;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn healTarget) || healTarget.health?.hediffSet == null) return;

            var injuries = new List<Hediff_Injury>();
            foreach (var h in healTarget.health.hediffSet.hediffs)
            {
                if (h is Hediff_Injury injury) injuries.Add(injury);
            }

            foreach (var injury in injuries)
            {
                healTarget.health.RemoveHediff(injury);
            }

            var bloodLoss = healTarget.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss);
            if (bloodLoss != null && bloodLoss.Severity > 0.05f)
            {
                bloodLoss.Severity = 0.05f;
            }

            KaynVFX.SpawnMist(healTarget.Position, healTarget.Map, KaynVFX.ShadowGreen, 6, 1.1f);
            KaynVFX.PlaySound("PsychicSootheGlobal", healTarget.Position, healTarget.Map);
            MoteMaker.ThrowText(healTarget.DrawPos, healTarget.Map, "Kayn_Heal_Mote".Translate(), UnityEngine.Color.green);
            Messages.Message("Kayn_Heal_Message".Translate(healTarget.LabelShort, injuries.Count), healTarget, MessageTypeDefOf.PositiveEvent);
        }
    }
}
