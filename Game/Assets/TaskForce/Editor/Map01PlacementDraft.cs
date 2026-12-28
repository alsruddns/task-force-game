using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TaskForce.Rts.Editor
{
    [Serializable]
    internal sealed class Map01PlacementData
    {
        public Vector3[] cratePositions = Array.Empty<Vector3>();
        public Vector3[] cureCratePositions = Array.Empty<Vector3>();
        public SupplySettings.EquipmentPlacement[] equipment = Array.Empty<SupplySettings.EquipmentPlacement>();
        public Map01Layout.ObjectivePoint[] objectivePoints = Array.Empty<Map01Layout.ObjectivePoint>();

        internal static Map01PlacementData Load(Map01Layout layout, SupplySettings supplies) => new()
        {
            cratePositions = supplies.cratePositions ?? Array.Empty<Vector3>(),
            cureCratePositions = supplies.cureCratePositions ?? Array.Empty<Vector3>(),
            equipment = supplies.equipment ?? Array.Empty<SupplySettings.EquipmentPlacement>(),
            objectivePoints = layout.objectivePoints ?? Array.Empty<Map01Layout.ObjectivePoint>()
        };

        internal string Encode() => JsonUtility.ToJson(this);
        internal Map01PlacementData Copy() => JsonUtility.FromJson<Map01PlacementData>(Encode());

        internal int SupplyCount => cratePositions.Length + cureCratePositions.Length + equipment.Length;

        internal (Vector3 Point, string Item, int Floor, string Region, int Quantity) SupplyAt(int index)
        {
            if (index < cratePositions.Length) return (cratePositions[index], "aid", 1, null, 1);
            index -= cratePositions.Length;
            if (index < cureCratePositions.Length) return (cureCratePositions[index], "cure", 1, null, 1);
            var item = equipment[index - cureCratePositions.Length];
            return item == null ? (default, null, 0, null, 0) : (item.position, item.equipmentId, item.floor, item.region, item.quantity);
        }

        internal void MoveSupply(int index, Vector3 point)
        {
            if (index < cratePositions.Length) cratePositions[index] = point;
            else if ((index -= cratePositions.Length) < cureCratePositions.Length) cureCratePositions[index] = point;
            else if (equipment[index - cureCratePositions.Length] is { } item) item.position = point;
        }
    }

    internal sealed class Map01PlacementDraft : ScriptableObject
    {
        public Map01PlacementData placements = new();
        [SerializeField] private RtsPrototypeSettings source;
        [SerializeField] private string baseline;
        internal RtsPrototypeSettings Source => source;
        internal bool HasChanges => placements.Encode() != baseline;

        internal void Reload(Map01Layout layout, RtsPrototypeSettings source)
        {
            this.source = source;
            var saved = Map01PlacementData.Load(layout, source.supplies);
            baseline = saved.Encode();
            placements = saved.Copy();
        }

        internal bool Apply(Map01Layout layout, RtsPrototypeSettings source, bool hasScene, out List<Map01PlacementIssue> issues)
        {
            issues = Map01PlacementAudit.Check(layout, source?.supplies, placements, hasScene);
            if (source != Source || source?.supplies == null || baseline != Map01PlacementData.Load(layout, source.supplies).Encode())
                issues.Add(new Map01PlacementIssue(true, "Placement assets changed after loading this draft. Reload before applying."));
            if (issues.Any(issue => issue.Error)) return false;
            if (!HasChanges) return true;

            var data = placements.Copy();
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { this, layout, source }, "Apply validated Map01 placements");
            layout.objectivePoints = data.objectivePoints;
            source.supplies.cratePositions = data.cratePositions;
            source.supplies.cureCratePositions = data.cureCratePositions;
            source.supplies.equipment = data.equipment;
            EditorUtility.SetDirty(layout);
            EditorUtility.SetDirty(source);
            baseline = placements.Encode();
            return true;
        }
    }
}
