using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private Transform saveCard;
        private GameObject saveBackdrop;
        private Button pauseButton, continueButton;
        private Text pauseCaption;
        private int pauseCaptionRevision = -1;
        private ShortcutBindings pauseCaptionBindings;
        private MatchAutosaves autosaves;
        private MatchSaveType saveTab;
        private Encounter scheduledEncounter;
        private int savePage;
        private bool paused, choosingSaves, saveBeforeExit, lootDetailsOpen;
        private float previousScale;
        private InputField slotName;
        private CheckpointStatus? saveMessage;
        private static CheckpointStatus? reloadMessage;
        private int worldInputSuppressedOn = -1;
        internal bool BlocksWorldInput => SaveMenuOpen || worldInputSuppressedOn == Time.frameCount;
        internal void SuppressWorldInputForFrame() => worldInputSuppressedOn = Time.frameCount;
        internal bool SaveMenuOpen => recoveryPresetMember != null || paused || choosingSaves || optionsOpen || encyclopediaOpen || sandboxOpen || sandboxPresetsOpen || sandboxMonsterMenuOpen || qaSkillsOpen || accountPage != AccountPage.Closed;
        private Button formationOptions;

        private PlayerMatchSaves Saves => command.PlayerSaves;

        private void CreateSaveMenus(Transform formationCard, float formationHeight)
        {
            if (!command.HasMapSettlement) return;
            formationEncyclopedia = SaveButton(formationCard, "Formation Encyclopedia", "EncyclopediaTitle", 260, 26, 108, OpenEncyclopedia);
            formationOptions = SaveButton(formationCard, "Formation Display Options", "DisplayMenuIcon", 374, 26, 45, OpenDisplayOptions);
            continueButton = SaveButton(formationCard, "Match Save Browser", "SaveContinue", 294, formationHeight - 38, 128, OpenSaveBrowser);
            continueButton.gameObject.SetActive(Saves != null);
            if (!command.Map01RosterTest && command.SandboxTimeline?.Valid == true)
                formationSandbox = SaveButton(formationCard, "Open Sandbox Mode", "SandboxMode", 24, formationHeight - 5, 532, OpenSandbox);

            if (!command.Map01RosterTest)
                formationProfile = SaveButton(formationCard, "Formation Account Profile", "AccountProfile",
                    394, formationHeight - 70, 162, OpenAccountProfile);

            var root = new GameObject("Map01 Save UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 18;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 640);
            scaler.matchWidthOrHeight = .5f;
            menuScaling = new DisplayCanvasScale(scaler, new Vector2(704, 524));

            pauseButton = SaveButton(root.transform, "Pause Match", "DisplayMenu", 0, 0, 115, () => TogglePause());
            pauseCaption = pauseButton.GetComponentInChildren<Text>();
            var captionRect = pauseCaption.rectTransform;
            captionRect.anchorMin = Vector2.zero;
            captionRect.anchorMax = Vector2.one;
            captionRect.offsetMin = new Vector2(4, 2);
            captionRect.offsetMax = new Vector2(-4, -2);
            pauseCaption.resizeTextForBestFit = true;
            pauseCaption.resizeTextMinSize = 12;
            pauseCaption.resizeTextMaxSize = pauseCaption.fontSize;
            var rect = (RectTransform)pauseButton.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-15, -15);
            FindFirstObjectByType<PrototypeHud>()?.PlacePauseButton(rect);
            pauseButton.gameObject.SetActive(false);

            var shade = Element<Image>(root.transform, "Save Menu", Vector2.zero, Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.color = new Color(.023f, .04f, .05f, .94f);
            saveBackdrop = shade.gameObject;
            saveBackdrop.SetActive(false);
            var card = Element<Image>(shade.transform, "Save Menu Card", new Vector2(680, 500), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = Vector2.one * .5f;
            card.color = new Color(.065f, .10f, .12f);
            saveCard = card.transform;
            UiText.Changed += RefreshSaveLanguage;
        }

        private void LateUpdate()
        {
            if (saveBackdrop == null) return;
            RefreshDisplayScale();
            var bindings = command.Display.Shortcuts;
            if (pauseCaptionBindings != bindings || pauseCaptionRevision != bindings.Revision) RefreshPauseCaption();
            bool available = Saves != null;
            var encounter = command.ActiveEncounter;
            bool playing = encounter?.IsProductionSurvival == true && !encounter.MatchEnded && available;
            pauseButton.gameObject.SetActive(encounter?.IsProductionSurvival == true &&
                !encounter.MatchEnded && !SaveMenuOpen);
            continueButton.gameObject.SetActive(available);
            if (available && reloadMessage.HasValue)
            {
                OpenSaveBrowser();
                saveMessage = reloadMessage;
                reloadMessage = null;
                DrawSaveBrowser();
            }
            if (!available || encounter == null) return;
            if (!playing || Time.timeScale <= 0) return;
            double elapsed = encounter.StatisticsTime;
            int wave = encounter.SurvivalWaves.Wave;
            if (scheduledEncounter != encounter)
            {
                scheduledEncounter = encounter;
                var start = encounter.AutosaveBaseline;
                autosaves = new MatchAutosaves(start.Elapsed, start.Wave, Saves.RecoveryMinutes);
            }
            autosaves.Tick(elapsed, wave, Saves.RecoveryMinutes,
                type => Saves.Save(encounter, type, type == MatchSaveType.Wave ? "Wave autosave" : "Recovery autosave") == CheckpointStatus.Ok);
        }

        internal bool TogglePause()
        {
            if (command.ActiveEncounter?.IsProductionSurvival != true ||
                command.ActiveEncounter.MatchEnded || saveBackdrop == null) return false;
            if (paused) CloseSaveMenu();
            else
            {
                paused = true;
                previousScale = Time.timeScale;
                Time.timeScale = 0;
                command.GetComponent<RtsInputController>()?.OnWorldPauseOpened();
                saveMessage = null;
                DrawPause();
            }
            return true;
        }

        internal bool HandleSaveMenuEscape()
        {
            if (!SaveMenuOpen) return false;
            if (shortcutsOpen)
            {
                if (capturing.HasValue) CancelShortcutCapture();
                else CloseShortcuts();
            }
            else if (sandboxPresetsOpen)
            {
                if (sandboxPresetConfirmDelete) BackFromSandboxPresetDelete();
                else CloseSaveMenu();
            }
            else if (recoveryPresetMember != null || sandboxOpen || sandboxMonsterMenuOpen || qaSkillsOpen) CloseSaveMenu();
            else if (cameraBookmarksOpen)
            {
                if (confirmCameraBookmarkDelete) BackFromCameraBookmarkDelete();
                else DrawPause();
            }
            else if (lootDetailsOpen) DrawPause();
            else if (accountPage != AccountPage.Closed) CloseAccountPage();
            else if (encyclopediaOpen) CloseEncyclopedia();
            else if (cameraOptionsOpen) CloseCameraOptions();
            else if (graphicsOptionsOpen) CloseGraphicsOptions();
            else if (helpOptionsOpen) CloseContextHelpOptions();
            else if (minimapFiltersOpen) CloseMinimapFilters();
            else if (emphasisOptionsOpen) CloseSelectionEmphasis();
            else if (optionsOpen) CloseDisplayOptions();
            else if (paused)
            {
                if (pauseHome) return ResumeByShortcut();
                DrawPause();
            }
            else CloseSaveMenu();
            return true;
        }

        private void CloseSaveMenu()
        {
            SuppressWorldInputForFrame();
            helpOptionsOpen = graphicsOptionsOpen = cameraOptionsOpen = emphasisOptionsOpen = minimapFiltersOpen = false;
            EventSystem.current?.SetSelectedGameObject(null);
            saveBackdrop.SetActive(false);
            recoveryPresetMember = null;
            if (paused) command.ApplyMatchSpeed(previousScale);
            paused = choosingSaves = optionsOpen = encyclopediaOpen = sandboxOpen = false;
            sandboxPresetsOpen = sandboxPresetConfirmDelete = sandboxMonsterMenuOpen = qaSkillsOpen = false;
            accountPage = AccountPage.Closed;
            shortcutsOpen = false;
            capturing = null;
            pauseHome = lootDetailsOpen = cameraBookmarksOpen = confirmCameraBookmarkDelete = false;
        }

        private void RefreshPauseCaption()
        {
            pauseCaptionBindings = command.Display.Shortcuts;
            pauseCaptionRevision = pauseCaptionBindings.Revision;
            pauseCaption.font = UiText.DisplayFont;
            pauseCaption.text = UiText.Get("ShortcutLabelKey", UiText.Get("DisplayMenu"),
                command.Display.Shortcuts.KeyLabel(ShortcutAction.Pause));
        }

        private void RefreshSaveLanguage()
        {
            if (saveCard == null) return;
            RefreshPauseCaption();
            SetCaption(formationOptions, "DisplayMenuIcon");
            SetCaption(continueButton, "SaveContinue");
            SetCaption(formationEncyclopedia, "EncyclopediaTitle");
            if (formationProfile != null) SetCaption(formationProfile, "AccountProfile");
            if (formationSandbox != null) SetCaption(formationSandbox, "SandboxMode");
            RefreshSandboxMonsterControls();
            if (recoveryPresetMember != null) DrawFormationRecovery();
            else if (qaSkillsOpen) DrawQaSkills();
            else if (sandboxPresetsOpen) DrawSandboxPresets();
            else if (sandboxMonsterMenuOpen) DrawSandboxMonsterCatalog();
            else if (sandboxOpen) DrawSandbox();
            else if (shortcutsOpen) DrawShortcuts();
            else if (accountPage != AccountPage.Closed) DrawAccountPage();
            else if (encyclopediaOpen) DrawEncyclopedia();
            else if (cameraOptionsOpen) DrawCameraOptions();
            else if (graphicsOptionsOpen) DrawGraphicsOptions();
            else if (helpOptionsOpen) DrawContextHelpOptions();
            else if (minimapFiltersOpen) DrawMinimapFilters();
            else if (emphasisOptionsOpen) DrawSelectionEmphasis();
            else if (optionsOpen) DrawDisplayOptions();
            else if (cameraBookmarksOpen) DrawCameraBookmarks();
            else if (lootDetailsOpen) DrawLootDetails();
            else if (paused) DrawPause();
            else if (choosingSaves) DrawSaveBrowser();
        }

        private void StartSavePage(string titleKey)
        {
            pauseHome = titleKey == "SavePaused";
            EventSystem.current?.SetSelectedGameObject(null);
            foreach (Transform child in saveCard)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            saveBackdrop.SetActive(true);
            Label(saveCard, UiText.Get(titleKey), 24, 17, 630, 42, 27);
        }

        private static readonly string[] LootGroupLabels =
        {
            "LootBasic", "LootSpecial", "LootEquipment", "LootParts", "LootOtherEquipment", "LootInstallation"
        };

        private int equipmentLootPage = -1;

        private void DrawEquipmentLootDetails(FarmLootLedger ledger)
        {
            StartSavePage("LootEquipmentBreakdown");
            var rows = ledger.equipmentDetails.OrderBy(row => row.source).ThenBy(row => row.bucket).ThenBy(row => row.tier).ToArray();
            const int rowsPerPage = 7;
            int lastPage = Math.Max(0, (rows.Length - 1) / rowsPerPage);
            equipmentLootPage = Math.Min(equipmentLootPage, lastPage);
            Label(saveCard, UiText.Get(ledger.equipmentHistoryPartial ? "LootEquipmentPartial" : "LootEquipmentScope"),
                24, 65, 630, 44, 15);
            Label(saveCard, UiText.Get("LootEquipmentColumns"), 24, 121, 630, 30, 15);
            int rowY = 154;
            foreach (var row in rows.Skip(equipmentLootPage * rowsPerPage).Take(rowsPerPage))
            {
                string origin = UiText.Get(row.source switch
                {
                    SupplySource.Farm => "LootEquipmentWorld",
                    SupplySource.LogisticsGear => "LootEquipmentLogistics",
                    _ => "LootEquipmentLucky"
                });
                Label(saveCard, UiText.Get("LootEquipmentRow", origin, UiText.Get("LootBucket" + row.bucket),
                    row.tier == 0 ? "–" : row.tier.ToString(CultureInfo.CurrentCulture),
                    row.counts.Attempts, row.counts.piles, row.counts.units, row.counts.noCandidate,
                    row.counts.capped, row.counts.noPosition, row.counts.skipped - row.counts.noCandidate - row.counts.capped),
                    24, rowY, 630, 30, 14).gameObject.name = $"Equipment loot {row.source} {row.bucket} {row.tier}";
                rowY += 34;
            }
            if (rows.Length == 0)
                Label(saveCard, UiText.Get("LootEquipmentEmpty"), 24, 155, 630, 30, 15);
            SaveButton(saveCard, "Close Equipment Loot Details", "SaveBack", 24, 444, 160,
                () => { equipmentLootPage = -1; DrawLootDetails(); });
            SaveButton(saveCard, "Previous Equipment Loot Page", "SavePrevious", 202, 444, 132,
                () => { equipmentLootPage--; DrawLootDetails(); }).interactable = equipmentLootPage > 0;
            SaveButton(saveCard, "Next Equipment Loot Page", "SaveNext", 350, 444, 132,
                () => { equipmentLootPage++; DrawLootDetails(); }).interactable = equipmentLootPage < lastPage;
            Label(saveCard, $"{equipmentLootPage + 1}/{lastPage + 1}", 525, 444, 80, 34, 15);
        }

        private void DrawLootDetails()
        {
            var farm = command.ActiveEncounter?.Farming;
            var ledger = farm?.LootLedgerSnapshot();
            if (ledger == null) { DrawPause(); return; }
            lootDetailsOpen = true;
            if (equipmentLootPage >= 0 && ledger.equipmentDetailsKnown)
            {
                DrawEquipmentLootDetails(ledger);
                return;
            }
            StartSavePage("SaveLootTitle");

            int roundSeconds = farm.LastLootRoundSeconds;
            int nextRoundSeconds = farm.NextLootRoundSeconds;
            int approved = 0;
            var totals = new FarmLootCounts();
            string[] headings = { "LootGroup", "LootPlan", "LootAttempted", "LootPiles", "LootUnits", "LootSkipped", "LootNoPosition" };
            float[] columns = { 24, 187, 253, 324, 398, 472, 550 };
            for (int i = 0; i < headings.Length; i++)
                Label(saveCard, UiText.Get(headings[i]), columns[i], 117, i == 0 ? 155 : 77, 26, 14);
            for (int i = 0; i < ledger.scheduled.Length; i++)
            {
                int plan = farm.SlotCount((LootGroup)i, roundSeconds);
                approved += plan;
                var row = ledger.scheduled[i];
                totals.piles += row.piles;
                totals.units += row.units;
                totals.skipped += row.skipped;
                totals.noPosition += row.noPosition;
                DrawRow(i, LootGroupLabels[i], plan, row);
            }
            DrawRow(ledger.scheduled.Length, "LootTotal", approved, totals);
            Label(saveCard, UiText.Get("LootLedgerScope", roundSeconds / 60, roundSeconds % 60, approved,
                nextRoundSeconds / 60, nextRoundSeconds % 60), 24, 66, 630, 50, 16)
                .gameObject.name = "Loot Round Schedule";
            Label(saveCard, ledger.firstRecordedCycle > 0
                ? UiText.Get("LootHistoryUnknown", ledger.firstRecordedCycle) : UiText.Get("LootHistoryFull"),
                24, 313, 630, 29, 15);
            Label(saveCard, ledger.fixedKnown
                ? UiText.Get("LootFixedCounts", ledger.fixedSupplies.piles, ledger.fixedSupplies.units)
                : UiText.Get("LootFixedUnknown"), 24, 350, 630, 26, 16);
            Label(saveCard, UiText.Get("LootLegacyCounts", ledger.legacy.piles, ledger.legacy.units,
                ledger.legacy.skipped, ledger.legacy.noPosition), 24, 383, 630, 44, 16);
            SaveButton(saveCard, "Close Loot Details", "SaveBack", 24, 444, 190, DrawPause);
            if (ledger.equipmentDetailsKnown)
                SaveButton(saveCard, "Open Equipment Loot Details", "LootEquipmentBreakdown", 232, 444, 260,
                    () => { equipmentLootPage = 0; DrawLootDetails(); });

            void DrawRow(int row, string label, int plan, FarmLootCounts counts)
            {
                int y = 145 + row * 23;
                Label(saveCard, UiText.Get(label), columns[0], y, 155, 23, 16);
                long[] numbers = { plan, counts.Attempts, counts.piles, counts.units, counts.skipped, counts.noPosition };
                for (int i = 0; i < numbers.Length; i++)
                    Label(saveCard, numbers[i].ToString(CultureInfo.CurrentCulture), columns[i + 1], y, 75, 23, 16)
                        .gameObject.name = $"Loot {label} {headings[i + 1]}";
            }
        }

        private void DrawPause()
        {
            lootDetailsOpen = cameraBookmarksOpen = confirmCameraBookmarkDelete = false;
            equipmentLootPage = -1;
            StartSavePage("SavePaused");
            SaveButton(saveCard, "Resume Match", "SaveResume", 24, 85, 190, CloseSaveMenu);
            SaveButton(saveCard, "Open Display Options", "DisplayOptions", 348, 85, 270, OpenDisplayOptions);
            SaveButton(saveCard, "Open Encyclopedia", "EncyclopediaTitle", 348, 132, 270, OpenEncyclopedia);
            SaveButton(saveCard, "Pause Update History", "UpdatesTitle", 348, 179, 270, OpenUpdateHistory);
            if (command.ActiveEncounter?.Farming?.LootLedgerSnapshot() != null)
                SaveButton(saveCard, "Open Loot Details", "SaveLootTitle", 348, 226, 270, DrawLootDetails);
            if (BookmarkCamera != null)
                SaveButton(saveCard, "Open Camera Bookmarks", "CameraBookmarks", 348, 263, 270, OpenCameraBookmarks);
            SaveButton(saveCard, "Pause Camera Speed", "CameraSceneTitle", 348, 300, 270, () => OpenCameraOptions(true));
            Label(saveCard, UiText.Get("MatchSpeed"), 24, 390, 124, 28, 16);
            int x = 148;
            foreach (int speed in GameDisplayOptions.MatchSpeeds)
            {
                var button = SaveButton(saveCard, "Match Speed " + speed, "MatchSpeed", x, 384, 76, () =>
                {
                    command.Display.SetMatchSpeed(speed);
                    previousScale = command.Display.MatchSpeed;
                    DrawPause();
                });
                button.GetComponentInChildren<Text>().text = (speed / 10f).ToString("0.#", CultureInfo.InvariantCulture) + "×";
                button.interactable = command.Display.MatchSpeedTenths != speed;
                x += 82;
            }
            if (Saves == null) return;
            SaveButton(saveCard, "Create Match Save", "SaveManual", 24, 132, 275, () => DrawSaveName(false));
            SaveButton(saveCard, "Save and End Match Session", "SaveAndExit", 24, 179, 275, () => DrawSaveName(true));
            SaveButton(saveCard, "Discard Match", "SaveDiscard", 24, 226, 275, () =>
                Confirm("SaveConfirmDiscard", () =>
                {
                    saveMessage = Saves.Discard(command.ActiveEncounter.RunId);
                    if (saveMessage == CheckpointStatus.Ok) ReturnToFormation();
                    else DrawPause();
                }, DrawPause));
            Label(saveCard, UiText.Get("SaveRecoveryInterval"), 24, 300, 520, 30, 17);
            foreach (int interval in new[] { 1, 3, 5 })
            {
                var button = SaveButton(saveCard, "Recovery " + interval, "SaveMinutes", 24 + interval * 80, 341, 124,
                    () => { Saves.SetRecoveryMinutes(interval); DrawPause(); });
                button.GetComponentInChildren<Text>().text = UiText.Get("SaveMinutes", interval);
                button.interactable = Saves.RecoveryMinutes != interval;
            }
            DrawSaveStatus();
        }

        private void DrawSaveName(bool exit)
        {
            saveBeforeExit = exit;
            StartSavePage(exit ? "SaveAndExit" : "SaveManual");
            var field = Element<Image>(saveCard, "Match Slot Name", new Vector2(600, 39), new Vector2(24, -88));
            field.color = new Color(.14f, .21f, .23f);
            slotName = field.gameObject.AddComponent<InputField>();
            slotName.targetGraphic = field;
            slotName.textComponent = Label(field.transform, "", 10, 0, 580, 39, 17);
            slotName.textComponent.font = UiText.UserInputFont;
            slotName.characterLimit = 36;
            slotName.text = PlayerMatchSaves.ValidName(command.TeamName) ? command.TeamName : "Map01";
            SaveButton(saveCard, "Confirm Match Save", "SaveConfirm", 24, 154, 190, SaveNamedSlot);
            SaveButton(saveCard, "Cancel Match Save", "SaveBack", 232, 154, 138, DrawPause);
            DrawSaveStatus();
        }

        private void SaveNamedSlot()
        {
            string name = slotName.text.Trim();
            saveMessage = PlayerMatchSaves.ValidName(name)
                ? Saves.Save(command.ActiveEncounter, MatchSaveType.Manual, name) : CheckpointStatus.InvalidSlot;
            if (saveMessage == CheckpointStatus.Ok && saveBeforeExit) ReturnToFormation();
            else DrawPause();
        }

        private void OpenSaveBrowser()
        {
            if (Saves == null) return;
            choosingSaves = true;
            saveTab = MatchSaveType.Recovery;
            if (Saves.List(saveTab, out var candidates) == CheckpointStatus.Ok && candidates.Count == 0)
                saveTab = MatchSaveType.Manual;
            savePage = 0;
            saveMessage = null;
            DrawSaveBrowser();
        }

        private void DrawSaveBrowser()
        {
            StartSavePage("SaveContinue");
            foreach (MatchSaveType type in Enum.GetValues(typeof(MatchSaveType)))
            {
                var button = SaveButton(saveCard, "Open " + type + " Saves", "SaveTab" + type,
                    24 + (int)type * 169, 65, 157, () =>
                    { saveTab = type; savePage = 0; saveMessage = null; DrawSaveBrowser(); });
                button.interactable = saveTab != type;
            }
            const int perPage = 4;
            var listStatus = Saves.List(saveTab, out var slots);
            if (listStatus != CheckpointStatus.Ok) saveMessage = listStatus;
            savePage = Mathf.Min(savePage, Mathf.Max(0, (slots.Count - 1) / perPage));
            if (slots.Count == 0) Label(saveCard, UiText.Get("SaveEmpty"), 24, 125, 632, 38, 17);
            for (int index = 0; index < perPage && savePage * perPage + index < slots.Count; index++)
            {
                var slot = slots[savePage * perPage + index];
                float y = 108 + index * 76;
                var status = Saves.Read(saveTab, slot.Id, false, traitProfile, out var match);
                bool backup = false;
                if (status is CheckpointStatus.Corrupt or CheckpointStatus.Missing or CheckpointStatus.Incompatible)
                {
                    var backupStatus = Saves.Read(saveTab, slot.Id, true, traitProfile, out var previous);
                    backup = backupStatus == CheckpointStatus.Ok;
                    if (backup) match = previous;
                    else if (backupStatus == CheckpointStatus.Ended)
                    {
                        status = CheckpointStatus.Ended;
                        match = previous;
                    }
                }

                string name = saveTab == MatchSaveType.Manual ? match?.slotName ?? slot.Name : UiText.Get("SaveTab" + saveTab);
                if (string.IsNullOrWhiteSpace(name)) name = slot.Id[..8];
                string details = status == CheckpointStatus.Ok || backup
                    ? UiText.Get("SaveSlotDetails", UiText.Get("Difficulty" + match.difficulty),
                        TimeSpan.FromSeconds(match.elapsed).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
                        match.surviving, new DateTime(match.savedUtcTicks, DateTimeKind.Utc).ToLocalTime()
                            .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                    : UiText.Get("SaveStatus" + status);
                if (backup) name += " · " + UiText.Get("SaveStatus" + status);
                var label = Label(saveCard, name + "\n" + details, 24, y, 450, 58, 15);
                label.gameObject.name = "Save Slot " + index + " Summary";
                label.font = UiText.UserInputFont;
                var resume = SaveButton(saveCard, "Continue Slot " + index, backup ? "SaveLoadBackup" : "SaveLoad",
                    479, y + 8, 104, () => LoadSlot(slot.Id, backup));
                resume.interactable = status == CheckpointStatus.Ok || backup;
                SaveButton(saveCard, "Delete Slot " + index, "Remove", 591, y + 8, 67, () =>
                    Confirm("SaveConfirmDelete", () =>
                    {
                        saveMessage = Saves.Delete(saveTab, slot.Id);
                        DrawSaveBrowser();
                    }, DrawSaveBrowser));
            }
            var prev = SaveButton(saveCard, "Previous Save Page", "SavePrevious", 24, 419, 150,
                () => { savePage--; DrawSaveBrowser(); });
            prev.interactable = savePage > 0;
            var next = SaveButton(saveCard, "Next Save Page", "SaveNext", 185, 419, 150,
                () => { savePage++; DrawSaveBrowser(); });
            next.interactable = (savePage + 1) * perPage < slots.Count;
            SaveButton(saveCard, "Close Save Browser", "SaveBack", 512, 419, 146, CloseSaveMenu);
            DrawSaveStatus();
        }

        private void LoadSlot(string id, bool backup)
        {
            saveMessage = Saves.Read(saveTab, id, backup, traitProfile, out var saved);
            if (saveMessage == CheckpointStatus.Ok) saveMessage = command.ResumePlayerCheckpoint(saved, traitProfile);
            if (saveMessage == CheckpointStatus.Ok)
            {
                if (backup) Saves.MarkBackupResumed(saveTab, id, saved);
                CloseSaveMenu();
                if (backup) FindFirstObjectByType<PrototypeHud>()?.ShowBackupResumeStatus();
            }
            else if (command.RestoreAttempted)
            {
                reloadMessage = saveMessage;
                ReturnToFormation();
            }
            else DrawSaveBrowser();
        }

        private void Confirm(string key, Action accept, Action back)
        {
            StartSavePage("SaveConfirm");
            Label(saveCard, UiText.Get(key), 24, 65, 625, 75, 19);
            SaveButton(saveCard, "Confirm Save Menu Action", "SaveConfirm", 24, 160, 196, accept);
            SaveButton(saveCard, "Cancel Save Menu Action", "SaveBack", 236, 160, 196, back);
        }

        private void DrawSaveStatus()
        {
            if (saveMessage.HasValue)
                Label(saveCard, UiText.Get("SaveStatus" + saveMessage), 24, 458, 635, 30, 16);
        }

        private Button SaveButton(Transform parent, string name, string key, float x, float y, float width, Action action)
        {
            var button = ActionButton(parent, name, x, y, width, action);
            if (key != "SaveMinutes") SetCaption(button, key);
            return button;
        }

        private static void SetCaption(Button button, string key)
        {
            var caption = button.GetComponentInChildren<Text>(true);
            caption.font = UiText.DisplayFont;
            caption.text = UiText.Get(key);
        }

        private static void ReturnToFormation()
        {
            Time.timeScale = 0;
            SceneManager.sceneLoaded += ResumeOnFormationLoad;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

            static void ResumeOnFormationLoad(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= ResumeOnFormationLoad;
                Time.timeScale = 1;
            }
        }
    }
}
