using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
        private const float MinMeleeTeleportDist = 3.0f;
        private const float ScytheTriggerDist = 3.5f;
        private const float RangedMinEnemyClearance = 8.0f;

        // Detección por reflexión de Search and Destroy (original, Unofficial, Continued, Reworked...)
        private static bool sdSearchDone;
        private static Type sdStorageType;
        private static MethodInfo sdGetExtendedDataMethod;
        private static MemberInfo sdEnabledMember;
        private static bool isCheckingGizmos;

        public static bool IsSearchAndDestroyActive(Pawn pawn, out bool modDetected)
        {
            modDetected = false;
            if (pawn == null) return false;

            // 1. Intentar leer directamente el estado interno de SearchAndDestroy (sin asignar gizmos)
            if (TryCheckSearchAndDestroyReflection(pawn, out bool reflectionActive))
            {
                modDetected = true;
                return reflectionActive;
            }

            // 2. Fallback seguro: leer el botón toggle real ("Buscar y destruir" / "Search and Destroy")
            if (!isCheckingGizmos)
            {
                isCheckingGizmos = true;
                try
                {
                    foreach (Gizmo g in pawn.GetGizmos())
                    {
                        if (g is Command_Toggle toggle && !string.IsNullOrEmpty(toggle.defaultLabel))
                        {
                            string lbl = toggle.defaultLabel.ToLowerInvariant();
                            if (lbl.Contains("buscar y destruir") || lbl.Contains("search and destroy"))
                            {
                                modDetected = true;
                                return toggle.isActive != null && toggle.isActive();
                            }
                        }
                    }
                }
                catch
                {
                    // Ignorar errores de gizmos de terceros
                }
                finally
                {
                    isCheckingGizmos = false;
                }
            }

            return false;
        }

        private static bool TryCheckSearchAndDestroyReflection(Pawn pawn, out bool isActive)
        {
            isActive = false;

            if (!sdSearchDone)
            {
                sdSearchDone = true;
                try
                {
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        string asmName = asm.GetName().Name ?? string.Empty;
                        if (asmName.IndexOf("SearchAndDestroy", StringComparison.OrdinalIgnoreCase) < 0) continue;

                        Type[] types;
                        try
                        {
                            types = asm.GetTypes();
                        }
                        catch (ReflectionTypeLoadException ex)
                        {
                            types = ex.Types.Where(t => t != null).ToArray();
                        }

                        foreach (var t in types)
                        {
                            if (t == null) continue;
                            var getExt = t.GetMethod("GetExtendedDataFor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(Pawn) }, null);
                            if (getExt != null)
                            {
                                sdStorageType = t;
                                sdGetExtendedDataMethod = getExt;
                                break;
                            }
                        }
                        if (sdStorageType != null) break;
                    }
                }
                catch
                {
                    sdStorageType = null;
                }
            }

            if (sdStorageType == null || sdGetExtendedDataMethod == null) return false;

            try
            {
                object storage = null;

                if (Find.World != null && typeof(RimWorld.Planet.WorldComponent).IsAssignableFrom(sdStorageType))
                {
                    storage = Find.World.GetComponent(sdStorageType);
                }
                else if (Current.Game != null && typeof(GameComponent).IsAssignableFrom(sdStorageType))
                {
                    storage = Current.Game.GetComponent(sdStorageType);
                }

                if (storage == null) return false;

                object pawnData = sdGetExtendedDataMethod.Invoke(storage, new object[] { pawn });
                if (pawnData == null) return false;

                if (sdEnabledMember == null)
                {
                    string[] candidateNames = { "SD_enabled", "SD_Enabled", "enabled", "isEnabled", "active", "isActive" };
                    var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    foreach (string name in candidateNames)
                    {
                        var f = pawnData.GetType().GetField(name, flags);
                        if (f != null && f.FieldType == typeof(bool))
                        {
                            sdEnabledMember = f;
                            break;
                        }
                        var p = pawnData.GetType().GetProperty(name, flags);
                        if (p != null && p.PropertyType == typeof(bool))
                        {
                            sdEnabledMember = p;
                            break;
                        }
                    }
                }

                if (sdEnabledMember is FieldInfo fi)
                {
                    isActive = (bool)fi.GetValue(pawnData);
                    return true;
                }
                if (sdEnabledMember is PropertyInfo pi)
                {
                    isActive = (bool)pi.GetValue(pawnData);
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        public static void Tick(Pawn pawn, KaynAutoCombatState state)
        {
            var settings = KaynModMain.Settings;
            if (settings == null || !settings.enableAutoCombat) return;
            if (pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed || pawn.Map == null) return;
            if (!pawn.Drafted || pawn.InMentalState) return;
            if (pawn.stances?.stunner?.Stunned == true) return;

            // Si "Requerir Buscar y Destruir" está activo y el mod está presente, NO usar habilidades si está desactivado (X roja)
            if (settings.requireSearchAndDestroy)
            {
                bool sdActive = IsSearchAndDestroyActive(pawn, out bool sdDetected);
                if (sdDetected && !sdActive) return;
            }

            int now = Find.TickManager?.TicksGame ?? 0;
            ThingWithComps primary = pawn.equipment?.Primary;
            bool isMeleeMode = primary == null || primary.def.IsMeleeWeapon;

            Pawn target = FindCombatTarget(pawn, isMeleeMode);
            if (target == null) return;

            float dist = pawn.Position.DistanceTo(target.Position);

            // 1. Guadaña de Sombras: solo si NO tiene ningún arma equipada Y NO lleva ya una guadaña (evita duplicados por otros mods)
            if (settings.autoUseShadowScythe && now >= state.nextScytheTick && primary == null
                && !Worker_ShadowScythe.HasAnyScytheEquipped(pawn)
                && !Worker_ShadowScythe.HasAnyScytheInInventory(pawn))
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
                        // En modo a distancia: evita saltar delante de enemigos en primera línea evaluando la distancia a TODOS los hostiles
                        float weaponRange = primary.def.Verbs?.Count > 0 ? primary.def.Verbs[0].range : 20f;
                        bool hasLoS = GenSight.LineOfSight(pawn.Position, target.Position, pawn.Map, true);
                        float nearestEnemyDist = GetNearestHostileDistance(pawn, pawn.Position);
                        bool tooCloseToEnemy = nearestEnemyDist < RangedMinEnemyClearance * 0.75f;

                        if ((!hasLoS || dist > weaponRange * 0.95f || tooCloseToEnemy) && dist <= Mathf.Min(teleportDef.range, MaxAutoTeleportRange))
                        {
                            dest = FindSafeRangedVantageCell(pawn, target, weaponRange);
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

            // 3. Habilidades ofensivas / de control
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
                if (stunDef != null)
                {
                    // Priorizar siempre al enemigo más cercano sin aturdir (el que se acerca primero)
                    Pawn stunTarget = FindNearestHostileInRange(pawn, stunDef.range, true);
                    if (stunTarget != null)
                    {
                        KaynTargeting.Execute(pawn, stunDef, new LocalTargetInfo(stunTarget));
                        state.nextStunTick = now + StunCooldown;
                        return;
                    }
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

        private static Pawn FindCombatTarget(Pawn pawn, bool isMeleeMode)
        {
            if (!isMeleeMode)
            {
                Pawn nearest = FindNearestHostileInRange(pawn, MaxAutoTeleportRange, false);
                if (nearest != null) return nearest;
            }

            if (pawn.CurJob != null)
            {
                if (pawn.CurJob.targetA.Thing is Pawn jobTarget && IsValidHostileTarget(pawn, jobTarget))
                {
                    return jobTarget;
                }
            }

            if (pawn.mindState?.enemyTarget is Pawn enemyTarget && IsValidHostileTarget(pawn, enemyTarget))
            {
                return enemyTarget;
            }

            return null;
        }

        private static Pawn FindNearestHostileInRange(Pawn caster, float maxRange, bool requireNotStunned)
        {
            Map map = caster.Map;
            Pawn best = null;
            float bestDist = maxRange;

            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (!IsValidHostileTarget(caster, p)) continue;
                if (requireNotStunned && p.stances?.stunner?.Stunned == true) continue;

                float d = caster.Position.DistanceTo(p.Position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }

            return best;
        }

        private static List<Pawn> GetNearbyHostiles(Pawn caster, IntVec3 anchor, float maxDist)
        {
            var result = new List<Pawn>();
            foreach (Pawn p in caster.Map.mapPawns.AllPawnsSpawned)
            {
                if (!IsValidHostileTarget(caster, p)) continue;
                if (p.Position.DistanceTo(anchor) <= maxDist)
                {
                    result.Add(p);
                }
            }
            return result;
        }

        private static float GetNearestHostileDistance(Pawn caster, IntVec3 cell)
        {
            float best = float.MaxValue;
            foreach (Pawn p in caster.Map.mapPawns.AllPawnsSpawned)
            {
                if (!IsValidHostileTarget(caster, p)) continue;
                float d = cell.DistanceTo(p.Position);
                if (d < best) best = d;
            }
            return best;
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

        private static IntVec3 FindSafeRangedVantageCell(Pawn caster, Pawn target, float weaponRange)
        {
            Map map = caster.Map;
            float maxSearchRadius = Mathf.Min(Mathf.Max(weaponRange * 0.9f, 12f), 26f);
            float maxValidTargetDist = weaponRange * 0.92f;
            float minSafeClearance = Mathf.Min(RangedMinEnemyClearance, weaponRange * 0.55f);

            var nearbyHostiles = GetNearbyHostiles(caster, target.Position, maxSearchRadius + minSafeClearance + 6f);

            IntVec3 bestCell = IntVec3.Invalid;
            float bestScore = float.MinValue;

            foreach (IntVec3 c in GenRadial.RadialCellsAround(target.Position, maxSearchRadius, false))
            {
                float distToTarget = c.DistanceTo(target.Position);
                if (distToTarget < minSafeClearance || distToTarget > maxValidTargetDist) continue;
                if (!IsSafeTeleportCell(c, map)) continue;

                float nearestEnemy = float.MaxValue;
                bool unsafeCell = false;
                for (int i = 0; i < nearbyHostiles.Count; i++)
                {
                    float d = c.DistanceTo(nearbyHostiles[i].Position);
                    if (d < minSafeClearance)
                    {
                        unsafeCell = true;
                        break;
                    }
                    if (d < nearestEnemy) nearestEnemy = d;
                }
                if (unsafeCell) continue;

                if (!GenSight.LineOfSight(c, target.Position, map, true)) continue;

                float distToCaster = c.DistanceTo(caster.Position);
                float score = Mathf.Min(nearestEnemy, 20f) * 2.0f - distToCaster * 0.25f;
                if (score > bestScore)
                {
                    bestScore = score;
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
