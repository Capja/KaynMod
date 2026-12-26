using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace KaynMod
{
    public class HediffCompProperties_KaynPsycastBattery : HediffCompProperties
    {
        public HediffCompProperties_KaynPsycastBattery()
        {
            compClass = typeof(HediffComp_KaynPsycastBattery);
        }
    }

    public class HediffComp_KaynPsycastBattery : HediffComp
    {
        // Campos privados verificados en RimWorld 1.6 y 1.7.
        // Escribirlos directamente evita disparar el postfix de Harmony de Vanilla Psycasts Expanded
        // en OffsetPsyfocusDirectly(), que otorgaba XP psiónica cada 30 ticks y provocaba decenas
        // de mensajes de subida de nivel.
        private static readonly FieldInfo CurrentPsyfocusField =
            typeof(Pawn_PsychicEntropyTracker).GetField("currentPsyfocus", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static readonly FieldInfo CurrentEntropyField =
            typeof(Pawn_PsychicEntropyTracker).GetField("currentEntropy", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private bool psylinkGranted;

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref psylinkGranted, "psylinkGranted", false);
        }

        public override void CompPostMake()
        {
            base.CompPostMake();
            EnsureBasePsylink();
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);

            if (Pawn != null && Pawn.IsHashIntervalTick(30))
            {
                // Solo otorga psylink una única vez si aún no se ha concedido
                if (!psylinkGranted && ModLister.RoyaltyInstalled)
                {
                    EnsureBasePsylink();
                }

                // 1. Mantener calor neuronal a cero y psicofoco al 100% sin disparar XP de VPE
                MaintainPsyfocusAndEntropy();

                // 2. Mantener puntos disponibles en Vanilla Psycasts Expanded (VPE) sin subir nivel ni spamear mensajes
                if (Pawn.health?.hediffSet != null)
                {
                    var vpeHediff = Pawn.health.hediffSet.hediffs
                        .FirstOrDefault(h => h.GetType().Name == "Hediff_PsycastAbilities");

                    if (vpeHediff != null)
                    {
                        FieldInfo pointsField = vpeHediff.GetType().GetField("points");
                        if (pointsField != null)
                        {
                            int currentPoints = (int)pointsField.GetValue(vpeHediff);
                            if (currentPoints < 100)
                            {
                                pointsField.SetValue(vpeHediff, 100);
                            }
                        }
                    }
                }
            }
        }

        private void MaintainPsyfocusAndEntropy()
        {
            var tracker = Pawn.psychicEntropy;
            if (tracker == null) return;

            if (tracker.EntropyValue > 0.01f)
            {
                if (CurrentEntropyField != null)
                {
                    CurrentEntropyField.SetValue(tracker, 0f);
                }
                else
                {
                    tracker.RemoveAllEntropy();
                }
            }

            if (tracker.CurrentPsyfocus < 0.999f)
            {
                if (CurrentPsyfocusField != null)
                {
                    CurrentPsyfocusField.SetValue(tracker, 1.0f);
                }
                else
                {
                    // Fallback seguro: solo envía el delta real si no estuviera ya al 100%
                    tracker.OffsetPsyfocusDirectly(1.0f - tracker.CurrentPsyfocus);
                }
            }
        }

        private void EnsureBasePsylink()
        {
            if (psylinkGranted || !ModLister.RoyaltyInstalled || Pawn == null) return;

            int currentLevel = Pawn.GetPsylinkLevel();
            if (currentLevel < 6)
            {
                Pawn.ChangePsylinkLevel(6 - currentLevel, false);
            }
            psylinkGranted = true;
        }
    }
}
