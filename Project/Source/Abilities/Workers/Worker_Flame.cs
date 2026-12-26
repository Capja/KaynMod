using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_Flame : KaynAbilityWorker
    {
        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            KaynVFX.SpawnShadowBurst(target.Cell, caster.Map, 0.9f, 5, false, KaynVFX.ShadowMagenta);
            KaynVFX.PlaySound("Interact_Ignite", target.Cell, caster.Map);
            FireUtility.TryStartFireIn(target.Cell, caster.Map, 0.2f, caster);
        }
    }
}
