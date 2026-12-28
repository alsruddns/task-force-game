using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum Order { Stop, Hold, Attack, Hunt, Move }

    public sealed class Combatant : MonoBehaviour
    {
        public int Maximum => roleStats.HasValue
            ? VitalMaximum(roleStats.Value.Health, GrowthAttribute.Health, externalHealth, 1)
            : miniBossHealth > 0 ? miniBossHealth : stats.health;
        public int MaximumEnergy => roleStats.HasValue
            ? VitalMaximum(roleStats.Value.Energy, GrowthAttribute.Energy, externalEnergy, 0) : 0;
        private UnitProgression progression;
        private int externalHealth, externalEnergy;

        private int VitalMaximum(int baseline, GrowthAttribute attribute, int external, int minimum) =>
            (int)System.Math.Clamp((long)baseline + AttributeRank(attribute) * GrowthInvestment.VitalPerRank + external,
                minimum, int.MaxValue);

        private int AttributeRank(GrowthAttribute attribute) => progression?.AttributeRank(attribute) ?? 0;

        internal double RecoveryRate(GrowthAttribute attribute) =>
            MatchCoreRules.RecoveryPerSecond + AttributeRank(attribute) * GrowthInvestment.RecoveryPerRank;

        internal int Defense => roleStats.HasValue
            ? GrowthInvestment.BaseDefense + AttributeRank(GrowthAttribute.Defense) * GrowthInvestment.DefensePerRank : 0;

        internal float StatusReduction => AttributeRank(GrowthAttribute.Defense) * GrowthInvestment.StatusReductionPerRank;

        internal float WalkSpeed => roleStats.GetValueOrDefault().WalkSpeed +
            AttributeRank(GrowthAttribute.Mobility) * GrowthInvestment.MovementStatPerRank * Map01Layout.MetersPerSecondPerStat;

        private bool CanInvest => Alive && progression != null &&
            encounter.WaveDemo?.Status.Phase != WavePhase.Cleared && !GetComponent<SquadUnit>().HasExtracted;

        internal InvestmentResult InvestSkill(GrowthSkill skill, int expectedRank) =>
            CanInvest ? progression.InvestSkill(skill, expectedRank) : InvestmentResult.Inactive;

        internal InvestmentResult InvestAttribute(GrowthAttribute attribute, int expectedRank)
        {
            if (!CanInvest) return InvestmentResult.Inactive;
            var result = progression.InvestAttribute(attribute, expectedRank);
            if (result != InvestmentResult.Applied) return result;
            switch (attribute)
            {
                case GrowthAttribute.Health:
                    health = System.Math.Min(Maximum, health + GrowthInvestment.VitalPerRank);
                    break;
                case GrowthAttribute.Energy:
                    Energy = System.Math.Min(MaximumEnergy, Energy + GrowthInvestment.VitalPerRank);
                    break;
                case GrowthAttribute.Mobility:
                    navigation.SetWalkSpeed(WalkSpeed);
                    break;
            }
            progression.PublishInvestment();
            if (attribute == GrowthAttribute.Health || attribute == GrowthAttribute.Energy) HealthChanged?.Invoke();
            return result;
        }

        internal void SetExternalVitalModifiers(int maximumHealth, int maximumEnergy)
        {
            if (!roleStats.HasValue) return;
            externalHealth = maximumHealth;
            externalEnergy = maximumEnergy;
            health = System.Math.Min(Maximum, health);
            Energy = System.Math.Min(MaximumEnergy, Energy);
            HealthChanged?.Invoke();
        }
        public double CurrentHealth => health;
        public double Energy { get; private set; }
        internal int MonsterGrade => stats.monsterGrade;
        private MatchCoreRules.RoleStats? roleStats;
        private double health;
        public bool IsMiniBoss => miniBossHealth > 0;
        private int miniBossHealth;
        public int Health => (int)System.Math.Ceiling(health);
        public Combatant Target { get; private set; }
        public Order Current { get; private set; }
        public bool Enemy => navigation == null;
        public bool Alive => Health > 0 && isActiveAndEnabled;
        public int Requests { get; private set; }
        public bool IsProne { get; private set; }
        public float AttackRange => encounter.Config.riflemanRange.Resolve(hasRiflemanRange, IsProne, stats.range);
        private bool hasRiflemanRange;

        internal event System.Action HealthChanged;
        internal event System.Action InfectionChanged;
        private InfectionState infection;
        private bool wasInfected;
        internal bool IsInfected => Alive && infection.ActiveAt(Time.timeAsDouble);
        internal event System.Action<Combatant, int> Defeated;
        private readonly DefeatReward reward = new();

        private Encounter encounter;
        private UnitNavigation navigation;
        private NavMeshAgent agent;
        private CombatSettings.Stats stats;
        private float nextHit, nextPath, nextHoldScan;
        private int generation, targetGeneration;
        private int obstacles;

        internal void Initialize(Encounter owner, UnitNavigation movement, int bossHealth = 0)
        {
            encounter = owner;
            obstacles = LayerMask.GetMask("Obstacle");
            navigation = movement;
            agent = GetComponent<NavMeshAgent>();
            stats = Enemy ? owner.Config.infected : owner.Config.soldier;
            roleStats = !Enemy && owner.CoreMatch
                ? MatchCoreRules.ForRole(GetComponent<SquadUnit>().DeploymentMember?.RoleId) : null;
            progression = roleStats.HasValue ? GetComponent<SquadUnit>().Progression : null;
            externalHealth = externalEnergy = 0;
            if (roleStats.HasValue) navigation.SetWalkSpeed(WalkSpeed);
            hasRiflemanRange = !Enemy && owner.Config.riflemanRange.AppliesTo(GetComponent<SquadUnit>().DeploymentMember?.RoleId);
            infection.Clear();
            wasInfected = false;
            IsProne = false;
            generation++;
            if (Enemy) reward.BeginLife(generation);
            miniBossHealth = Enemy ? bossHealth : 0;
            health = Maximum;
            Energy = MaximumEnergy;
            nextHit = nextPath = Requests = 0;
            SetOrder(Enemy ? Order.Hunt : Order.Stop);
        }

        internal bool ToggleProne()
        {
            if (Enemy || !Alive) return false;
            IsProne = !IsProne;
            if (IsProne) navigation.CancelSprint();
            return true;
        }

        internal void ToggleSprint()
        {
            if (!Enemy && Alive && !IsProne) navigation.ToggleSprint();
        }

        private void Halt()
        {
            if (navigation != null) navigation.Stop();
            else if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.velocity = Vector3.zero;
            }
        }

        public void SetOrder(Order order, Combatant target = null)
        {
            if (!Alive) return;
            if (!Enemy && order == Order.Attack &&
                (target == null || !target.Enemy || !target.Alive || !InRange(target) || !encounter.IsSpotted(target)))
                return;
            if (order != Order.Move) Halt();
            Current = order;
            Target = target;
            targetGeneration = target != null ? target.generation : 0;
            nextPath = 0;
            nextHoldScan = 0;
        }

        internal bool TryCureInfection()
        {
            if (!IsInfected) return false;
            ClearInfection();
            return true;
        }

        internal void ReceiveEnemyHit(int amount)
        {
            if (!Alive || Enemy || amount <= 0) return;
            Damage(Mathf.Max(1, amount - Defense));
            if (Alive && infection.TryApply(encounter.InfectionSettings, Time.timeAsDouble, UnityEngine.Random.value, StatusReduction))
            {
                wasInfected = true;
                InfectionChanged?.Invoke();
            }
        }

        private void OnDisable() => ClearInfection();

        private void ClearInfection()
        {
            infection.Clear();
            if (!wasInfected) return;
            wasInfected = false;
            InfectionChanged?.Invoke();
        }

        internal bool TryHeal(int amount)
        {
            if (!Alive || amount <= 0 || health >= Maximum) return false;
            health = System.Math.Min(Maximum, health + amount);
            HealthChanged?.Invoke();
            return true;
        }

        public void Damage(int amount)
        {
            if (!Alive || amount <= 0) return;
            health = System.Math.Max(0, health - amount);
            HealthChanged?.Invoke();
            if (Health > 0) return;
            Halt();
            Target = null;
            gameObject.SetActive(false);
            if (Enemy)
            {
                Defeated?.Invoke(this, generation);
                encounter.Recycle(this);
            }
        }

        internal bool TryClaimDefeat(int defeatedGeneration) =>
            Enemy && Health == 0 && reward.TryClaim(defeatedGeneration);

        private bool HasEnemyAttackLine(Combatant other) =>
            !Physics.Linecast(transform.position + Vector3.up, other.transform.position + Vector3.up, obstacles);

        internal bool TrySpendEnergy(int amount)
        {
            if (!Alive || amount <= 0 || amount > Energy) return false;
            Energy -= amount;
            HealthChanged?.Invoke();
            return true;
        }

        internal void Recover(float seconds)
        {
            if (!roleStats.HasValue || !Alive || !float.IsFinite(seconds) || seconds <= 0) return;
            if (health >= Maximum && Energy >= MaximumEnergy) return;
            int visibleHealth = Health;
            int visibleEnergy = (int)System.Math.Ceiling(Energy);
            health = System.Math.Min(Maximum, health + seconds * RecoveryRate(GrowthAttribute.Health));
            Energy = System.Math.Min(MaximumEnergy, Energy + seconds * RecoveryRate(GrowthAttribute.Energy));
            if (Health != visibleHealth || (int)System.Math.Ceiling(Energy) != visibleEnergy)
                HealthChanged?.Invoke();
        }

        private void Update()
        {
            if (encounter != null && encounter.WaveDemo?.Status.Phase != WavePhase.Cleared)
                Recover(Time.deltaTime);
            if (wasInfected && encounter.WaveDemo?.Status.Phase != WavePhase.Cleared)
            {
                if (!IsInfected) ClearInfection();
                else Damage(infection.Tick(Time.timeAsDouble));
            }
            if (!Alive || Current == Order.Stop || Current == Order.Move) return;
            if (!Enemy)
            {
                UpdatePlayerAttack();
                return;
            }
            if (Target == null || !Target.Alive || Target.generation != targetGeneration)
            {
                if (Current == Order.Attack)
                {
                    SetOrder(Order.Stop);
                    return;
                }
                Target = null;
                float best = encounter.Config.detection;
                foreach (var other in encounter.Actors)
                {
                    if (!other.Alive || other.Enemy == Enemy) continue;
                    float distance = Vector3.Distance(transform.position, other.transform.position);
                    if (distance > best) continue;
                    best = distance;
                    Target = other;
                    targetGeneration = other.generation;
                }
                if (Target == null)
                {
                    if (agent.hasPath || agent.pathPending) Halt();
                    return;
                }
                nextPath = 0;
            }

            if (InRange(Target) && HasEnemyAttackLine(Target))
            {
                if (agent.hasPath || agent.pathPending) Halt();
                if (Time.time >= nextHit)
                {
                    nextHit = Time.time + stats.interval;
                    Target.ReceiveEnemyHit(stats.damage);
                }
            }
            else if (Current != Order.Hold && Time.time >= nextPath && agent.isOnNavMesh && !agent.pathPending)
            {
                nextPath = Time.time + encounter.Config.repath;
                agent.isStopped = false;
                agent.SetDestination(Target.transform.position);
                Requests++;
            }
        }

        private void UpdatePlayerAttack()
        {
            if (Time.time < nextHit) return;

            if (Target == null || !Target.Alive || Target.generation != targetGeneration ||
                !InRange(Target) || !encounter.IsSpotted(Target))
            {
                Target = null;
                if (Current == Order.Attack)
                {
                    SetOrder(Order.Stop);
                    return;
                }
            }

            if (Current == Order.Hold && Target == null)
            {
                if (Time.time < nextHoldScan) return;
                nextHoldScan = Time.time + encounter.VisionSettings.scanInterval;
                FindHoldTarget();
            }

            if (Target == null) return;
            nextHit = Time.time + stats.interval;
            Target.Damage(stats.damage);
        }

        private void FindHoldTarget()
        {
            Target = null;
            float best = AttackRange * AttackRange;
            foreach (var candidate in encounter.Actors)
            {
                if (!candidate.Enemy || !candidate.Alive) continue;
                float distance = (transform.position - candidate.transform.position).sqrMagnitude;
                if (distance > best || !encounter.IsSpotted(candidate)) continue;
                best = distance;
                Target = candidate;
                targetGeneration = candidate.generation;
            }
        }

        private bool InRange(Combatant other)
        {
            float range = AttackRange;
            return (transform.position - other.transform.position).sqrMagnitude <= range * range;
        }
    }
}
