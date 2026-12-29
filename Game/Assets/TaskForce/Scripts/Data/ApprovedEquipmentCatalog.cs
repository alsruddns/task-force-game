using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum EquipmentCatalogCategory
    {
        Automatic, Sniper, Shotgun, Machine, SemiAuto,
        Optic, Grip, Magazine, Frame, Reload, AmmoCommon, AmmoShotgun, AmmoEnergy, AmmoFlame
    }

    internal enum EquipmentCatalogStatus { Pending, QaPart, Future }

    internal readonly struct EquipmentCatalogEntry
    {
        internal readonly string Id, English, Korean;
        internal readonly int Tier;
        internal readonly EquipmentCatalogCategory Category;
        internal readonly EquipmentCatalogStatus Status;

        internal EquipmentCatalogEntry(string id, string english, string korean, int tier,
            EquipmentCatalogCategory category, EquipmentCatalogStatus status = EquipmentCatalogStatus.Pending)
        {
            Id = id;
            English = english;
            Korean = korean;
            Tier = tier;
            Category = category;
            Status = status;
        }

        internal bool IsPart => Category >= EquipmentCatalogCategory.Optic;
        internal IReadOnlyList<string> RoleIds => ApprovedEquipmentCatalog.RolesFor(Category);
    }

    // Design metadata is independent of playable inventory definitions and legacy save resolution.
    internal static class ApprovedEquipmentCatalog
    {
        private static readonly IReadOnlyList<string> AutomaticRoles = Array.AsReadOnly(new[]
            { "rifleman", "medic", "scout", "radio-operator" });
        private static readonly IReadOnlyList<string> SniperRoles = Array.AsReadOnly(new[] { "sniper" });
        private static readonly IReadOnlyList<string> ShotgunRoles = Array.AsReadOnly(new[]
            { "engineer", "riot-control", "javelin" });
        private static readonly IReadOnlyList<string> MachineRoles = Array.AsReadOnly(new[] { "machine-gunner" });

        internal static IReadOnlyList<string> RolesFor(EquipmentCatalogCategory category) => category switch
        {
            EquipmentCatalogCategory.Automatic => AutomaticRoles,
            EquipmentCatalogCategory.Sniper => SniperRoles,
            EquipmentCatalogCategory.Shotgun => ShotgunRoles,
            EquipmentCatalogCategory.Machine => MachineRoles,
            _ => Array.Empty<string>()
        };

        internal static IReadOnlyList<EquipmentCatalogEntry> Entries { get; } = Array.AsReadOnly(new EquipmentCatalogEntry[]
        {
            new("primary.rifle", "Basic rifle", "기본 소총", 1, EquipmentCatalogCategory.Automatic),
            new("primary.rifle-light", "Light rifle", "기본 경량소총", 1, EquipmentCatalogCategory.Automatic),
            new("primary.vesper", "Vesper", "Vesper", 2, EquipmentCatalogCategory.Automatic),
            new("primary.rook", "Rook", "Rook", 2, EquipmentCatalogCategory.Automatic),
            new("primary.aegis", "Aegis", "Aegis", 3, EquipmentCatalogCategory.Automatic),
            new("primary.swift", "Swift", "Swift", 3, EquipmentCatalogCategory.Automatic),
            new("primary.precision", "Basic sniper rifle", "기본 저격소총", 1, EquipmentCatalogCategory.Sniper),
            new("primary.falcon", "Falcon", "Falcon", 2, EquipmentCatalogCategory.Sniper),
            new("primary.specter", "Specter", "Specter", 2, EquipmentCatalogCategory.Sniper),
            new("primary.horizon", "Horizon", "Horizon", 3, EquipmentCatalogCategory.Sniper),
            new("primary.sentinel", "Sentinel", "Sentinel", 3, EquipmentCatalogCategory.Sniper),
            new("primary.close", "Basic shotgun", "기본 샷건", 1, EquipmentCatalogCategory.Shotgun),
            new("primary.morrow", "Morrow", "Morrow", 2, EquipmentCatalogCategory.Shotgun),
            new("primary.bastion", "Bastion", "Bastion", 2, EquipmentCatalogCategory.Shotgun),
            new("primary.reaver", "Reaver", "Reaver", 3, EquipmentCatalogCategory.Shotgun),
            new("primary.rampart", "Rampart", "Rampart", 3, EquipmentCatalogCategory.Shotgun),
            new("primary.support", "Basic machine gun", "기본 기관총", 1, EquipmentCatalogCategory.Machine),
            new("primary.tempest", "Tempest", "Tempest", 2, EquipmentCatalogCategory.Machine),
            new("primary.cyclone", "Cyclone", "Cyclone", 3, EquipmentCatalogCategory.Machine),
            new("primary.semi-basic", "Basic semi-auto rifle", "기본 반자동소총", 1, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future),
            new("primary.dusk", "Dusk", "Dusk", 2, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future),
            new("primary.kestrel", "Kestrel", "Kestrel", 2, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future),
            new("primary.warden", "Warden", "Warden", 3, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future),
            new("primary.solstice", "Solstice", "Solstice", 3, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future),
            new("optic.basic", "Sight", "조준경", 1, EquipmentCatalogCategory.Optic, EquipmentCatalogStatus.QaPart),
            new("optic.scope", "Scope", "배율 스코프", 2, EquipmentCatalogCategory.Optic, EquipmentCatalogStatus.QaPart),
            new("optic.advanced", "Advanced sight", "고급 조준 장치", 3, EquipmentCatalogCategory.Optic),
            new("grip.basic", "Grip", "손잡이", 1, EquipmentCatalogCategory.Grip),
            new("grip.advanced", "Upgraded grip", "고급 손잡이", 2, EquipmentCatalogCategory.Grip),
            new("magazine.extended", "Extended magazine", "확장 탄창", 2, EquipmentCatalogCategory.Magazine, EquipmentCatalogStatus.QaPart),
            new("frame.light", "Light frame", "경량 프레임", 3, EquipmentCatalogCategory.Frame),
            new("reload.quick", "Quick-load module", "신속 장전 모듈", 1, EquipmentCatalogCategory.Reload),
            new("modifier.ammo-common", "Common ammunition modifier", "공통 탄환 파츠", 2, EquipmentCatalogCategory.AmmoCommon),
            new("modifier.ammo-shotgun", "Shotgun ammunition modifier", "샷건용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoShotgun),
            new("modifier.ammo-energy", "Energy ammunition modifier", "에너지무기용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoEnergy, EquipmentCatalogStatus.Future),
            new("modifier.ammo-flame", "Flame ammunition modifier", "화염방사기용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoFlame, EquipmentCatalogStatus.Future),
        });

        private static readonly IReadOnlyDictionary<string, EquipmentCatalogEntry> ById =
            Entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);

        internal static bool TryGet(string id, out EquipmentCatalogEntry entry) => ById.TryGetValue(id, out entry);
    }
}

