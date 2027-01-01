using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [Serializable]
    public sealed class FacilityRecoverySettings
    {
        [Serializable]
        public struct Rule
        {
            [Min(.01f)] public float radius;
            [Min(.01f)] public float recoveryPerSecond;

            public Rule(float radius, float recoveryPerSecond)
            {
                this.radius = radius;
                this.recoveryPerSecond = recoveryPerSecond;
            }

            internal bool Valid => float.IsFinite(radius) && radius > 0 &&
                float.IsFinite(recoveryPerSecond) && recoveryPerSecond > 0;
        }

        public Rule restSite = new(10, 3);
        public Rule fieldInfirmary = new(20, 2);
        public Rule campfire = new(100, 1.5f);
        [Min(.01f)] public float generatorTransferPerSecond = 10;

        internal static float GeneratorRate(Map01Layout map) =>
            map?.facilityRecovery?.generatorTransferPerSecond is float rate && float.IsFinite(rate) && rate > 0
                ? rate : Defaults.generatorTransferPerSecond;

        internal static bool HasAreaRecovery(InstallationKind kind) =>
            kind is InstallationKind.RestSite or InstallationKind.FieldInfirmary or InstallationKind.Campfire;

        private static readonly FacilityRecoverySettings Defaults = new();

        private Rule For(InstallationKind kind) => kind switch
        {
            InstallationKind.RestSite => restSite,
            InstallationKind.FieldInfirmary => fieldInfirmary,
            InstallationKind.Campfire => campfire,
            _ => default
        };

        internal static (float Radius, float Rate) Read(Map01Layout map, InstallationKind kind)
        {
            var rule = map?.facilityRecovery?.For(kind) ?? default;
            if (!rule.Valid) rule = Defaults.For(kind);
            return (rule.radius, rule.recoveryPerSecond);
        }
    }

    [Serializable]
    public struct FacilityRetrievalPolicy
    {
        [Range(.01f, 1)] public double minimumHealthFraction;
        [Min(.01f)] public double preparationSeconds;

        internal static FacilityRetrievalPolicy Default => new()
        {
            minimumHealthFraction = .9,
            preparationSeconds = 2
        };

        internal bool Valid => minimumHealthFraction > 0 && minimumHealthFraction <= 1 &&
            preparationSeconds > 0 && double.IsFinite(preparationSeconds);

        internal static FacilityRetrievalPolicy Read(Map01Layout map) =>
            map?.facilityRetrieval is { Valid: true } rules ? rules : Default;

        internal bool TryRestore(out FacilityRetrievalPolicy rules)
        {
            rules = minimumHealthFraction == 0 && preparationSeconds == 0 ? Default : this;
            return rules.Valid;
        }

        internal FacilityRetrievalPolicy For(InstallationKind? kind) =>
            kind is { } value && (value == InstallationKind.Barricade || InstalledStructure.SupportsRecoveryPlanning(value))
                ? this : Default;

        internal bool AllowsRemaining(double remaining) =>
            CheckpointNumber.Time(remaining) && remaining <= preparationSeconds + .000001;
    }

    [Serializable]
    public struct NaturalRecoveryPolicy
    {
        [HideInInspector] public int version;
        [Min(0)] public float healthPerSecond, energyPerSecond;

        internal static NaturalRecoveryPolicy Default => new()
        {
            version = 1,
            healthPerSecond = MatchCoreRules.RecoveryPerSecond,
            energyPerSecond = MatchCoreRules.RecoveryPerSecond
        };

        private bool Valid => version == 1 && float.IsFinite(healthPerSecond) && healthPerSecond >= 0 &&
            float.IsFinite(energyPerSecond) && energyPerSecond >= 0;

        internal static NaturalRecoveryPolicy Read(Map01Layout map) =>
            map?.naturalRecovery is { Valid: true } policy ? policy : Default;

        internal bool TryRestore(out NaturalRecoveryPolicy policy)
        {
            policy = version == 0 && healthPerSecond == 0 && energyPerSecond == 0 ? Default : this;
            return policy.Valid;
        }

        internal float PerSecond(GrowthAttribute attribute) =>
            attribute == GrowthAttribute.Energy ? energyPerSecond : healthPerSecond;
    }

    public sealed class Map01Layout : ScriptableObject
    {
        public WeatherSettings weather = new();
        public NaturalRecoveryPolicy naturalRecovery = NaturalRecoveryPolicy.Default;
        public InjuryDistribution injuryDistribution = InjuryDistribution.Default;
        [Min(1)] public int windIntervalSeconds = WindCycle.IntervalSeconds;
        [Min(1)] public int worldDaySeconds = WorldClock.CycleSeconds;
        [SerializeField] internal DaylightSchedule daylightSchedule = DaylightSchedule.Default;
        [SerializeField] internal ExplorationVisionTuning explorationVision = ExplorationVisionTuning.Default;
        internal ExplorationVisionTuning ExplorationVision => explorationVision.WithDefault();

        internal int WindPeriod => windIntervalSeconds > 0 ? windIntervalSeconds : WindCycle.IntervalSeconds;
        internal int WorldDayPeriod => worldDaySeconds > 0 ? worldDaySeconds : WorldClock.CycleSeconds;
        public RegionalWeatherSettings regionalWeather = new();
        public SurvivalWaveSettings survivalWaves = new();
        public RoamingSettings roaming = new();
        public MapEvacuationSettings evacuation = new();
        public bool enableTreeVariants;
        [Range(0f, 100f)] public float infectedTreePercent;
        [Tooltip("Stable installation type names or item IDs excluded from NPC movement selection.")]
        public string[] excludedNpcDestinationTypes = { "mine", "satchel" };

        [Serializable]
        public struct Region
        {
            public string id;
            public Vector2 center;
            public int floors;

            public Region(string id, float x, float z, int floors = 1)
            {
                this.id = id;
                center = new Vector2(x, z);
                this.floors = floors;
            }
        }

        [Serializable]
        public struct TerrainZone
        {
            public string id;
            public Rect bounds;
            [Min(1)] public int floor;
            public bool walkable;
            public bool blocksSight;
            public bool allowsPlacement;
        }

        [Serializable]
        public struct Crossing
        {
            public string id;
            public Vector2 from, to;

            public Crossing(string id, Vector2 from, Vector2 to)
            {
                this.id = id;
                this.from = from;
                this.to = to;
            }
        }

        public const int SectorSize = 500;
        public const int SectorsPerSide = 6;
        public const int Width = SectorSize * SectorsPerSide;
        public const float MetersPerSecondPerStat = 10f;

        public TerrainContaminationRules terrainContamination = TerrainContaminationRules.Default;
        public float movementStat = 3f;
        [Min(0), Tooltip("Meters per second per movement stat for Map01 squad members and ground creatures.")]
        public float walkingMetersPerSecondPerStat = MetersPerSecondPerStat;
        public float WalkMetersPerSecond => movementStat * WalkingMetersPerSecondPerStat;
        internal float WalkingMetersPerSecondPerStat => ValidWalkingConversion(walkingMetersPerSecondPerStat)
            ? walkingMetersPerSecondPerStat : MetersPerSecondPerStat;
        internal static bool ValidWalkingConversion(float value) => value > 0 && float.IsFinite(value);
        public Vector3 AnnexOrigin => formationStart + new Vector3(-40, 0, -60);
        public Rect playableBounds = new(-1300, -1250, 500, 440);
        public Vector3 formationStart = new(-1050, 0, -1105);
        public Vector3 gate = new(-1050, 0, -970);
        public Vector3 timingStart = new(-1050, 0, -1200);
        public Vector3 timingEnd = new(-1050, 0, -900);

        public Region[] regions =
        {
            new("forward-base", -1050, -1030, 3),
            new("military", -220, 1120),
            new("research", 1000, 1010),
            new("port", 1070, -1030),
            new("forest-checkpoint", -1040, 870),
            new("city-hospital", 630, 15),
            new("industry-logistics", -160, -1000)
        };

        public Vector2[] mainRiver =
        {
            new(-1500, 190), new(-1000, 180), new(-400, 290), new(220, 380),
            new(690, 560), new(1080, 830), new(1360, 1050)
        };

        public Vector2[] riverBranch =
        {
            new(220, 380), new(330, -150), new(370, -680), new(570, -1120), new(610, -1500)
        };

        public Crossing[] internalBridges =
        {
            new("west", new(-895, 115), new(-860, 330)),
            new("north", new(485, 355), new(455, 560)),
            new("south", new(255, -620), new(490, -660))
        };

        public Crossing[] outerBridges =
        {
            new("outer-west", new(-1420, 90), new(-1420, 295)),
            new("outer-south", new(500, -1420), new(715, -1420))
        };

        public const float MainRiverWidth = 105f;
        public const float BranchRiverWidth = 90f;
        public const float BridgeWidth = 28f;
        public float ringRoadInset = 80f;
        [Serializable]
        public struct ObjectivePoint
        {
            public string id, region;
            public Vector3 position;
            [Min(1)] public int floor;
        }

        public ObjectivePoint[] objectivePoints = Array.Empty<ObjectivePoint>();
        public TerrainZone[] terrainZones = Array.Empty<TerrainZone>();
        public FarmPolicy farming = new();
        public MatchExperienceSharingPolicy matchExperienceSharing = MatchExperienceSharingPolicy.Default;
        public MatchGrowthPolicy matchGrowth = MatchGrowthPolicy.Default;
        public FacilityRecoverySettings facilityRecovery = new();
        public FacilityRetrievalPolicy facilityRetrieval = FacilityRetrievalPolicy.Default;
        [Min(1)] public float farmingRegionRadius = 180;

        internal bool TryGetRegion(string id, out Region region)
        {
            region = default;
            if (string.IsNullOrWhiteSpace(id) || regions == null) return false;
            bool found = false;
            foreach (var candidate in regions)
            {
                if (!string.Equals(candidate.id, id, StringComparison.Ordinal)) continue;
                if (found || candidate.floors < 1 || !Bounds.Contains(candidate.center))
                {
                    region = default;
                    return false;
                }
                region = candidate;
                found = true;
            }
            return found;
        }

        public bool GroundTraversable(Vector2 point)
        {
            foreach (var zone in terrainZones)
                if (zone.floor == 1 && !zone.walkable && zone.bounds.Contains(point)) return false;
            if (!NearPolyline(mainRiver, point, MainRiverWidth * .5f) &&
                !NearPolyline(riverBranch, point, BranchRiverWidth * .5f)) return true;
            foreach (var bridge in internalBridges)
                if (NearSegment(bridge.from, bridge.to, point, BridgeWidth * .5f)) return true;
            foreach (var bridge in outerBridges)
                if (NearSegment(bridge.from, bridge.to, point, BridgeWidth * .5f)) return true;
            return false;
        }

        private static bool NearPolyline(Vector2[] line, Vector2 point, float radius)
        {
            for (int i = 1; i < line.Length; i++)
                if (NearSegment(line[i - 1], line[i], point, radius)) return true;
            return false;
        }

        private static bool NearSegment(Vector2 a, Vector2 b, Vector2 point, float radius)
        {
            Vector2 direction = b - a;
            float lengthSquared = direction.sqrMagnitude;
            var nearest = lengthSquared > 0 ? a + Mathf.Clamp01(Vector2.Dot(point - a, direction) / lengthSquared) * direction : a;
            return (point - nearest).sqrMagnitude < radius * radius;
        }
        [Min(1f)] public float floorHeight = 5f;
        [Min(.1f)] public float previewPlacementWidth = 2f;
        [Min(.1f)] public float facilityWorkReach = 1f;

        [Range(24, 96)] public int explorationShadeCells = 64;
        [Min(.2f)] public float explorationShadeRefreshSeconds = .5f;
        internal const float DefaultWorldExplorationOpacity = .35f;
        internal const float DefaultWorldExplorationFeather = .65f;
        [Range(0, 1)] public float worldExplorationOpacity = DefaultWorldExplorationOpacity;
        [Range(0, 1)] public float worldExplorationFeather = DefaultWorldExplorationFeather;

        public Rect Bounds => new(-Width * .5f, -Width * .5f, Width, Width);

        public static string WaveId(int index) => $"wave-{index + 1:00}";
        public static string RescueId(int index) => $"rescue-{index + 1:00}";

        public Vector2[] wavePoints =
        {
            new(-1200, -830), new(-825, -1230), new(-805, -905), new(-1200, 740),
            new(-980, 810), new(-1130, 1100), new(-355, 930), new(-25, 1150),
            new(200, 990), new(820, 970), new(1100, 1170), new(1220, 1060),
            new(435, 110), new(830, -140), new(600, -240), new(-300, -860),
            new(-125, -1070), new(120, -1130), new(940, -965), new(1230, -1100)
        };

        public Vector2[] rescueCandidates =
        {
            new(-1160, -1230), new(-1170, 1220), new(1300, 1240), new(1250, -1260), new(790, -260)
        };

        public Rect Sector(int column, int row) => new(
            column * SectorSize - Width * .5f, row * SectorSize - Width * .5f,
            SectorSize, SectorSize);
    }
}
