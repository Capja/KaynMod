using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_Cataclysm : KaynAbilityWorker
    {
        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            float radius = def.explosionRadius > 0f ? def.explosionRadius : 4.9f;
            KaynVFX.SpawnShadowBurst(target.Cell, caster.Map, radius * 0.55f, 14, true, KaynVFX.ShadowPurple);
            GenExplosion.DoExplosion(target.Cell, caster.Map, radius, DamageDefOf.Bomb, caster);
        }
    }
}
