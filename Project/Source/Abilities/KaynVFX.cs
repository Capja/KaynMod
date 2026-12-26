using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace KaynMod
{
    public static class KaynVFX
    {
        public static readonly Color ShadowPurple = new Color(0.55f, 0.20f, 0.95f);
        public static readonly Color ShadowIndigo = new Color(0.25f, 0.12f, 0.50f);
        public static readonly Color ShadowCyan = new Color(0.30f, 0.80f, 1.0f);
        public static readonly Color ShadowGreen = new Color(0.30f, 0.95f, 0.65f);
        public static readonly Color ShadowMagenta = new Color(0.85f, 0.25f, 0.95f);

        private static FleckDef ShadowPuffDef => DefDatabase<FleckDef>.GetNamedSilentFail("Kayn_ShadowPuff");
        private static FleckDef ArcaneWispDef => DefDatabase<FleckDef>.GetNamedSilentFail("Kayn_ArcaneWisp");
        private static FleckDef ShadowRingDef => DefDatabase<FleckDef>.GetNamedSilentFail("Kayn_ShadowRing");

        public static void SpawnShadowBurst(IntVec3 cell, Map map, float scale = 1.0f, int puffCount = 6, bool withRing = true, Color? tint = null)
        {
            if (map == null || !cell.InBounds(map)) return;

            Vector3 center = cell.ToVector3Shifted();
            var puffDef = ShadowPuffDef;
            var wispDef = ArcaneWispDef;

            if (puffDef != null)
            {
                for (int i = 0; i < puffCount; i++)
                {
                    var data = FleckMaker.GetDataStatic(center + Gen.RandomHorizontalVector(0.45f * scale), map, puffDef, Rand.Range(0.75f, 1.35f) * scale);
                    data.rotationRate = Rand.Range(-45f, 45f);
                    data.velocityAngle = Rand.Range(0, 360);
                    data.velocitySpeed = Rand.Range(0.5f, 1.8f);
                    if (tint.HasValue) data.instanceColor = tint.Value;
                    map.flecks.CreateFleck(data);
                }
            }

            if (wispDef != null)
            {
                int wisps = Mathf.Max(2, puffCount / 2);
                for (int i = 0; i < wisps; i++)
                {
                    var data = FleckMaker.GetDataStatic(center + Gen.RandomHorizontalVector(0.3f * scale), map, wispDef, Rand.Range(0.55f, 1.0f) * scale);
                    data.rotationRate = Rand.Range(-60f, 60f);
                    data.velocityAngle = Rand.Range(0, 360);
                    data.velocitySpeed = Rand.Range(0.8f, 2.2f);
                    if (tint.HasValue) data.instanceColor = tint.Value;
                    map.flecks.CreateFleck(data);
                }
            }

            if (withRing)
            {
                SpawnRing(cell, map, 1.1f * scale, tint);
            }
        }

        public static void SpawnMist(IntVec3 cell, Map map, Color color, int count = 5, float scale = 1.0f)
        {
            if (map == null || !cell.InBounds(map)) return;

            Vector3 center = cell.ToVector3Shifted();
            var wispDef = ArcaneWispDef ?? ShadowPuffDef;
            if (wispDef == null) return;

            for (int i = 0; i < count; i++)
            {
                var data = FleckMaker.GetDataStatic(center + Gen.RandomHorizontalVector(0.4f * scale), map, wispDef, Rand.Range(0.5f, 1.0f) * scale);
                data.velocityAngle = Rand.Range(0, 360);
                data.velocitySpeed = Rand.Range(0.25f, 0.8f);
                data.instanceColor = color;
                map.flecks.CreateFleck(data);
            }
        }

        public static void SpawnRing(IntVec3 cell, Map map, float scale = 1.5f, Color? tint = null)
        {
            if (map == null || !cell.InBounds(map)) return;

            var ringDef = ShadowRingDef;
            if (ringDef == null) return;

            var data = FleckMaker.GetDataStatic(cell.ToVector3Shifted(), map, ringDef, scale);
            if (tint.HasValue) data.instanceColor = tint.Value;
            map.flecks.CreateFleck(data);
        }

        public static void PlaySound(string soundDefName, IntVec3 cell, Map map, string fallbackSoundDefName = null)
        {
            if (map == null || !cell.InBounds(map)) return;

            SoundDef sound = DefDatabase<SoundDef>.GetNamedSilentFail(soundDefName);
            if (sound == null && !string.IsNullOrEmpty(fallbackSoundDefName))
            {
                sound = DefDatabase<SoundDef>.GetNamedSilentFail(fallbackSoundDefName);
            }

            sound?.PlayOneShot(new TargetInfo(cell, map));
        }
    }
}
