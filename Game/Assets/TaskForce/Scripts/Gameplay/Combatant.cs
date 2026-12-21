using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    public enum Order { Stop, Hold, Attack, Hunt, Move }

    public sealed class Combatant : MonoBehaviour
    {
        public int Maximum => stats.health;
        public int Health { get; private set; }
        public Combatant Target { get; private set; }
        public Order Current { get; private set; }
        public bool Enemy => navigation == null;
        public bool Alive => Health > 0 && isActiveAndEnabled;
        public int Requests { get; private set; }
        public bool IsProne { get; private set; }
        public float AttackRange => encounter.Config.riflemanRange.Resolve(hasRiflemanRange, IsProne, stats.range);
        private bool hasRiflemanRange;

        internal event System.Action<Combatant, int> Defeated;
        private readonly DefeatReward reward = new();

        private Encounter encounter;
        private UnitNavigation navigation;
        private NavMeshAgent agent;
        private CombatSettings.Stats stats;
        private float nextHit, nextPath;
        private int generation, targetGeneration;
        private int obstacles;

        internal void Initialize(Encounter owner, UnitNavigation movement)
        {
            encounter = owner;
            obstacles = LayerMask.GetMask("Obstacle");
            navigation = movement;
            agent = GetComponent<NavMeshAgent>();
            stats = Enemy ? owner.Config.infected : owner.Config.soldier;
            hasRiflemanRange = !Enemy && owner.Config.riflemanRange.AppliesTo(GetComponent<SquadUnit>().DeploymentMember?.RoleId);
            IsProne = false;
            generation++;
            if (Enemy) reward.BeginLife(generation);
            Health = stats.health;
            nextHit = nextPath = Requests = 0;
            SetOrder(Enemy ? Order.Hunt : Order.Stop);
        }

        internal bool ToggleProne()
        {
            if (Enemy || !Alive) return false;
            IsProne = !IsProne;
            return true;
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
            if (order != Order.Move) Halt();
            Current = order;
            Target = target;
            targetGeneration = target != null ? target.generation : 0;
            nextPath = 0;
        }

        public void Damage(int amount)
        {
            if (!Alive || amount <= 0) return;
            Health = Mathf.Max(0, Health - amount);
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

        private bool Visible(Combatant other) =>
            !Physics.Linecast(transform.position + Vector3.up, other.transform.position + Vector3.up, obstacles);

        private void Update()
        {
            if (Current == Order.Stop || Current == Order.Move) return;
            if (Target == null || !Target.Alive || Target.generation != targetGeneration ||
                (Current == Order.Hold && (!InRange(Target) || !Visible(Target))))
            {
                if (Current == Order.Attack)
                {
                    SetOrder(Order.Stop);
                    return;
                }
                Target = null;
                float best = Enemy ? encounter.Config.detection : AttackRange;
                foreach (var other in encounter.Actors)
                {
                    if (!other.Alive || other.Enemy == Enemy) continue;
                    float distance = Vector3.Distance(transform.position, other.transform.position);
                    if (distance > best || (!Enemy && !Visible(other))) continue;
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

            if (InRange(Target) && Visible(Target))
            {
                if (agent.hasPath || agent.pathPending) Halt();
                if (Time.time >= nextHit)
                {
                    nextHit = Time.time + stats.interval;
                    Target.Damage(stats.damage);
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

        private bool InRange(Combatant other)
        {
            float range = AttackRange;
            return (transform.position - other.transform.position).sqrMagnitude <= range * range;
        }
    }
}
