using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private static readonly string[] EncyclopediaTabs =
            { "EncyclopediaItems", "EncyclopediaMonsters", "EncyclopediaRoles", "EncyclopediaTraits", "EncyclopediaSkins" };
        private const int EntriesPerPage = 8;
        private Button formationEncyclopedia;
        private bool encyclopediaOpen;
        private int encyclopediaTab, encyclopediaPage, encyclopediaSelected;

        private readonly struct EncyclopediaEntry
        {
            internal readonly string Title, Details;
            internal EncyclopediaEntry(string title, string details) { Title = title; Details = details; }
        }

        private void OpenEncyclopedia()
        {
            encyclopediaOpen = true;
            encyclopediaTab = encyclopediaPage = encyclopediaSelected = 0;
            DrawEncyclopedia();
        }

        private void CloseEncyclopedia()
        {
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
                SaveButton(saveCard, "Encyclopedia Tab " + tab, EncyclopediaTabs[tab], 24 + tab * 127, 62, 120,
                    () =>
                    {
                        encyclopediaTab = target;
                        encyclopediaPage = encyclopediaSelected = 0;
                        DrawEncyclopedia();
                    }).interactable = encyclopediaTab != tab;
            }

            var entries = EncyclopediaRows().ToArray();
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
            var detailLabel = Label(saveCard, details, 272, 110, 380, 308, 16);
            detailLabel.name = "Encyclopedia Details";
            detailLabel.alignment = TextAnchor.UpperLeft;
            detailLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            SaveButton(saveCard, "Encyclopedia Back", "SaveBack", 24, 448, 119, CloseEncyclopedia);
            Label(saveCard, UiText.Get("EncyclopediaPage", encyclopediaPage + 1, lastPage + 1), 289, 448, 106, 30, 14)
                .alignment = TextAnchor.MiddleCenter;
            PageButton("Encyclopedia Previous", "SavePrevious", 159, -1, encyclopediaPage > 0);
            PageButton("Encyclopedia Next", "SaveNext", 410, 1, encyclopediaPage < lastPage);

            void PageButton(string name, string key, float left, int offset, bool enabled) =>
                SaveButton(saveCard, name, key, left, 448, 122, () =>
                {
                    encyclopediaPage += offset;
                    encyclopediaSelected = encyclopediaPage * EntriesPerPage;
                    DrawEncyclopedia();
                }).interactable = enabled;
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaRows()
        {
            switch (encyclopediaTab)
            {
                case 0: return EncyclopediaItems();
                case 1: return EncyclopediaMonsters();
                case 2: return settings.roles.Where(role => MatchCoreRules.HasRole(role.id)).Select(EncyclopediaRole);
                case 3: return CommonTraits.Definitions.Select(EncyclopediaTrait);
                default: return new[] { new EncyclopediaEntry(UiText.Get("EncyclopediaAppearance"),
                    UiText.Get("EncyclopediaSkinPending")) };
            }
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaItems()
        {
            var (supplies, armor) = command.EncyclopediaEquipment;
            var definitions = new[]
            {
                ItemDefinition.ForSupply(supplies?.treatment), ItemDefinition.ForSupply(supplies?.infectionCure),
                InventoryCatalog.StartingArmor(armor), ItemDefinition.Magazine, ItemDefinition.MagazineBox
            }.Concat(InventoryCatalog.FarmEquipment).Concat(EquipmentContent.Definitions);
            foreach (var item in definitions.Where(item => item != null).GroupBy(item => item.Id).Select(group => group.First()))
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
                    ItemKind.Magazine or ItemKind.MagazineBox => "EncyclopediaItemSupply",
                    _ => "EncyclopediaItemConsumable"
                };
                bool starter = item.Id == "armor.basic" || item == ItemDefinition.Magazine ||
                    settings.roles.Any(role => InventoryCatalog.StartingPrimary(role.id) == item);
                string source = item.Id == "armor.basic" ? "EncyclopediaSourceStarter" :
                    starter ? "EncyclopediaSourceStarterAndLoot" : "EncyclopediaSourceLoot";
                string status = UiText.Get(carried ? "EncyclopediaCarried" : "EncyclopediaDiscovered");
                string detail = item.Level <= 0 ? UiText.Get("EncyclopediaUnassignedLoot", UiText.Get(group), status) :
                    UiText.Get("EncyclopediaItemSummary", UiText.Get(group), item.Level, status, UiText.Get(source));
                if (command.EncyclopediaFarm is FarmPolicy farm && item.Level > 1)
                    detail += "\n" + UiText.Get("EncyclopediaLootGate",
                        UiText.MinutesSeconds(item.Level == 2 ? farm.levelTwoAt : farm.levelThreeAt));
                if (item.Kind == ItemKind.Armor)
                    detail += "\n\n" + UiText.Get("EncyclopediaArmorStats", item.Armor.Defense, item.Armor.Shield);
                else if (item.Kind == ItemKind.Treatment)
                    detail += "\n\n" + UiText.Get("EncyclopediaTreatment", supplies.treatment.healthRestored);
                else if (item.Effect == ItemEffect.Campfire)
                    detail += "\n\n" + UiText.Get("CampfireGuide", EquipmentContent.CampfireRadius,
                        EquipmentContent.CampfireLifetime, EquipmentContent.CampfireRecovery);
                else if (item.Effect == ItemEffect.NightVision)
                    detail += "\n\n" + UiText.Get("NightVisionGuide", item.Magnitude, EquipmentContent.NightVisionCritical * 100);
                else if (item.Installation.HasValue)
                    detail += "\n\n" + UiText.Get("EncyclopediaInstallation", item.Magnitude, item.Duration);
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
                        ItemEffect.Flare or ItemEffect.FlareTool => "EncyclopediaLightEffect",
                        ItemEffect.Fuel => "EncyclopediaFuel",
                        _ => null
                    };
                    if (effect != null) detail += "\n\n" + UiText.Get(effect, item.Magnitude, item.Duration);
                }
                yield return new EncyclopediaEntry(UiText.Get(item.LabelKey), detail);
            }
        }

        private IEnumerable<EncyclopediaEntry> EncyclopediaMonsters()
        {
            foreach (var monster in MonsterCatalog.Live.Definitions.OrderBy(row => row.Grade).ThenBy(row => row.Id))
            {
                if (!traitProfile.Encyclopedia.KnowsMonster(monster.Id) || !monster.CanSpawn)
                {
                    yield return new EncyclopediaEntry("?", UiText.Get(monster.CanSpawn ? "EncyclopediaDiscoverMonster" : "EncyclopediaPending"));
                    continue;
                }
                yield return new EncyclopediaEntry(UiText.Get(monster.LabelKey),
                    UiText.Get("EncyclopediaMonsterStats", monster.Grade, monster.Health, monster.Speed,
                        monster.Defense, monster.CriticalDefense.GetValueOrDefault() * 100, monster.Experience));
            }
        }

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
            return new EncyclopediaEntry(UiText.Role(role.id, role.label), string.Join("\n", lines));
        }

        private static string TraitDescription(CommonTraitDefinition definition) => definition.Trait switch
        {
            CommonTrait.FocusRecharge => UiText.Get(definition.LabelKey + "Info", CommonTraits.FocusDefeatRechargeReductionSeconds),
            CommonTrait.RadioSupportEnergy => UiText.Get(definition.LabelKey + "Info", CommonTraits.RadioSupportRecovery),
            _ => UiText.Get(definition.LabelKey + "Info")
        };

        private EncyclopediaEntry EncyclopediaTrait(CommonTraitDefinition definition)
        {
            string method = definition.RequiresHellClear
                ? UiText.Get("EncyclopediaHell", UiText.Role(definition.RequiredRole,
                    settings.roles.FirstOrDefault(role => role.id == definition.RequiredRole)?.label ?? definition.RequiredRole))
                : UiText.Get("EncyclopediaXpUnlock", definition.UnlockExperience);
            string status = UiText.Get(traitProfile.IsUnlocked(definition.Trait) ? "EncyclopediaOwned" : "EncyclopediaLocked");
            string pending = definition.RuntimeAvailable ? "" : "\n" + UiText.Get("EncyclopediaPending");
            return new EncyclopediaEntry(UiText.Get(definition.LabelKey), status + "\n" + method + pending +
                "\n\n" + TraitDescription(definition));
        }
    }
}
