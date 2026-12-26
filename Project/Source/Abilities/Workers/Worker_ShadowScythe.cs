using RimWorld;
using UnityEngine;
using Verse;

namespace KaynMod
{
    public class Worker_ShadowScythe : KaynAbilityWorker
    {
        public const string ScytheDefName = "Kayn_ShadowScythe";

        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            // Solo se puede invocar en uno mismo
            return target.Thing == caster;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn p) || p.equipment == null) return;

            var scytheDef = ThingDef.Named(ScytheDefName);
            ThingWithComps currentWeapon = p.equipment.Primary;

            // 1. CASO DISIPAR: Si ya tiene la guadaña en la mano, SE DISUELVE
            if (currentWeapon != null && currentWeapon.def == scytheDef)
            {
                p.equipment.DestroyEquipment(currentWeapon);

                KaynVFX.SpawnShadowBurst(p.Position, p.Map, 1.3f, 8, false, KaynVFX.ShadowIndigo);
                KaynVFX.PlaySound("EnergyShield_Reset", p.Position, p.Map);
                MoteMaker.ThrowText(p.DrawPos, p.Map, "Kayn_Scythe_DismissMote".Translate(), Color.gray);
                Messages.Message("Kayn_Scythe_Dismissed".Translate(p.LabelShort), p, MessageTypeDefOf.NeutralEvent);
                return;
            }

            // 2. Si tenía otra arma normal empuñada, la suelta al suelo
            if (currentWeapon != null)
            {
                p.equipment.TryDropEquipment(currentWeapon, out _, p.Position, false);
            }

            // 3. CASO MANIFESTAR: Crear y equipar la guadaña
            ThingWithComps scythe = (ThingWithComps)ThingMaker.MakeThing(scytheDef);
            p.equipment.AddEquipment(scythe);

            KaynVFX.SpawnShadowBurst(p.Position, p.Map, 1.6f, 10, true, KaynVFX.ShadowPurple);
            KaynVFX.PlaySound("Psycast_Skip_Exit", p.Position, p.Map, "EnergyShield_Reset");
            MoteMaker.ThrowText(p.DrawPos, p.Map, "Kayn_Scythe_SummonMote".Translate(), new Color(0.6f, 0.2f, 0.9f));
            Messages.Message("Kayn_Scythe_Summoned".Translate(p.LabelShort), p, MessageTypeDefOf.PositiveEvent);
        }
    }
}
