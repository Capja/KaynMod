using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaynMod
{
    public class Worker_ShadowScythe : KaynAbilityWorker
    {
        public const string ScytheDefName = "Kayn_ShadowScythe";

        public static bool HasAnyScytheEquipped(Pawn p)
        {
            if (p?.equipment?.AllEquipmentListForReading == null) return false;
            return p.equipment.AllEquipmentListForReading.Any(eq => eq?.def?.defName == ScytheDefName);
        }

        public static bool HasAnyScytheInInventory(Pawn p)
        {
            if (p?.inventory?.innerContainer == null) return false;
            return p.inventory.innerContainer.Any(t => t?.def?.defName == ScytheDefName);
        }

        public override bool CanTarget(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            return target.Thing == caster;
        }

        public override void Apply(KaynAbilityDef def, Pawn caster, LocalTargetInfo target)
        {
            if (!(target.Thing is Pawn p) || p.equipment == null) return;

            var scytheDef = ThingDef.Named(ScytheDefName);

            // 1. CASO DISIPAR: Buscar y destruir TODAS las guadañas equipadas (evita duplicados por Dual Wield / Simple Sidearms)
            var existingScythes = p.equipment.AllEquipmentListForReading
                .Where(eq => eq != null && eq.def == scytheDef)
                .ToList();

            if (existingScythes.Count > 0)
            {
                foreach (var existing in existingScythes)
                {
                    p.equipment.DestroyEquipment(existing);
                }

                KaynVFX.SpawnShadowBurst(p.Position, p.Map, 1.3f, 8, false, KaynVFX.ShadowIndigo);
                KaynVFX.PlaySound("EnergyShield_Reset", p.Position, p.Map);
                MoteMaker.ThrowText(p.DrawPos, p.Map, "Kayn_Scythe_DismissMote".Translate(), Color.gray);
                Messages.Message("Kayn_Scythe_Dismissed".Translate(p.LabelShort), p, MessageTypeDefOf.NeutralEvent);
                return;
            }

            // 2. Si tenía otra arma normal empuñada, la suelta al suelo
            ThingWithComps currentWeapon = p.equipment.Primary;
            if (currentWeapon != null)
            {
                p.equipment.TryDropEquipment(currentWeapon, out _, p.Position, false);
            }

            // 3. CASO MANIFESTAR: Crear y equipar exactamente una guadaña
            ThingWithComps scythe = (ThingWithComps)ThingMaker.MakeThing(scytheDef);
            p.equipment.AddEquipment(scythe);

            KaynVFX.SpawnShadowBurst(p.Position, p.Map, 1.6f, 10, true, KaynVFX.ShadowPurple);
            KaynVFX.PlaySound("Psycast_Skip_Exit", p.Position, p.Map, "EnergyShield_Reset");
            MoteMaker.ThrowText(p.DrawPos, p.Map, "Kayn_Scythe_SummonMote".Translate(), new Color(0.6f, 0.2f, 0.9f));
            Messages.Message("Kayn_Scythe_Summoned".Translate(p.LabelShort), p, MessageTypeDefOf.PositiveEvent);
        }
    }
}
