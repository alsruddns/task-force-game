using UnityEngine;
using UnityEngine.AI;

namespace TaskForce.Rts
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class UnitNavigation : MonoBehaviour
    {
        [SerializeField] private RtsPrototypeSettings settings;
        // The native solver still owns paths, braking and avoidance. A large finite
        // rate lets it hit the current speed cap in its first movement step.
        private const float InstantAcceleration = 1_000_000f;
        private NavMeshAgent agent;
        private bool initialized;
        private bool preciseApproach;
        private RtsPrototypeSettings.MovementConfiguration config;
        private float sprintRemaining;
        private RunStaminaState runStamina;
        internal RunStaminaState CheckpointRunStamina => runStamina;
        internal bool SprintWarning => runStamina.warningRemaining > 0;
        internal bool Exhausted => runStamina.exhaustedRemaining > 0;
        internal StaminaPolicy StaminaPolicy { get; private set; }
        private float walkSpeed;
        private readonly Vector3[] firstSegment = new Vector3[2];
        private NavMeshPath ordinaryMovePath;
        // Keep one planning buffer per actor so simultaneous formation candidates do not overwrite each other.
        internal NavMeshPath OrdinaryMovePath => ordinaryMovePath ??= new NavMeshPath();
        private double nextGeneralJump;
        internal const double GeneralJumpCooldownSeconds = 2.5;
        internal bool GeneralJumpReady(double now) => now >= nextGeneralJump;
        internal void StartGeneralJumpCooldown(double now) => nextGeneralJump = now + GeneralJumpCooldownSeconds;
        internal void ResetGeneralJumpCooldown() => nextGeneralJump = 0;
        internal double GeneralJumpRemaining(double now) =>
            System.Math.Min(GeneralJumpCooldownSeconds, CheckpointNumber.Remaining(nextGeneralJump, now));
        private DevelopmentEnvironment trainingEnvironment;
        internal float DevelopmentStaminaRecovery { get; set; }
        internal float DevelopmentWeatherResistance { get; set; }
        internal bool TrainingSkillsSuppressed => trainingEnvironment?.SuppressesNewSkillsAt(transform.position) == true;
        private Combatant combatant;
        private bool developmentActionLocked;

        internal void SetDevelopmentActionLocked(bool locked) => developmentActionLocked = locked;

        internal void SetTrainingEnvironment(DevelopmentEnvironment environment)
        {
            trainingEnvironment = environment;
            if (environment == null)
            {
                developmentActionLocked = false;
                DevelopmentStaminaRecovery = DevelopmentWeatherResistance = 0;
            }
            if (IsReady) RefreshAgentSpeed();
        }
        internal void BindCombatant(Combatant actor) => combatant = actor;
        internal InstalledStructure OccupiedStation { get; set; }
        internal InstalledStructure TankSeat => OccupiedStation?.Kind == InstallationKind.TrainingTankSupport
            ? OccupiedStation : null;
        internal bool ActionBlocked => developmentActionLocked || (OccupiedStation != null && TankSeat == null) ||
            (combatant != null && combatant.ActionBlocked);

        internal float WalkSpeed => walkSpeed;
        internal float StaminaCapacity { get; private set; }
        internal float CheckpointStamina => sprintRemaining;
        internal void RestoreMovementState(SquadMemberCheckpoint saved, double now)
        {
            sprintRemaining = Mathf.Min(saved.stamina, StaminaCapacity);
            runStamina = StaminaPolicy.running.Enabled ? saved.runStamina : default;
            SprintRequested = saved.sprint && !Exhausted;
            nextGeneralJump = now + saved.generalJumpRemaining;
        }
        internal bool CanRestoreStamina => !Exhausted && sprintRemaining < StaminaCapacity;

        internal void RestoreStamina(float amount)
        {
            if (Exhausted) return;
            sprintRemaining = Mathf.Min(StaminaCapacity, sprintRemaining + amount);
            if (StaminaPolicy.running.Enabled) runStamina.Rearm(sprintRemaining, StaminaPolicy.running);
        }

        internal void SetStaminaPolicy(StaminaPolicy policy)
        {
            StaminaPolicy = policy;
            if (!policy.running.Enabled) runStamina = default;
            SetStaminaBonus(0);
        }

        internal void SetStaminaBonus(float bonus)
        {
            StaminaCapacity = StaminaPolicy.capacity + bonus;
            sprintRemaining = Mathf.Min(sprintRemaining, StaminaCapacity);
        }

        internal void SetWalkSpeed(float metersPerSecond)
        {
            walkSpeed = metersPerSecond;
            RefreshAgentSpeed();
        }

        private void RefreshAgentSpeed(bool starting = false, Vector3 plannedHeading = default)
        {
            bool onPath = IsReady && !agent.isStopped && (starting || agent.hasPath || agent.pathPending);
            bool running = CanRun && onPath;
            float speed = walkSpeed;
            if (running && StaminaPolicy.running.Enabled)
                speed += StaminaPolicy.running.At(sprintRemaining).speedBonus *
                    (combatant?.MovementStatConversion ?? Map01Layout.MetersPerSecondPerStat);
            Vector3 heading = onPath && HasDestination
                ? (starting ? plannedHeading : agent.steeringTarget - transform.position) : Vector3.zero;
            if (trainingEnvironment != null)
                speed = trainingEnvironment.WalkSpeed(speed, heading, DevelopmentWeatherResistance);
            else if (onPath && HasDestination && combatant != null)
                speed = combatant.WalkSpeedIntoWind(speed, heading);
            if (running && !StaminaPolicy.running.Enabled) speed *= config.sprintSpeedMultiplier;
            agent.speed = TankSeat?.TankWalkingSpeed ?? speed;
        }

        internal bool SprintRequested { get; private set; }
        private bool CanRun => SprintRequested && sprintRemaining > 0 && !Exhausted && !ActionBlocked &&
            OccupiedStation == null && (combatant?.CanSprintOrJump ?? true);

        internal bool IsSprinting => CanRun && IsReady && !agent.isStopped &&
            agent.hasPath && agent.velocity.sqrMagnitude > 0.0001f;
        internal int SprintPercent => Mathf.CeilToInt(100f * (sprintRemaining / StaminaCapacity));

        public bool IsReady => isActiveAndEnabled && agent != null && agent.enabled && agent.isOnNavMesh;
        public NavMeshAgent Agent => agent;
        public bool HasDestination { get; private set; }
        public Vector3 Destination { get; private set; }
        internal bool AutomaticPickupTravel { get; private set; }
        internal bool CanCollectAlongRoute => AutomaticPickupTravel && IsReady && !agent.isStopped &&
            agent.hasPath && agent.velocity.sqrMagnitude > .0001f;

        internal bool CancelAutomaticPickupTravel()
        {
            if (!AutomaticPickupTravel) return false;
            AutomaticPickupTravel = false;
            return true;
        }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            config = settings.MovementSettings;
            config.Validate();
            SetStaminaPolicy(config.Stamina);
            sprintRemaining = StaminaCapacity;
            SetWalkSpeed(config.speed);
            agent.acceleration = InstantAcceleration;
            agent.angularSpeed = config.angularSpeed;
            agent.radius = config.radius;
            agent.height = config.height;
            agent.stoppingDistance = config.stoppingDistance;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.autoBraking = true;
        }

        private void Start() => InitializeDeployment();

        internal void InitializeDeployment()
        {
            if (initialized) return;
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
            if (!TrySpawnPosition(transform.position, settings.MovementSettings.sampleRadius, out var snapped))
            {
                Debug.LogError($"No walkable NavMesh at {name}'s spawn position.", this);
                return;
            }

            transform.position = snapped;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                agent.enabled = false;
                Debug.LogError($"Unable to activate the NavMeshAgent for {name}.", this);
            }
        }

        internal bool TrySpawnPosition(Vector3 point, float radius, out Vector3 destination)
        {
            bool found = NavMesh.SamplePosition(point, out var hit, radius, Filter);
            destination = hit.position;
            return found;
        }

        internal bool TryResolveSkillDestination(MapFloorRules floors, Vector3 point, float range,
            float sampleRadius, out Vector3 destination)
        {
            destination = default;
            if (floors == null || !IsReady || !float.IsFinite(range) || range <= 0 || !CheckpointNumber.Vector(point))
                return false;
            var origin = transform.position;
            float limit = range * range;
            return (point - origin).sqrMagnitude <= limit && TrySpawnPosition(point, sampleRadius, out destination) &&
                floors.AllowsMoveSnap(point, destination) && (destination - origin).sqrMagnitude <= limit;
        }

        internal bool TryPlanAuthoredFloorMove(MapFloorRules floors, Vector3 point, float range,
            out Vector3 destination, out NavMeshPath path)
        {
            path = null;
            destination = default;
            if (ActionBlocked || floors == null || !floors.TryResolveAreaFloor(point, out int floor) ||
                floor < floors.FloorAt(transform.position) ||
                !TryResolveSkillDestination(floors, point, range, .3f, out destination) ||
                (destination - transform.position).sqrMagnitude < .0001f) return false;

            path = new NavMeshPath();
            return TryPlan(destination, path);
        }

        internal bool CanReachDirectly(Vector3 point) => CanReachDirectlyFrom(transform.position, point);

        internal bool CanReachDirectlyFrom(Vector3 origin, Vector3 point) => IsReady &&
            TrySpawnPosition(point, .2f, out var target) &&
            !NavMesh.Raycast(origin, target, out _, Filter) &&
            !Physics.Linecast(origin + Vector3.up * .45f, point + Vector3.up * .45f,
                LayerMask.GetMask("Obstacle"), QueryTriggerInteraction.Ignore);

        private NavMeshQueryFilter Filter => new() { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };

        internal void ResetStamina()
        {
            CancelSprint();
            runStamina = default;
            sprintRemaining = StaminaCapacity;
        }

        public bool TryPlan(Vector3 target, NavMeshPath path)
        {
            return IsReady && agent.CalculatePath(target, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        public bool TryApply(Vector3 target, NavMeshPath path) => TryApply(target, path, false);

        internal bool TryApply(Vector3 target, NavMeshPath path, bool fromQueue, bool closeContact = false, bool restoring = false,
            bool ordinaryTravel = false)
        {
            if (ActionBlocked || !IsReady ||
                (TankSeat != null && (!ordinaryTravel || !TankSeat.AllowsTankWalkPoint(target))) ||
                path.status != NavMeshPathStatus.PathComplete || !agent.SetPath(path)) return false;

            agent.isStopped = false;
            preciseApproach = closeContact;
            agent.stoppingDistance = closeContact ? .02f : config.stoppingDistance;
            if (!restoring) combatant?.ApplyOrder(Order.Move, null, replaceSkillOrders: !fromQueue, ordinaryTravel: ordinaryTravel);
            Destination = target;
            HasDestination = true;
            AutomaticPickupTravel = ordinaryTravel && TankSeat == null;
            int corners = path.GetCornersNonAlloc(firstSegment);
            var heading = (corners >= 2 ? firstSegment[1] : target) - transform.position;
            RefreshAgentSpeed(starting: true, plannedHeading: heading);
            return true;
        }

        internal bool PathFinished(out bool arrived)
        {
            arrived = IsReady && HasDestination &&
                (transform.position - Destination).sqrMagnitude <= Mathf.Pow(agent.stoppingDistance + (preciseApproach ? .01f : .15f), 2);
            return arrived || !IsReady || !HasDestination || (!agent.pathPending &&
                (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete));
        }

        internal void ToggleSprint()
        {
            if (OccupiedStation != null) return;
            if (SprintRequested) CancelSprint();
            else if (!Exhausted && sprintRemaining > 0f) SprintRequested = true;
            RefreshAgentSpeed();
        }

        internal void CancelSprint()
        {
            SprintRequested = false;
            runStamina.warningRemaining = 0;
            RefreshAgentSpeed();
        }

        private void Update()
        {
            if (!IsReady) return;
            TankSeat?.SyncTankSeatPosition();
            RefreshAgentSpeed();
            float elapsed = Time.deltaTime;
            if (elapsed <= 0) return;
            var tuning = StaminaPolicy.running;
            if (IsSprinting)
            {
                float cost = combatant?.SprintCost ?? 1;
                sprintRemaining = tuning.Enabled ? runStamina.Run(sprintRemaining, elapsed, tuning, cost) :
                    Mathf.Max(0, sprintRemaining - StaminaPolicy.drainPerSecond * cost * elapsed);
                if (sprintRemaining == 0) CancelSprint();
                else if (tuning.Enabled) RefreshAgentSpeed();
            }
            else
                RecoverStamina(tuning.Enabled ? runStamina.Walk(elapsed) : elapsed);
        }

        internal void RecoverStamina(float seconds)
        {
            if (!CanRestoreStamina || seconds <= 0) return;
            float traitRecovery = trainingEnvironment != null ? DevelopmentStaminaRecovery :
                combatant?.RunTraits?.EquippedBalanceValue(CommonTrait.LongMarch, 1) ?? 0;
            float rate = StaminaPolicy.running.Enabled ? StaminaPolicy.running.RecoveryAt(sprintRemaining) :
                StaminaPolicy.recoveryPerSecond;
            RestoreStamina((rate + (combatant?.RestSiteRecovery ?? 0) + traitRecovery) * seconds);
        }

        public void Stop()
        {
            HasDestination = false;
            AutomaticPickupTravel = false;
            preciseApproach = false;
            Destination = default;
            if (!IsReady) return;
            agent.ResetPath();
            agent.stoppingDistance = config.stoppingDistance;
            agent.velocity = Vector3.zero;
            RefreshAgentSpeed();
        }

        private void OnDisable()
        {
            HasDestination = false;
            AutomaticPickupTravel = false;
            if (agent != null)
            {
                CancelSprint();
                if (combatant?.IsSquadCorpse != true)
                {
                    runStamina = default;
                    sprintRemaining = StaminaCapacity;
                }
                agent.enabled = false;
            }
        }
    }
}
