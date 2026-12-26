using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace KaynMod
{
    public class Gizmo_KaynCategorySelector : Command_Action
    {
        private readonly CompKayn comp;

        public Gizmo_KaynCategorySelector(CompKayn comp)
        {
            this.comp = comp;

            string current = comp.ActiveCategory;
            string currentLabel = CompKayn.GetCategoryLabel(current);
            int totalCount = comp.GetAbilityCount(current == CompKayn.CategoryHidden ? CompKayn.CategoryAll : current);

            defaultLabel = "Kayn_CategoryGizmo_Label".Translate(currentLabel);
            defaultDesc = "Kayn_CategoryGizmo_Desc".Translate(totalCount);
            icon = ContentFinder<Texture2D>.Get("UI/Abilities/EsenciaKayn", false)
                ?? ContentFinder<Texture2D>.Get("UI/Commands/DesirePower", false)
                ?? BaseContent.BadTex;

            defaultIconColor = GetCategoryColor(current);
            action = comp.CycleCategory;
        }

        public override IEnumerable<FloatMenuOption> RightClickFloatMenuOptions
        {
            get
            {
                foreach (string cat in comp.GetAvailableCategories())
                {
                    string captured = cat;
                    string label = CompKayn.GetCategoryLabel(captured);
                    if (captured != CompKayn.CategoryHidden)
                    {
                        label = $"{label} ({comp.GetAbilityCount(captured)})";
                    }
                    yield return new FloatMenuOption(label, () => comp.SetCategory(captured));
                }
            }
        }

        private static Color GetCategoryColor(string category)
        {
            switch (category)
            {
                case CompKayn.CategoryHidden: return new Color(0.65f, 0.65f, 0.72f);
                case "Combat": return new Color(0.95f, 0.45f, 0.85f);
                case "Stealth": return new Color(0.45f, 0.78f, 1.0f);
                case "Support": return new Color(0.45f, 0.95f, 0.70f);
                case CompKayn.CategoryAll: return new Color(0.85f, 0.75f, 1.0f);
                default: return Color.white;
            }
        }
    }
}
