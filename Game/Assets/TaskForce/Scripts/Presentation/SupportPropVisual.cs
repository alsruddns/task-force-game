using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public enum SupportPropVisualState { Available, Enabled, Disabled, Expired, StorageEmpty, StorageOccupied }
    public enum SupportPropFallback { InventoryLabel, GroundMarker, InstallationPlaceholder }

    /// <summary>Read-only presentation data. DefinitionId is the binding key; no art asset is required.</summary>
    public readonly struct SupportPropVisual
    {
        public string DefinitionId { get; }
        public Guid ItemInstanceId { get; }
        // Empty for carried slots. For ground bundles this identifies the pile, not an individual unit.
        public Guid WorldEntityId { get; }
        public Vector3 Position { get; }
        public int Floor { get; }
        public Quaternion Rotation { get; }
        public SupportPropVisualState State { get; }
        public SupportPropFallback Fallback { get; }

        internal SupportPropVisual(ItemInstance item, Guid worldEntityId, Vector3 position, int floor,
            Quaternion rotation, SupportPropVisualState state, SupportPropFallback fallback)
        {
            DefinitionId = item.Definition.Id;
            ItemInstanceId = item.InstanceId;
            WorldEntityId = worldEntityId;
            Position = position;
            Floor = floor;
            Rotation = rotation;
            State = state;
            Fallback = fallback;
        }
    }

    public sealed partial class Encounter
    {
        /// <summary>Replaces the destination with the current installations and ground props directly visible to the squad.</summary>
        /// <remarks>Radar-only pickups continue to use the existing generic marker.</remarks>
        public void ReadWorldSupportProps(List<SupportPropVisual> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            double now = Time.timeAsDouble;
            foreach (var structure in installations)
            {
                if (structure == null || !structure.Active || !IsSupportProp(structure.Item)) continue;
                var pose = structure.transform;
                var state = structure.Kind switch
                {
                    InstallationKind.Light => structure.LightOn ? SupportPropVisualState.Enabled : SupportPropVisualState.Disabled,
                    InstallationKind.Campfire => now >= structure.ExpiresAt ? SupportPropVisualState.Expired :
                        Weather?.ActiveKind == WeatherKind.Snow ? SupportPropVisualState.Enabled : SupportPropVisualState.Disabled,
                    InstallationKind.SupplyStorage => structure.Storage.StorageEmpty
                        ? SupportPropVisualState.StorageEmpty : SupportPropVisualState.StorageOccupied,
                    _ => SupportPropVisualState.Enabled
                };
                destination.Add(new SupportPropVisual(structure.Item, structure.EntityId, pose.position,
                    CheckpointFloor(pose.position), pose.rotation, state, SupportPropFallback.InstallationPlaceholder));
            }

            foreach (var crate in supplyCrates)
            {
                var item = crate.MarkerItem;
                if (!IsSupportProp(item) || SupplyVisibility(crate) != SupplyMarkerVisibility.Normal) continue;
                destination.Add(new SupportPropVisual(item, crate.EntityId, crate.Position, CheckpointFloor(crate.Position),
                    Quaternion.identity, SupportPropVisualState.Available, SupportPropFallback.GroundMarker));
            }
        }

        /// <summary>Reads the leading item of an ordinary support inventory slot.</summary>
        public bool TryReadCarriedSupportProp(SquadUnit member, int slot, out SupportPropVisual visual)
        {
            visual = default;
            if (member == null || !squad.Contains(member)) return false;
            var item = member.Inventory?.At(slot);
            if (!IsSupportProp(item)) return false;
            var pose = member.transform;
            visual = new SupportPropVisual(item, Guid.Empty, pose.position, CheckpointFloor(pose.position),
                pose.rotation, SupportPropVisualState.Available, SupportPropFallback.InventoryLabel);
            return true;
        }

        private static bool IsSupportProp(ItemInstance item) => item?.Definition.Id is
            "gear.medical" or "supply-storage" or "rest-site" or "placed-light" or "campfire" or "field-infirmary";
    }
}
