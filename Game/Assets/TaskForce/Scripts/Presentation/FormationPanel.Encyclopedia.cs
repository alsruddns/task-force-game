using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private static readonly string[] EncyclopediaTabs =
            { "EncyclopediaItems", "EncyclopediaMonsters", "EncyclopediaRoles", "EncyclopediaTraits", "EncyclopediaSkins", "EncyclopediaBasics" };
        private const int BasicsTab = 5;
        private const string RecoveryGuide = "basics.recovery", GrowthGuide = "basics.growth", ControlsGuide = "basics.controls";
        private const string InjuryGuide = "basics.injuries", WeatherOddsGuide = "basics.weather-odds";
        private const string WaveGuide = "basics.wave-plan", RoamingGuide = "basics.roaming-plan";
        private const int EntriesPerPage = 8;
        private Button formationEncyclopedia;
        private bool encyclopediaOpen;
        private int encyclopediaTab, encyclopediaPage, encyclopediaSelected;
        private readonly Stack<(int Tab, int Page, int Entry)> encyclopediaHistory = new();

        private readonly struct EncyclopediaEntry
        {
            internal readonly string Title, Details, Id;
            internal EncyclopediaEntry(string title, string details, string id = null)
            {
                Title = title;
                Details = details;
                Id = id;
            }
        }

        private void OpenEncyclopedia() => ShowEncyclopedia(null);

        internal bool OpenContextEncyclopedia(string itemId)
        {
            if (BlocksWorldInput || !command.AcceptsWorldInput || Time.timeScale <= 0) return false;
            ShowEncyclopedia(itemId);
            return true;
        }

        private void ShowEncyclopedia(string itemId)
        {
            encyclopediaOpen = true;
            encyclopediaHistory.Clear();
            encyclopediaTab = encyclopediaPage = encyclopediaSelected = 0;
            if (itemId != null)
                encyclopediaSelected = Mathf.Max(0, FindEncyclopediaEntry(0, itemId).Index);
            encyclopediaPage = encyclopediaSelected / EntriesPerPage;
            DrawEncyclopedia();
        }

        private (int Index, EncyclopediaEntry Entry) FindEncyclopediaEntry(int tab, string id)
        {
            if ((uint)tab >= EncyclopediaTabs.Length || string.IsNullOrEmpty(id)) return (-1, default);
            var entries = EncyclopediaRows(tab).ToArray();
            int index = System.Array.FindIndex(entries, row => row.Id == id);
            return (index, index >= 0 ? entries[index] : default);
        }

        internal bool TryFollowEncyclopediaEntry(int tab, string id)
        {
            if (!encyclopediaOpen) return false;
            int index = FindEncyclopediaEntry(tab, id).Index;
            if (index < 0 || (tab == encyclopediaTab && index == encyclopediaSelected)) return false;
            encyclopediaHistory.Push((encyclopediaTab, encyclopediaPage, encyclopediaSelected));
            encyclopediaTab = tab;
            encyclopediaSelected = index;
            encyclopediaPage = index / EntriesPerPage;
            DrawEncyclopedia();
            return true;
        }

        private void CloseEncyclopedia()
        {
            if (encyclopediaHistory.Count > 0)
            {
                (encyclopediaTab, encyclopediaPage, encyclopediaSelected) = encyclopediaHistory.Pop();
                DrawEncyclopedia();
                return;
            }
            encyclopediaOpen = false;
            if (paused) DrawPause();
            else CloseSaveMenu();
        }

        private void DrawEncyclopedia()
        {
            StartSavePage("EncyclopediaTitle");
            for (int tab = 0; tab < EncyclopediaTabs.Length; tab++)
            {
                int target = tab;
                SaveButton(saveCard, "Encyclopedia Tab " + tab, EncyclopediaTabs[tab], 24 + tab * 105, 62, 99,
                    () =>
                    {
                        encyclopediaTab = target;
                        encyclopediaPage = encyclopediaSelected = 0;
                        DrawEncyclopedia();
                    }).interactable = encyclopediaTab != tab;
            }

            var entries = EncyclopediaRows(encyclopediaTab).ToArray();
            int lastPage = Mathf.Max(0, (entries.Length - 1) / EntriesPerPage);
            for (int i = encyclopediaPage * EntriesPerPage; i < entries.Length &&
                i < (encyclopediaPage + 1) * EntriesPerPage; i++)
            {
                int entry = i;
                var button = SaveButton(saveCard, "Encyclopedia Entry " + i, "EncyclopediaUnknown", 24,
                    104 + (i % EntriesPerPage) * 38, 226, () => { encyclopediaSelected = entry; DrawEncyclopedia(); });
                button.GetComponentInChildren<Text>().text = entries[i].Title;
                button.interactable = i != encyclopediaSelected;
            }

            var details = entries.Length == 0 ? UiText.Get("EncyclopediaPending") :
                entries[encyclopediaSelected].Title + "\n\n" + entries[encyclopediaSelected].Details;
            var links = entries.Length == 0
                ? System.Array.Empty<(int Tab, string Id, string Title)>()
                : RelatedEncyclopediaEntries(entries[encyclopediaSelected].Id).Select(destination =>
                    (destination.Tab, destination.Id, FindEncyclopediaEntry(destination.Tab, destination.Id).Entry.Title))
                    .Where(destination => encyclopediaTab != BasicsTab || destination.Title != null).ToArray();
            int linkTop = 406 - Mathf.Max(0, (links.Length - 1) / 2) * 34;
            var detailLabel = Label(saveCard, details, 272, 110, 380, links.Length == 0 ? 308 : linkTop - 138, 16);
            if (links.Length > 0)
            {
                Label(saveCard, UiText.Get("HelpRelated"), 272, linkTop - 27, 380, 24, 14);
                for (int i = 0; i < links.Length; i++)
                {
                    var destination = links[i];
                    var link = SaveButton(saveCard, "Encyclopedia Related " + i, "EncyclopediaUnknown",
                        272 + 191 * (i % 2), linkTop + 34 * (i / 2), 182,
                        () => TryFollowEncyclopediaEntry(destination.Tab, destination.Id));
                    link.interactable = destination.Title != null;
                    if (link.interactable) link.GetComponentInChildren<Text>().text = destination.Title;
                }
            }
            detailLabel.name = "Encyclopedia Details";
            detailLabel.alignment = TextAnchor.UpperLeft;
            detailLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            SaveButton(saveCard, "Encyclopedia Back", "SaveBack", 24, 448, 119, CloseEncyclopedia);
            Label(saveCard, UiText.Get("EncyclopediaPage", encyclopediaPage + 1, lastPage + 1), 289, 448, 106, 30, 14)
                .alignment = TextAnchor.MiddleCenter;
            PageButton("Encyclopedia Previous", "SavePrevious", 159, -1, encyclopediaPage > 0);
            PageButton("Encyclopedia Next", "SaveNext", 410, 1, encyclopediaPage < lastPage);
            if (CanManageUnlockGoals && entries.Length > 0)
                DrawEncyclopediaGoalButton(entries[encyclopediaSelected].Id);

            void PageButton(string name, string key, float left, int offset, bool enabled) =>
                SaveButton(saveCard, name, key, left, 448, 122, () =>
                {
                    encyclopediaPage += offset;
                    encyclopediaSelected = encyclopediaPage * EntriesPerPage;
                    DrawEncyclopedia();
                }).interactable = enabled;
        }

        private IEnumerable<(int Tab, string Id)> RelatedEncyclopediaEntries(string id)
        {
            if (id == null) yield break;
            var supplies = command.EncyclopediaEquipment.Supplies;
            var treatmentId = ItemDefinition.ForSupply(supplies?.treatment)?.Id;
            var cureId = ItemDefinition.ForSupply(supplies?.infectionCure)?.Id;
            if (encyclopediaTab == BasicsTab && id == RecoveryGuide)
            {
                yield return (0, treatmentId);
                yield return (0, InventoryCatalog.FindPickup("energy")?.Id);
                yield return (0, InventoryCatalog.FindPickup("stamina")?.Id);
                yield return (BasicsTab, GrowthGuide);
                yield return (BasicsTab, ControlsGuide);
            }
            else if (encyclopediaTab == 0)
            {
                if (id == treatmentId || id == cureId) yield return (2, "medic");
                if (id == ItemDefinition.Magazine.Id) yield return (0, ItemDefinition.MagazineBox.Id);
                if (id == ItemDefinition.MagazineBox.Id) yield return (0, ItemDefinition.Magazine.Id);
            }
            else if (encyclopediaTab == 2 && id == "medic")
            {
                if (treatmentId != null) yield return (0, treatmentId);
                if (cureId != null) yield return (0, cureId);
            }
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaRows(int tab)
        {
            switch (tab)
            {
                case 0: return EncyclopediaItems();
                case 1: return EncyclopediaMonsters();
                case 2: return EncyclopediaRoles();
                case 3: return CommonTraits.Definitions.Select(EncyclopediaTrait);
                case BasicsTab: return EncyclopediaBasics();
                default: return new[] { new EncyclopediaEntry(UiText.Get("EncyclopediaAppearance"),
                    UiText.Get("EncyclopediaSkinPending")) };
            }
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaBasics()
        {
            var keys = command.Display.Shortcuts;
            yield return new EncyclopediaEntry(UiText.Get("EncyclopediaRecoveryTitle"),
                UiText.Get("EncyclopediaRecoveryGuide", UiText.Get("RecoveryItemOptions")), RecoveryGuide);
            yield return new EncyclopediaEntry(UiText.Get("Growth"),
                keys[ShortcutAction.SkillInvestment] == Key.None ? UiText.Get("HelpUnspentMenu") :
                    UiText.Get("HelpUnspent", keys.KeyLabel(ShortcutAction.SkillInvestment)), GrowthGuide);
            yield return new EncyclopediaEntry(UiText.Get("ShortcutsTitle"),
                UiText.Get("HelpSelection", keys.KeyLabel(ShortcutAction.WorldCommand), keys.KeyLabel(ShortcutAction.QueueModifier)) +
                "\n\n" + UiText.Get("EncyclopediaControlGuide", keys.KeyLabel(ShortcutAction.Cancel), keys.KeyLabel(ShortcutAction.Pause)) +
                "\n\n" + UiText.Get("EncyclopediaCameraShortcutGuide", keys.KeyLabel(ShortcutAction.CycleAndFocus),
                    keys.KeyLabel(ShortcutAction.CameraFollow), keys.KeyLabel(ShortcutAction.CameraReset)), ControlsGuide);
            var distribution = command.ActiveEncounter?.MatchInjuryDistribution ?? InjuryDistribution.Read(command.MinimapLayout);
            var catalog = MonsterCatalog.Live;
            var gradeChances = Enumerable.Range(1, 4).Select(grade => catalog.InjuryChanceForGrade(grade) * 100);
            var weights = Enumerable.Range(0, InjuryRules.Count).Select(index =>
            {
                var injury = (Injury)index;
                return UiText.Get("EncyclopediaInjuryWeight", UiText.Get("Injury" + injury), distribution.Weight(injury));
            });
            yield return new EncyclopediaEntry(UiText.Get("EncyclopediaInjuryTitle"),
                UiText.Get("EncyclopediaInjuryGradeChance", string.Join(" / ", gradeChances.Select(rate => $"{rate:0.#}%"))) +
                "\n\n" + UiText.Get("EncyclopediaInjuryConditional") + "\n" + string.Join("\n", weights), InjuryGuide);
            var weather = command.ActiveEncounter?.Weather;
            var settings = command.MinimapLayout?.weather ?? new WeatherSettings();
            var weatherWeights = weather?.CopyWeights() ?? settings.CopyValidatedWeights();
            var kinds = Enumerable.Range(1, WeatherSettings.KindCount).Select(kind => UiText.Get("Weather" + (WeatherKind)kind));
            var rows = Enumerable.Range(0, WeatherSettings.DifficultyCount).Select(index =>
                UiText.Get("EncyclopediaWeatherOddsRow", UiText.Get("Difficulty" + (WeatherDifficulty)index),
                    string.Join(" / ", weatherWeights.Skip(index * WeatherSettings.KindCount).Take(WeatherSettings.KindCount)
                        .Select(weight => $"{weight}%"))));
            yield return new EncyclopediaEntry(UiText.Get("EncyclopediaWeatherOddsTitle"),
                UiText.Get("EncyclopediaWeatherOddsScope") + "\n\n" + string.Join(" / ", kinds) + "\n\n" +
                string.Join("\n", rows), WeatherOddsGuide);

            var encounter = command.ActiveEncounter;
            var wavePlan = encounter?.SurvivalWaves?.SettingsSnapshot() ?? command.MinimapLayout?.survivalWaves;
            if (wavePlan?.waves is { Length: > 0 } && wavePlan.intervalSeconds > 0)
            {
                var waveRows = wavePlan.waves.Select((row, index) =>
                {
                    long seconds = (index + 1L) * wavePlan.intervalSeconds;
                    return UiText.Get("EncyclopediaWavePlanRow", seconds / 60, seconds % 60,
                        row.level1, row.level2, row.level3, row.level4);
                });
                yield return new EncyclopediaEntry(UiText.Get("EncyclopediaWavePlanTitle"),
                    UiText.Get("EncyclopediaWavePlanScope") + "\n\n" + string.Join("\n", waveRows), WaveGuide);
            }
            var roaming = encounter?.Roaming;
            var roamingPlan = roaming?.SettingsSnapshot() ?? command.MinimapLayout?.roaming;
            if (roamingPlan?.weights is { Length: > 0 })
            {
                string schedule = UiText.Get("EncyclopediaRoamingPlanSchedule", roamingPlan.initialCount,
                    roamingPlan.periodicCount, UiText.MinutesSeconds(roamingPlan.intervalSeconds));
                if (roaming?.Snapshot.mixedGroundPool ?? (roamingPlan.levelTwoPercent == 50))
                    schedule += "\n" + UiText.Get("EncyclopediaRoamingPlanGrades",
                        UiText.MinutesSeconds(roamingPlan.levelTwoUnlockSeconds));
                var regions = roamingPlan.weights.Select(row => UiText.Get("EncyclopediaRoamingPlanRegion",
                    PrototypeHud.WeatherRegionName(row.id, UiText.IsKorean), row.percent));
                yield return new EncyclopediaEntry(UiText.Get("EncyclopediaRoamingPlanTitle"),
                    schedule + "\n\n" + UiText.Get("EncyclopediaRoamingPlanScope") + "\n" + string.Join("\n", regions), RoamingGuide);
            }
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaItems()
        {
            var (supplies, armor) = command.EncyclopediaEquipment;
            var definitions = new[]
            {
                ItemDefinition.ForSupply(supplies?.treatment), ItemDefinition.ForSupply(supplies?.infectionCure),
                InventoryCatalog.StartingArmor(armor), ItemDefinition.Magazine, ItemDefinition.MagazineBox
            }.Concat(InventoryCatalog.FarmEquipment).Append(InventoryCatalog.HeavyArmor)
                .Append(InventoryCatalog.ShockGuard).Concat(EquipmentContent.Definitions);
            var entries = definitions.Where(item => item != null).GroupBy(item => item.Id).Select(group => group.First()).ToArray();
            foreach (var item in entries)
            {
                if (!traitProfile.Encyclopedia.KnowsItem(item.Id))
                {
                    yield return new EncyclopediaEntry("?", UiText.Get("EncyclopediaDiscoverItem"));
                    continue;
                }

                bool carried = command.ActiveEncounter?.SquadCombatants.Any(actor =>
                    actor.InstallationOwner.Inventory?.EncyclopediaItemIds().Contains(item.Id) == true) == true;
                string group = item.Kind switch
                {
                    ItemKind.Primary => "EncyclopediaItemGear",
                    ItemKind.Armor => "EncyclopediaItemArmor",
                    ItemKind.Part => "EncyclopediaItemPart",
                    ItemKind.Passive => "EncyclopediaItemPassive",
                    ItemKind.Active when item.Reusable => "EncyclopediaReusableGear",
                    ItemKind.Magazine or ItemKind.MagazineBox => "EncyclopediaItemSupply",
                    _ => "EncyclopediaItemConsumable"
                };
                bool starter = item.Id == "armor.basic" || item == ItemDefinition.Magazine ||
                    settings.roles.Any(role => InventoryCatalog.StartingPrimary(role.id) == item);
                string source = starter ? "EncyclopediaSourceStarterAndLoot" : "EncyclopediaSourceLoot";
                string status = UiText.Get(carried ? "EncyclopediaCarried" : "EncyclopediaDiscovered");
                string detail = item.Installation.HasValue
                    ? UiText.Get("EncyclopediaSupportLoot", status, UiText.Get(source))
                    : item.Level <= 0 ? UiText.Get("EncyclopediaUnassignedLoot", UiText.Get(group), status) :
                    UiText.Get("EncyclopediaItemSummary", UiText.Get(group), item.Level, status, UiText.Get(source));
                if (command.EncyclopediaFarmTiers is FarmTierPolicy farm && item.Level > 1 && !item.Installation.HasValue)
                    detail += "\n" + UiText.Get("EncyclopediaLootGate",
                        UiText.MinutesSeconds(item.Level == 2 ? farm.levelTwoAt : farm.levelThreeAt));
                if (item.Kind == ItemKind.Armor)
                {
                    detail += "\n\n" + UiText.Get("EncyclopediaArmorStats", item.Armor.Defense, item.Armor.Shield,
                        item.Armor.CriticalDefense, item.Armor.MoveStat);
                    if (item.HasShockGuardEffect)
                        detail += "\n" + UiText.Get("EncyclopediaShockGuard", InventoryCatalog.ShockGuardRadius,
                            InventoryCatalog.ShockGuardDuration, item.Cooldown);
                }
                else if (item.Kind == ItemKind.Treatment)
                    detail += "\n\n" + UiText.Get("EncyclopediaTreatment", item.TreatmentHealing);
                else if (item.Effect == ItemEffect.NightVision)
                    detail += "\n\n" + UiText.Get("NightVisionGuide", item.Magnitude, EquipmentContent.NightVisionCritical * 100);
                else if (item.Installation.HasValue)
                {
                    detail += "\n\n" + UiText.Get("EncyclopediaInstallation", item.Magnitude, item.Duration);
                    if (item.Installation == InstallationKind.Campfire)
                    {
                        var (radius, rate) = FacilityRecoverySettings.Read(command.MinimapLayout, InstallationKind.Campfire);
                        detail += "\n" + UiText.Get("CampfireGuide", radius, EquipmentContent.CampfireLifetime, rate);
                    }
                    if (item.Installation is InstallationKind.RestSite or InstallationKind.FieldInfirmary)
                    {
                        var kind = item.Installation.Value;
                        var (radius, rate) = FacilityRecoverySettings.Read(command.MinimapLayout, kind);
                        detail += "\n" + UiText.Get(kind == InstallationKind.RestSite ? "RestSiteGuide" : "FieldInfirmaryGuide",
                            radius, rate);
                    }
                    if (item.Installation == InstallationKind.SupplyStorage)
                        detail += "\n" + UiText.Get("StorageGuide", UnitInventory.StorageSlots, UnitInventory.TransferDistance,
                            command.DisplayedFacilityRetrieval.minimumHealthFraction * 100);
                    if (item.Installation is { } facility && InstalledStructure.SupportsRecoveryPlanning(facility))
                        detail += "\n" + UiText.Get("InstallationRecoveryPreparation",
                            command.DisplayedFacilityRetrieval.preparationSeconds);
                }
                else if (item.Kind == ItemKind.Primary)
                    detail += "\n\n" + UiText.Get("EncyclopediaCompatible", string.Join(", ", settings.roles
                        .Where(role => item.Compatible(role.id)).Select(role => UiText.Role(role.id, role.label))));
                else if (item.Kind == ItemKind.Part)
                    detail += "\n\n" + UiText.Get("EncyclopediaPartNote");
                else if (item.Kind == ItemKind.InfectionCure)
                    detail += "\n\n" + UiText.Get("EncyclopediaCure");
                else
                {
                    string effect = item.Effect switch
                    {
                        ItemEffect.Energy => "EncyclopediaEnergy",
                        ItemEffect.Stamina => "EncyclopediaStamina",
                        ItemEffect.HealthUp => "EncyclopediaHealthUp",
                        ItemEffect.Mobility => "EncyclopediaMobility",
                        ItemEffect.Guard => "EncyclopediaGuard",
                        ItemEffect.Fuel => "EncyclopediaFuel",
                        _ => null
                    };
                    if (effect != null) detail += "\n\n" + UiText.Get(effect, item.Magnitude, item.Duration);
                }
                string supportInfo = item.Effect switch
                {
                    ItemEffect.Flare => UiText.Get("EncyclopediaLightMarker", item.Magnitude, item.Duration, item.StackLimit),
                    ItemEffect.FlareTool => UiText.Get("EncyclopediaLightTool", item.Magnitude, item.Duration, EquipmentContent.LightToolCharges),
                    ItemEffect.Medical => UiText.Get("EncyclopediaMedicalKit", item.Magnitude, item.Duration, item.Cooldown),
                    ItemEffect.EnergyPack => UiText.Get("EncyclopediaEnergyPack", item.BonusCapacity, item.Magnitude),
                    ItemEffect.Communications => UiText.Get("EncyclopediaCommsGear", item.Magnitude * 100),
                    ItemEffect.Backpack => UiText.Get("EncyclopediaBackpackGear", item.Magnitude),
                    _ => null
                };
                if (supportInfo != null) detail += "\n\n" + supportInfo;
                if (item.Effect == ItemEffect.SmokeArea)
                    detail += "\n" + UiText.Get("EncyclopediaSmokeConsumable", item.SupplyBundle, item.PointRange,
                        item.Magnitude, item.Duration, item.AreaMovementSlow * 100, item.StackLimit);
                else if (item.AreaMovementSlow > 0)
                    detail += "\n" + UiText.Get("EncyclopediaLightMovementSlow", item.AreaMovementSlow * 100);
                if (item.HasRevisedStackLimit && item.Effect != ItemEffect.Flare)
                    detail += "\n" + (item.InstantInMatch
                        ? UiText.Get("EncyclopediaInstantConsumableLimits", item.StackLimit)
                        : UiText.Get("EncyclopediaConsumableLimits", item.UseTime, item.StackLimit));
                if (item.Effect == ItemEffect.Guard && item.Level == 0)
                    detail += "\n" + UiText.Get("EncyclopediaLegacyGuard");
                string title = UiText.ItemName(item);
                if (ApprovedEquipmentCatalog.TryGet(item.Id, out var approved))
                {
                    title = EquipmentCatalogTitle(approved);
                    if (approved.DesignValues is EquipmentDesignValues values)
                        detail += "\n\n" + EquipmentDesignDetail(values);
                    else if (approved.ReviewValues is EquipmentReviewValues review)
                        detail += "\n\n" + EquipmentReviewDetail(review);
                }
                yield return new EncyclopediaEntry(title, detail, item.Id);
            }

            var runtimeIds = new HashSet<string>(entries.Select(item => item.Id), System.StringComparer.Ordinal);
            foreach (var entry in ApprovedEquipmentCatalog.Entries)
            {
                if (runtimeIds.Contains(entry.Id)) continue;
                bool future = entry.Status == EquipmentCatalogStatus.Future;
                bool isolatedCatalog = entry.IsIsolatedWorldCatalogItem &&
                    (command.ActiveEncounter is { } encounter ? encounter.Farming?.CatalogWeights != null : command.Map01RosterTest);
                string status = entry.Status == EquipmentCatalogStatus.LuckyDrawOnly ? "EncyclopediaLuckyDrawOnly" :
                    isolatedCatalog ? "EncyclopediaIsolatedCatalogStock" :
                    future ? "EncyclopediaCatalogFuture" : "EncyclopediaCatalogPending";
                string detail = UiText.Get(status,
                    entry.Tier, UiText.Get(entry.IsPart ? "EncyclopediaItemPart" : "EncyclopediaItemGear"));
                if (isolatedCatalog && entry.Status == EquipmentCatalogStatus.LuckyDrawOnly)
                    detail += "\n" + UiText.Get("EncyclopediaIsolatedCatalogSources");
                if (entry.DesignValues is EquipmentDesignValues values)
                {
                    detail += "\n\n" + EquipmentDesignDetail(values);
                    detail += "\n\n" + UiText.Get("EncyclopediaCompatible", string.Join(", ", settings.roles
                        .Where(role => entry.RoleIds.Contains(role.id)).Select(role => UiText.Role(role.id, role.label))));
                    if (entry.Status is EquipmentCatalogStatus.FarmDisplay or EquipmentCatalogStatus.LuckyDrawOnly)
                        detail += "\n" + UiText.Get("EncyclopediaLuckyDrawClasses",
                            string.Join(", ", entry.LuckyDrawRoleIds.Select(role => UiText.Role(role, role))));
                    yield return new EncyclopediaEntry(EquipmentCatalogTitle(entry), detail, entry.Id);
                }
                else if (entry.ReviewValues is EquipmentReviewValues review)
                {
                    detail += "\n\n" + EquipmentReviewDetail(review);
                    if (entry.RoleIds.Count > 0)
                        detail += "\n\n" + UiText.Get("EncyclopediaCompatible",
                            string.Join(", ", entry.RoleIds.Select(role => UiText.Role(role, role))));
                    yield return new EncyclopediaEntry(EquipmentCatalogTitle(entry), detail, entry.Id);
                }
                else yield return new EncyclopediaEntry(future ? EquipmentCatalogTitle(entry) : "?", detail);
            }
        }

        private static string EquipmentCatalogTitle(EquipmentCatalogEntry entry) =>
            UiText.IsKorean ? entry.Korean : entry.English;

        private static string EquipmentDesignDetail(EquipmentDesignValues values)
        {
            string detail = UiText.Get("EncyclopediaEquipmentDesign", values.Minimum, values.Maximum, values.Interval,
                values.Range, values.Quantity, values.Reload);
            if (values.CriticalPoints != 0)
                detail += "\n" + UiText.Get(values.CriticalUnitPending ? "InventoryAutomaticDesignCritical" : "EncyclopediaDesignCritical",
                    values.CriticalPoints);
            if (values.Move != 0) detail += "\n" + UiText.Get("EncyclopediaDesignMovement", values.Move);
            return detail;
        }

        internal static string EquipmentReviewDetail(EquipmentReviewValues values, bool equipped = false)
        {
            string detail = UiText.Get("EncyclopediaReviewOnly") + "\n" + UiText.DamageTooltip(values.Type) + "\n" +
                UiText.Get("EncyclopediaReviewHp", values.MinimumHp, values.MaximumHp, values.Interval);
            detail += "\n" + UiText.Get("EncyclopediaReviewDistances", Display(values.Range, "EncyclopediaReviewMeters"),
                Display(values.Radius, "EncyclopediaReviewMeters"));
            detail += "\n" + UiText.Get("EncyclopediaReviewCapacity", Display(values.Capacity),
                Display(values.RecoveryDelay, "EncyclopediaReviewSeconds"));
            if (values.Move is float move) detail += "\n" + UiText.Get("EncyclopediaReviewMove", move);
            string passiveState = UiText.Get(equipped ? "InventoryCatalogPassiveActive" : "InventoryCatalogPassiveWhenEquipped");
            if (values.MaximumMpBonus is int mp)
                detail += "\n" + (mp == 0 ? UiText.Get("EncyclopediaReviewNoExtra") : UiText.Get("InventoryCatalogPassiveMp", mp, passiveState));
            if (values.BurnBonusPercent is float burn) detail += "\n" + UiText.Get("EncyclopediaReviewBurn", burn);
            if (values.MpRecoveryPerSecond is float recovery)
                detail += "\n" + UiText.Get("InventoryCatalogPassiveRecovery", recovery, passiveState);
            if (values.ActiveCooldownReductionPercent is float cooldownReduction)
                detail += "\n" + UiText.Get("InventoryCatalogPassiveCooldown", cooldownReduction, passiveState);
            return detail;

            static string Display(float? value, string unit = null) => value.HasValue
                ? unit == null ? value.Value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : UiText.Get(unit, value.Value)
                : UiText.Get("EncyclopediaReviewUnconfirmed");
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaMonsters()
        {
            foreach (var monster in MonsterCatalog.Live.EncyclopediaDefinitions().OrderBy(row => row.Grade).ThenBy(row => row.Id))
            {
                bool hasPublishedStats = monster.HasEncyclopediaStats;
                if (!traitProfile.Encyclopedia.KnowsMonster(monster.Id) || !hasPublishedStats)
                {
                    yield return new EncyclopediaEntry("?", UiText.Get(hasPublishedStats ? "EncyclopediaDiscoverMonster" : "EncyclopediaPending"));
                    continue;
                }
                float walkingConversion = command.ActiveEncounter?.WalkingMetersPerSecondPerStat ??
                    command.MinimapLayout?.WalkingMetersPerSecondPerStat ?? Map01Layout.MetersPerSecondPerStat;
                yield return new EncyclopediaEntry(UiText.Get(monster.LabelKey), MonsterEncyclopediaDetail(monster, walkingConversion));
            }
        }

        internal static string MonsterEncyclopediaDetail(MonsterDefinition monster,
            float walkingConversion = Map01Layout.MetersPerSecondPerStat)
        {
            string pending = UiText.Get("EncyclopediaPending");
            string defense = monster.Defense?.ToString() ?? pending;
            string critical = monster.CriticalDefense is float value ? $"{value * 100:0.#}%" : pending;
            float speed = monster.Habitat == MonsterHabitat.Ground ? monster.MovementStat * walkingConversion : monster.Speed;
            string detail = monster.CanSpawnFixedTree || monster.CanSpawnSpecialEvent
                ? UiText.Get("EncyclopediaMonsterVitals", monster.Grade, monster.Health, speed)
                : UiText.Get("EncyclopediaMonsterStats", monster.Grade, monster.Health, speed,
                    defense, critical, monster.Experience);
            detail += "\n" + UiText.Get("EncyclopediaMonsterClassification", UiText.Get("SandboxMonster" + monster.Habitat),
                monster.SizeTypeId == null ? pending : UiText.Get("SandboxMonsterSize." + monster.SizeTypeId));
            if (monster.CanSpawnFixedTree) detail += "\n" + UiText.Get("EncyclopediaMonsterFixed");
            if (monster.CanSpawnSpecialEvent) detail += "\n" + UiText.Get("EncyclopediaMonsterSpecial");
            var mana = monster.ManaProfile;
            if (mana.Maximum > 0)
                detail += "\n" + UiText.Get("EncyclopediaMonsterMana", mana.Maximum, mana.Initial,
                    mana.RecoveryPerSecond, mana.Cost, mana.Cooldown);
            else detail += "\n" + UiText.Get("EncyclopediaMonsterNoMana");
            if (monster.BodyLengthMeters is float length)
                detail += "\n" + UiText.Get("SandboxCreatureLength", length);
            if (monster.ConcealmentRevealRadius > 0)
                detail += "\n" + UiText.Get("EncyclopediaConcealmentRevealRadius", monster.ConcealmentRevealRadius);
            if (monster.IlluminationSuppressionRadius > 0)
                detail += "\n" + UiText.Get("EncyclopediaMonsterIllumination", monster.IlluminationSuppressionRadius);
            if (monster.Id == Map01MonsterDesignCatalog.StormWyvernId)
                detail += "\n" + UiText.Get("EncyclopediaMonsterStorm", Map01MonsterDesignCatalog.StormWyvernAuraRadius,
                    Map01MonsterDesignCatalog.StormWyvernHealthPerSecond);
            if (monster.Id == Map01MonsterDesignCatalog.AbyssWormId)
            {
                var design = Map01MonsterDesignCatalog.Find(monster.Id);
                detail += "\n" + UiText.Get("EncyclopediaAbyssWormEffect", design.AttackMin, design.AttackMax,
                    Map01MonsterDesignCatalog.AbyssWormEffectRadius, design.AttackInterval);
            }
            if (monster.SummonCount > 0)
                detail += "\n" + UiText.Get("EncyclopediaMonsterSummonPending", monster.SummonInterval, monster.SummonCount);
            return detail;
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaRoles()
        {
            foreach (var role in settings.roles.Where(role => MatchCoreRules.HasRole(role.id)))
                yield return EncyclopediaRole(role);
            if (command.QaRolePreview) yield break;
            foreach (var role in DevelopmentRoleCatalog.Roles)
            {
                var stats = role.ApprovedBaseStats;
                var details = PreReleaseRoleSummary(role);
                if (stats.HasValue)
                    details += "\n" + UiText.Get("EncyclopediaRoleStats", stats.Value.Health,
                        stats.Value.Energy, stats.Value.WalkSpeed);
                details += "\n" + UiText.PreReleaseStartingItem(role, UiText.IsKorean);
                details += "\n" + UiText.PreReleaseStartingArmor(command.DevelopmentStartingArmor, UiText.IsKorean);
                details += "\n" + UiText.PreReleaseLeaderAura(role, UiText.IsKorean);
                if (role.Resources is { } rules)
                    details += "\n" + UiText.Qa21RoleDefaults(rules, UiText.IsKorean) + "\n" + UiText.Get("Qa21PendingSkills") +
                        "\n" + UiText.Get("Qa21TrainingAvailableRanks", role.Qa21TrainingRankLimit);
                yield return new EncyclopediaEntry(PreReleaseRoleName(role), details, role.Id);
            }
        }

        private static string PreReleaseRoleName(DevelopmentRole role) => UiText.IsKorean ? role.Korean : role.English;

        private static string PreReleaseRoleSummary(DevelopmentRole role) =>
            UiText.Get("PreReleaseMainRoleStatus", role.ApprovedUnlockXp);

        private EncyclopediaEntry EncyclopediaRole(FormationSettings.Role role)
        {
            var stats = MatchCoreRules.ForRole(role.id);
            var lines = new List<string>
            {
                UiText.Get(traitProfile.HasRole(role) ? "EncyclopediaOwned" : "EncyclopediaLocked"),
                UiText.Get(role.unlockExperience == 0 ? "EncyclopediaDefaultRole" : "EncyclopediaXpUnlock", role.unlockExperience),
                UiText.Get("EncyclopediaRoleStats", stats.Health, stats.Energy, stats.WalkSpeed),
                UiText.Get("EncyclopediaSkills")
            };
            foreach (bool auxiliary in new[] { false, true })
                for (var slot = GrowthSkill.Q; slot <= GrowthSkill.R; slot++)
                {
                    var skill = SkillCatalog.Resolve(role.id, slot, auxiliary);
                    if (skill == null) continue;
                    string label = UiText.Get(skill.LabelKey);
                    if (!skill.Implemented) label += " · " + UiText.Get("EncyclopediaPending");
                    lines.Add((auxiliary ? "B → " : "") + slot + "  " + label);
                }
            return new EncyclopediaEntry(UiText.Role(role.id, role.label), string.Join("\n", lines), role.id);
        }

        private static string TraitDescription(CommonTraitDefinition definition) => definition.Trait switch
        {
            CommonTrait.LastStand or CommonTrait.Escape or CommonTrait.EnergyCycle =>
                ApprovedCommonTraits.Find(definition.Trait).Details(UiText.IsKorean),
            CommonTrait.FocusRecharge => UiText.Get(definition.LabelKey + "Info", CommonTraits.FocusDefeatRechargeReductionSeconds),
            CommonTrait.RadioSupportEnergy => UiText.Get(definition.LabelKey + "Info", CommonTraits.RadioSupportRecovery),
            _ => UiText.Get(definition.LabelKey + "Info")
        };

        private EncyclopediaEntry EncyclopediaTrait(CommonTraitDefinition definition)
        {
            string method = definition.RequiresHellClear
                ? UiText.Get("EncyclopediaHell", UiText.Role(definition.RequiredRole,
                    settings.FindRole(definition.RequiredRole)?.label ?? definition.RequiredRole))
                : UiText.Get("EncyclopediaXpUnlock", definition.UnlockExperience);
            string status = UiText.Get(traitProfile.IsUnlocked(definition.Trait) ? "EncyclopediaOwned" : "EncyclopediaLocked");
            string pending = definition.RuntimeAvailable ? "" : "\n" + UiText.Get("EncyclopediaPending");
            return new EncyclopediaEntry(UiText.Get(definition.LabelKey), status + "\n" + method + pending +
                "\n\n" + TraitDescription(definition), definition.Id);
        }
    }
}
