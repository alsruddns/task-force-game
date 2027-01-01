using System;
using System.Collections.Generic;
using System.Linq;

namespace TaskForce.Rts
{
    internal enum EquipmentCatalogCategory
    {
        Automatic, Sniper, Shotgun, Machine, SemiAuto,
        Optic, Grip, Magazine, Frame, Reload, AmmoCommon, AmmoShotgun, AmmoEnergy, AmmoFlame,
        GrenadeLauncher, Flamethrower, EnergyWeapon, Mortar
    }

    internal enum EquipmentCatalogStatus { Pending, QaPart, Future, QaPartPreview, PlayablePart, FarmDisplay, LuckyDrawOnly }

    // Catalog values. Only the approved character movement bonus is used in play.
    internal readonly struct EquipmentDesignValues
    {
        internal readonly int Minimum, Maximum, Range, Quantity, CriticalPoints;
        internal readonly float Interval, Reload, Move;
        internal readonly bool CriticalUnitPending;
        internal int? ApprovedCriticalPoints => CriticalUnitPending ? null : CriticalPoints;

        internal EquipmentDesignValues(int minimum, int maximum, float interval, int range, int quantity,
            float reload, int criticalPoints = 0, float move = 0, bool criticalUnitPending = false)
        {
            Minimum = minimum;
            Maximum = maximum;
            Interval = interval;
            Range = range;
            Quantity = quantity;
            Reload = reload;
            CriticalPoints = criticalPoints;
            CriticalUnitPending = criticalUnitPending;
            Move = move;
        }
    }

    // Review values may be incomplete. Only the explicitly wired resource and cooldown passives affect equipped characters.
    internal readonly struct EquipmentReviewValues
    {
        internal readonly GameDamageType Type;
        internal readonly int MinimumHp, MaximumHp;
        internal readonly float Interval;
        internal readonly int? Range, Radius, Capacity, MaximumMpBonus;
        internal readonly float? RecoveryDelay, Move, BurnBonusPercent, MpRecoveryPerSecond, ActiveCooldownReductionPercent;

        internal EquipmentReviewValues(GameDamageType type, int minimumHp, int maximumHp, float interval,
            int? range = null, int? radius = null, int? capacity = null, float? recoveryDelay = null,
            float? move = null, int? maximumMpBonus = null, float? burnBonusPercent = null,
            float? mpRecoveryPerSecond = null, float? activeCooldownReductionPercent = null)
        {
            Type = type;
            MinimumHp = minimumHp;
            MaximumHp = maximumHp;
            Interval = interval;
            Range = range;
            Radius = radius;
            Capacity = capacity;
            RecoveryDelay = recoveryDelay;
            Move = move;
            MaximumMpBonus = maximumMpBonus;
            BurnBonusPercent = burnBonusPercent;
            MpRecoveryPerSecond = mpRecoveryPerSecond;
            ActiveCooldownReductionPercent = activeCooldownReductionPercent;
        }
    }

    internal readonly struct EquipmentCatalogEntry
    {
        internal readonly string Id, English, Korean;
        internal readonly int Tier;
        internal readonly EquipmentCatalogCategory Category;
        internal readonly EquipmentCatalogStatus Status;
        internal readonly EquipmentDesignValues? DesignValues;
        internal readonly EquipmentReviewValues? ReviewValues;
        // Design targets for pending parts, independent of legacy item effects.
        internal readonly (int Range, int CriticalPoints, int FrequencyPercent, double ReloadSeconds, int AttackPercent)? PartDesign;

        internal EquipmentCatalogEntry(string id, string english, string korean, int tier,
            EquipmentCatalogCategory category, EquipmentCatalogStatus status = EquipmentCatalogStatus.Pending,
            EquipmentDesignValues? designValues = null,
            (int Range, int CriticalPoints, int FrequencyPercent, double ReloadSeconds, int AttackPercent)? partDesign = null,
            EquipmentReviewValues? reviewValues = null)
        {
            Id = id;
            English = english;
            Korean = korean;
            Tier = tier;
            Category = category;
            Status = status;
            DesignValues = designValues;
            PartDesign = partDesign;
            ReviewValues = reviewValues;
        }

        internal bool IsIsolatedWorldCatalogItem => Status is EquipmentCatalogStatus.FarmDisplay or EquipmentCatalogStatus.LuckyDrawOnly ||
            (Tier == 1 && !IsPart && (DesignValues.HasValue || ReviewValues.HasValue));

        internal bool IsPart => Category >= EquipmentCatalogCategory.Optic && Category <= EquipmentCatalogCategory.AmmoFlame;
        internal IReadOnlyList<string> RoleIds => ApprovedEquipmentCatalog.RolesFor(Category);
        internal IReadOnlyList<string> LuckyDrawRoleIds => Category == EquipmentCatalogCategory.Automatic &&
            Status == EquipmentCatalogStatus.FarmDisplay ? ApprovedEquipmentCatalog.AutomaticLuckyDrawRoles : RoleIds;

        internal EquipmentCatalogCategory? PartSlot => Category switch
        {
            EquipmentCatalogCategory.AmmoShotgun or EquipmentCatalogCategory.AmmoEnergy or
                EquipmentCatalogCategory.AmmoFlame => EquipmentCatalogCategory.AmmoCommon,
            _ => IsPart ? Category : null
        };
    }

    // Design metadata is independent of playable inventory definitions and legacy save resolution.
    internal static class ApprovedEquipmentCatalog
    {
        private static readonly IReadOnlyList<string> AutomaticRoles = Array.AsReadOnly(new[]
            { "rifleman", "medic", "scout", "radio-operator" });
        internal static IReadOnlyList<string> AutomaticLuckyDrawRoles { get; } = Array.AsReadOnly(AutomaticRoles.Concat(new[]
        {
            DevelopmentRoleCatalog.LogisticsRoleId, MatchCoreRules.InfiltrationSpecialistId, DevelopmentDemolition.RoleId,
            DevelopmentRoleCatalog.ElectronicWarfareRoleId, DevelopmentRoleCatalog.SupplyScanRoleId,
            DevelopmentRoleCatalog.TankSupportRoleId
        }).ToArray());
        private static readonly IReadOnlyList<string> MarksmanRoles = Array.AsReadOnly(new[] { DevelopmentRoleCatalog.MarksmanRoleId });
        private static readonly IReadOnlyList<string> SniperRoles = Array.AsReadOnly(new[] { "sniper" });
        private static readonly IReadOnlyList<string> ShotgunRoles = Array.AsReadOnly(new[]
            { "engineer", "riot-control", "javelin" });
        private static readonly IReadOnlyList<string> MachineRoles = Array.AsReadOnly(new[] { "machine-gunner" });

        private static readonly IReadOnlyList<string> FlameRoles = Array.AsReadOnly(new[] { MatchCoreRules.PyroSpecialistId });
        private static readonly IReadOnlyList<string> EnergyRoles = Array.AsReadOnly(new[] { MatchCoreRules.EnergySpecialistId });

        private static readonly IReadOnlyList<string> MortarRoles = Array.AsReadOnly(new[] { ClassSkills.MortarRole });
        private static readonly IReadOnlyList<string> GrenadeLauncherRoles = Array.AsReadOnly(new[]
            { MatchCoreRules.BioEnhancedOperativeId, ClassSkills.GrenadierRole });

        internal static IReadOnlyList<string> RolesFor(EquipmentCatalogCategory category) => category switch
        {
            EquipmentCatalogCategory.Automatic => AutomaticRoles,
            EquipmentCatalogCategory.SemiAuto => MarksmanRoles,
            EquipmentCatalogCategory.Sniper => SniperRoles,
            EquipmentCatalogCategory.Shotgun => ShotgunRoles,
            EquipmentCatalogCategory.Machine => MachineRoles,
            EquipmentCatalogCategory.Flamethrower => FlameRoles,
            EquipmentCatalogCategory.EnergyWeapon => EnergyRoles,
            EquipmentCatalogCategory.Mortar => MortarRoles,
            EquipmentCatalogCategory.GrenadeLauncher => GrenadeLauncherRoles,
            _ => Array.Empty<string>()
        };

        internal static IReadOnlyList<EquipmentCatalogEntry> Entries { get; } = Array.AsReadOnly(new EquipmentCatalogEntry[]
        {
            new("primary.rifle", "Basic rifle", "기본 소총", 1, EquipmentCatalogCategory.Automatic, designValues: new EquipmentDesignValues(90, 100, .55f, 250, 40, 1.5f)),
            new("primary.rifle-light", "Light rifle", "기본 경량소총", 1, EquipmentCatalogCategory.Automatic, designValues: new EquipmentDesignValues(75, 90, .35f, 200, 40, 1.3f, move: .05f)),
            new("primary.vesper", "Vesper", "Vesper", 2, EquipmentCatalogCategory.Automatic, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(115, 130, .45f, 250, 30, 1.8f)),
            new("primary.rook", "Rook", "Rook", 2, EquipmentCatalogCategory.Automatic, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(95, 110, .4f, 250, 40, 1.4f, move: .05f)),
            new("primary.aegis", "Aegis", "Aegis", 3, EquipmentCatalogCategory.Automatic, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(160, 180, .45f, 300, 40, 1.3f, criticalPoints: 10)),
            new("primary.swift", "Swift", "Swift", 3, EquipmentCatalogCategory.Automatic, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(115, 130, .3f, 250, 50, 1.3f, criticalPoints: 10)),
            new("primary.precision", "Basic sniper rifle", "기본 저격소총", 1, EquipmentCatalogCategory.Sniper, designValues: new EquipmentDesignValues(250, 300, 1.5f, 600, 15, 1.5f)),
            new("primary.falcon", "Falcon", "Falcon", 2, EquipmentCatalogCategory.Sniper, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(350, 400, 1f, 650, 15, 1.5f)),
            new("primary.specter", "Specter", "Specter", 2, EquipmentCatalogCategory.Sniper, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(450, 550, 1.5f, 600, 15, 1.5f)),
            new("primary.horizon", "Horizon", "Horizon", 3, EquipmentCatalogCategory.Sniper, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(380, 420, .7f, 750, 20, 1.5f, criticalPoints: 15)),
            new("primary.sentinel", "Sentinel", "Sentinel", 3, EquipmentCatalogCategory.Sniper, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(650, 750, 1.2f, 800, 20, 1.5f, criticalPoints: 15)),
            new("primary.close", "Basic shotgun", "기본 샷건", 1, EquipmentCatalogCategory.Shotgun, designValues: new EquipmentDesignValues(140, 170, .8f, 120, 20, 1.5f)),
            new("primary.morrow", "Morrow", "Morrow", 2, EquipmentCatalogCategory.Shotgun, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(190, 220, 1f, 120, 20, 1.5f)),
            new("primary.bastion", "Bastion", "Bastion", 2, EquipmentCatalogCategory.Shotgun, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(160, 190, .6f, 120, 20, 1.5f)),
            new("primary.reaver", "Reaver", "Reaver", 3, EquipmentCatalogCategory.Shotgun, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(350, 400, .9f, 150, 20, 1.5f, criticalPoints: 10)),
            new("primary.rampart", "Rampart", "Rampart", 3, EquipmentCatalogCategory.Shotgun, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(240, 280, .5f, 150, 20, 1.5f, criticalPoints: 10)),
            new("primary.support", "Basic machine gun", "기본 기관총", 1, EquipmentCatalogCategory.Machine, designValues: new EquipmentDesignValues(80, 95, .3f, 250, 100, 3f)),
            new("primary.tempest", "Tempest", "Tempest", 2, EquipmentCatalogCategory.Machine, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(110, 130, .3f, 250, 100, 3f, move: .05f)),
            new("primary.cyclone", "Cyclone", "Cyclone", 3, EquipmentCatalogCategory.Machine, EquipmentCatalogStatus.FarmDisplay, designValues: new EquipmentDesignValues(140, 190, .25f, 300, 150, 2.5f, criticalPoints: 10)),
            new("primary.semi-basic", "Basic semi-auto rifle", "기본 반자동소총", 1, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.Future,
                designValues: new EquipmentDesignValues(135, 150, .75f, 400, 25, 1.5f)),
            new("primary.dusk", "Dusk", "Dusk", 2, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.LuckyDrawOnly,
                designValues: new EquipmentDesignValues(210, 230, .7f, 450, 25, 1.5f)),
            new("primary.kestrel", "Kestrel", "Kestrel", 2, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.LuckyDrawOnly,
                designValues: new EquipmentDesignValues(125, 145, .5f, 450, 30, 1.5f)),
            new("primary.warden", "Warden", "Warden", 3, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.LuckyDrawOnly,
                designValues: new EquipmentDesignValues(260, 310, .4f, 500, 20, 1.5f, criticalPoints: 15)),
            new("primary.solstice", "Solstice", "Solstice", 3, EquipmentCatalogCategory.SemiAuto, EquipmentCatalogStatus.LuckyDrawOnly,
                designValues: new EquipmentDesignValues(390, 420, .7f, 550, 20, 1.5f, criticalPoints: 15)),
            // GDD v333 names the starter; ITEM_DESIGN v16 §3 identifies its LV1 basic form.
            new("primary.grenade-launcher-basic", "Basic grenade launcher", "기본 유탄발사기", 1,
                EquipmentCatalogCategory.GrenadeLauncher, EquipmentCatalogStatus.Future,
                reviewValues: new(GameDamageType.Explosive, 120, 130, .7f, range: 250, radius: 5,
                    capacity: 15, recoveryDelay: 2f, maximumMpBonus: 0)),
            new("primary.havoc", "Havoc", "Havoc", 2, EquipmentCatalogCategory.GrenadeLauncher, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Explosive, 170, 190, .7f, range: 300, radius: 7,
                    capacity: 15, recoveryDelay: 2f, maximumMpBonus: 0)),
            new("primary.ruin", "Ruin", "Ruin", 3, EquipmentCatalogCategory.GrenadeLauncher, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Explosive, 230, 260, .65f, range: 350, radius: 9,
                    capacity: 15, recoveryDelay: 2f, maximumMpBonus: 50)),
            // GDD v336 and ITEM_DESIGN v17 approve these LV1 starters as disabled catalog entries.
            new("primary.flamethrower-basic", "Basic flamethrower", "기본 화염방사기", 1,
                EquipmentCatalogCategory.Flamethrower, EquipmentCatalogStatus.Future,
                reviewValues: new(GameDamageType.Fire, 70, 85, .5f, range: 60, capacity: 60, recoveryDelay: 2.5f)),
            new("primary.ember", "Ember", "Ember", 2, EquipmentCatalogCategory.Flamethrower, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Fire, 95, 110, .5f, range: 70, capacity: 60, recoveryDelay: 2.5f)),
            new("primary.inferno", "Inferno", "Inferno", 3, EquipmentCatalogCategory.Flamethrower, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Fire, 120, 140, .5f, range: 80, capacity: 60, recoveryDelay: 2.5f,
                    burnBonusPercent: 10)),
            new("primary.energy-weapon-basic", "Basic energy weapon", "기본 에너지무기", 1,
                EquipmentCatalogCategory.EnergyWeapon, EquipmentCatalogStatus.Future,
                reviewValues: new(GameDamageType.Energy, 80, 100, .6f, range: 300, capacity: 50, recoveryDelay: 1.5f)),
            new("primary.pulse", "Pulse", "Pulse", 2, EquipmentCatalogCategory.EnergyWeapon, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Energy, 110, 130, .55f, range: 350, capacity: 50, recoveryDelay: 1.5f)),
            new("primary.nova", "Nova", "Nova", 3, EquipmentCatalogCategory.EnergyWeapon, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Energy, 140, 160, .5f, range: 400, capacity: 50, recoveryDelay: 1.5f,
                    mpRecoveryPerSecond: .5f)),
            new("primary.mortar-basic", "Basic mortar", "기본 박격포", 1,
                EquipmentCatalogCategory.Mortar, EquipmentCatalogStatus.Future,
                reviewValues: new(GameDamageType.Explosive, 300, 350, 2f, range: 700, radius: 10,
                    capacity: 15, recoveryDelay: 3f, move: -.05f)),
            new("primary.atlas", "Atlas", "Atlas", 2, EquipmentCatalogCategory.Mortar, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Explosive, 400, 450, 2f, range: 750, radius: 12,
                    capacity: 15, recoveryDelay: 3f, move: -.05f)),
            new("primary.ragnarok", "Ragnarok", "Ragnarok", 3, EquipmentCatalogCategory.Mortar, EquipmentCatalogStatus.LuckyDrawOnly,
                reviewValues: new(GameDamageType.Explosive, 550, 600, 2f, range: 800, radius: 15,
                    capacity: 15, recoveryDelay: 3f, move: -.05f, activeCooldownReductionPercent: 10)),
            new("optic.basic", "Sight", "조준경", 1, EquipmentCatalogCategory.Optic, EquipmentCatalogStatus.QaPart),
            new("optic.scope", "Scope", "배율 스코프", 2, EquipmentCatalogCategory.Optic, EquipmentCatalogStatus.QaPart),
            new("optic.advanced", "Advanced sight", "고급 조준 장치", 3, EquipmentCatalogCategory.Optic, partDesign: (200, 10, 0, 0, 0)),
            new("grip.basic", "Grip", "손잡이", 1, EquipmentCatalogCategory.Grip, EquipmentCatalogStatus.PlayablePart, partDesign: (0, 0, 10, 0, 0)),
            new("grip.advanced", "Upgraded grip", "고급 손잡이", 2, EquipmentCatalogCategory.Grip, EquipmentCatalogStatus.PlayablePart, partDesign: (0, 0, 20, 0, 0)),
            new("magazine.extended", "Extended magazine", "확장 탄창", 2, EquipmentCatalogCategory.Magazine, EquipmentCatalogStatus.QaPart),
            new("frame.light", "Light frame", "경량 프레임", 3, EquipmentCatalogCategory.Frame),
            new("reload.quick", "Quick-load module", "신속 장전 모듈", 1, EquipmentCatalogCategory.Reload, EquipmentCatalogStatus.PlayablePart, partDesign: (0, 0, 0, -.5, 0)),
            new("modifier.ammo-common", "Armor-piercing part", "철갑탄", 2, EquipmentCatalogCategory.AmmoCommon, EquipmentCatalogStatus.PlayablePart, partDesign: (0, 0, 0, 0, 20)),
            new(EquipmentContent.ShotgunAmmoPartId, "Shotgun ammunition modifier", "샷건용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoShotgun, EquipmentCatalogStatus.PlayablePart, partDesign: (0, 0, 0, 0, 20)),
            new("modifier.ammo-energy", "Energy ammunition modifier", "에너지무기용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoEnergy, EquipmentCatalogStatus.Future),
            new("modifier.ammo-flame", "Flame ammunition modifier", "화염방사기용 탄환 파츠", 2, EquipmentCatalogCategory.AmmoFlame, EquipmentCatalogStatus.Future),
        });

        private static readonly IReadOnlyDictionary<string, EquipmentCatalogEntry> ById =
            Entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);

        internal static bool TryGet(string id, out EquipmentCatalogEntry entry) => ById.TryGetValue(id, out entry);
    }
}

