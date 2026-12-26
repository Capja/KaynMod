using RimWorld;
using Verse;

namespace KaynMod
{
    public class Worker_Teleport : KaynAbilityWorker
    {
        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            return target.Cell.Standable(caster.Map) && !target.Cell.Fogged(caster.Map);
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            IntVec3 origin = caster.Position;
            Map map = caster.Map;

            KaynVFX.SpawnShadowBurst(origin, map, 1.3f, 7, true, KaynVFX.ShadowIndigo);
            KaynVFX.PlaySound("Psycast_Skip_Entry", origin, map, "EnergyShield_Reset");

            caster.Position = target.Cell;
            caster.pather?.StopDead();
            caster.Notify_Teleported(true, true);
            caster.Drawer?.tweener?.ResetTweenedPosToRoot();

            KaynVFX.SpawnShadowBurst(target.Cell, map, 1.3f, 7, true, KaynVFX.ShadowCyan);
            KaynVFX.PlaySound("Psycast_Skip_Exit", target.Cell, map, "EnergyShield_Reset");
        }
    }
}
