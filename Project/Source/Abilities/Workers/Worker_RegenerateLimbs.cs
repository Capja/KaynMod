using System.Linq;
using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_RegenerateLimbs : KaynAbilityWorker
    {
        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (target.Thing is Pawn targetPawn)
            {
                return targetPawn == caster || (targetPawn.Faction != null && targetPawn.Faction == caster.Faction);
            }
            return false;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn p) || p.health?.hediffSet == null) return;

            var missingParts = p.health.hediffSet.GetMissingPartsCommonAncestors().ToList();

            if (missingParts.Count == 0)
            {
                Messages.Message("Kayn_Regen_NoMissing".Translate(p.LabelShort), p, MessageTypeDefOf.NeutralEvent);
                return;
            }

            int count = missingParts.Count;
            foreach (var missing in missingParts)
            {
                p.health.RestorePart(missing.Part);
            }

            // === ARREGLO VISUAL: Fuerza al motor a redibujar cabeza, pelo, ojos y extremidades ===
            p.Drawer?.renderer?.SetAllGraphicsDirty();
            PortraitsCache.SetDirty(p);
            GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(p);

            KaynVFX.SpawnShadowBurst(p.Position, p.Map, 1.5f, 8, true, KaynVFX.ShadowGreen);
            KaynVFX.PlaySound("PsychicSootheGlobal", p.Position, p.Map);
            MoteMaker.ThrowText(p.DrawPos, p.Map, "Kayn_Regen_Mote".Translate(), UnityEngine.Color.green);
            Messages.Message("Kayn_Regen_Message".Translate(p.LabelShort, count), p, MessageTypeDefOf.PositiveEvent);
        }
    }
}
