using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using UnityEngine;

internal sealed class CombatUpdateContext
{
    public PlayerShip Player;
    public List<EnemyShip> Enemies;
    public List<ModuleState> Modules;
    public ShipEquipmentState EquipmentState;
    public EnemyShip TargetEnemy;
    public bool HasPlayerTarget;
    public bool TargetAllowsWeaponFire;
    public Transform PlayerTargetTransform;
    public Vector3 PlayerTargetPosition;
    public float PlayerTargetRadius;    public Transform EnemyTargetTransform;
    public ShipDamageReceiver EnemyTargetDamageReceiver;
    public float EnemyTargetRadius;

    public Transform ProjectileRoot;
    public IPoolService PoolService;
    public int Wave;
    public Func<string, string> Localize;
    public Action<string, string> LogMessage;
    public Action<ModuleState> UpdateModuleVisual;
    public Action<WeaponDataSO, Vector3, CombatFaction> PlayWeaponShot;
    public Action<Vector3, EnemyShip> SpawnScrapPickup;
    public Action<Vector3, EnemyShip, int> SpawnSurvivalXpPickup;
    public Action<Vector3, EnemyShip, int> SpawnHybridXpPickup;
    public Action<Vector2, float> CameraShake;

}

internal readonly struct CombatUpdateResult
{
    public CombatUpdateResult(EnemyShip targetEnemy, bool levelUpRequested)
    {
        TargetEnemy = targetEnemy;
        LevelUpRequested = levelUpRequested;
    }

    public EnemyShip TargetEnemy { get; }
    public bool LevelUpRequested { get; }
}

internal sealed class CombatService : ICombatService
{
    private const string WeaponDebugPrefix = "[WeaponDebug]";
    private const bool EnableWeaponDebugLogs = false;
    private const float MultiShotLateralSpacing = 0.32f;
    private const float EnemyBaseCollisionRadiusFallback = 0.38f;
    private const float MinAttackPhaseDuration = 1.8f;
    private const float MaxFlankingPhaseDuration = 3.1f;
    private const float AttackToFlankChancePerSecond = 0.42f;
    private const float EnemyAimPointRetargetInterval = 0.55f;
    private const float EnemyPaceScale = 0.94f;
    private const float EnemySeparationRadius = 1.9f;
    private static readonly Collider2D[] EnemyMovementCollisionBuffer = new Collider2D[16];
    private bool levelUpRequested;

    public CombatUpdateResult UpdateFrame(CombatUpdateContext context, float deltaTime)
    {
        levelUpRequested = false;

        UpdateEnemies(context, deltaTime);
        UpdateModules(context, deltaTime);
        UpdateInstalledWeapons(context, deltaTime);
        CleanupDestroyedEnemies(context);

        return new CombatUpdateResult(context.TargetEnemy, levelUpRequested);
    }

    public void ApplyDamage(PlayerStats stats, float amount)
    {
        ShipDurabilityState state = new ShipDurabilityState
        {
            MaxShield = stats.MaxShield,
            Shield = stats.Shield,
            MaxArmor = stats.MaxArmor,
            Armor = stats.Armor,
            MaxHull = stats.MaxHull,
            Hull = stats.Hull
        };

        DamageResolutionResult result = DamageService.ResolveDamage(state, amount);
        stats.Shield = result.State.Shield;
        stats.Armor = result.State.Armor;
        stats.Hull = result.State.Hull;
    }

    public bool ApplyDamage(EnemyShip enemy, float amount)
    {
        if (enemy == null)
        {
            return false;
        }

        ShipDurabilityState state = new ShipDurabilityState
        {
            MaxShield = enemy.MaxShield,
            Shield = enemy.Shield,
            MaxArmor = enemy.MaxArmor,
            Armor = enemy.Armor,
            MaxHull = enemy.MaxHull,
            Hull = enemy.Hull
        };

        DamageResolutionResult result = DamageService.ResolveDamage(state, amount);
        enemy.Shield = result.State.Shield;
        enemy.Armor = result.State.Armor;
        enemy.Hull = result.State.Hull;
        return result.Destroyed;
    }

    private void UpdateEnemies(CombatUpdateContext context, float deltaTime)
    {
        Vector3 fallbackTargetPosition = ResolveEnemyTargetTransform(context) != null
            ? ResolveEnemyTargetTransform(context).position
            : Vector3.zero;
        Vector3 actualPlayerPos = context.Player != null && context.Player.Transform != null
            ? context.Player.Transform.position
            : fallbackTargetPosition;

        for (int i = context.Enemies.Count - 1; i >= 0; i--)
        {
            EnemyShip enemy = context.Enemies[i];
            if (!enemy.IsAlive())
            {
                continue;
            }

            if (enemy.ForceDirectAttack && enemy.CombatPhase != EnemyCombatPhase.Attack)
            {
                enemy.CombatPhase = EnemyCombatPhase.Attack;
                enemy.PhaseTimer = 0f;
            }

            bool aggroOnPlayer = enemy.PlayerDamageContributed > 0f ||
                Vector3.Distance(enemy.Transform.position, actualPlayerPos) <= 24f;
            Vector3 playerPosition = aggroOnPlayer ? actualPlayerPos : fallbackTargetPosition;

            enemy.AttackFlashTimer = Mathf.Max(0f, enemy.AttackFlashTimer - deltaTime * 4f);
            enemy.HitFlashTimer = Mathf.Max(0f, enemy.HitFlashTimer - deltaTime * 4f);

            if (enemy.SlowTimer > 0f)
            {
                enemy.SlowTimer = Mathf.Max(0f, enemy.SlowTimer - deltaTime);
                if (enemy.SlowTimer <= 0f)
                {
                    enemy.SlowMultiplier = 1f;
                }
            }
            else
            {
                enemy.SlowMultiplier = 1f;
            }

            if (enemy.StunTimer > 0f)
            {
                enemy.StunTimer = Mathf.Max(0f, enemy.StunTimer - deltaTime);
                enemy.Velocity = Vector2.Lerp(enemy.Velocity, Vector2.zero, Mathf.Clamp01(deltaTime * 5f));
                if (enemy.Velocity.sqrMagnitude > 0.001f)
                {
                    MoveEnemyWithBaseCollision(enemy, (Vector3)(enemy.Velocity * deltaTime));
                }
                continue;
            }

            if (enemy.BurnoutSlowTimer > 0f)
            {
                enemy.BurnoutSlowTimer = Mathf.Max(0f, enemy.BurnoutSlowTimer - deltaTime);
            }

            if (enemy.BossAbility != null && enemy.BossAbility.Tick(context, enemy, deltaTime))
            {
                continue;
            }
            TryActivateKamikazePhase(context, enemy);

            float effectiveDt = deltaTime * Mathf.Clamp(enemy.SlowMultiplier, 0.2f, 1f);
            TryUseEliteSkill(context, enemy, playerPosition, effectiveDt);

            bool isPatrolling = TryUpdateSectorPatrol(enemy, playerPosition, deltaTime);

            // Обновляем позицию и получаем фактическое перемещение
            Vector3 appliedDelta = Vector3.zero;
            if (!isPatrolling)
            {
                Vector3 separation = ComputeEnemySeparation(context.Enemies, i, enemy.Transform.position);
                UpdateEnemyPosition(enemy, playerPosition, separation, effectiveDt, out appliedDelta);
            }

            // Переход в режим облёта только если враг находится на желаемой дистанции (в пределах допуска)
            float distanceToPlayer = Vector3.Distance(enemy.Transform.position, playerPosition);
            if (TryResolveKamikazeImpact(context, enemy, playerPosition, distanceToPlayer))
            {
                continue;
            }

            float orbitDistance = Mathf.Max(0.1f, enemy.OrbitDistance);
            float tolerance = Mathf.Max(0.05f, enemy.HoldDistanceTolerance);
            bool isAtOptimalDistance = Mathf.Abs(distanceToPlayer - orbitDistance) <= tolerance;
            enemy.PhaseTimer += deltaTime;

            // Плавное удержание бортового галса без маятниковых дёрганий влево-вправо
            if (enemy.ManeuverTurnCooldown <= 0f)
            {
                enemy.ManeuverTurnCooldown = UnityEngine.Random.Range(5.5f, 10.5f);
                if (UnityEngine.Random.value < 0.55f)
                {
                    enemy.FlankDirection = -enemy.FlankDirection;
                }
            }
            else
            {
                enemy.ManeuverTurnCooldown -= deltaTime;
            }

            bool hasForwardWeapon = HasForwardArcWeapon(enemy);

            // Управление фазами живых заходов (Attack Pass -> Sweep Turn)
            if (enemy.CombatPhase == EnemyCombatPhase.Attack)
            {
                bool canStartFlanking = !enemy.ForceDirectAttack && enemy.PhaseTimer >= MinAttackPhaseDuration;
                bool tooCloseForPass = distanceToPlayer < Mathf.Max(1.6f, orbitDistance * 0.72f);
                float flankChanceThisFrame = (tooCloseForPass ? AttackToFlankChancePerSecond * 2.1f : AttackToFlankChancePerSecond) * deltaTime;
                if (canStartFlanking && !enemy.Retreating && (isAtOptimalDistance || tooCloseForPass) && UnityEngine.Random.value < flankChanceThisFrame)
                {
                    enemy.CombatPhase = EnemyCombatPhase.Flanking;
                    enemy.PhaseTimer = 0f;
                }
            }
            else // Flanking — длинная естественная дуга выхода из атаки перед новым заходом
            {
                float maxFlankingDuration = hasForwardWeapon ? MaxFlankingPhaseDuration : MaxFlankingPhaseDuration * 1.2f;
                if (enemy.Retreating || enemy.PhaseTimer >= maxFlankingDuration || distanceToPlayer > orbitDistance * 1.65f)
                {
                    enemy.CombatPhase = EnemyCombatPhase.Attack;
                    enemy.PhaseTimer = 0f;
                }
            }

            // Нос корабля смотрит по реальному курсу полёта (а не висит лицом к игроку),
            // курсовые истребители лишь слегка упреждают при заходе на выстрел.
            Vector3 toPlayerDir = (playerPosition - enemy.Transform.position).normalized;
            Vector3 velocityDir = enemy.Velocity.sqrMagnitude > 0.04f
                ? ((Vector3)enemy.Velocity).normalized
                : (appliedDelta.sqrMagnitude > 0.0001f ? appliedDelta.normalized : toPlayerDir);
            float aimBlend = enemy.IsKamikaze
                ? 0.90f
                : (hasForwardWeapon && enemy.CombatPhase == EnemyCombatPhase.Attack && !enemy.Retreating ? 0.24f : 0.05f);
            Vector3 headingDir = Vector3.Slerp(velocityDir, toPlayerDir, aimBlend);
            if (headingDir.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.Euler(0f, 0f, Mathf.Atan2(headingDir.y, headingDir.x) * Mathf.Rad2Deg - 90f);
                float turnSpeedDeg = Mathf.Clamp(Mathf.Max(1.0f, enemy.DistanceResponsiveness) * 175f, 110f, 245f);
                enemy.Transform.rotation = Quaternion.RotateTowards(
                    enemy.Transform.rotation,
                    targetRot,
                    turnSpeedDeg * deltaTime);
            }

            Vector3 toPlayer = playerPosition - enemy.Transform.position;
            enemy.AttackTimer += effectiveDt;

            bool canFire = (enemy.CombatPhase == EnemyCombatPhase.Attack || UnityEngine.Random.value < 0.65f) && enemy.AfterburnerRetreatTimer <= 0f;
            bool fired = canFire && TryFireEnemyWeapons(context, enemy, playerPosition, effectiveDt);
            if (fired)
            {
                enemy.AttackFlashTimer = 1f;
                enemy.AttackTimer = 0f;
            }
            else if (enemy.CombatPhase == EnemyCombatPhase.Attack && enemy.AttackTimer >= enemy.AttackCooldown && toPlayer.magnitude <= 3.8f)
            {
                enemy.AttackTimer = 0f;
                enemy.AttackFlashTimer = 1f;
                DamageInfo fallbackDamage = BuildDamageInfo(
                    amount: enemy.Damage,
                    sourceFaction: CombatFaction.Enemy,
                    sourceObject: enemy.Transform != null ? enemy.Transform.gameObject : null,
                    weaponData: null,
                    hitPoint: playerPosition,
                    direction: toPlayer.normalized);

                ApplyDamageToPlayer(context, fallbackDamage, enemy.Id);
            }
        }
    }

    private static bool HasForwardArcWeapon(EnemyShip enemy)
    {
        if (enemy == null || enemy.WeaponInstances == null || enemy.WeaponInstances.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < enemy.WeaponInstances.Count; i++)
        {
            WeaponInstance w = enemy.WeaponInstances[i];
            if (w != null && w.Data != null && w.Data.firingAngle < 220f)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryUpdateSectorPatrol(EnemyShip enemy, Vector3 playerPosition, float deltaTime)
    {
        if (enemy == null || !enemy.PatrolUntilAggro || enemy.AggroTriggered)
        {
            return false;
        }

        if (enemy.Transform == null)
        {
            return true;
        }

        float aggroRadius = Mathf.Max(0.5f, enemy.PatrolAggroRadius);
        Vector3 toPlayer = playerPosition - enemy.Transform.position;
        if (enemy.PlayerDamageContributed > 0f || toPlayer.sqrMagnitude <= aggroRadius * aggroRadius)
        {
            enemy.AggroTriggered = true;
            enemy.CombatPhase = EnemyCombatPhase.Attack;
            enemy.PhaseTimer = 0f;
            enemy.Retreating = false;
            return false;
        }

        UpdateEnemyPatrolPosition(enemy, deltaTime);
        return true;
    }

    private static void UpdateEnemyPatrolPosition(EnemyShip enemy, float deltaTime)
    {
        if (enemy == null || enemy.Transform == null)
        {
            return;
        }

        float safeDeltaTime = Mathf.Max(0f, deltaTime);
        float radius = Mathf.Max(0.5f, enemy.PatrolRadius);
        float angularSpeed = Mathf.Abs(enemy.PatrolAngularSpeed) > 0.001f ? enemy.PatrolAngularSpeed : 0.45f;
        enemy.PatrolAngle += angularSpeed * safeDeltaTime;

        Vector3 fromCenter = enemy.Transform.position - enemy.PatrolCenter;
        float currentRadius = fromCenter.magnitude;
        Vector3 radial = currentRadius > 0.001f
            ? fromCenter / currentRadius
            : Vector3.up;
        Vector3 tangent = new Vector3(-radial.y, radial.x, 0f) * Mathf.Sign(angularSpeed);
        float patrolSpeed = Mathf.Clamp(Mathf.Abs(angularSpeed) * Mathf.Max(1f, enemy.PatrolRadius), Mathf.Max(0.2f, enemy.DriftSpeed * 0.35f), Mathf.Max(0.5f, enemy.DriftSpeed * 0.85f));
        float radiusError = currentRadius - radius;
        float radialSpeed = Mathf.Clamp(-radiusError * 2.2f, -patrolSpeed * 0.8f, patrolSpeed * 0.8f);
        Vector3 desiredVelocity = tangent * patrolSpeed + radial * radialSpeed;

        float acceleration = Mathf.Max(0.1f, enemy.PatrolAcceleration) * patrolSpeed;
        enemy.PatrolVelocity = Vector3.MoveTowards(
            enemy.PatrolVelocity,
            desiredVelocity,
            acceleration * safeDeltaTime);

        Vector3 moveDelta = enemy.PatrolVelocity * safeDeltaTime;
        Vector3 beforePosition = enemy.Transform.position;
        MoveEnemyWithBaseCollision(enemy, moveDelta);
        Vector3 appliedDelta = enemy.Transform.position - beforePosition;
        if (appliedDelta.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.Euler(
            0f,
            0f,
            Mathf.Atan2(appliedDelta.y, appliedDelta.x) * Mathf.Rad2Deg - 90f);
        float turnSpeedDeg = Mathf.Max(10f, enemy.PatrolTurnSpeed);
        enemy.Transform.rotation = Quaternion.RotateTowards(
            enemy.Transform.rotation,
            targetRotation,
            turnSpeedDeg * safeDeltaTime);
    }

    private static Vector3 ComputeEnemySeparation(IReadOnlyList<EnemyShip> enemies, int selfIndex, Vector3 selfPos)
    {
        Vector3 push = Vector3.zero;
        float minDistSq = EnemySeparationRadius * EnemySeparationRadius;
        int checks = 0;
        for (int j = 0; j < enemies.Count && checks < 18; j++)
        {
            if (j == selfIndex) continue;
            EnemyShip other = enemies[j];
            if (other == null || other.Transform == null || !other.IsAlive()) continue;
            Vector3 diff = selfPos - other.Transform.position;
            float dSq = diff.sqrMagnitude;
            if (dSq > 0.0001f && dSq < minDistSq)
            {
                float d = Mathf.Sqrt(dSq);
                push += (diff / d) * ((EnemySeparationRadius - d) / EnemySeparationRadius);
                checks++;
            }
        }
        return push;
    }

    private static void UpdateEnemyPosition(EnemyShip enemy, Vector3 playerPosition, Vector3 separation, float deltaTime, out Vector3 appliedDelta)
    {
        appliedDelta = Vector3.zero;
        if (enemy == null || enemy.Transform == null)
        {
            return;
        }

        Vector3 awayFromPlayer = enemy.Transform.position - playerPosition;
        float currentDistance = awayFromPlayer.magnitude;
        if (currentDistance <= 0.01f)
        {
            awayFromPlayer = Quaternion.Euler(0f, 0f, enemy.OrbitAngle * Mathf.Rad2Deg) * Vector3.up;
            currentDistance = 0.01f;
        }

        Vector3 radialDirection = awayFromPlayer / currentDistance;
        if (enemy.IsKamikaze)
        {
            Vector3 chargeDirection = -radialDirection;
            float chargeSpeed = enemy.DriftSpeed * EnemyPaceScale * Mathf.Max(1f, enemy.KamikazeApproachMultiplier);
            Vector3 beforeCharge = enemy.Transform.position;
            MoveEnemyWithBaseCollision(enemy, chargeDirection * chargeSpeed * Mathf.Max(0f, deltaTime));
            appliedDelta = enemy.Transform.position - beforeCharge;
            return;
        }

        // Если враг только что заспавнен и не повёрнут, сразу ориентируем его на игрока
        if (enemy.Transform.rotation == Quaternion.identity)
        {
            Vector3 toPlayer = playerPosition - enemy.Transform.position;
            if (toPlayer.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(toPlayer.y, toPlayer.x) * Mathf.Rad2Deg - 90f;
                enemy.Transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        float durabilityPercent = GetDurabilityPercent(enemy);
        bool lowDurability = durabilityPercent <= Mathf.Clamp01(enemy.LowDurabilityRetreatThreshold);

        // One-time short high-speed afterburner retreat on low durability -> followed by engine burnout slowdown
        if (!enemy.IsBoss && !enemy.ForceDirectAttack && !enemy.HasTriggeredLowHpAfterburner && lowDurability)
        {
            enemy.HasTriggeredLowHpAfterburner = true;
            enemy.AfterburnerRetreatTimer = 1.35f;
            enemy.Retreating = true;
        }

        if (enemy.AfterburnerRetreatTimer > 0f)
        {
            enemy.AfterburnerRetreatTimer = Mathf.Max(0f, enemy.AfterburnerRetreatTimer - deltaTime);
            enemy.Retreating = true;
            enemy.AttackFlashTimer = Mathf.Max(enemy.AttackFlashTimer, 0.72f);
            if (enemy.AfterburnerRetreatTimer <= 0f)
            {
                enemy.Retreating = false;
                enemy.BurnoutSlowTimer = 3.2f; // Engines overheated: sluggish limp after short burst
            }
        }
        else
        {
            float retreatDistance = Mathf.Max(0.1f, enemy.RetreatDistance);
            float reengageDistance = Mathf.Max(retreatDistance + 0.1f, enemy.ReengageDistance);
            if (currentDistance < retreatDistance * 0.85f)
            {
                enemy.Retreating = true;
            }
            else if (currentDistance > reengageDistance)
            {
                enemy.Retreating = false;
            }
        }

        // Желаемая дистанция зависит от фазы боя
        float desiredDistance;
        if (enemy.CombatPhase == EnemyCombatPhase.Attack)
        {
            desiredDistance = Mathf.Min(enemy.OrbitDistance, enemy.PrimaryWeaponRange * Mathf.Clamp(enemy.WeaponRangeHoldFactor, 0.5f, 0.97f));
        }
        else
        {
            desiredDistance = enemy.OrbitDistance;
        }
        desiredDistance = Mathf.Max(0.1f, desiredDistance);

        float holdTolerance = Mathf.Max(0.05f, enemy.HoldDistanceTolerance);
        float weaponRange = Mathf.Max(0.1f, enemy.PrimaryWeaponRange);
        float mustApproachDistance = weaponRange * Mathf.Clamp(enemy.OutOfRangeApproachFactor, 0.5f, 1.2f);
        bool outOfFireRange = currentDistance > mustApproachDistance;

        float pacedDrift = enemy.DriftSpeed * EnemyPaceScale;
        float flankSign = Mathf.Abs(enemy.FlankDirection) > 0.01f ? Mathf.Sign(enemy.FlankDirection) : 1f;
        Vector3 tangent = new Vector3(-radialDirection.y, radialDirection.x, 0f);
        Vector3 sepPush = separation * (pacedDrift * 0.95f);
        bool forwardPassPilot = HasForwardArcWeapon(enemy);

        float slowCurveWave = Mathf.Sin(Time.time * 0.55f + enemy.StrafeJitterPhase + enemy.OrbitAngle) * 0.28f;
        float desiredCruiseSpeed = pacedDrift * (enemy.IsDrone ? 1.15f : 1.02f);

        Vector3 desiredDir;
        if (enemy.AfterburnerRetreatTimer > 0f)
        {
            // Fast short-range afterburner break-away
            desiredDir = (radialDirection * 0.86f + tangent * (flankSign * 0.45f)).normalized;
            desiredCruiseSpeed = pacedDrift * 2.25f;
        }
        else if (enemy.Retreating)
        {
            desiredDir = (radialDirection * 0.72f + tangent * (flankSign * (0.68f + slowCurveWave * 0.3f))).normalized;
            desiredCruiseSpeed = pacedDrift * 1.15f;
        }
        else if (enemy.ForceDirectAttack)
        {
            desiredDir = (-radialDirection).normalized;
        }
        else if (enemy.CombatPhase == EnemyCombatPhase.Attack)
        {
            if (outOfFireRange)
            {
                // Decisive aggressive intercept arc
                desiredDir = (-radialDirection * 0.90f + tangent * (flankSign * (0.38f + slowCurveWave * 0.25f))).normalized;
                desiredCruiseSpeed = pacedDrift * 1.32f;
            }
            else if (forwardPassPilot)
            {
                float radialPull = currentDistance < desiredDistance * 0.78f ? 0.36f : -0.56f;
                desiredDir = (radialDirection * radialPull + tangent * (flankSign * (0.82f + slowCurveWave * 0.22f))).normalized;
                desiredCruiseSpeed = pacedDrift * 1.12f;
            }
            else
            {
                float distRatio = (desiredDistance - currentDistance) / Mathf.Max(1.0f, desiredDistance);
                float radialBias = Mathf.Clamp(distRatio * 1.45f + slowCurveWave, -0.62f, 0.62f);
                desiredDir = (tangent * flankSign + radialDirection * radialBias).normalized;
                desiredCruiseSpeed = Mathf.Max(pacedDrift * 0.84f, enemy.OrbitSpeed * EnemyPaceScale);
            }
        }
        else
        {
            float targetSweepRadius = Mathf.Max(enemy.OrbitDistance, desiredDistance * 1.14f);
            float distError = currentDistance - targetSweepRadius;
            float radialBias = Mathf.Clamp(-distError * 0.18f + slowCurveWave * 0.6f, -0.45f, 0.60f);
            desiredDir = (tangent * flankSign + radialDirection * radialBias).normalized;
            desiredCruiseSpeed = pacedDrift * 1.12f;
            enemy.OrbitAngle += flankSign * 0.45f * deltaTime;
        }

        if (enemy.BurnoutSlowTimer > 0f && enemy.AfterburnerRetreatTimer <= 0f)
        {
            // Engine overheat after afterburner retreat: severely crippled speed so player can finish them off
            desiredCruiseSpeed *= 0.22f;
        }

        Vector3 desiredVel3 = desiredDir * desiredCruiseSpeed + sepPush;
        if (desiredVel3.sqrMagnitude > 0.001f)
        {
            float maxSpeed = desiredCruiseSpeed * 1.25f;
            if (desiredVel3.magnitude > maxSpeed)
            {
                desiredVel3 = desiredVel3.normalized * maxSpeed;
            }
        }

        Vector3 moveDelta;
        if (deltaTime > 0.0001f)
        {
            Vector2 desiredVelocity = (Vector2)desiredVel3;
            float accelRate = enemy.AfterburnerRetreatTimer > 0f ? 7.5f : 4.2f;
            enemy.Velocity = Vector2.Lerp(enemy.Velocity, desiredVelocity, Mathf.Clamp01(deltaTime * accelRate));
            moveDelta = (Vector3)(enemy.Velocity * deltaTime);
        }
        else
        {
            moveDelta = desiredVel3 * deltaTime;
        }

        Vector3 beforePos = enemy.Transform.position;
        // Применяем перемещение с учётом коллизий
        MoveEnemyWithBaseCollision(enemy, moveDelta);
        // Вычисляем фактическое перемещение
        appliedDelta = enemy.Transform.position - beforePos;
    }

    private static void TryActivateKamikazePhase(CombatUpdateContext context, EnemyShip enemy)
    {
        if (enemy == null || !enemy.KamikazeEnabled || enemy.IsKamikaze)
        {
            return;
        }

        float threshold = Mathf.Clamp01(enemy.KamikazeHealthThreshold);
        if (GetDurabilityPercent(enemy) > threshold)
        {
            return;
        }

        enemy.IsKamikaze = true;
        enemy.CombatPhase = EnemyCombatPhase.Attack;
        enemy.Retreating = false;
        enemy.PhaseTimer = 0f;
        enemy.StrafeJitterAmplitude = 0f;
        enemy.StrafeJitterFrequency = 0.1f;
        enemy.DriftSpeed *= Mathf.Max(1.15f, enemy.KamikazeApproachMultiplier);
        enemy.KamikazeApproachMultiplier = 1.25f;
        context?.LogMessage?.Invoke(enemy.Id + ": ����� ���������", "warning");
    }

    private static float GetDurabilityPercent(EnemyShip enemy)
    {
        if (enemy == null)
        {
            return 0f;
        }

        float shieldMax = Mathf.Max(0f, enemy.MaxShield);
        float armorMax = Mathf.Max(0f, enemy.MaxArmor);
        float hullMax = Mathf.Max(0.01f, enemy.MaxHull);
        float durabilityNow = Mathf.Max(0f, enemy.Shield) + Mathf.Max(0f, enemy.Armor) + Mathf.Max(0f, enemy.Hull);
        float durabilityMax = Mathf.Max(0.01f, shieldMax + armorMax + hullMax);
        return durabilityNow / durabilityMax;
    }

private bool TryResolveKamikazeImpact(CombatUpdateContext context, EnemyShip enemy, Vector3 playerPosition, float distanceToPlayer)
    {
        if (context == null || context.Player == null || ResolveEnemyTargetTransform(context) == null || enemy == null || !enemy.IsKamikaze)
        {
            return false;
        }

        float impactRadius = Mathf.Max(2.6f, enemy.KamikazeImpactRadius);
        if (distanceToPlayer > impactRadius)
        {
            return false;
        }

        Vector3 direction = playerPosition - enemy.Transform.position;
        float blastDamage = Mathf.Max(55f, enemy.KamikazeImpactDamage * 0.55f);
        DamageInfo impactDamage = BuildDamageInfo(
            amount: blastDamage,
            sourceFaction: CombatFaction.Enemy,
            sourceObject: enemy.Transform != null ? enemy.Transform.gameObject : null,
            weaponData: null,
            hitPoint: playerPosition,
            direction: direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up);

        // Always deal kamikaze detonation damage directly to the player's receiver when within blast radius.
        if (context.Player.DamageReceiver != null)
        {
            context.Player.DamageReceiver.TakeDamage(impactDamage);
            context.Player.HitFlashTimer = 1f;
        }
        else
        {
            ApplyDamageToPlayer(context, impactDamage, enemy.Id);
        }
        CombatGpuVfxPool.EmitExplosion(enemy.Transform.position, new Color(1f, 0.32f, 0.08f, 1f), 1.22f, true);
        FloatingTextService.Spawn(playerPosition, "БУМ! -" + Mathf.RoundToInt(blastDamage), new Color(1f, 0.38f, 0.16f, 1f), 1.3f);
        context.CameraShake?.Invoke(direction, 1.25f);
        enemy.Shield = 0f;
        enemy.Armor = 0f;
        enemy.Hull = 0f;
        enemy.AttackFlashTimer = 1f;
        context.LogMessage?.Invoke(enemy.Id + ": Камикадзе (-" + Mathf.RoundToInt(blastDamage) + ")", "warning");
        return true;
    }
    private void TryUseEliteSkill(CombatUpdateContext context, EnemyShip enemy, Vector3 playerPosition, float deltaTime)
    {
        if (context == null || context.Player == null || enemy == null || !enemy.IsElite || enemy.Transform == null)
        {
            return;
        }

        enemy.EliteSkillTimer -= Mathf.Max(0f, deltaTime);
        if (enemy.EliteSkillTimer > 0f)
        {
            return;
        }

        float distanceToPlayer = Vector3.Distance(enemy.Transform.position, playerPosition);
        if (distanceToPlayer > Mathf.Max(0.5f, enemy.EliteSkillRange))
        {
            return;
        }

        Vector3 direction = playerPosition - enemy.Transform.position;
        DamageInfo pulseDamage = BuildDamageInfo(
            amount: Mathf.Max(1f, enemy.EliteSkillDamage),
            sourceFaction: CombatFaction.Enemy,
            sourceObject: enemy.Transform.gameObject,
            weaponData: null,
            hitPoint: playerPosition,
            direction: direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.up);

        ApplyDamageToPlayer(context, pulseDamage, enemy.Id + " ELITE");
        MissileExplosionVfx.Spawn(enemy.Transform.position, Mathf.Max(0.8f, enemy.EliteSkillRadius));
        enemy.AttackFlashTimer = 1f;
        enemy.EliteSkillTimer = Mathf.Max(1f, enemy.EliteSkillCooldown);
        context.LogMessage?.Invoke(enemy.Id + ": elite pulse", "warning");
    }


    private static void MoveEnemyWithBaseCollision(EnemyShip enemy, Vector3 delta)
    {
        if (enemy == null || enemy.Transform == null || delta.sqrMagnitude <= 0.000001f)
        {
            return;
        }

        delta *= Mathf.Clamp(enemy.SectorMovementMultiplier, 0.1f, 1f);
        Vector3 current = enemy.Transform.position;
        float radius = ResolveCollisionRadius(enemy.Transform);
        if (TryResolveBaseOverlap(current, radius, enemy.Transform, out Vector3 resolved))
        {
            enemy.Transform.position = resolved;
            current = resolved;
        }

        Vector3 target = current + delta;

        if (!IsBlockedByBase(target, radius, enemy.Transform))
        {
            enemy.Transform.position = target;
            return;
        }

        Vector3 xOnly = current + new Vector3(delta.x, 0f, 0f);
        Vector3 yOnly = current + new Vector3(0f, delta.y, 0f);
        bool xFree = !IsBlockedByBase(xOnly, radius, enemy.Transform);
        bool yFree = !IsBlockedByBase(yOnly, radius, enemy.Transform);

        if (xFree && yFree)
        {
            enemy.Transform.position = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? xOnly : yOnly;
            return;
        }

        if (xFree)
        {
            enemy.Transform.position = xOnly;
            return;
        }

        if (yFree)
        {
            enemy.Transform.position = yOnly;
            return;
        }

        if (TryMoveAlongBaseEdge(current, delta, radius, enemy.Transform, out Vector3 slidePosition))
        {
            enemy.Transform.position = slidePosition;
        }
    }

    private static float ResolveCollisionRadius(Transform root)
    {
        if (root == null)
        {
            return EnemyBaseCollisionRadiusFallback;
        }

        Collider2D collider = root.GetComponentInChildren<Collider2D>();
        if (collider != null)
        {
            Bounds bounds = collider.bounds;
            float extent = Mathf.Max(bounds.extents.x, bounds.extents.y);
            if (extent > 0.01f)
            {
                return extent * 0.9f;
            }
        }

        return EnemyBaseCollisionRadiusFallback;
    }

    private static bool IsBlockedByBase(Vector3 position, float radius, Transform selfRoot)
    {
        int hitCount = Physics2D.OverlapCircleNonAlloc(position, Mathf.Max(0.1f, radius), EnemyMovementCollisionBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D collider = EnemyMovementCollisionBuffer[i];
            if (collider == null || collider.isTrigger)
            {
                continue;
            }

            Transform colliderRoot = collider.transform.root;
            if (selfRoot != null && colliderRoot == selfRoot)
            {
                continue;
            }

            EnemyBaseLair baseLair = collider.GetComponentInParent<EnemyBaseLair>();
            if (baseLair != null && baseLair.IsAlive)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryResolveBaseOverlap(Vector3 current, float radius, Transform selfRoot, out Vector3 resolvedPosition)
    {
        resolvedPosition = current;
        if (!IsBlockedByBase(current, radius, selfRoot))
        {
            return false;
        }

        float step = Mathf.Max(0.2f, radius * 0.55f);
        float maxDistance = Mathf.Max(step * 2f, radius * 4f);
        Vector3[] directions =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down,
            (Vector3.right + Vector3.up).normalized,
            (Vector3.right + Vector3.down).normalized,
            (Vector3.left + Vector3.up).normalized,
            (Vector3.left + Vector3.down).normalized
        };

        for (float distance = step; distance <= maxDistance; distance += step)
        {
            for (int i = 0; i < directions.Length; i++)
            {
                Vector3 candidate = current + directions[i] * distance;
                if (!IsBlockedByBase(candidate, radius, selfRoot))
                {
                    resolvedPosition = candidate;
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryMoveAlongBaseEdge(Vector3 current, Vector3 delta, float radius, Transform selfRoot, out Vector3 slidePosition)
    {
        slidePosition = current;
        if (delta.sqrMagnitude <= 0.000001f)
        {
            return false;
        }

        Vector3 dir = delta.normalized;
        Vector3 tangentA = new Vector3(-dir.y, dir.x, 0f);
        Vector3 tangentB = -tangentA;
        float length = delta.magnitude;
        Vector3 candidateA = current + tangentA * length;
        Vector3 candidateB = current + tangentB * length;

        bool freeA = !IsBlockedByBase(candidateA, radius, selfRoot);
        bool freeB = !IsBlockedByBase(candidateB, radius, selfRoot);

        if (freeA && freeB)
        {
            slidePosition = candidateA;
            return true;
        }

        if (freeA)
        {
            slidePosition = candidateA;
            return true;
        }

        if (freeB)
        {
            slidePosition = candidateB;
            return true;
        }

        return false;
    }

    private bool TryFireEnemyWeapons(CombatUpdateContext context, EnemyShip enemy, Vector3 playerPosition, float deltaTime)
    {
        if (enemy.WeaponInstances == null || enemy.WeaponInstances.Count == 0)
        {
            return false;
        }

        float playerRadius = context.EnemyTargetRadius > 0f
            ? context.EnemyTargetRadius
            : ResolveCollisionRadius(context.Player != null ? context.Player.Transform : null);
        bool firedAny = false;
        for (int i = 0; i < enemy.WeaponInstances.Count; i++)
        {
            WeaponInstance weapon = enemy.WeaponInstances[i];
            if (weapon == null)
            {
                continue;
            }

            weapon.Tick(deltaTime);

            // Keep the point stable for a short burst so the mount can track it smoothly.
            Vector3 aimPoint = ResolveShipAimPoint(ResolveEnemyTargetTransform(context), enemy.Transform, i);
            AimWeaponAt(weapon, aimPoint, deltaTime);
            if (!weapon.CanFireAt(aimPoint, playerRadius))
            {
                continue;
            }

            if (!weapon.BeginFire())
            {
                continue;
            }

            if (enemy.IsDrone)
            {
                weapon.SelectNextAlternateMuzzle();
            }

            // The direction is calculated from the muzzle to the sampled hull point.
            // Non-missile projectiles keep this direction after launch and can miss a moving ship.
            Vector2 shotDirection = weapon.GetShotDirectionTo(aimPoint);
            float shotDamage = weapon.Data != null
                ? Mathf.Max(1f, weapon.Data.damage * Mathf.Max(0.1f, enemy.WeaponDamageMultiplier))
                : Mathf.Max(1f, enemy.Damage);

            bool fired = ExecuteWeaponFire(
                context,
                weapon,
                shotDirection,
                shotDamage,
                aimPoint,
                enemy.Id,
                isDroneVisual: enemy.IsDrone);

            firedAny |= fired;
        }

        return firedAny;
    }

    private void UpdateModules(CombatUpdateContext context, float deltaTime)
    {
        if (context.Modules == null || context.Player == null)
        {
            if (context.Player != null)
            {
                context.Player.SpeedMultiplier = 1f;
            }

            return;
        }

        bool afterburnerActive = false;

        for (int i = 0; i < context.Modules.Count; i++)
        {
            ModuleState module = context.Modules[i];
            if (module == null || module.Type == ModuleType.Weapon || !module.Active)
            {
                continue;
            }

            if (module.Type == ModuleType.Afterburner && module.EffectRemaining > 0f)
            {
                afterburnerActive = true;
                context.Player.SpeedMultiplier = module.SpeedBonus;
            }
        }

        if (!afterburnerActive)
        {
            context.Player.SpeedMultiplier = 1f;
        }
    }

    private void UpdateInstalledWeapons(CombatUpdateContext context, float deltaTime)
    {
        if (context.EquipmentState == null || context.EquipmentState.RuntimeWeapons.Count == 0)
        {
            return;
        }

        ModuleState weaponControlModule = GetWeaponControlModule(context.Modules);
        bool weaponGroupActive = weaponControlModule != null && weaponControlModule.Active;

        for (int i = 0; i < context.EquipmentState.RuntimeWeapons.Count; i++)
        {
            WeaponInstance weapon = context.EquipmentState.RuntimeWeapons[i];
            if (weapon == null)
            {
                if (i < context.EquipmentState.WeaponTimers.Count)
                {
                    context.EquipmentState.WeaponTimers[i] = 0f;
                }
                continue;
            }

            weapon.Tick(deltaTime);
            if (i < context.EquipmentState.WeaponTimers.Count)
            {
                context.EquipmentState.WeaponTimers[i] = weapon.CooldownRemaining;
            }

            if (!weaponGroupActive || !context.HasPlayerTarget || !context.TargetAllowsWeaponFire)
            {
                continue;
            }

            Transform targetTransform = context.PlayerTargetTransform;
            Vector3 targetPosition = targetTransform != null
                ? ResolveShipAimPoint(targetTransform, context.Player != null ? context.Player.Transform : null, i)
                : context.PlayerTargetPosition;
            float targetRadius = Mathf.Max(0f, context.PlayerTargetRadius);
            float weaponRangeBonus = Mathf.Max(0f, context.Player != null ? context.Player.BonusWeaponRange : 0f);
            AimWeaponAt(weapon, targetPosition, deltaTime);
            if (!weapon.CanFireAt(targetPosition, targetRadius, weaponRangeBonus))
            {
                continue;
            }

            float capacitorPerShot = Mathf.Max(0f, weapon.Data != null ? weapon.Data.capacitorPerShot : 0f);
            if (capacitorPerShot > 0f && !context.Player.ConsumeCapacitor(capacitorPerShot))
            {
                context.UpdateModuleVisual?.Invoke(weaponControlModule);
                continue;
            }

            if (!weapon.BeginFire())
            {
                continue;
            }

            Vector2 shotDirection = weapon.ApplySpread(weapon.GetForwardDirection());
            float flatDamageBonus = Mathf.Max(0f, context.Player != null ? context.Player.BonusWeaponDamage : 0f);
            float shotDamage = weapon.Data != null
                ? Mathf.Max(1f, weapon.Data.damage * context.Player.DamageMultiplier + flatDamageBonus)
                : Mathf.Max(1f, weaponControlModule.Damage * context.Player.DamageMultiplier + flatDamageBonus);
            int extraProjectileCount = Mathf.Clamp(context.Player != null ? context.Player.ExtraProjectileCount : 0, 0, 1);
            float missileExplosionRadiusBonus = Mathf.Max(0f, context.Player != null ? context.Player.BonusMissileExplosionRadius : 0f);
            if (context.Player != null)
            {
                weapon.CooldownMultiplier = 1f / (1f + Mathf.Max(0f, context.Player.BonusAttackSpeedPercent));
            }

            bool fired = ExecuteWeaponFire(
                context,
                weapon,
                shotDirection,
                shotDamage,
                targetPosition,
                null,
                weaponRangeBonus,
                extraProjectileCount,
                missileExplosionRadiusBonus);

            if (!fired)
            {
                context.EquipmentState.WeaponTimers[i] = 0f;
            }
        }
    }

    private static void AimWeaponAt(WeaponInstance weapon, Vector3 targetWorldPosition, float deltaTime)
    {
        if (weapon == null || weapon.Data == null || weapon.MuzzleTransform == null)
        {
            return;
        }

        Transform mount = weapon.GetAimMountTransform();
        Transform arcRoot = weapon.GetArcRootTransform();
        if (mount == null || arcRoot == null)
        {
            return;
        }

        // ��������� ��������� �� pivot ���������, � �� �� Muzzle.
        // Muzzle ������ ����� � ��� �������� ��� ��������� ������ pivot, ��� ��� ������ "��������".
        Vector2 origin = mount.position;
        Vector2 toTarget = (Vector2)targetWorldPosition - origin;
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Vector2 centerForward = weapon.GetArcCenterDirection();

        float arc = Mathf.Clamp(weapon.Data.firingAngle, 0f, 360f);
        float signedAngle = Vector2.SignedAngle(centerForward, toTarget.normalized);
        if (arc < 359.9f)
        {
            signedAngle = Mathf.Clamp(signedAngle, -arc * 0.5f, arc * 0.5f);
        }

        Vector2 aimedForward = Quaternion.Euler(0f, 0f, signedAngle) * centerForward;
        float targetAngle = Mathf.Atan2(aimedForward.y, aimedForward.x) * Mathf.Rad2Deg - 90f;
        Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
        float turnSpeed = Mathf.Max(1f, weapon.Data.aimTurnSpeed);
        float maxStep = turnSpeed * Mathf.Max(0f, deltaTime);
        float angleDiff = Quaternion.Angle(mount.rotation, targetRotation);
        float smoothT = angleDiff > 0.01f ? Mathf.Clamp01(maxStep / angleDiff) * 0.72f : 1f;
        mount.rotation = Quaternion.Slerp(mount.rotation, targetRotation, Mathf.Max(smoothT, Mathf.Clamp01(deltaTime * 3.5f)));
    }

    private bool ExecuteWeaponFire(
        CombatUpdateContext context,
        WeaponInstance weapon,
        Vector2 shotDirection,
        float shotDamage,
        Vector3 fallbackTargetPosition,
        string sourceEnemyId,
        float bonusRange = 0f,
        int extraProjectileCount = 0,
        float missileExplosionRadiusBonus = 0f,
        bool isDroneVisual = false)
    {
        if (weapon == null || weapon.Data == null)
        {
            return false;
        }

        CombatFaction ownerFaction = ResolveOwnerFaction(weapon);
        FireMode mode = weapon.Data.fireMode;
        bool useProjectile = mode == FireMode.Projectile || mode == FireMode.Missile;
        int totalShots = Mathf.Clamp(1 + Mathf.Max(0, extraProjectileCount), 1, 2);
        bool firedAny = false;

        if (EnableWeaponDebugLogs)
        {
            Debug.Log(
                $"{WeaponDebugPrefix} Fire request: owner={(weapon.OwnerObject != null ? weapon.OwnerObject.name : "None")} team={ownerFaction} weapon={weapon.Data.name} mode={mode}");
        }

        for (int shotIndex = 0; shotIndex < totalShots; shotIndex++)
        {
            Vector2 originOffset = GetMultiShotOriginOffset(shotDirection, shotIndex, totalShots);
            bool fired = useProjectile
                ? SpawnProjectile(context, weapon, ownerFaction, shotDirection, originOffset, shotDamage, fallbackTargetPosition, bonusRange, missileExplosionRadiusBonus)
                : FireHitscan(context, weapon, ownerFaction, shotDirection, originOffset, shotDamage, fallbackTargetPosition, sourceEnemyId, bonusRange);

            if (fired)
            {
                firedAny = true;
            }
        }
        if (isDroneVisual && ownerFaction == CombatFaction.Enemy && mode == FireMode.Beam)
        {
            DroneLaserProjectileVisual.Spawn(weapon.Data.enemyProjectileVisualPrefab, weapon.GetMuzzlePosition(), fallbackTargetPosition);
        }


        if (firedAny)
        {
            SpawnMuzzleVfx(weapon);
            context.PlayWeaponShot?.Invoke(weapon.Data, weapon.GetMuzzlePosition(), ownerFaction);
        }

        return firedAny;
    }
    private static void SpawnImpactVfx(WeaponDataSO weaponData, Vector2 hitPoint, Vector2 direction)
    {
        if (weaponData == null)
        {
            return;
        }

        // Always emit crisp zero-alloc GPU impact sparks + dynamic hull flash (even if impactVfxPrefab is empty!).
        Color impactTint = new Color(1f, 0.82f, 0.5f, 0.7f);
        string wn = weaponData.name ?? string.Empty;
        Color lightCol = impactTint;
        if (wn.IndexOf("Emp", System.StringComparison.OrdinalIgnoreCase) >= 0) lightCol = new Color(0.46f, 0.62f, 1.0f, 1f);
        else if (wn.IndexOf("Plasma", System.StringComparison.OrdinalIgnoreCase) >= 0 || wn.IndexOf("Plazma", System.StringComparison.OrdinalIgnoreCase) >= 0) lightCol = new Color(0.18f, 0.90f, 1.0f, 1f);
        else if (wn.IndexOf("Green", System.StringComparison.OrdinalIgnoreCase) >= 0) lightCol = new Color(0.28f, 1.0f, 0.45f, 1f);
        else if (wn.IndexOf("Red", System.StringComparison.OrdinalIgnoreCase) >= 0) lightCol = new Color(1.0f, 0.28f, 0.24f, 1f);
        else if (wn.IndexOf("Blue", System.StringComparison.OrdinalIgnoreCase) >= 0 || wn.IndexOf("Lightning", System.StringComparison.OrdinalIgnoreCase) >= 0) lightCol = new Color(0.28f, 0.88f, 1.0f, 1f);
        SpacePointLight2D.Flash(new Vector3(hitPoint.x, hitPoint.y, 0f), lightCol, 1.35f, 5.6f * Mathf.Clamp(weaponData.impactVfxScale, 0.6f, 1.6f), 0.15f);
        Vector2 impactNormal = direction.sqrMagnitude > 0.0001f ? -direction : Vector2.up;
        CombatGpuVfxPool.EmitImpact(hitPoint, impactNormal, lightCol, Mathf.Clamp(weaponData.impactVfxScale, 0.85f, 1.65f));

        if (weaponData.impactVfxPrefab == null)
        {
            return;
        }

        Quaternion rotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.FromToRotation(Vector3.up, direction)
            : Quaternion.identity;
        GameObject effectObject = UnityEngine.Object.Instantiate(
            weaponData.impactVfxPrefab,
            new Vector3(hitPoint.x, hitPoint.y, 0f),
            rotation);
        if (effectObject == null)
        {
            return;
        }

        effectObject.transform.localScale = Vector3.one * Mathf.Max(0.01f, weaponData.impactVfxScale);

        // Brief additive emissive flash on authored prefab impact!
        CombatGlowUtility.AddGlow(
            effectObject.transform,
            "ImpactFlashLight",
            Vector3.zero,
            impactTint,
            diameter: 1.4f * Mathf.Max(0.4f, weaponData.impactVfxScale),
            sortingOrder: 5000,
            lightIntensity: 0f,
            lightRange: 0f);

        ParticleSystem[] particleSystems = effectObject.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            if (particleSystems[i] != null)
            {
                particleSystems[i].Play(true);
            }
        }

        float lifetime = weaponData.impactVfxLifetime;
        if (lifetime <= 0f)
        {
            lifetime = 0.35f;
        }

        UnityEngine.Object.Destroy(effectObject, lifetime);
    }

    private static void SpawnMuzzleVfx(WeaponInstance weapon)
    {
        if (weapon == null || weapon.Data == null || weapon.Data.muzzleVfxPrefab == null)
        {
            return;
        }

        Vector3 position = weapon.GetMuzzlePosition();
        Vector2 direction = weapon.GetForwardDirection();
        Quaternion rotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.FromToRotation(Vector3.up, direction)
            : Quaternion.identity;

        GameObject effectObject = UnityEngine.Object.Instantiate(
            weapon.Data.muzzleVfxPrefab,
            position,
            rotation);
        if (effectObject == null)
        {
            return;
        }

        effectObject.transform.localScale = Vector3.one * Mathf.Max(0.01f, weapon.Data.muzzleVfxScale);
        ParticleSystem[] particleSystems = effectObject.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < particleSystems.Length; i++)
        {
            if (particleSystems[i] != null)
            {
                particleSystems[i].Play(true);
            }
        }

        float lifetime = weapon.Data.muzzleVfxLifetime;
        if (lifetime <= 0f)
        {
            lifetime = 0.25f;
        }

        UnityEngine.Object.Destroy(effectObject, lifetime);
    }

    private bool SpawnProjectile(
        CombatUpdateContext context,
        WeaponInstance weapon,
        CombatFaction ownerFaction,
        Vector2 shotDirection,
        Vector2 originOffset,
        float shotDamage,
        Vector3 fallbackTargetPosition,
        float bonusRange,
        float missileExplosionRadiusBonus)
    {
        if (context.PoolService == null || context.ProjectileRoot == null)
        {
            return false;
        }

        GameObject projectilePrefab = weapon.Data.projectilePrefab;
        if (projectilePrefab == null)
        {
            return false;
        }

        GameObject projectileObject = context.PoolService.Get(projectilePrefab, context.ProjectileRoot);
        if (projectileObject == null)
        {
            return false;
        }

        Vector3 origin = weapon.GetMuzzlePosition();
        origin.x += originOffset.x;
        origin.y += originOffset.y;
        origin.z = 0f;
        projectileObject.transform.position = origin;
        // Brief dynamic muzzle flash illuminating the firing ship's armor plates!
        Color muzzleCol = weapon.Data.fireMode == FireMode.Missile
            ? new Color(1.0f, 0.58f, 0.18f, 1f)
            : (weapon.Data.name != null && weapon.Data.name.IndexOf("Plasma", System.StringComparison.OrdinalIgnoreCase) >= 0
                ? new Color(0.20f, 0.90f, 1.0f, 1f)
                : (weapon.Data.name != null && weapon.Data.name.IndexOf("Emp", System.StringComparison.OrdinalIgnoreCase) >= 0
                    ? new Color(0.48f, 0.60f, 1.0f, 1f)
                    : new Color(1.0f, 0.84f, 0.45f, 1f)));
        SpacePointLight2D.Flash(origin, muzzleCol, 1.25f, 4.8f, 0.11f);
        CombatGpuVfxPool.EmitMuzzle(origin, shotDirection, muzzleCol, 0.95f);
        projectileObject.transform.rotation = Quaternion.FromToRotation(Vector3.up, shotDirection) *
                                              Quaternion.Euler(0f, 0f, weapon.Data.projectileRotationOffset);
        projectileObject.transform.localScale = Vector3.one * Mathf.Max(0.01f, weapon.Data.projectileVisualScale);

        SpriteRenderer renderer = projectileObject.GetComponent<SpriteRenderer>();
        if (renderer != null)
        {
            renderer.sortingOrder = 14;
        }

        if (weapon.Data.projectileTrailPrefab == null)
        {
            ConfigureProjectileTrail(projectileObject, ownerFaction);
        }
        else
        {
            DisableFallbackProjectileTrail(projectileObject);
        }

        ProjectileBehaviour behaviour = projectileObject.GetComponent<ProjectileBehaviour>();
        if (behaviour == null)
        {
            behaviour = projectileObject.AddComponent<ProjectileBehaviour>();
        }

        float baseMaxDistance = weapon.Data.projectileMaxDistance > 0f ? weapon.Data.projectileMaxDistance : weapon.GetEffectiveMaxRange(0f);
        float maxDistance = Mathf.Max(0f, baseMaxDistance * (1f + Mathf.Max(0f, bonusRange)));
        float lifetime = weapon.Data.projectileLifetime;
        if (lifetime <= 0f && maxDistance > 0f && weapon.Data.projectileSpeed > 0f)
        {
            lifetime = maxDistance / weapon.Data.projectileSpeed;
        }

        behaviour.Initialize(
            runtimePoolService: context.PoolService,
            sourcePrefab: projectilePrefab,
            sourceOwner: weapon.OwnerObject,
            sourceFaction: ownerFaction,
            sourceWeaponData: weapon.Data,
            preferredTargetTransform: ownerFaction == CombatFaction.Player
                ? context.PlayerTargetTransform
                : context.EnemyTargetTransform,
            startDirection: shotDirection,
            preferredTargetPoint: fallbackTargetPosition,
            projectileDamage: shotDamage,
            projectileSpeed: Mathf.Max(0.5f, weapon.Data.projectileSpeed),
            projectileMaxDistance: maxDistance,
            projectileLifetime: lifetime,
            sourceImpactVfxPrefab: weapon.Data.impactVfxPrefab,
            sourceImpactVfxLifetime: weapon.Data.impactVfxLifetime,
            sourceImpactVfxScale: weapon.Data.impactVfxScale,
            sourceProjectileTrailPrefab: weapon.Data.projectileTrailPrefab,
            sourceProjectileTrailScale: weapon.Data.projectileTrailScale,
            sourceDetachTrailOnDespawn: weapon.Data.detachTrailOnDespawn,
            sourceDetachedTrailLifetime: weapon.Data.detachedTrailLifetime,
            sourceMissileExplosionRadiusBonus: missileExplosionRadiusBonus);

        CombatLayerUtility.ApplyProjectileLayer(projectileObject, ownerFaction);
        if (EnableWeaponDebugLogs)
        {
            Debug.Log(
                $"{WeaponDebugPrefix} Projectile spawned: muzzle={(weapon.MuzzleTransform != null ? weapon.MuzzleTransform.name : "None")} position={origin} scale={projectileObject.transform.localScale.x:0.###}");
        }
        return true;
    }

    private static void ConfigureProjectileTrail(GameObject projectileObject, CombatFaction ownerFaction)
    {
        if (projectileObject == null)
        {
            return;
        }

        TrailRenderer trail = projectileObject.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            trail = projectileObject.AddComponent<TrailRenderer>();
        }

        trail.time = 0.28f;
        trail.minVertexDistance = 0.02f;
        trail.widthMultiplier = 0.08f;
        trail.autodestruct = false;
        trail.enabled = true;
        trail.emitting = true;
        trail.sortingOrder = 13;
        trail.material = GetProjectileTrailMaterial();
        Color start = ownerFaction == CombatFaction.Player
            ? new Color(0.35f, 0.9f, 1f, 0.95f)
            : new Color(1f, 0.38f, 0.24f, 0.95f);
        Color end = new Color(start.r, start.g, start.b, 0f);
        trail.startColor = start;
        trail.endColor = end;
        trail.Clear();
    }

    private static void DisableFallbackProjectileTrail(GameObject projectileObject)
    {
        if (projectileObject == null)
        {
            return;
        }

        TrailRenderer trail = projectileObject.GetComponent<TrailRenderer>();
        if (trail == null)
        {
            return;
        }

        bool looksLikeGeneratedFallback =
            trail.sharedMaterial == GetProjectileTrailMaterial() ||
            (Mathf.Approximately(trail.time, 0.28f) &&
             Mathf.Approximately(trail.widthMultiplier, 0.08f) &&
             trail.sortingOrder == 13);
        if (!looksLikeGeneratedFallback)
        {
            return;
        }

        trail.emitting = false;
        trail.enabled = false;
        trail.Clear();
    }

    private static Material projectileTrailMaterial;

    private static Material GetProjectileTrailMaterial()
    {
        if (projectileTrailMaterial != null)
        {
            return projectileTrailMaterial;
        }

        Shader shader = Shader.Find("Sprites/Default");
        projectileTrailMaterial = shader != null ? new Material(shader) : null;
        return projectileTrailMaterial;
    }

    private static Vector2 GetMultiShotOriginOffset(Vector2 direction, int shotIndex, int totalShots)
    {
        if (totalShots <= 1)
        {
            return Vector2.zero;
        }

        // ������� ������� ������ ���� ����������� � ����, � �� ����������� ������.
        Vector2 normalizedDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.up;
        Vector2 perpendicular = new Vector2(-normalizedDirection.y, normalizedDirection.x);
        float normalizedIndex = shotIndex - (totalShots - 1) * 0.5f;
        return perpendicular * (normalizedIndex * MultiShotLateralSpacing);
    }

    private bool FireHitscan(
        CombatUpdateContext context,
        WeaponInstance weapon,
        CombatFaction ownerFaction,
        Vector2 shotDirection,
        Vector2 originOffset,
        float shotDamage,
        Vector3 fallbackTargetPosition,
        string sourceEnemyId,
        float bonusRange = 0f)
    {
        Vector3 origin3 = weapon.GetMuzzlePosition();
        origin3.x += originOffset.x;
        origin3.y += originOffset.y;
        origin3.z = 0f;
        Vector2 origin = origin3;

        float range = weapon.GetEffectiveMaxRange(bonusRange);
        if (range <= 0f)
        {
            range = 100f;
        }

        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, shotDirection, range, Physics2D.DefaultRaycastLayers);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D collider = hits[i].collider;
            if (collider == null)
            {
                continue;
            }

            if (IsOwnedCollider(collider, weapon.OwnerObject))
            {
                if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Hitscan ignored {collider.name}: owner collider.");
                continue;
            }

            TeamMember teamMember = ResolveTeamMember(collider);
            if (teamMember == null)
            {
                if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Hitscan ignored {collider.name}: no TeamMember.");
                continue;
            }

            if (ownerFaction != CombatFaction.Neutral && teamMember.Faction == ownerFaction)
            {
                if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Hitscan ignored {collider.name}: same team {ownerFaction}.");
                continue;
            }

            IDamageable damageable = ResolveDamageable(collider);
            if (damageable == null)
            {
                if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Hitscan ignored {collider.name}: no IDamageable.");
                continue;
            }

            DamageInfo info = BuildDamageInfo(
                amount: shotDamage,
                sourceFaction: ownerFaction,
                sourceObject: weapon.OwnerObject,
                weaponData: weapon.Data,
                hitPoint: hits[i].point,
                direction: shotDirection);
            string hitObjectName = collider.gameObject.name;
            info.HitShieldSurface = hitObjectName.IndexOf("shield", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    hitObjectName.IndexOf("aura", StringComparison.OrdinalIgnoreCase) >= 0;

            damageable.TakeDamage(info);
            SpawnImpactVfx(weapon.Data, hits[i].point, shotDirection);

            if (weapon.Data.fireMode == FireMode.Beam)
            {
                bool isLightning = weapon.Data.name.IndexOf("Lightning", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   weapon.Data.name.IndexOf("Дуговой", StringComparison.OrdinalIgnoreCase) >= 0;
                SpawnBeamOrLightningVfx(origin, hits[i].point, isLightning);
                if (isLightning)
                {
                    int totalJumps = 2 + (ownerFaction == CombatFaction.Player && context.Player != null ? context.Player.BonusChainTargets : 0);
                    TriggerChainLightning(context, weapon, ownerFaction, hits[i].point, teamMember, shotDamage * 0.65f, totalJumps);
                }
            }
            if (EnableWeaponDebugLogs) Debug.Log($"{WeaponDebugPrefix} Hitscan damage applied to {collider.name}: {shotDamage:0.##}");

            if (ownerFaction == CombatFaction.Enemy)
            {
                context.Player.HitFlashTimer = 1f;
                string sourceId = string.IsNullOrEmpty(sourceEnemyId) ? "Enemy" : sourceEnemyId;
                context.LogMessage?.Invoke(sourceId + context.Localize("log_enemy_hits") + Mathf.RoundToInt(shotDamage), "hit");
            }
            else
            {
                EnemyShip hitEnemy = FindEnemyByTeamMember(context.Enemies, teamMember);
                if (hitEnemy != null)
                {
                    hitEnemy.HitFlashTimer = 1f;
                    context.LogMessage?.Invoke(context.Localize("log_hit") + hitEnemy.Id + context.Localize("log_for") + Mathf.RoundToInt(shotDamage), "hit");
                }
                else
                {
                    context.LogMessage?.Invoke(context.Localize("log_hit") + Mathf.RoundToInt(shotDamage), "hit");
                }
            }

            return true;
        }

        if (ownerFaction == CombatFaction.Enemy)
        {
            return false;
        }

        context.LogMessage?.Invoke(context.Localize("log_shot_missed"), "miss");
        return false;
    }

    private static readonly Collider2D[] ChainOverlapBuffer = new Collider2D[32];
    private static readonly HashSet<TeamMember> ChainHitSet = new HashSet<TeamMember>();

    private static void TriggerChainLightning(
        CombatUpdateContext context,
        WeaponInstance weapon,
        CombatFaction ownerFaction,
        Vector2 originPoint,
        TeamMember primaryTarget,
        float chainDamage,
        int maxJumps)
    {
        if (maxJumps <= 0 || chainDamage <= 0f) return;

        int hitCount = Physics2D.OverlapCircleNonAlloc(originPoint, 6.0f, ChainOverlapBuffer);
        Vector2 currentOrigin = originPoint;
        int jumps = 0;
        ChainHitSet.Clear();
        if (primaryTarget != null) ChainHitSet.Add(primaryTarget);

        for (int i = 0; i < hitCount && jumps < maxJumps; i++)
        {
            Collider2D col = ChainOverlapBuffer[i];
            if (col == null || IsOwnedCollider(col, weapon.OwnerObject)) continue;
            TeamMember tm = ResolveTeamMember(col);
            if (tm == null || ChainHitSet.Contains(tm)) continue;
            if (ownerFaction != CombatFaction.Neutral && tm.Faction == ownerFaction) continue;
            IDamageable dmg = ResolveDamageable(col);
            if (dmg == null) continue;

            ChainHitSet.Add(tm);
            Vector2 targetPt = col.bounds.center;
            Vector2 dir = (targetPt - currentOrigin).sqrMagnitude > 0.001f ? (targetPt - currentOrigin).normalized : Vector2.up;
            dmg.TakeDamage(BuildDamageInfo(chainDamage, ownerFaction, weapon.OwnerObject, weapon.Data, targetPt, dir));
            SpawnBeamOrLightningVfx(currentOrigin, targetPt, true);
            SpawnImpactVfx(weapon.Data, targetPt, dir);
            currentOrigin = targetPt;
            jumps++;
        }
    }

    private static Material sharedAdditiveBeamMat;

    private static Material GetAdditiveBeamMaterial()
    {
        if (sharedAdditiveBeamMat == null)
        {
            Shader addSh = Shader.Find("SpaceFrontier/AdditiveGlow2D");
            if (addSh == null) addSh = Shader.Find("Sprites/Default");
            if (addSh != null)
            {
                sharedAdditiveBeamMat = new Material(addSh) { hideFlags = HideFlags.HideAndDontSave };
                if (sharedAdditiveBeamMat.HasProperty("_Intensity"))
                {
                    sharedAdditiveBeamMat.SetFloat("_Intensity", 1.28f);
                }
            }
        }
        return sharedAdditiveBeamMat;
    }

    private static void SpawnBeamOrLightningVfx(Vector2 start, Vector2 end, bool isLightning)
    {
        GameObject go = new GameObject(isLightning ? "LightningArcVFX" : "BeamVFX");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.sortingOrder = 18;
        Material addMat = GetAdditiveBeamMaterial();
        if (addMat != null) lr.sharedMaterial = addMat;

        // Warp-style travelling glints racing from muzzle -> target along every beam & lightning bolt!
        Color beamLightCol = isLightning ? new Color(0.32f, 0.92f, 1f, 1f) : new Color(0.24f, 0.88f, 1f, 1f);
        Vector3 bStart = new Vector3(start.x, start.y, 0f);
        Vector3 bEnd = new Vector3(end.x, end.y, 0f);
        SpacePointLight2D.FlashSweep(bStart, bEnd, beamLightCol, isLightning ? 1.55f : 1.15f, 6.2f, isLightning ? 0.16f : 0.18f);
        SpacePointLight2D.Flash(bEnd, beamLightCol, isLightning ? 1.45f : 1.05f, 6.4f, 0.14f);
        go.transform.position = Vector3.zero;
        if (isLightning)
        {
            const int segs = 10;
            lr.positionCount = segs + 1;
            // Core line trimmed 30% thinner while keeping the wide electric halo untouched
            lr.startWidth = 0.15f;
            lr.endWidth = 0.10f;
            lr.startColor = new Color(0.55f, 0.96f, 1f, 0.95f);
            lr.endColor = new Color(0.18f, 0.78f, 1f, 0.88f);

            // Bright crisp outer glow halo behind the Tesla bolt
            GameObject glowGo = new GameObject("LightningHalo");
            glowGo.transform.SetParent(go.transform, false);
            LineRenderer halo = glowGo.AddComponent<LineRenderer>();
            halo.useWorldSpace = true;
            halo.sortingOrder = 17;
            if (addMat != null) halo.sharedMaterial = addMat;
            halo.positionCount = segs + 1;
            halo.startWidth = 0.52f;
            halo.endWidth = 0.34f;
            halo.startColor = new Color(0.12f, 0.76f, 1f, 0.42f);
            halo.endColor = new Color(0.10f, 0.52f, 1f, 0.32f);

            Vector2 delta = end - start;
            Vector2 perp = new Vector2(-delta.y, delta.x).normalized;
            float dist = delta.magnitude;
            for (int s = 0; s <= segs; s++)
            {
                float t = (float)s / segs;
                Vector2 pt = Vector2.Lerp(start, end, t);
                if (s > 0 && s < segs)
                {
                    float jitter = UnityEngine.Random.Range(-1f, 1f) * Mathf.Min(0.45f, dist * 0.09f);
                    pt += perp * jitter;
                }
                Vector3 pos3 = new Vector3(pt.x, pt.y, 0f);
                lr.SetPosition(s, pos3);
                halo.SetPosition(s, pos3);
            }
            UnityEngine.Object.Destroy(go, 0.14f);
        }
        else
        {
            lr.positionCount = 2;
            lr.startWidth = 0.14f;
            lr.endWidth = 0.11f;
            // Equally vivid from muzzle to target (no dim end at the enemy ship!)
            lr.startColor = new Color(0.32f, 0.94f, 1f, 0.96f);
            lr.endColor = new Color(0.45f, 0.96f, 1f, 0.95f);
            lr.SetPosition(0, new Vector3(start.x, start.y, 0f));
            lr.SetPosition(1, new Vector3(end.x, end.y, 0f));
            UnityEngine.Object.Destroy(go, 0.12f);
        }
    }

    private static EnemyShip FindEnemyByTeamMember(List<EnemyShip> enemies, TeamMember teamMember)
    {
        if (enemies == null || teamMember == null)
        {
            return null;
        }

        Transform teamTransform = teamMember.transform;
        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy == null || enemy.Transform == null)
            {
                continue;
            }

            if (teamTransform == enemy.Transform || teamTransform.IsChildOf(enemy.Transform))
            {
                return enemy;
            }
        }

        return null;
    }

    private static bool IsOwnedCollider(Collider2D collider, GameObject ownerObject)
    {
        if (collider == null || ownerObject == null)
        {
            return false;
        }

        Transform ownerTransform = ownerObject.transform;
        return collider.transform == ownerTransform || collider.transform.IsChildOf(ownerTransform);
    }

    private static TeamMember ResolveTeamMember(Collider2D collider)
    {
        if (collider == null)
        {
            return null;
        }

        Transform hierarchyRoot = collider.transform.root;
        TeamMember rootMember = hierarchyRoot != null ? hierarchyRoot.GetComponent<TeamMember>() : null;
        return rootMember != null ? rootMember : collider.GetComponentInParent<TeamMember>();
    }

    private static IDamageable ResolveDamageable(Collider2D collider)
    {
        if (collider == null)
        {
            return null;
        }

        Transform hierarchyRoot = collider.transform.root;
        IDamageable rootDamageable = hierarchyRoot != null ? hierarchyRoot.GetComponent<IDamageable>() : null;
        return rootDamageable != null ? rootDamageable : collider.GetComponentInParent<IDamageable>();
    }

    private static DamageInfo BuildDamageInfo(
        float amount,
        CombatFaction sourceFaction,
        GameObject sourceObject,
        WeaponDataSO weaponData,
        Vector2 hitPoint,
        Vector2 direction)
    {
        return new DamageInfo
        {
            Amount = Mathf.Max(0f, amount),
            SourceFaction = sourceFaction,
            Source = sourceObject,
            WeaponData = weaponData,
            HitPoint = hitPoint,
            Direction = direction
        };
    }

private void ApplyDamageToPlayer(CombatUpdateContext context, DamageInfo info, string enemyId)
    {
        if (context == null || context.Player == null)
        {
            return;
        }
        ShipDamageReceiver receiver = context.EnemyTargetDamageReceiver != null
            ? context.EnemyTargetDamageReceiver
            : context.Player.DamageReceiver;
        receiver?.TakeDamage(info);
        if (receiver == context.Player.DamageReceiver)
        {
            context.Player.HitFlashTimer = 1f;
        }
        context.LogMessage?.Invoke(enemyId + context.Localize("log_enemy_hits") + Mathf.RoundToInt(info.Amount), "hit");
    }

    private static ModuleState GetWeaponControlModule(List<ModuleState> modules)
    {
        if (modules == null)
        {
            return null;
        }

        for (int i = 0; i < modules.Count; i++)
        {
            if (modules[i].Type == ModuleType.Weapon)
            {
                return modules[i];
            }
        }

        return null;
    }

    private static CombatFaction ResolveOwnerFaction(WeaponInstance weapon)
    {
        if (weapon?.OwnerObject != null)
        {
            TeamMember member = weapon.OwnerObject.GetComponentInParent<TeamMember>();
            if (member != null)
            {
                return member.Faction;
            }
        }

        return weapon != null ? weapon.OwnerFaction : CombatFaction.Neutral;
    }

    private void CleanupDestroyedEnemies(CombatUpdateContext context)
    {
        for (int i = context.Enemies.Count - 1; i >= 0; i--)
        {
            EnemyShip enemy = context.Enemies[i];
            if (enemy == null || enemy.IsAlive())
            {
                continue;
            }

            HandleEnemyDestroyed(context, enemy);
        }
    }

    private static float ComputePlayerPowerScore(CombatUpdateContext context)
    {
        if (context == null || context.Player == null)
        {
            return 220f;
        }

        float ehp = Mathf.Max(100f, context.Player.MaxShield + context.Player.MaxArmor + context.Player.MaxHull);
        float dps = 0f;
        if (context.EquipmentState != null && context.EquipmentState.RuntimeWeapons != null)
        {
            for (int i = 0; i < context.EquipmentState.RuntimeWeapons.Count; i++)
            {
                WeaponInstance w = context.EquipmentState.RuntimeWeapons[i];
                if (w == null || w.Data == null) continue;
                float cd = Mathf.Max(0.15f, w.EffectiveCooldown > 0.05f ? w.EffectiveCooldown : w.Data.cooldown);
                dps += (Mathf.Max(1f, w.Data.damage) / cd) * Mathf.Max(1f, context.Player.DamageMultiplier);
            }
        }

        return Mathf.Max(140f, ehp * 0.04f + dps * 1.6f + Mathf.Max(1, context.Player.Level) * 24f);
    }

    private static float ComputeEnemyPowerScore(EnemyShip enemy)
    {
        if (enemy == null)
        {
            return 80f;
        }

        float ehp = Mathf.Max(20f, enemy.MaxShield + enemy.MaxArmor + enemy.MaxHull);
        float dmg = Mathf.Max(4f, enemy.Damage);
        float tierBonus = (enemy.IsElite ? 65f : 0f) + (enemy.IsBoss ? 240f : 0f);
        return Mathf.Max(30f, ehp * 0.055f + dmg * 2.2f + tierBonus);
    }

    private void HandleEnemyDestroyed(CombatUpdateContext context, EnemyShip enemy)
    {
        context.LogMessage?.Invoke(enemy.Id + context.Localize("log_destroyed"), "warning");
        float baseScore = enemy.ScoreValue > 0 ? enemy.ScoreValue : 36f;
        float rawXp = baseScore * 0.48f + Mathf.Max(0, context.Wave) * 2f;
        float playerPower = ComputePlayerPowerScore(context);
        float enemyPower = ComputeEnemyPowerScore(enemy);
        float powerRatio = Mathf.Clamp(Mathf.Pow(enemyPower / Mathf.Max(1f, playerPower), 0.55f), 0.25f, 2.25f);
        int reward = Mathf.Max(3, Mathf.RoundToInt(rawXp * powerRatio));

        float playerShare = 1f;
        if (enemy.TotalDamageContributed > 0f)
        {
            playerShare = Mathf.Clamp01(enemy.PlayerDamageContributed / enemy.TotalDamageContributed);
            playerShare = Mathf.Max(0.2f, playerShare);
        }

        int playerReward = reward > 0
            ? Mathf.Clamp(Mathf.CeilToInt(reward * playerShare), 1, reward)
            : 0;
        if (GameSettingsService.ArcaneSurvivalMode && context.SpawnSurvivalXpPickup != null)
        {
            int instantXp = Mathf.Max(2, playerReward / 4);
            int orbXp = Mathf.Max(8, playerReward - instantXp);
            context.Player.AddExperience(instantXp);
            if (enemy.Transform != null)
            {
                context.SpawnSurvivalXpPickup.Invoke(enemy.Transform.position, enemy, orbXp);
            }
        }
        else if (context.SpawnHybridXpPickup != null && enemy.Transform != null)
        {
            // Hybrid XP loop (best retention feel): 30% instant + 70% collectible glowing orbs!
            int instantXp = Mathf.Max(1, Mathf.RoundToInt(playerReward * 0.30f));
            int orbXp = Mathf.Max(0, playerReward - instantXp);
            context.Player.AddExperience(instantXp);
            if (orbXp > 0)
            {
                context.SpawnHybridXpPickup.Invoke(enemy.Transform.position, enemy, orbXp);
            }
        }
        else
        {
            context.Player.AddExperience(playerReward);
        }
        if (enemy.Transform != null)
        {
            bool bigKill = enemy.IsElite || enemy.IsBoss;
            // Volatile kamikaze drones also blast the player if shot down right next to the hull!
            if (enemy.IsKamikaze && context.Player != null && context.Player.Transform != null)
            {
                Vector3 toPlayer = context.Player.Transform.position - enemy.Transform.position;
                float proxRadius = Mathf.Max(4.2f, enemy.KamikazeImpactRadius + 0.8f);
                if (toPlayer.sqrMagnitude <= proxRadius * proxRadius && context.Player.DamageReceiver != null)
                {
                    float proxDmg = Mathf.Max(35f, enemy.KamikazeImpactDamage * 0.35f);
                    DamageInfo blastInfo = BuildDamageInfo(
                        proxDmg,
                        CombatFaction.Enemy,
                        enemy.Transform.gameObject,
                        null,
                        context.Player.Transform.position,
                        toPlayer.sqrMagnitude > 0.0001f ? toPlayer.normalized : Vector3.up);
                    context.Player.DamageReceiver.TakeDamage(blastInfo);
                    context.Player.HitFlashTimer = 1f;
                    FloatingTextService.Spawn(context.Player.Transform.position, "ДЕТОНАЦИЯ! -" + Mathf.RoundToInt(proxDmg), new Color(1f, 0.45f, 0.14f, 1f), 1.15f);
                    context.CameraShake?.Invoke(toPlayer, 0.9f);
                }
            }
            ShipDeathExplosionVfx.Spawn(enemy.Transform, ResolveEnemyVisualRadius(enemy));
            CombatJuiceAudio.PlayExplosion(bigKill);
            if (bigKill)
            {
                CombatJuiceAudio.TriggerHitStop(enemy.IsBoss ? 0.085f : 0.042f);
                context.CameraShake?.Invoke(Vector2.up, enemy.IsBoss ? 1.45f : 0.78f);
            }
            context.SpawnScrapPickup?.Invoke(enemy.Transform.position, enemy);
        }
        context.Enemies.Remove(enemy);

        if (enemy.Transform != null)
        {
            if (enemy.Prefab != null && context.PoolService != null)
            {
                context.PoolService.Return(enemy.Prefab, enemy.Transform.gameObject);
            }
            else
            {
                UnityEngine.Object.Destroy(enemy.Transform.gameObject);
            }
        }

        if (context.TargetEnemy == enemy)
        {
            context.TargetEnemy = context.Enemies.Count > 0 ? context.Enemies[0] : null;
        }

        if (context.Player.Experience >= context.Player.ExperienceToNext)
        {
            levelUpRequested = true;
        }
    }

    private static float ResolveEnemyVisualRadius(EnemyShip enemy)
    {
        if (enemy == null)
        {
            return 0.8f;
        }

        if (enemy.BodyRenderer != null)
        {
            Bounds bounds = enemy.BodyRenderer.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y, 0.55f);
        }

        if (enemy.Transform != null)
        {
            Vector3 scale = enemy.Transform.lossyScale;
            return Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), 0.55f);
        }

        return 0.8f;
    }


private static Vector3 ResolveShipAimPoint(Transform targetTransform, Transform sourceTransform, int weaponIndex)
    {
        if (targetTransform == null)
        {
            return sourceTransform != null ? sourceTransform.position : Vector3.zero;
        }

        int timeBucket = Mathf.FloorToInt(Time.time / EnemyAimPointRetargetInterval);
        int baseSeed = targetTransform.GetHashCode() * 397;
        baseSeed ^= (sourceTransform != null ? sourceTransform.GetHashCode() : 0) * 17;
        baseSeed ^= weaponIndex * 7919;
        baseSeed ^= timeBucket * 104729;

        Collider2D[] colliders = targetTransform.GetComponentsInChildren<Collider2D>(true);
        int validColliderCount = 0;
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider2D collider = colliders[i];
            if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger)
            {
                validColliderCount++;
            }
        }

        if (validColliderCount > 0)
        {
            int selectedIndex = PositiveModulo(baseSeed, validColliderCount);
            int currentIndex = 0;
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D collider = colliders[i];
                if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy || collider.isTrigger)
                {
                    continue;
                }
                if (currentIndex != selectedIndex)
                {
                    currentIndex++;
                    continue;
                }
                Bounds bounds = collider.bounds;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float x = Hash01(baseSeed + attempt * 31);
                    float y = Hash01(baseSeed + attempt * 47 + 11);
                    Vector2 candidate = new Vector2(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, x),
                        Mathf.Lerp(bounds.min.y, bounds.max.y, y));
                    if (collider.OverlapPoint(candidate))
                    {
                        return candidate;
                    }
                }
                return collider.ClosestPoint(bounds.center);
            }
        }

        SpriteRenderer[] renderers = targetTransform.GetComponentsInChildren<SpriteRenderer>(true);
        Bounds visualBounds = new Bounds(targetTransform.position, Vector3.zero);
        bool hasVisualBounds = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer renderer = renderers[i];
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.sprite == null)
            {
                continue;
            }
            if (!hasVisualBounds)
            {
                visualBounds = renderer.bounds;
                hasVisualBounds = true;
            }
            else
            {
                visualBounds.Encapsulate(renderer.bounds);
            }
        }

        if (hasVisualBounds)
        {
            return new Vector3(
                Mathf.Lerp(visualBounds.min.x, visualBounds.max.x, Hash01(baseSeed + 101)),
                Mathf.Lerp(visualBounds.min.y, visualBounds.max.y, Hash01(baseSeed + 151)),
                targetTransform.position.z);
        }

        return targetTransform.position;
    }

    private static int PositiveModulo(int value, int length)
    {
        if (length <= 0)
        {
            return 0;
        }

        int result = value % length;
        return result < 0 ? result + length : result;
    }

    private static float Hash01(int value)
    {
        return Mathf.Repeat(Mathf.Sin(value * 12.9898f) * 43758.5453f, 1f);
    }


private static Transform ResolveEnemyTargetTransform(CombatUpdateContext context)
    {
        if (context == null)
        {
            return null;
        }

        if (context.EnemyTargetTransform != null && context.Player != null && context.Player.Transform != null)
        {
            float distToStation = (context.EnemyTargetTransform.position - context.Player.Transform.position).sqrMagnitude;
            if (distToStation <= 14f * 14f)
            {
                return context.Player.Transform;
            }
            return context.EnemyTargetTransform;
        }

        return context.EnemyTargetTransform != null
            ? context.EnemyTargetTransform
            : context.Player != null ? context.Player.Transform : null;
    }
}


