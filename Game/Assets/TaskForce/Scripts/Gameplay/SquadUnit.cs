using System;
using UnityEngine;

namespace TaskForce.Rts
{
    [RequireComponent(typeof(UnitNavigation))]
    public sealed class SquadUnit : MonoBehaviour
    {
        [SerializeField] private string unitId;
        [SerializeField] private Transform selectionAnchor;
        [SerializeField] private SelectionIndicator selectionIndicator;
        [SerializeField] private UnitNavigation navigation;

        [SerializeField, Min(1)] private int sightFloor = 1;

        public int SightFloor => sightFloor;

        internal void SetSightFloor(int floor)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor));
            sightFloor = floor;
        }

        public string UnitId => unitId;
        internal SquadUnit CreateDeploymentSlot(string id, Vector3 position)
        {
            var unit = Instantiate(this, position, transform.rotation, transform.parent);
            unit.AssignDeploymentId(id);
            unit.Navigation.InitializeDeployment();
            return unit;
        }
        internal void AssignDeploymentId(string id)
        {
            unitId = id;
            name = id;
        }

        internal bool IsTemporaryRescueMember => DeploymentMember?.RoleId == SurvivalObjectiveRules.RescueRoleId;
        public Vector3 SelectionPoint => selectionAnchor.position;
        public UnitNavigation Navigation => navigation;
        public bool IsSelected { get; private set; }
        internal AutoMedicalSkill AutoMedicalSkills { get; set; }
        internal MedicalReserve AutoMedicalReserve { get; set; }
        internal bool AutomaticFacilityRepair { get; set; }
        internal AutomaticRecoveryItems AutomaticRecoveryItems { get; set; }
        internal AutomaticPickupPreference AutomaticPickup { get; set; }
        private UnitInventory inventory;
        private EquipmentAppearance appearance;
        internal UnitInventory Inventory
        {
            get => inventory;
            set
            {
                inventory = value;
                if (appearance == null && value?.HasEquipmentSlots == true)
                    appearance = GetComponent<EquipmentAppearance>() ?? gameObject.AddComponent<EquipmentAppearance>();
                if (appearance != null) appearance.Bind(value?.HasEquipmentSlots == true ? value : null);
            }
        }
        internal UnitSkillOrders SkillOrders { get; private set; }
        internal void InitializeSkills(Combatant actor) => SkillOrders = new UnitSkillOrders(this, actor);
        internal AutoGrowth AutoGrowth { get; set; }
        public UnitProgression Progression { get; internal set; }
        public SquadFormation.Member DeploymentMember { get; internal set; }
        public bool IsLeader { get; internal set; }
        public bool HasExtracted { get; internal set; }
        public Rank DisplayRank => IsLeader ? Rank.Officer : DeploymentMember?.BaseRank ?? Rank.Unspecified;

        public SupportActionPresentation? CurrentSupportAction => SkillOrders?.ReadSupportPresentation(Time.timeAsDouble);
        public event Action<SupportActionPresentation> SupportActionChanged;
        internal void ReportSupportAction(SupportActionPresentation value) => SupportActionChanged?.Invoke(value);

        internal event Action<SquadUnit, InstallationWorkResult> InstallationWorkFinished;
        internal void ReportInstallationWork(InstallationWorkResult result) => InstallationWorkFinished?.Invoke(this, result);

        public event Action<SquadUnit> Disabled;
        public event Action<SquadUnit> Destroyed;

        internal void SetSelectionEmphasis(bool enabled) => selectionIndicator?.SetEmphasis(enabled);

        internal void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionIndicator != null)
                selectionIndicator.SetSelected(selected);
        }

        private void OnDisable()
        {
            SetSelected(false);
            Disabled?.Invoke(this);
        }

        private void OnDestroy() => Destroyed?.Invoke(this);
    }
}
