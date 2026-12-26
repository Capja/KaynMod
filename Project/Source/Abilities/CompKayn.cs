using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace KaynMod
{
    public class CompKayn : ThingComp
    {
        public const string AwakenedHediffDefName = "Kayn_Awakened";
        public const string CategoryHidden = "Hidden";
        public const string CategoryAll = "All";

        private static readonly string[] DefaultCategoryOrder = { "Combat", "Stealth", "Support" };

        private string activeCategory = CategoryHidden;
        private readonly KaynAutoCombatState autoCombatState = new KaynAutoCombatState();

        public Pawn Pawn => (Pawn)parent;
        public string ActiveCategory => activeCategory;

        public bool IsAwakened => Pawn?.health?.hediffSet?.HasHediff(HediffDef.Named(AwakenedHediffDefName)) == true;

        public override void CompTick()
        {
            base.CompTick();

            // Chequeo ultra ligero: solo evalúa cada 15 ticks en peones reclutados y despertados
            if (parent is Pawn pawn && pawn.Drafted && pawn.IsHashIntervalTick(15) && IsAwakened)
            {
                KaynAutoCombat.Tick(pawn, autoCombatState);
            }
        }

        public void SetCategory(string category)
        {
            activeCategory = string.IsNullOrEmpty(category) ? CategoryHidden : category;
        }

        public List<string> GetAvailableCategories()
        {
            var result = new List<string> { CategoryHidden };
            var enabledDefs = DefDatabase<KaynAbilityDef>.AllDefs.Where(KaynModMain.IsAbilityEnabled).ToList();

            foreach (string cat in DefaultCategoryOrder)
            {
                if (enabledDefs.Any(d => d.category == cat))
                {
                    result.Add(cat);
                }
            }

            foreach (var def in enabledDefs)
            {
                string cat = string.IsNullOrEmpty(def.category) ? "Combat" : def.category;
                if (!result.Contains(cat))
                {
                    result.Add(cat);
                }
            }

            result.Add(CategoryAll);
            return result;
        }

        public void CycleCategory()
        {
            var cats = GetAvailableCategories();
            int index = cats.IndexOf(activeCategory);
            int nextIndex = (index + 1) % cats.Count;
            activeCategory = cats[nextIndex];
        }

        public int GetAbilityCount(string category)
        {
            if (category == CategoryHidden) return 0;
            var enabledDefs = DefDatabase<KaynAbilityDef>.AllDefs.Where(KaynModMain.IsAbilityEnabled);
            if (category == CategoryAll) return enabledDefs.Count();
            return enabledDefs.Count(d => (string.IsNullOrEmpty(d.category) ? "Combat" : d.category) == category);
        }

        public static string GetCategoryLabel(string category)
        {
            string key = $"Kayn_Category_{category}";
            if (key.CanTranslate())
            {
                return key.Translate();
            }
            return category;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!IsAwakened) yield break;

            // 1. Selector de Estado dinámico (auto-descubre todos los KaynStateDef)
            yield return new Gizmo_KaynStateSelector(Pawn);

            // 2. Selector de categoría de habilidades (oculta o filtra los botones de poder)
            yield return new Gizmo_KaynCategorySelector(this);

            if (activeCategory == CategoryHidden) yield break;

            // 3. Habilidades habilitadas y filtradas por la categoría seleccionada
            foreach (var def in DefDatabase<KaynAbilityDef>.AllDefs)
            {
                if (!KaynModMain.IsAbilityEnabled(def)) continue;
                string defCat = string.IsNullOrEmpty(def.category) ? "Combat" : def.category;
                if (activeCategory == CategoryAll || defCat == activeCategory)
                {
                    yield return new Command_KaynAbility(Pawn, def);
                }
            }
        }
    }
}
