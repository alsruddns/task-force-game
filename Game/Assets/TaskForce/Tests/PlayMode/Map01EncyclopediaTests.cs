using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TaskForce.Rts.Tests
{
    public sealed class Map01EncyclopediaTests
    {
        [UnityTest]
        public IEnumerator ApprovedMortarAndGrenadeCatalogRewardsStaySeparateFromNormalSupply()
        {
            string folder = Path.Combine(Path.GetTempPath(), "TaskForce-EquipmentRecords-" + Guid.NewGuid().ToString("N"));
            float savedTimeScale = Time.timeScale;
            UnitCommand.Map01RosterTestDirectoryOverride = folder;
            UnitCommand.SelectMap01RosterTest(false);
            try
            {
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                Click("Toggle Map01 roster test");
                yield return null;
                yield return null;

                var command = Object.FindFirstObjectByType<UnitCommand>();
                Assert.That(command.Map01RosterTest, Is.True);
                var panel = command.GetComponent<FormationPanel>();
                Click("Formation Encyclopedia");
                AssertEntry("primary.mortar-basic", 1, 300, 350, 2f);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewDistances",
                    UiText.Get("EncyclopediaReviewMeters", 700), UiText.Get("EncyclopediaReviewMeters", 10))), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewCapacity",
                    "15", UiText.Get("EncyclopediaReviewSeconds", 3))), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewMove", -.05)), Is.True);

                var starter = UnitInventory.StartingItemRecordDefinition(DevelopmentRoleCatalog.Find("mortar-specialist"),
                    "primary.mortar-basic");
                Assert.That(starter.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                Assert.That(starter.Weapon, Is.Null);
                Assert.That(starter.CatalogReview?.Range, Is.EqualTo(700));
                Assert.That(starter.CatalogReview?.Move, Is.EqualTo(-.05f));

                AssertEntry("primary.grenade-launcher-basic", 1, 120, 130, .7f);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewNoExtra")), Is.True);
                AssertEntry("primary.havoc", 2, 170, 190, .7f);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewDistances",
                    UiText.Get("EncyclopediaReviewMeters", 300), UiText.Get("EncyclopediaReviewMeters", 7))), Is.True);
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewCapacity",
                    "15", UiText.Get("EncyclopediaReviewSeconds", 2))), Is.True);
                AssertEntry("primary.ruin", 3, 230, 260, .65f);
                Assert.That(Map01Probe.DetailContains(UiText.Get("InventoryCatalogPassiveMp", 50,
                    UiText.Get("InventoryCatalogPassiveWhenEquipped"))), Is.True);
                AssertEntry("primary.atlas", 2, 400, 450, 2f);
                AssertEntry("primary.ragnarok", 3, 550, 600, 2f);
                Assert.That(Map01Probe.DetailContains(UiText.Get("InventoryCatalogPassiveCooldown", 10,
                    UiText.Get("InventoryCatalogPassiveWhenEquipped"))), Is.True);
                for (int index = 0; index <= 6; index++)
                    Click("Encyclopedia Back");

                string[] roles = { ClassSkills.MortarRole, MatchCoreRules.BioEnhancedOperativeId, ClassSkills.GrenadierRole };
                string[] secondTier = { "primary.atlas", "primary.havoc", "primary.havoc" };
                string[] thirdTier = { "primary.ragnarok", "primary.ruin", "primary.ruin" };
                GameObject.Find("Team Name").GetComponent<InputField>().text = "Equipment records";
                foreach (string role in roles)
                    Click("Map01 Test Add " + role);
                Click("Leader 1");
                for (int index = 0; index < roles.Length; index++)
                {
                    Assert.That(LuckyDrawReward.Candidates(roles[index], 2).Select(item => item.Id),
                        Is.EqualTo(new[] { secondTier[index] }));
                    Assert.That(LuckyDrawReward.Candidates(roles[index], 3).Select(item => item.Id),
                        Is.EqualTo(new[] { thirdTier[index] }));
                    Click("Formation Traits " + (index + 1));
                    while (GameObject.Find("Test trait lucky-draw") == null &&
                        GameObject.Find("Next test traits").GetComponent<Button>().interactable)
                        Click("Next test traits");
                    Click("Test trait lucky-draw");
                    Click("Close Traits");
                }

                Click("Start combat");
                yield return null;
                yield return null;
                var encounter = command.ActiveEncounter;
                Assert.That(encounter.IsolatedRoleRoster, Is.True);
                var rewards = command.SquadMembers.Select((member, index) =>
                {
                    Guid itemId = LuckyDrawReward.ItemId(Guid.ParseExact(encounter.RunId, "N"), member.DeploymentMember.Id);
                    var crate = encounter.SupplyCrates.Single(supply => supply.Source == SupplySource.LuckyDrawQa &&
                        supply.MarkerItem.InstanceId == itemId);
                    Assert.That(new[] { secondTier[index], thirdTier[index] }, Does.Contain(crate.MarkerItem.Definition.Id));
                    return crate;
                }).ToArray();
                Assert.That(rewards, Has.Length.EqualTo(3));

                var mortar = command.SquadMembers[0];
                Assert.That(mortar.Inventory.DevelopmentStartingItem.Definition.Id, Is.EqualTo("primary.mortar-basic"));
                Assert.That(command.SquadMembers[1].Inventory.DevelopmentStartingItem.Definition.Id,
                    Is.EqualTo("primary.grenade-launcher-basic"));
                var record = rewards[0].MarkerItem;
                var remainingIds = rewards.Skip(1).Select(crate => crate.MarkerItem.InstanceId).ToArray();
                command.GetComponent<UnitSelection>().SelectSingle(mortar, false);
                command.PickupSupply(rewards[0], false);
                Assert.That(rewards[0].IsEmpty, Is.True);
                int slot = Enumerable.Range(0, UnitInventory.GeneralSlots).Single(index => mortar.Inventory.At(index) == record);
                Assert.That(record.Definition.Kind, Is.EqualTo(ItemKind.InventoryOnly));
                Assert.That(record.Definition.Weapon, Is.Null);

                Click("Pause Match");
                Click("Save and End Match Session");
                Click("Confirm Match Save");
                yield return null;
                yield return null;
                command = Object.FindFirstObjectByType<UnitCommand>();
                Click("Match Save Browser");
                if (GameObject.Find("Open Manual Saves").GetComponent<Button>().interactable)
                    Click("Open Manual Saves");
                Click("Continue Slot 0");
                yield return null;
                yield return null;
                encounter = command.ActiveEncounter;
                Assert.That(encounter, Is.Not.Null);
                mortar = command.SquadMembers[0];
                var restored = mortar.Inventory.At(slot);
                Assert.That(restored.InstanceId, Is.EqualTo(record.InstanceId));
                Assert.That(restored.Owner, Is.SameAs(mortar.Inventory));
                Assert.That(restored.Definition, Is.SameAs(record.Definition));
                Assert.That(encounter.SupplyCrates.Where(supply => supply.Source == SupplySource.LuckyDrawQa)
                    .Select(supply => supply.MarkerItem.InstanceId), Is.EquivalentTo(remainingIds));

                void AssertEntry(string id, int level, int min, int max, float interval)
                {
                    Assert.That(ApprovedEquipmentCatalog.TryGet(id, out var entry), Is.True);
                    var status = level == 1 ? EquipmentCatalogStatus.Future : EquipmentCatalogStatus.LuckyDrawOnly;
                    Assert.That(entry.Status, Is.EqualTo(status));
                    Assert.That(panel.TryFollowEncyclopediaEntry(0, id), Is.True, id);
                    Assert.That(Map01Probe.DetailContains(UiText.IsKorean ? entry.Korean : entry.English), Is.True);
                    string statusKey = level == 1 ? "EncyclopediaIsolatedCatalogStock" : "EncyclopediaLuckyDrawOnly";
                    Assert.That(Map01Probe.DetailContains(UiText.Get(statusKey, level,
                        UiText.Get("EncyclopediaItemGear"))), Is.True);
                    Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaReviewHp", min, max, interval)), Is.True);
                    Assert.That(Map01Probe.DetailContains(UiText.DamageTooltip(GameDamageType.Explosive)), Is.True);
                    Assert.That(DevelopmentSupplySchedule.RequestTier(id), Is.Zero);
                    Assert.That(DevelopmentSupplySchedule.IsLegacyCatalogRecord(id), Is.False);
                    Assert.That(InventoryCatalog.FindPickup(id), Is.Null);
                }
            }
            finally
            {
                Time.timeScale = savedTimeScale;
                UnitCommand.SelectMap01RosterTest(false);
                UnitCommand.Map01RosterTestDirectoryOverride = null;
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }

        [UnityTest]
        public IEnumerator DiscoveredFixedAndEventCreaturesUseTheirSavedWorldDefinitionsInTheGuide()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            var catalog = MonsterCatalog.Live;
            var tree = MonsterDefinition.FixedTreeCreature;
            var silence = MonsterDefinition.SilenceEventCreature;
            var hunter = catalog.Find(Map01MonsterDesignCatalog.HunterId);
            Assert.That(catalog.Find(tree.Id), Is.Null);
            Assert.That(catalog.Find(silence.Id), Is.Null);
            Assert.That(catalog.FindEncounterDefinition(tree.Id), Is.SameAs(tree));
            Assert.That(catalog.FindEncounterDefinition(silence.Id), Is.SameAs(silence));

            var rows = catalog.EncyclopediaDefinitions().OrderBy(row => row.Grade).ThenBy(row => row.Id).ToArray();
            Assert.That(rows.Count(row => row.Id == tree.Id), Is.EqualTo(1));
            Assert.That(rows.Count(row => row.Id == silence.Id), Is.EqualTo(1));
            Click("Formation Encyclopedia");
            Click("Encyclopedia Tab 1");
            Inspect(tree, "?");
            Inspect(silence, "?");
            Click("Encyclopedia Back");

            // Simulate knowledge gained from a world observation without running creature behavior.
            foreach (var creature in new[] { tree, silence, hunter })
                profile.Encyclopedia.DiscoverMonster(creature.Id);
            Assert.That(profile.Encyclopedia.KnowsMonster(tree.Id), Is.True);
            Assert.That(profile.Encyclopedia.KnowsMonster(silence.Id), Is.True);

            var treeRow = new TreeVariantCheckpoint
            {
                id = Guid.NewGuid().ToString("N"), variant = TreeVariant.Infected, hasCreatureState = true, health = tree.Health
            };
            Assert.That(JsonUtility.FromJson<TreeVariantCheckpoint>(JsonUtility.ToJson(treeRow)).Valid, Is.True);
            Click("Formation Encyclopedia");
            Click("Encyclopedia Tab 1");
            Inspect(tree, UiText.Get(tree.LabelKey));
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterFixed")), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterNoMana")), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterVitals", 1, 600, 0)), Is.True);

            Inspect(silence, UiText.Get(silence.LabelKey));
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterSpecial")), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterNoMana")), Is.True);
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaMonsterVitals", 4, 20000, silence.Speed)), Is.True);
            var manaRow = new MonsterCheckpoint { usesCatalog = true, definition = silence.Id, monsterManaRecorded = true, monsterMana = 1 };
            Assert.That(manaRow.ValidMonsterMana, Is.False);
            manaRow.definition = hunter.Id;
            manaRow.monsterMana = 150;
            Assert.That(manaRow.ValidMonsterMana, Is.True);
            Assert.That(new MonsterMana(hunter.ManaProfile).Current, Is.EqualTo(50));
            Assert.That(hunter.ManaProfile.RecoveryPerSecond, Is.EqualTo(1));

            void Inspect(MonsterDefinition definition, string expectedTitle)
            {
                int index = Array.IndexOf(rows, definition);
                while (Map01Probe.TitleAt(index) == null)
                {
                    var next = GameObject.Find("Encyclopedia Next").GetComponent<Button>();
                    if (next.interactable && index > CurrentPageStart()) Click("Encyclopedia Next");
                    else Click("Encyclopedia Previous");
                }
                Assert.That(Map01Probe.TitleAt(index), Is.EqualTo(expectedTitle));
                var button = GameObject.Find("Encyclopedia Entry " + index).GetComponent<Button>();
                if (button.interactable) Click(button.name);
            }

            int CurrentPageStart()
            {
                for (int i = 0; i < rows.Length; i++)
                    if (GameObject.Find("Encyclopedia Entry " + i) != null) return i;
                throw new InvalidOperationException("Encyclopedia page unavailable.");
            }
        }

        [UnityTest]
        public IEnumerator MainMenusBrowsePreReleaseRolesWithoutCreatingPurchaseOrRosterActions()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile(10000);
            command.GetComponent<FormationPanel>().UseTraitProfile(profile);
            string before = profile.Encode();

            Click("Formation Encyclopedia");
            Click("Encyclopedia Tab 2");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Role(ClassSkills.Rifleman, "Rifleman")));
            Click("Encyclopedia Next");

            int row = MatchCoreRules.RoleCount;
            foreach (var role in MatchCoreRules.PreReleaseRoles)
            {
                string name = UiText.IsKorean ? role.Korean : role.English;
                Assert.That(Map01Probe.TitleAt(row), Is.EqualTo(name));
                Click("Encyclopedia Entry " + row++);
                Assert.That(Map01Probe.DetailContains(UiText.Get("PreReleaseMainRoleStatus", role.ApprovedUnlockXp)), Is.True);
                var stats = role.ApprovedBaseStats.Value;
                Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaRoleStats", stats.Health, stats.Energy, stats.WalkSpeed)), Is.True);
            }

            Click("Encyclopedia Back");
            Click("Formation Account Profile");
            Click("Profile Tab 1");
            var account = Map01Probe.AccountText("Account Profile Text");
            foreach (var role in MatchCoreRules.PreReleaseRoles)
            {
                string name = UiText.IsKorean ? role.Korean : role.English;
                Assert.That(account, Does.Contain(UiText.Get("AccountUnlockRow", name,
                    UiText.Get("PreReleaseMainRoleStatus", role.ApprovedUnlockXp))));
            }
            Click("Account Back");

            var buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var role in MatchCoreRules.PreReleaseRoles)
                Assert.That(buttons.Any(button => button.name == "Unlock " + role.Id ||
                    button.name.StartsWith("Add ", StringComparison.Ordinal) &&
                    (button.name.Contains(role.English) || button.name.Contains(role.Korean))), Is.False, role.Id);
            Assert.That(command.ActiveEncounter, Is.Null);
            Assert.That(profile.Encode(), Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator FormationGuideHidesUnknownsAndPauseGuideShowsRealDiscoveries()
        {
            yield return SceneManager.LoadSceneAsync("Map01");
            yield return null;
            var command = Object.FindFirstObjectByType<UnitCommand>();
            var profile = new TraitProfile();
            Click("Formation Encyclopedia");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
            Click("Encyclopedia Next");
            Assert.That(Map01Probe.TitleAt(8), Is.EqualTo("?"));
            Click("Encyclopedia Tab 1");
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo("?"));
            Click("Encyclopedia Tab 4");
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaSkinPending")), Is.True);
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);

            Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 8), Is.True);
            yield return null;
            yield return null;
            Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
            Assert.That(profile.Encyclopedia.KnowsItem(command.TreatmentId), Is.True);
            var encounter = command.ActiveEncounter;
            string id = "infected-boar";
            var origin = command.SquadMembers[0].transform.position;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.False);
            Assert.That(encounter.SpawnMonster(origin + Vector3.back * 40, id), Is.Not.Null);
            for (double limit = Time.timeAsDouble + 2; !profile.Encyclopedia.KnowsMonster(id) && Time.timeAsDouble < limit;)
                yield return null;
            Assert.That(profile.Encyclopedia.KnowsMonster(id), Is.True);
            Assert.That(profile.Experience, Is.Zero);

            Click("Pause Match");
            Click("Open Encyclopedia");
            Assert.That(command.AcceptsWorldInput, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("ItemTreatment")));
            Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaCarried")), Is.True);
            Click("Encyclopedia Tab 1");
            int row = Array.FindIndex(MonsterCatalog.Live.Definitions.OrderBy(value => value.Grade).ThenBy(value => value.Id).ToArray(),
                value => value.Id == id);
            Assert.That(Map01Probe.TitleAt(row), Is.EqualTo(UiText.Get("Monster." + id)));
            Assert.That(command.GetComponent<RtsInputController>().HandleEscape(), Is.True);
            Click("Resume Match");
            Assert.That(command.AcceptsWorldInput, Is.True);
        }

        [UnityTest]
        public IEnumerator PauseGuideLinksOnlyDiscoveredRecoveryAndReturnsToTheExactPage()
        {
            string previousLanguage = UiText.IsKorean ? UiText.KoreanCode : UiText.EnglishCode;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var editor = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            try
            {
                UiText.SetLanguage(UiText.EnglishCode, persist: false);
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                yield return SceneManager.LoadSceneAsync("Map01");
                yield return null;
                var command = Object.FindFirstObjectByType<UnitCommand>();
                var profile = new TraitProfile();
                Assert.That(Map01Probe.DeployRosterForProbe(command, profile, 1), Is.True);
                command.ActiveEncounter.Roaming.Stop();
                var selection = command.GetComponent<UnitSelection>();
                var member = command.SquadMembers[0];
                selection.SelectSingle(member, false);
                yield return null;
                yield return null;
                var menu = command.GetComponent<FormationPanel>();
                var input = command.GetComponent<RtsInputController>();
                keyboard = InputSystem.AddDevice<Keyboard>();
                yield return PressPause();
                double pausedAt = Time.timeAsDouble;
                Assert.That(Time.timeScale, Is.Zero);
                Click("Open Encyclopedia");
                Click("Encyclopedia Tab 5");
                Assert.That(Map01Probe.TitleAt(0), Is.EqualTo(UiText.Get("EncyclopediaRecoveryTitle")));
                Assert.That(LinkTitle(0), Is.EqualTo(UiText.Get("Growth")));
                Assert.That(LinkTitle(1), Is.EqualTo(UiText.Get("ShortcutsTitle")));
                Assert.That(GameObject.Find("Encyclopedia Related 2"), Is.Null);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, command.TreatmentId), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, "missing-guide-entry"), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(0, null), Is.False);
                Assert.That(menu.TryFollowEncyclopediaEntry(99, command.TreatmentId), Is.False);
                Assert.That(profile.Encyclopedia.KnowsMonster("infected-boar"), Is.False);
                Assert.That(Time.timeAsDouble, Is.EqualTo(pausedAt));
                Click("Encyclopedia Back");
                Assert.That(GameObject.Find("Resume Match"), Is.Not.Null, "invalid links added no history");
                yield return PressPause();
                Assert.That(menu.SaveMenuOpen, Is.False);
                Assert.That(Map01Probe.AcquireEncyclopediaTreatment(command), Is.True);
                var energy = InventoryCatalog.FindPickup("energy");
                var stamina = InventoryCatalog.FindPickup("stamina");
                profile.Encyclopedia.DiscoverItem(energy.Id);
                profile.Encyclopedia.DiscoverItem(stamina.Id);

                yield return PressPause();
                pausedAt = Time.timeAsDouble;
                Click("Open Encyclopedia");
                Click("Encyclopedia Tab 5");
                foreach (var viewport in new[] { new Vector2(960, 720), new Vector2(1920, 1080), new Vector2(2560, 1440) })
                    Assert.That(Map01Probe.DisplayMenuFits(viewport), Is.True, viewport.ToString());
                var titles = new[]
                {
                    UiText.Get("ItemTreatment"), UiText.Get(energy.LabelKey), UiText.Get(stamina.LabelKey),
                    UiText.Get("Growth"), UiText.Get("ShortcutsTitle")
                };
                for (int i = 0; i < titles.Length; i++)
                {
                    Assert.That(LinkTitle(i), Is.EqualTo(titles[i]));
                    Click("Encyclopedia Related " + i);
                    Assert.That(Map01Probe.DetailContains(titles[i]), Is.True);
                    if (i == 0)
                    {
                        // The existing treatment-to-medic link gives a two-level history.
                        Click("Encyclopedia Related 0");
                        Click("Encyclopedia Back");
                        Assert.That(Map01Probe.DetailContains(titles[0]), Is.True);
                    }
                    if (i == 3)
                        Assert.That(Map01Probe.DetailContains(command.Display.Shortcuts.KeyLabel(ShortcutAction.SkillInvestment)), Is.True);
                    if (i == 4)
                        Assert.That(Map01Probe.DetailContains("Escape") && Map01Probe.DetailContains("F10"), Is.True);
                    Click("Encyclopedia Back");
                    Assert.That(Map01Probe.DetailContains(UiText.Get("EncyclopediaRecoveryTitle")), Is.True);
                    Assert.That(LinkTitle(i), Is.EqualTo(titles[i]));
                }

                UiText.SetLanguage(UiText.KoreanCode, persist: false);
                Assert.That(LinkTitle(0), Is.EqualTo(UiText.Get("ItemTreatment")));
                Assert.That(LinkTitle(4), Is.EqualTo(UiText.Get("ShortcutsTitle")));
                Assert.That(Map01Probe.DisplayMenuFits(new Vector2(960, 720)), Is.True);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(Time.timeAsDouble, Is.EqualTo(pausedAt));
                Assert.That(selection.Selected.Single(), Is.SameAs(member));
                Assert.That(profile.Encyclopedia.KnowsMonster("infected-boar"), Is.False);
                Click("Encyclopedia Back");
                yield return PressPause();
                Assert.That(command.AcceptsWorldInput, Is.True);
                Assert.That(selection.Selected.Single(), Is.SameAs(member));

                IEnumerator PressPause()
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F10));
                    yield return null;
                    Assert.That(keyboard.f10Key.wasPressedThisFrame, Is.True);
                    if (!Application.isFocused)
                        Assert.That(input.ReadControlShortcuts(menu, keyboard, focused: true), Is.True);
                }
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = editor;
                UiText.SetLanguage(previousLanguage, persist: false);
            }

            static string LinkTitle(int index) => GameObject.Find("Encyclopedia Related " + index)
                ?.GetComponentInChildren<Text>().text;
        }

        private static void Click(string id)
        {
            var button = GameObject.Find(id)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, id);
            Assert.That(button.interactable, Is.True, id);
            button.onClick.Invoke();
        }
    }
}
