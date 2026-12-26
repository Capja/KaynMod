using RimWorld;
using UnityEngine;
using Verse;

namespace KaynMod
{
    // Clase de propiedades que hereda de CompProperties_UseEffect (elimina el InvalidCastException)
    public class CompProperties_UseEffect_AwakenKayn : CompProperties_UseEffect
    {
        public CompProperties_UseEffect_AwakenKayn()
        {
            compClass = typeof(CompUseEffect_AwakenKayn);
        }
    }

    public class CompUseEffect_AwakenKayn : CompUseEffect
    {
        public override void DoEffect(Pawn user)
        {
            base.DoEffect(user);

            if (user == null || user.health?.hediffSet == null) return;

            var hediffDef = HediffDef.Named(CompKayn.AwakenedHediffDefName);
            if (!user.health.hediffSet.HasHediff(hediffDef))
            {
                user.health.AddHediff(hediffDef);
                MoteMaker.ThrowText(user.DrawPos, user.Map, "Kayn_Core_Mote".Translate(), new Color(0.6f, 0.2f, 0.9f));
                KaynVFX.SpawnShadowBurst(user.Position, user.Map, 2.0f, 12, true, KaynVFX.ShadowPurple);
                KaynVFX.PlaySound("PsychicPulseGlobal", user.Position, user.Map);
                Messages.Message("Kayn_Core_Message".Translate(user.LabelShort), user, MessageTypeDefOf.PositiveEvent);
            }

            // Consume y destruye el objeto tras su uso
            parent.SplitOff(1).Destroy(DestroyMode.Vanish);
        }

        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p == null) return false;
            var hediffDef = HediffDef.Named(CompKayn.AwakenedHediffDefName);
            if (p.health?.hediffSet?.HasHediff(hediffDef) == true)
            {
                return "Kayn_Core_AlreadyAwakened".Translate();
            }
            if (p.RaceProps.IsMechanoid)
            {
                return "Kayn_Core_NoMechanoid".Translate();
            }
            return true;
        }
    }
}