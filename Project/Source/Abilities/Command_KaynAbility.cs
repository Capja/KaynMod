using UnityEngine;
using Verse;

namespace KaynMod
{
    public class Command_KaynAbility : Command_Action
    {
        public Pawn caster;
        public KaynAbilityDef abilityDef;

        public Command_KaynAbility(Pawn caster, KaynAbilityDef def)
        {
            this.caster = caster;
            this.abilityDef = def;
            defaultLabel = def.label;
            defaultDesc = def.description;
            icon = def.UIIcon;

            if (def.selfCastInstant)
            {
                action = () => KaynTargeting.Execute(caster, def, new LocalTargetInfo(caster));
            }
            else
            {
                action = () => KaynTargeting.Begin(caster, def);
            }

            if (def.workerClass == typeof(Worker_ShadowScythe) && caster?.equipment?.Primary?.def?.defName == Worker_ShadowScythe.ScytheDefName)
            {
                defaultLabel = "Kayn_Scythe_DismissLabel".Translate();
                defaultIconColor = new Color(0.85f, 0.45f, 1.0f);
            }
        }

        public override void GizmoUpdateOnMouseover()
        {
            base.GizmoUpdateOnMouseover();
            if (caster != null && abilityDef != null && !abilityDef.selfCastInstant)
            {
                abilityDef.Worker.DrawHighlight(abilityDef, caster, LocalTargetInfo.Invalid);
            }
        }
    }
}
