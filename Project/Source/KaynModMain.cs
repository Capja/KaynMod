using UnityEngine;
using Verse;

namespace KaynMod
{
    public class KaynModSettings : ModSettings
    {
        public bool enableTransferEssence = false;

        // Auto-combate (Opción 1): por defecto Paso Sombrío, Guadaña de Sombras (sin otra arma) y Presión Mental
        public bool enableAutoCombat = true;
        public bool requireSearchAndDestroy = true;
        public bool autoUseShadowStep = true;
        public bool autoUseShadowScythe = true;
        public bool autoUseStun = true;
        public bool autoUseSlumber = false;
        public bool autoUseFlame = false;
        public bool autoUseCataclysm = false;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref enableTransferEssence, "enableTransferEssence", false);

            Scribe_Values.Look(ref enableAutoCombat, "enableAutoCombat", true);
            Scribe_Values.Look(ref requireSearchAndDestroy, "requireSearchAndDestroy", true);
            Scribe_Values.Look(ref autoUseShadowStep, "autoUseShadowStep", true);
            Scribe_Values.Look(ref autoUseShadowScythe, "autoUseShadowScythe", true);
            Scribe_Values.Look(ref autoUseStun, "autoUseStun", true);
            Scribe_Values.Look(ref autoUseSlumber, "autoUseSlumber", false);
            Scribe_Values.Look(ref autoUseFlame, "autoUseFlame", false);
            Scribe_Values.Look(ref autoUseCataclysm, "autoUseCataclysm", false);
        }
    }

    public class KaynModMain : Mod
    {
        public static KaynModSettings Settings { get; private set; }

        public KaynModMain(ModContentPack content) : base(content)
        {
            Settings = GetSettings<KaynModSettings>();
        }

        public static bool IsAbilityEnabled(KaynAbilityDef def)
        {
            if (def == null) return false;
            if (def.requiresTransferSetting)
            {
                return Settings != null && Settings.enableTransferEssence;
            }
            return true;
        }

        public override string SettingsCategory()
        {
            return "KaynMod_Settings_Title".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);

            listing.CheckboxLabeled(
                "KaynMod_Settings_EnableTransferEssence".Translate(),
                ref Settings.enableTransferEssence,
                "KaynMod_Settings_EnableTransferEssenceDesc".Translate()
            );

            listing.GapLine(12f);
            Text.Font = GameFont.Medium;
            listing.Label("KaynMod_Settings_AutoCombatHeader".Translate());
            Text.Font = GameFont.Small;
            listing.Gap(4f);

            listing.CheckboxLabeled(
                "KaynMod_Settings_EnableAutoCombat".Translate(),
                ref Settings.enableAutoCombat,
                "KaynMod_Settings_EnableAutoCombatDesc".Translate()
            );

            if (Settings.enableAutoCombat)
            {
                listing.Gap(4f);
                listing.CheckboxLabeled(
                    "KaynMod_Settings_RequireSearchAndDestroy".Translate(),
                    ref Settings.requireSearchAndDestroy,
                    "KaynMod_Settings_RequireSearchAndDestroyDesc".Translate()
                );
                listing.Gap(4f);
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoShadowStep".Translate(),
                    ref Settings.autoUseShadowStep,
                    "KaynMod_Settings_AutoShadowStepDesc".Translate()
                );
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoShadowScythe".Translate(),
                    ref Settings.autoUseShadowScythe,
                    "KaynMod_Settings_AutoShadowScytheDesc".Translate()
                );

                listing.Gap(6f);
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoStun".Translate(),
                    ref Settings.autoUseStun,
                    "KaynMod_Settings_AutoStunDesc".Translate()
                );
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoSlumber".Translate(),
                    ref Settings.autoUseSlumber,
                    "KaynMod_Settings_AutoSlumberDesc".Translate()
                );
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoFlame".Translate(),
                    ref Settings.autoUseFlame,
                    "KaynMod_Settings_AutoFlameDesc".Translate()
                );
                listing.CheckboxLabeled(
                    "KaynMod_Settings_AutoCataclysm".Translate(),
                    ref Settings.autoUseCataclysm,
                    "KaynMod_Settings_AutoCataclysmDesc".Translate()
                );
            }

            listing.End();
            base.DoSettingsWindowContents(inRect);
        }
    }
}
