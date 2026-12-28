using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class UnitNavigation : MonoBehaviour
    {
        [SerializeField] private RtsPrototypeSettings settings;
        private NavMeshAgent agent;
        private bool initialized;
        private RtsPrototypeSettings.MovementConfiguration config;
        private float sprintRemaining;
        private float walkSpeed;
        private Combatant combatant;
        internal void BindCombatant(Combatant actor) => combatant = actor;
        internal bool ActionBlocked => combatant != null && combatant.ActionBlocked;

        internal bool CanRestoreStamina => sprintRemaining < config.sprintCapacity;
        internal void RestoreStamina(float amount) => sprintRemaining = Mathf.Min(config.sprintCapacity, sprintRemaining + amount);

        internal void SetWalkSpeed(float metersPerSecond)
        {
            walkSpeed = metersPerSecond;
            agent.speed = walkSpeed;
        }

        internal bool SprintRequested { get; private set; }
        internal bool IsSprinting => SprintRequested && IsReady && !agent.isStopped &&
            agent.hasPath && agent.velocity.sqrMagnitude > 0.0001f;
        internal int SprintPercent => Mathf.CeilToInt(100f * (sprintRemaining / config.sprintCapacity));

        public bool IsReady => isActiveAndEnabled && agent != null && agent.enabled && agent.isOnNavMesh;
        public NavMeshAgent Agent => agent;
        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            config = settings.MovementSettings;
            config.Validate();
            sprintRemaining = config.sprintCapacity;
            SetWalkSpeed(config.speed);
            agent.acceleration = config.acceleration;
            agent.angularSpeed = config.angularSpeed;
            agent.radius = config.radius;
            agent.height = config.height;
            agent.stoppingDistance = config.stoppingDistance;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.autoBraking = true;
        }

        private void Start()
        {
            initialized = true;
            ActivateAgent();
        }

        private void OnEnable()
        {
            if (initialized)
                ActivateAgent();
        }

        private void ActivateAgent()
        {
            // The prefab starts with its native agent disabled. Start happens
            // after the baked NavMeshSurface has registered its data.
            NavMeshQueryFilter filter = new() { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, settings.MovementSettings.sampleRadius, filter))
            {
                Debug.LogError($"No walkable NavMesh at {name}'s spawn position.", this);
                return;
            }

            transform.position = hit.position;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                agent.enabled = false;
                Debug.LogError($"Unable to activate the NavMeshAgent for {name}.", this);
            }
        }

        public bool TryPlan(Vector3 target, NavMeshPath path)
        {
            return IsReady && agent.CalculatePath(target, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        public bool TryApply(Vector3 target, NavMeshPath path) => TryApply(target, path, false);

        internal bool TryApply(Vector3 target, NavMeshPath path, bool fromQueue)
        {
            if (ActionBlocked || !IsReady || path.status != NavMeshPathStatus.PathComplete || !agent.SetPath(path))
                return false;

            agent.isStopped = false;
            combatant?.ApplyOrder(Order.Move, null, replaceSkillOrders: !fromQueue);
            Destination = target;
            HasDestination = true;
            return true;
        }

        internal bool PathFinished(out bool arrived)
        {
            arrived = IsReady && HasDestination &&
                (transform.position - Destination).sqrMagnitude <= Mathf.Pow(agent.stoppingDistance + .15f, 2);
            return arrived || !IsReady || !HasDestination || (!agent.pathPending &&
                (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete));
        }

        internal void ToggleSprint()
        {
            if (SprintRequested) CancelSprint();
            else if (sprintRemaining > 0f) SprintRequested = true;
        }

        internal void CancelSprint()
        {
            SprintRequested = false;
            agent.speed = walkSpeed;
        }

        private void Update()
        {
            if (!IsReady) return;
            bool runningPath = SprintRequested && !agent.isStopped && (agent.hasPath || agent.pathPending);
            agent.speed = runningPath ? walkSpeed * config.sprintSpeedMultiplier : walkSpeed;
            if (IsSprinting)
            {
                sprintRemaining = Mathf.Max(0f, sprintRemaining -
                    config.sprintDrainPerSecond * (combatant != null ? combatant.SprintCost : 1) * Time.deltaTime);
                if (sprintRemaining == 0f) CancelSprint();
            }
            else
                sprintRemaining = Mathf.Min(config.sprintCapacity, sprintRemaining + config.sprintRecoveryPerSecond * Time.deltaTime);
        }

        public void Stop()
        {
            HasDestination = false;
            Destination = default;
            if (!IsReady) return;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        private void OnDisable()
        {
            HasDestination = false;
            if (agent != null)
            {
                CancelSprint();
                sprintRemaining = config.sprintCapacity;
                agent.enabled = false;
            }
        }
    }
}
