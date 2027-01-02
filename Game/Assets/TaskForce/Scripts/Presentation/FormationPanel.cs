using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel : MonoBehaviour
    {
        private SquadFormation formation;
        private UnitCommand command;
        private GameObject overlay;
        private FormationSettings settings;
        private InputField teamName;
        private Text[] roleButtons;
        private Button[] addRoleButtons, unlockRoleButtons;
        private InputField[] memberNames;
        private Text title;
        private Text capacity;
        private Text defaultSquad;
        private Button language, rosterTestToggle;
        private Text[] labels;
        private FormationIssue lastFeedback;
        private Text status;
        private Text[] names;
        private Button[] leaders;
        private Button[] remove;
        private Button start;
        private Button[] plans, traitButtons, recoveryPresetButtons;
        private SquadFormation.Member recoveryPresetMember;
        private Button savePreset, loadPreset;
        private GrowthPlanPanel planPanel;
        internal string GrowthPresetKey { get; set; } = SquadGrowthPreset.RosterKey;
        private WeatherDifficulty difficulty = WeatherDifficulty.Normal;
        private Button[] difficultyButtons;
        private Text difficultyStatus;
        private SquadFormation.Member planMember;
        private static (string Scene, bool Isolated, string Roster, WeatherDifficulty Difficulty, TraitProfile Profile)? retry;

        internal void PrepareRetry()
        {
            var encounter = command.ActiveEncounter;
            if (retry.HasValue || encounter?.IsProductionSurvival != true || !encounter.MatchEnded) return;

            retry = (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, command.Map01RosterTest,
                encounter.ReadRetryRoster(command.TeamName), encounter.Difficulty, traitProfile);
            ReturnToFormation();
        }

        internal void Open(UnitCommand owner, FormationSettings settings, int availableSlots)
        {
            command = owner;
            if (settings.maxSquadSize > availableSlots)
                throw new ArgumentException("The map has fewer deployment slots than its formation capacity.");
            var setup = retry;
            retry = null;
            bool retryHere = setup.HasValue && setup.Value.Isolated == command.Map01RosterTest &&
                setup.Value.Scene == gameObject.scene.name;
            var profile = retryHere ? setup.Value.Profile : null;
            if (retryHere)
            {
                formation = SquadGrowthPreset.Decode(setup.Value.Roster, settings, profile, command.Map01RosterTest);
                if (formation != null) difficulty = setup.Value.Difficulty;
            }
            formation ??= new SquadFormation(settings, developmentTraits: command.Map01RosterTest) { TeamName = "TaskForce" };
            this.settings = settings;

            overlay = new GameObject("Squad Formation", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(960, 640);
            scaler.matchWidthOrHeight = command.HasMapSettlement ? 1 : .5f;

            var shade = Element<Image>(overlay.transform, "Backdrop", new Vector2(0, 0), Vector2.zero);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
            shade.color = new Color(.025f, .045f, .055f, .95f);
            bool growthEnabled = command.IsMapPreview;
            int roleColumns = Mathf.Min(4, settings.roles.Length);
            const int roleRowHeight = 38;
            int additionalRoleHeight = (Mathf.CeilToInt((float)settings.roles.Length / roleColumns) - 1) * roleRowHeight;
            int memberRow = command.HasMapSettlement ? 32 : 38;
            float height = (growthEnabled ? 305 : 266) + settings.maxSquadSize * memberRow + additionalRoleHeight;
            float sandboxRow = !command.Map01RosterTest && command.HasMapSettlement && command.SandboxTimeline?.Valid == true ? 34 : 0;
            float menuHeight = height + sandboxRow + (command.Map01RosterTestAvailable ? 34 : 0);
            if (command.HasMapSettlement)
                formationScaling = new DisplayCanvasScale(scaler, new Vector2(604, menuHeight + 16));
            var card = Element<Image>(overlay.transform, "Formation", new Vector2(580, menuHeight), Vector2.zero);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(.5f, .5f);
            card.rectTransform.pivot = new Vector2(.5f, .5f);
            card.color = new Color(.065f, .10f, .12f);

            var body = card.transform;
            title = Label(body, "", 24, 24, command.HasMapSettlement ? 232 : 390, 38, 27);
            capacity = Label(body, "", 24, 63, 520, 22, 15);
            language = ActionButton(body, "Formation Language Button", 426, 26, 130, () =>
            {
                EventSystem.current?.SetSelectedGameObject(null);
                UiText.ToggleLanguage(persist: !Application.isBatchMode &&
                    (UnitCommand.PackagedMap01RosterTest || (!command.QaRolePreview && !command.Map01RosterTest)));
            });
            bool chooseDifficulty = command.HasMapSettlement;
            var fieldBackground = Element<Image>(body, "Team Name", new Vector2(532, 34), new Vector2(24, chooseDifficulty ? -84 : -100));
            fieldBackground.color = new Color(.14f, .21f, .23f);
            var field = teamName = fieldBackground.gameObject.AddComponent<InputField>();
            field.targetGraphic = fieldBackground;
            field.characterLimit = settings.maxNameLength;
            field.textComponent = Label(field.transform, "", 10, 0, 510, 36, 17);
            field.placeholder = Label(field.transform, "Team name", 10, 0, 510, 36, 17);
            field.placeholder.color = new Color(.65f, .74f, .75f);
            field.SetTextWithoutNotify(formation.TeamName);
            field.onValueChanged.AddListener(value => { formation.TeamName = value; Refresh(); });

            if (chooseDifficulty) CreateDifficultySelection(body);

            roleButtons = new Text[settings.roles.Length];
            addRoleButtons = new Button[roleButtons.Length];
            unlockRoleButtons = new Button[roleButtons.Length];
            float roleWidth = 524f / roleColumns;
            for (int index = 0; index < settings.roles.Length; index++)
            {
                var role = settings.roles[index];
                float left = 24 + index % roleColumns * roleWidth;
                int top = 150 + index / roleColumns * roleRowHeight;
                string buttonName = command.Map01RosterTest ? "Map01 Test Add " + role.id
                    : string.IsNullOrEmpty(role.buttonName) ? UiText.English("AddRole", role.label, role.limit) : role.buttonName;
                var button = ActionButton(body, buttonName, left, top, roleWidth - 8, () => AddMember(role));
                addRoleButtons[index] = button;
                var caption = roleButtons[index] = button.GetComponentInChildren<Text>();
                caption.fontSize = 13;
                caption.resizeTextForBestFit = true;
                caption.resizeTextMinSize = 10;
                caption.resizeTextMaxSize = 13;
                if (role.unlockExperience > 0)
                    unlockRoleButtons[index] = ActionButton(body, "Unlock " + role.id, left, top, roleWidth - 8, () =>
                    {
                        if (!command.QaRolePreview && traitProfile.TryPurchaseRole(role)) Refresh();
                    });
            }

            names = new Text[settings.maxSquadSize];
            leaders = new Button[names.Length];
            remove = new Button[names.Length];
            if (growthEnabled)
            {
                plans = new Button[names.Length];
                traitButtons = new Button[names.Length];
                if (command.HasMapSettlement)
                {
                    memberNames = new InputField[names.Length];
                    if (!command.QaRolePreview) recoveryPresetButtons = new Button[names.Length];
                }
                UseTraitProfile(profile ?? TraitProfile.OpenForGame());
            }
            for (int index = 0; index < names.Length; index++)
            {
                int slot = index;
                int top = 192 + additionalRoleHeight + index * memberRow;
                names[index] = Label(body, "", 24, top, growthEnabled ? 176 : 300, 34, 16);
                if (memberNames != null)
                {
                    names[index].rectTransform.anchoredPosition = new Vector2(24, -top - 18);
                    names[index].rectTransform.sizeDelta = new Vector2(174, 13);
                    names[index].fontSize = 11;
                    var background = Element<Image>(body, "Member name " + (index + 1), new Vector2(168, 17),
                        new Vector2(24, -top));
                    background.color = fieldBackground.color;
                    var name = memberNames[index] = background.gameObject.AddComponent<InputField>();
                    name.targetGraphic = background;
                    name.characterLimit = 24;
                    name.textComponent = Label(background.transform, "", 4, 0, 160, 17, 13);
                    name.onEndEdit.AddListener(value =>
                    {
                        if (slot >= formation.Members.Count) return;
                        formation.Members[slot].TryRename(value);
                        Refresh();
                    });
                }
                bool recoveryPreset = recoveryPresetButtons != null;
                leaders[index] = ActionButton(body, $"Leader {index + 1}", growthEnabled ? 277 : 330, top, recoveryPreset ? 83 : 114,
                    () => { formation.SetLeader(formation.Members[slot]); Refresh(); });
                remove[index] = ActionButton(body, $"Remove {index + 1}", recoveryPreset ? 366 : growthEnabled ? 397 : 452,
                    top, recoveryPreset ? 48 : growthEnabled ? 72 : 104,
                    () => { formation.Remove(formation.Members[slot]); Refresh(); });
                if (growthEnabled)
                {
                    traitButtons[index] = ActionButton(body, $"Formation Traits {index + 1}", 201, top, 71, () => OpenTraits(slot));
                    plans[index] = ActionButton(body, $"Formation Plan {index + 1}", recoveryPreset ? 420 : 475,
                        top, recoveryPreset ? 57 : 81, () => OpenPlan(slot));
                }
                if (recoveryPreset)
                {
                    recoveryPresetButtons[index] = ActionButton(body, $"Formation Recovery {index + 1}", 483, top, 73, () =>
                    {
                        if ((uint)slot >= formation.Members.Count || SaveMenuOpen) return;
                        recoveryPresetMember = formation.Members[slot];
                        DrawFormationRecovery();
                    });
                }
            }

            if (growthEnabled)
            {
                savePreset = ActionButton(body, "Save Squad Preset", 24, height - 107, 247, SavePreset);
                loadPreset = ActionButton(body, "Load Squad Preset", 285, height - 107, 271, LoadPreset);
                planPanel = new GrowthPlanPanel(overlay.transform);
                CreateTraitPanel();
                if (command.QaRolePreview)
                    SaveButton(body, "Open QA Skills", "QaSkillsTitle", 24, height - 107, 247, OpenQaSkills);
                if (command.HasMapSettlement && !command.Map01RosterTest) CreateMatchHistory(body, height);
            }
            status = Label(body, "", 24, height - 69, command.HasMapSettlement ? 358 : 530, 26, 16);
            status.color = new Color(.94f, .78f, .43f);
            var defaultButton = ActionButton(body, "Use default squad", 24, height - 38, chooseDifficulty ? 128 : 190, () => Deploy(null));
            defaultButton.gameObject.SetActive(!command.Map01RosterTest);
            defaultSquad = defaultButton.GetComponentInChildren<Text>();
            start = ActionButton(body, "Start combat", chooseDifficulty ? 428 : 374, height - 38, chooseDifficulty ? 128 : 182, () =>
            {
                if (formation.ValidateRoster() == FormationIssue.None && formation.RolesAvailable(traitProfile, settings, command.QaRolePreview)) Deploy(formation);
                else Refresh();
            });
            CreateSaveMenus(body, height);
            if (command.Map01RosterTestAvailable)
                rosterTestToggle = ActionButton(body, "Toggle Map01 roster test", 24, height - 5 + sandboxRow, 532, () =>
                {
                    UnitCommand.SelectMap01RosterTest(!command.Map01RosterTest);
                    ReturnToFormation();
                });
            labels = overlay.GetComponentsInChildren<Text>(true);
            UiText.Changed += RefreshLanguage;
            RefreshLanguage();
#if TF_MAP01_ROSTER_BUILD
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfMap01RosterSmoke") >= 0)
                StartCoroutine(CheckPackagedRosterStartup());
#endif
        }

#if TF_MAP01_ROSTER_BUILD
        private System.Collections.IEnumerator CheckPackagedRosterStartup()
        {
            yield return null;
            int freeRoles = Array.FindAll(addRoleButtons, button => button.interactable).Length;
            if (!command.Map01RosterTest || freeRoles != 21 || TraitProfile.RegularProfileAllowed)
            {
                Debug.LogError($"Map01 isolated formation check failed. Free classes: {freeRoles}.");
                Application.Quit(1);
                yield break;
            }

            teamName.text = "Integrated build smoke";
            int role = Array.FindIndex(settings.roles, row => row.id == DevelopmentRoleCatalog.SupplyScanRoleId);
            addRoleButtons[role].onClick.Invoke();
            leaders[0].onClick.Invoke();
            start.onClick.Invoke();
            yield return null;
            yield return null;
            bool started = command.ActiveEncounter?.IsolatedRoleRoster == true && command.AcceptsWorldInput;
            Debug.Log($"Map01 integrated build smoke: {freeRoles} free classes; isolated match started: {started}.");
            Application.Quit(started ? 0 : 1);
        }
#endif

        private void OnDestroy()
        {
            UiText.Changed -= RefreshLanguage;
            UiText.Changed -= RefreshSaveLanguage;
        }

        private void RefreshLanguage()
        {
            Font font = UiText.DisplayFont;
            foreach (var label in labels) label.font = font;
            teamName.textComponent.font = UiText.UserInputFont;
            if (memberNames != null)
                foreach (var name in memberNames) name.textComponent.font = UiText.UserInputFont;
            ((Text)teamName.placeholder).text = UiText.Get("TeamName");
            title.text = command.Map01RosterTest ? UiText.Get("Map01RosterTestTitle", settings.roles.Length)
                : command.QaRolePreview ? UiText.Get("FormationQaAllRoles", settings.roles.Length) : UiText.Get("FormationTitle");
            if (rosterTestToggle != null)
                SetCaption(rosterTestToggle, command.Map01RosterTest ? "Map01StandardFormation" : "Map01OpenRosterTest");
            RefreshMatchHistory();
            capacity.text = UiText.Get("TrainingMap", settings.maxSquadSize);
            language.GetComponentInChildren<Text>().text = UiText.LanguageButtonLabel;
            language.interactable = UiText.KoreanAvailable;
            defaultSquad.text = UiText.Get("DefaultSquad");
            start.GetComponentInChildren<Text>().text = UiText.Get("StartCombat");
            for (int index = 0; index < roleButtons.Length; index++)
            {
                var role = settings.roles[index];
                roleButtons[index].text = UiText.Get("AddRoleButton", UiText.Role(role.id, role.label), role.limit);
            }
            if (planPanel != null)
            {
                savePreset.GetComponentInChildren<Text>().text = UiText.Get("PlanSaveSquad");
                loadPreset.GetComponentInChildren<Text>().text = UiText.Get("PlanLoadSquad");
                if (planPanel.IsOpen) planPanel.Refresh(PlanMemberName());
            }
            RefreshTraits();
            Refresh(lastFeedback);
        }

        private void AddMember(FormationSettings.Role role)
        {
            if (!command.QaRolePreview && role.unlockExperience > 0 && traitProfile?.HasRole(role) != true) return;
            var result = formation.TryAdd(role.id, equipRookie: command.HasMapSettlement);
            if (result == FormationIssue.None && planPanel != null && !command.Map01RosterTest)
                formation.Members[formation.Members.Count - 1].Growth = SquadGrowthPreset.LoadTemplate(role.id) ?? new GrowthPlan();
            Refresh(result);
        }

        private void OpenPlan(int slot)
        {
            if ((uint)slot >= formation.Members.Count) return;
            planMember = formation.Members[slot];
            planPanel.Open(planMember.Growth, PlanMemberName(), command.Map01RosterTest ? null : planMember.RoleId,
                skillRoleId: planMember.RoleId);
        }

        private string PlanMemberName() => SurvivalSettlementText.MemberName(planMember.RoleId, planMember.RoleLabel, planMember.Name);

        private void DrawFormationRecovery()
        {
            StartSavePage("RecoveryItemOptions");
            var member = recoveryPresetMember;
            Label(saveCard, SurvivalSettlementText.MemberName(member.RoleId, member.RoleLabel, member.Name),
                24, 69, 630, 30, 20);
            var recovery = member.RecoveryOptions;
            for (int index = 0; index < AutomaticRecoveryItems.Options.Length; index++)
            {
                var item = AutomaticRecoveryItems.Options[index];
                var threshold = recovery.Threshold(item);
                int top = 118 + index * 50;
                var toggle = SaveButton(saveCard, "Formation Toggle recovery " + item, "DisplayOff", 24, top, 288,
                    () => ChangeFormationRecovery(item, changeThreshold: false));
                toggle.GetComponentInChildren<Text>().text = UiText.Get("DisplayToggle", UiText.Get("RecoveryItem" + item),
                    UiText.Get((recovery.enabled & item) != 0 ? "DisplayOn" : "DisplayOff"));
                toggle.interactable = threshold != RecoveryThreshold.Unset;
                var limit = SaveButton(saveCard, "Formation Threshold recovery " + item, "RecoveryItemThresholdUnset",
                    338, top, 288, () => ChangeFormationRecovery(item, changeThreshold: true));
                if (threshold != RecoveryThreshold.Unset)
                    limit.GetComponentInChildren<Text>().text = UiText.Get("RecoveryItemThreshold", (int)threshold);
            }
            SaveButton(saveCard, "Close Formation Recovery", "SaveBack", 24, 448, 156, CloseSaveMenu);
        }

        private void ChangeFormationRecovery(RecoveryItem item, bool changeThreshold)
        {
            if (recoveryPresetMember == null) return;
            var recovery = recoveryPresetMember.RecoveryOptions;
            recovery.ChangeOption(item, changeThreshold);
            recoveryPresetMember.RecoveryOptions = recovery;
            DrawFormationRecovery();
        }

        private void SavePreset()
        {
            string presetFeedback = SquadGrowthPreset.Save(formation, settings, traitProfile, GrowthPresetKey) ? "PlanSquadSaved" : "PlanSavedDataUnavailable";
            Refresh();
            status.text = UiText.Get(presetFeedback);
        }

        private void LoadPreset()
        {
            var loaded = SquadGrowthPreset.Load(settings, traitProfile, GrowthPresetKey);
            if (loaded != null)
            {
                formation = loaded;
                teamName.SetTextWithoutNotify(formation.TeamName);
            }
            Refresh();
            status.text = UiText.Get(loaded == null ? "PlanSavedDataUnavailable" : "PlanSquadLoaded");
        }

        private void Refresh(FormationIssue feedback = FormationIssue.None)
        {
            lastFeedback = feedback;
            var validation = formation.ValidateRoster();
            var message = feedback == FormationIssue.None ? validation : feedback;
            status.text = message == FormationIssue.None ? UiText.Get("ReadyDeploy")
                : UiText.Get(message.ToString(), settings.maxNameLength);
            RefreshDifficulty();
            bool available = formation.RolesAvailable(traitProfile, settings, command.QaRolePreview);
            if (!available) status.text = UiText.Get("FormationLockedRoster");
            start.interactable = validation == FormationIssue.None && available;
            RefreshRoleAvailability();
            if (savePreset != null)
            {
                savePreset.gameObject.SetActive(!command.QaRolePreview && !command.Map01RosterTest);
                loadPreset.gameObject.SetActive(!command.QaRolePreview && !command.Map01RosterTest);
                savePreset.interactable = start.interactable;
            }
            for (int index = 0; index < names.Length; index++)
            {
                bool occupied = index < formation.Members.Count;
                names[index].gameObject.SetActive(occupied || memberNames != null);
                if (!occupied && memberNames != null) names[index].text = UiText.Get("FormationEmptySlot", index + 1);
                if (memberNames != null)
                {
                    memberNames[index].gameObject.SetActive(occupied);
                    if (occupied && !memberNames[index].isFocused)
                        memberNames[index].SetTextWithoutNotify(formation.Members[index].Name);
                }
                leaders[index].gameObject.SetActive(occupied);
                remove[index].gameObject.SetActive(occupied);
                if (plans != null)
                {
                    traitButtons[index].gameObject.SetActive(occupied);
                    traitButtons[index].GetComponentInChildren<Text>().text = UiText.Get("TraitsShort");
                    plans[index].gameObject.SetActive(occupied);
                    plans[index].GetComponentInChildren<Text>().text = UiText.Get("PlanShort");
                }
                if (recoveryPresetButtons != null)
                {
                    recoveryPresetButtons[index].gameObject.SetActive(occupied);
                    SetCaption(recoveryPresetButtons[index], "FormationRecoveryShort");
                }
                if (!occupied) continue;
                var member = formation.Members[index];
                var rank = formation.DisplayRank(member);
                names[index].text = UiText.Get("RosterMember", index + 1, UiText.Role(member.RoleId, member.RoleLabel),
                    UiText.Get(rank.ToString()));
                leaders[index].interactable = formation.Leader != member;
                leaders[index].GetComponentInChildren<Text>().text = UiText.Get(formation.Leader == member ? "TeamLeader" : "MakeLeader");
                remove[index].GetComponentInChildren<Text>().text = UiText.Get("Remove");
            }
        }

        private void RefreshRoleAvailability()
        {
            for (int index = 0; index < unlockRoleButtons.Length; index++)
            {
                var unlock = unlockRoleButtons[index];
                if (unlock == null) continue;
                var role = settings.roles[index];
                bool selectable = command.QaRolePreview || traitProfile?.HasRole(role) == true;
                addRoleButtons[index].gameObject.SetActive(selectable);
                unlock.gameObject.SetActive(!selectable);
                unlock.interactable = traitProfile?.CanSave == true && traitProfile.Experience >= role.unlockExperience;
                unlock.GetComponentInChildren<Text>().text = UiText.Get("FormationUnlockRole", UiText.Role(role.id, role.label), role.unlockExperience);
                unlock.GetComponentInChildren<Text>().resizeTextForBestFit = true;
                unlock.GetComponentInChildren<Text>().resizeTextMinSize = 10;
            }
        }

        internal void CloseDeploymentPanel()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            UiText.Changed -= RefreshLanguage;
            overlay.SetActive(false);
        }

        private void Deploy(SquadFormation roster)
        {
            if (SaveMenuOpen) return;
            if (command.Deploy(roster, traitProfile, difficulty)) CloseDeploymentPanel();
            else Refresh();
        }

        private void CreateDifficultySelection(Transform body)
        {
            difficultyStatus = capacity;
            difficultyStatus.fontSize = 13;
            difficultyStatus.gameObject.name = "Difficulty status";
            var choices = (WeatherDifficulty[])Enum.GetValues(typeof(WeatherDifficulty));
            difficultyButtons = new Button[choices.Length];
            for (int index = 0; index < choices.Length; index++)
            {
                var choice = choices[index];
                difficultyButtons[index] = ActionButton(body, "Difficulty " + choice, 24 + index * 108, 119, 100, () =>
                {
                    if (traitProfile?.DifficultyUnlocked(choice) != true) return;
                    difficulty = choice;
                    RefreshDifficulty();
                });
            }
        }

        private void RefreshDifficulty()
        {
            if (difficultyButtons == null) return;
            if (traitProfile?.DifficultyUnlocked(difficulty) != true) difficulty = WeatherDifficulty.Normal;
            string selected = UiText.Get("Difficulty" + difficulty);
            difficultyStatus.text = UiText.Get("FormationDifficulty", selected, settings.maxSquadSize);

            for (int index = 0; index < difficultyButtons.Length; index++)
            {
                var choice = (WeatherDifficulty)index;
                var button = difficultyButtons[index];
                string label = UiText.Get("Difficulty" + choice);
                bool unlocked = traitProfile?.DifficultyUnlocked(choice) == true;
                button.interactable = unlocked;
                button.GetComponentInChildren<Text>().text = choice == difficulty ? $"[{label}]" : label;
                if (!unlocked && DifficultyUnlockHint(choice) is string hint) difficultyStatus.text += "  ·  " + hint;
            }
        }

        private static string DifficultyUnlockHint(WeatherDifficulty difficulty) => difficulty switch
        {
            WeatherDifficulty.Hell => UiText.Get("DifficultyUnlockHell"),
            WeatherDifficulty.Impossible => UiText.Get("DifficultyUnlockImpossible"),
            _ => null
        };

        private Button ActionButton(Transform parent, string name, float x, float y, float width, Action action)
        {
            var background = Element<Image>(parent, name, new Vector2(width, 30), new Vector2(x, -y));
            background.color = new Color(.18f, .32f, .34f);
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => action());
            Label(button.transform, name, 0, 0, width, 30, 15).alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private Text Label(Transform parent, string value, float x, float y, float width, float height, int size)
        {
            var label = Element<Text>(parent, "Label", new Vector2(width, height), new Vector2(x, -y));
            label.font = UiText.DisplayFont;
            label.fontSize = size;
            label.alignment = TextAnchor.MiddleLeft;
            label.color = new Color(.91f, .96f, .96f);
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        private static T Element<T>(Transform parent, string name, Vector2 size, Vector2 position)
            where T : Graphic
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var rect = (RectTransform)child.transform;
            rect.pivot = rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return child.AddComponent<T>();
        }
    }
}
