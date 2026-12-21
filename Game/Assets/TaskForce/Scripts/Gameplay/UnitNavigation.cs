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

        public bool IsReady => isActiveAndEnabled && agent != null && agent.enabled && agent.isOnNavMesh;
        public NavMeshAgent Agent => agent;
        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            RtsPrototypeSettings.MovementConfiguration config = settings.MovementSettings;
            config.Validate();
            agent.speed = config.speed;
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

        public bool TryApply(Vector3 target, NavMeshPath path)
        {
            if (!IsReady || path.status != NavMeshPathStatus.PathComplete || !agent.SetPath(path))
                return false;

            agent.isStopped = false;
            GetComponent<Combatant>()?.SetOrder(Order.Move);
            Destination = target;
            HasDestination = true;
            return true;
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
                agent.enabled = false;
        }
    }
}
