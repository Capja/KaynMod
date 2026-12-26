using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace KaynMod
{
    public class KaynAutoCombatState
    {
        public int nextTeleportTick;
        public int nextScytheTick;
        public int nextStunTick;
        public int nextSlumberTick;
        public int nextFlameTick;
        public int nextCataclysmTick;
    }

    public static class KaynAutoCombat
    {
        private const int TeleportCooldown = 90;    // 1.5 s
        private const int ScytheCooldown = 60;      // 1 s
        private const int StunCooldown = 180;       // 3 s
        private const int SlumberCooldown = 240;    // 4 s
        private const int FlameCooldown = 300;      // 5 s
        private const int CataclysmCooldown = 420;  // 7 s

        private const float MaxAutoTeleportRange = 60f;
        private const float MinMeleeTeleportDist = 5.5f;
        private const float ScytheTriggerDist = 3.5f;

        public static void Tick(Pawn pawn, KaynAutoCombatState state)
        {
            var settings = KaynModMain.Settings;
            if (settings == null || !settings.enableAutoCombat) return;
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map == null) return;
            if (!pawn.Drafted || pawn.InMentalState) return;
            if (pawn.stances?.stunner?.Stunned == true) return;

            int now = Find.TickManager?.TicksGame ?? 0;
            Pawn target = FindCombatTarget(pawn);
            if (target == null) return;

            float dist = pawn.Position.DistanceTo(target.Position);
            ThingWithComps primary = pawn.equipment?.Primary;
            bool isMeleeMode = primary == null || primary.def.IsMeleeWeapon;

            // 1. Guadaña de Sombras: solo si NO tiene ninguna arma equipada (ni otra arma melee ni un arma a distancia)
            if (settings.autoUseShadowScythe && now >= state.nextScytheTick && primary == null)
            {
                bool inMeleeAction = pawn.CurJobDef == JobDefOf.AttackMelee || dist <= ScytheTriggerDist;
                if (inMeleeAction)
                {
                    var scytheDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Summon_Scythe");
                    if (scytheDef != null)
                    {
                        KaynTargeting.Execute(pawn, scytheDef, new LocalTargetInfo(pawn));
                        state.nextScytheTick = now + ScytheCooldown;
                        primary = pawn.equipment?.Primary;
                        isMeleeMode = primary == null || primary.def.IsMeleeWeapon;
                    }
                }
            }

            // 2. Paso Sombrío: teletransporte táctico hacia el enemigo
            if (settings.autoUseShadowStep && now >= state.nextTeleportTick)
            {
                var teleportDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Teleport");
                if (teleportDef != null)
                {
                    IntVec3 dest = IntVec3.Invalid;
                    if (isMeleeMode)
                    {
                        if (dist > MinMeleeTeleportDist && dist <= Mathf.Min(teleportDef.range, MaxAutoTeleportRange))
                        {
                            dest = FindBestTeleportCell(pawn, target, 1, 2);
                        }
                    }
                    else
                    {
                        // Si lleva arma a distancia, solo se teletransporta si no tiene línea de visión o está fuera de alcance
                        float weaponRange = primary.def.Verbs?.Count > 0 ? primary.def.Verbs[0].range : 20f;
                        bool hasLoS = GenSight.LineOfSight(pawn.Position, target.Position, pawn.Map, true);
                        if ((!hasLoS || dist > weaponRange * 0.95f) && dist <= Mathf.Min(teleportDef.range, MaxAutoTeleportRange))
                        {
                            dest = FindRangedVantageCell(pawn, target, weaponRange);
                        }
                    }

                    if (dest.IsValid)
                    {
                        JobDef prevJobDef = pawn.CurJobDef;
                        KaynTargeting.Execute(pawn, teleportDef, new LocalTargetInfo(dest));
                        state.nextTeleportTick = now + TeleportCooldown;

                        // Re-enganchar el ataque cuerpo a cuerpo tras teletransportarse (Worker_Teleport detiene el pather)
                        if (isMeleeMode && (prevJobDef == JobDefOf.AttackMelee || pawn.CurJob == null))
                        {
                            Job attackJob = JobMaker.MakeJob(JobDefOf.AttackMelee, target);
                            attackJob.expiryInterval = 120;
                            attackJob.checkOverrideOnExpire = true;
                            pawn.jobs?.StartJob(attackJob, JobCondition.InterruptForced, null, false, true);
                        }
                        return;
                    }
                }
            }

            // 3. Habilidades ofensivas / de control opcionales (desactivadas por defecto)
            if (settings.autoUseCataclysm && now >= state.nextCataclysmTick)
            {
                var cataclysmDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Test_Cataclysm");
                if (cataclysmDef != null && dist <= cataclysmDef.range && dist > cataclysmDef.explosionRadius + 1.5f)
                {
                    float safeRadius = (cataclysmDef.explosionRadius > 0f ? cataclysmDef.explosionRadius : 4.9f) + 1.5f;
                    if (!AnyFriendlyInRadius(pawn, target.Position, safeRadius))
                    {
                        KaynTargeting.Execute(pawn, cataclysmDef, new LocalTargetInfo(target.Position));
                        state.nextCataclysmTick = now + CataclysmCooldown;
                        return;
                    }
                }
            }

            if (settings.autoUseSlumber && now >= state.nextSlumberTick)
            {
                var slumberDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Slumber_Ability");
                if (slumberDef != null && dist <= slumberDef.range && slumberDef.Worker.CanTarget(slumberDef, pawn, new LocalTargetInfo(target)))
                {
                    if (!target.health.hediffSet.HasHediff(HediffDef.Named(Worker_Slumber.SlumberHediffDefName)))
                    {
                        KaynTargeting.Execute(pawn, slumberDef, new LocalTargetInfo(target));
                        state.nextSlumberTick = now + SlumberCooldown;
                        return;
                    }
                }
            }

            if (settings.autoUseStun && now >= state.nextStunTick)
            {
                var stunDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Test_TargetPawn");
                if (stunDef != null && dist <= stunDef.range && target.stances?.stunner?.Stunned != true)
                {
                    KaynTargeting.Execute(pawn, stunDef, new LocalTargetInfo(target));
                    state.nextStunTick = now + StunCooldown;
                    return;
                }
            }

            if (settings.autoUseFlame && now >= state.nextFlameTick)
            {
                var flameDef = DefDatabase<KaynAbilityDef>.GetNamedSilentFail("Kayn_Test_Flame");
                if (flameDef != null && dist <= flameDef.range && !target.Position.ContainsStaticFire(pawn.Map))
                {
                    KaynTargeting.Execute(pawn, flameDef, new LocalTargetInfo(target.Position));
                    state.nextFlameTick = now + FlameCooldown;
                }
            }
        }

        private static Pawn FindCombatTarget(Pawn pawn)
        {
            // 1. Priorizar objetivo actual del Job (ej. Search and Destroy o ataque directo)
            if (pawn.CurJob != null)
            {
                if (pawn.CurJob.targetA.Thing is Pawn jobTarget && IsValidHostileTarget(pawn, jobTarget))
                {
                    return jobTarget;
                }
            }

            // 2. Objetivo enemigo rastreado por mindState
            if (pawn.mindState?.enemyTarget is Pawn enemyTarget && IsValidHostileTarget(pawn, enemyTarget))
            {
                return enemyTarget;
            }

            return null;
        }

        private static bool IsValidHostileTarget(Pawn caster, Pawn target)
        {
            if (target == null || target == caster || !target.Spawned || target.Dead || target.Downed) return false;
            if (target.Map != caster.Map) return false;
            return target.HostileTo(caster);
        }

        private static IntVec3 FindBestTeleportCell(Pawn caster, Pawn target, int minOffset, int maxOffset)
        {
            Map map = caster.Map;
            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistToCaster = float.MaxValue;

            foreach (IntVec3 c in GenRadial.RadialCellsAround(target.Position, maxOffset, false))
            {
                if (c.DistanceTo(target.Position) < minOffset) continue;
                if (!IsSafeTeleportCell(c, map)) continue;

                float d = c.DistanceTo(caster.Position);
                if (d < bestDistToCaster)
                {
                    bestDistToCaster = d;
                    bestCell = c;
                }
            }

            return bestCell;
        }

        private static IntVec3 FindRangedVantageCell(Pawn caster, Pawn target, float weaponRange)
        {
            Map map = caster.Map;
            IntVec3 bestCell = IntVec3.Invalid;
            float bestDistToCaster = float.MaxValue;
            float desiredDist = Mathf.Max(8f, weaponRange * 0.72f);

            foreach (IntVec3 c in GenRadial.RadialCellsAround(target.Position, Mathf.Min(desiredDist + 2f, 22f), false))
            {
                float distToTarget = c.DistanceTo(target.Position);
                if (distToTarget < 8f || distToTarget > weaponRange * 0.9f) continue;
                if (!IsSafeTeleportCell(c, map)) continue;
                if (!GenSight.LineOfSight(c, target.Position, map, true)) continue;

                float d = c.DistanceTo(caster.Position);
                if (d < bestDistToCaster)
                {
                    bestDistToCaster = d;
                    bestCell = c;
                }
            }

            return bestCell;
        }

        private static bool IsSafeTeleportCell(IntVec3 c, Map map)
        {
            return c.InBounds(map)
                && c.Standable(map)
                && !c.Fogged(map)
                && c.GetFirstPawn(map) == null
                && !c.ContainsStaticFire(map);
        }

        private static bool AnyFriendlyInRadius(Pawn caster, IntVec3 center, float radius)
        {
            Map map = caster.Map;
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.Dead || p.HostileTo(caster)) continue;
                if (p.Position.DistanceTo(center) <= radius)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
