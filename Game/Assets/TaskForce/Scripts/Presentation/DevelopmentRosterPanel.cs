using System;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel : MonoBehaviour
    {
        internal const string LaunchArgument = "-tfQa16", ExpandedLaunchArgument = "-tfQa21Source";
        internal bool ExpandedRoster { get; private set; }
        private string ModeLabel => ExpandedRoster ? "QA21 Source" : "QA16";
        private DevelopmentRoster roster;
        private UnitCommand command;
        private FormationSettings formation;
        private float baseStamina;
        private string message;
        private Vector2 rolesScroll, detailScroll;
        private bool showDevelopmentAutomaticPickup;
        private (DevelopmentRosterMember Member, int Slot, Guid Item, bool Split)? trainingDrop;
        private string trainingDropQuantity;
        private GUISkin skin;
        private bool korean, permanentNight, expeditionRequested;
        private static readonly GrowthSkill[] SkillSlots = { GrowthSkill.Q, GrowthSkill.W, GrowthSkill.E, GrowthSkill.R, GrowthSkill.Training };

        internal DevelopmentRoster Roster => roster;

        internal static bool Requested(string[] arguments) =>
            Array.IndexOf(arguments, LaunchArgument) >= 0 || ExpandedRequested(arguments);

        internal static bool ExpandedRequested(string[] arguments) => Array.IndexOf(arguments, ExpandedLaunchArgument) >= 0;

        internal void Open(FormationSettings settings, float stamina, UnitCommand owner = null, bool expandedRoster = false)
        {
            ExpandedRoster = expandedRoster;
            command = owner;
            formation = settings;
            baseStamina = stamina;
            ResetRoster();
        }

        private void ResetRoster()
        {
            investmentOwner = null;
            CancelTrainingDrop();
            ResetTrainingExperienceInput();
            roster = new DevelopmentRoster(formation, baseStamina, ExpandedRoster,
                MatchGrowthPolicy.Read(command?.MinimapLayout), command?.DevelopmentStaminaPolicy);
            message = null;
            rolesScroll = detailScroll = Vector2.zero;
        }

        private bool Training => command?.DevelopmentTrainingActive == true;
        private static float TrainingPanelWidth => Mathf.Clamp(Screen.width * .31f, 235, 410);
        internal bool ContainsPointer(Vector2 point) => Training && TrainingDockContains(new Vector2(point.x, Screen.height - point.y));

        internal bool TryStartTraining(bool expedition = false)
        {
            var issue = roster.Start();
            Show(issue);
            if (issue != FormationIssue.None) return false;
            if (command?.BeginDevelopmentTraining(roster, permanentNight, expedition) == true) return true;
            roster.ReturnToFormation();
            message = Local("기존 맵 시작 지점에 대원을 배치할 수 없습니다.", "Could not place the squad at the map start.");
            return false;
        }

        private void ReturnToFormation()
        {
            investmentOwner = null;
            command.EndDevelopmentTraining();
            roster.Expedition = null;
            roster.ReturnToFormation();
            message = null;
        }

        internal void ReportDevelopmentQueuedMoveFailure(string member, MoveCommandStatus status)
        {
            string reason = status switch
            {
                MoveCommandStatus.NoWalkableFloor => "NoWalkableFloor",
                MoveCommandStatus.InvalidDestination => "InvalidDestination",
                _ => "NoRoute"
            };
            message = UiText.Get("QueuedWaypointSkipped", member, UiText.Get(reason));
        }

        private void Update()
        {
            if (investmentOwner != null && !InvestmentOpen) investmentOwner = null;
            if (trainingDrop is { } drop && (!Training || !Application.isFocused || command.DevelopmentTrainingPaused ||
                InvestmentOpen || command.DevelopmentSkillMember != drop.Member || drop.Member.Inventory.IsUsing ||
                !drop.Member.Inventory.MatchesSlotItem(drop.Slot, drop.Item)))
                CancelTrainingDrop();
            if (Training && !command.DevelopmentTrainingPaused && Time.deltaTime > 0)
            {
                roster.Advance(Time.deltaTime);
                command.AdvanceDevelopmentExpedition();
                if (!command.DevelopmentTrainingPaused)
                {
                    command.AdvanceDevelopmentResearch();
                    command.AdvanceDevelopmentPickupApproaches();
                    command.AdvanceDevelopmentQueuedMoves();
                    command.AdvanceDevelopmentInstallations(Time.deltaTime);
                    command.AdvanceDevelopmentRevival();
                    command.AdvanceDevelopmentRadio();
                    command.AdvanceDevelopmentSupply();
                    command.AdvanceDevelopmentRecoveryItems();
                    command.UpdateDevelopmentDiscovery();
                }
            }
        }

        private void OnGUI()
        {
            if (roster == null) return;
            experienceFieldFocused = false;
            GUI.depth = -1000;
            var original = GUI.skin;
            if (skin == null)
            {
                korean = UiText.KoreanAvailable;
                skin = Instantiate(original);
                skin.font = UiText.UserInputFont;
                skin.label.font = skin.button.font = skin.font;
                skin.label.wordWrap = true;
            }
            GUI.skin = skin;
            if (Training)
            {
                DrawSupplyWorld();
                DrawBioExerciseWorld();
                DrawExpeditionMarker();
                DrawDevelopmentMap();
                DrawTrainingDock();
                DrawTrainingEnvironmentPlacement();
                if (!trainingDetailsOpen) { GUI.skin = original; return; }
            }
            var color = GUI.color;
            GUI.color = new Color(.055f, .08f, .105f);
            float left = Training ? Screen.width - TrainingPanelWidth : 0;
            Rect contentArea = Training ? TrainingDetailsRect : new Rect(left + 12, 16, Screen.width - left - 24, Screen.height - 32);
            GUI.DrawTexture(Training ? contentArea : new Rect(left, 0, Screen.width - left, Screen.height), Texture2D.whiteTexture);
            GUI.color = color;
            GUILayout.BeginArea(contentArea);
            DrawSessionCheckpointButtons();
            if (Training)
            {
                if (DrawExpeditionStatus())
                {
                    if (GUILayout.Button(Local("새 탐사 편성으로 돌아가기", "Prepare a new expedition"))) PrepareNextExpedition();
                    GUILayout.EndArea();
                    GUI.skin = original;
                    return;
                }
                DrawTrainingEnvironment();
                DrawDevelopmentObjectives();
                DrawEnvironmentPartControls();
                GUILayout.Label(ModeLabel + " " + Local("일반 이동 훈련", "movement training"));
                GUILayout.Label(Local("좌클릭 선택 · 우클릭 이동 · 기존 카메라 조작 · 저장 비활성",
                    "Left click select · right click move · standard camera controls · saves disabled"));
                if (GUILayout.Button(Local("편성으로 돌아가기", "Return to roster"))) ReturnToFormation();
                else DrawSelected();
                GUILayout.EndArea();
                GUI.skin = original;
                return;
            }
            GUILayout.Label(ModeLabel + " " + Local("개발 편성", "development roster"));
            GUILayout.Label(Local("이 세션은 메모리에서만 실행됩니다. 계정·경기 저장과 전투는 비활성입니다.",
                "This session is memory-only. Account progress, match saves and combat are disabled."));
            GUILayout.BeginHorizontal();
            DrawRoster(Mathf.Clamp(Screen.width * .37f, 190, 410));
            DrawSelected();
            GUILayout.EndHorizontal();
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            if (GUILayout.Button(Local("종료", "Quit"), GUILayout.Width(120))) Application.Quit();
            GUILayout.EndArea();
            GUI.skin = original;
        }

        private void DrawTrainingEnvironmentPlacement()
        {
            var environment = command.TrainingEnvironment;
            GUI.Box(new Rect(Screen.width * .5f - 95, 12, 190, 29), PrototypeHud.DockClockText(environment.World, korean));
            Rect map = DevelopmentMapScreenRect;
            float scale = TrainingDockScale;
            var summary = new Rect(map.xMin, Screen.height - map.yMax - 86 * scale, 194 * scale, 61 * scale);
            GUI.Box(summary, GUIContent.none);
            float row = 20 * scale;
            GUI.Label(new Rect(summary.x + 8, summary.y, summary.width - 16, row),
                PrototypeHud.FormatMatchElapsed((int)environment.Elapsed));
            GUI.Label(new Rect(summary.x + 8, summary.y + row, summary.width - 16, row),
                PrototypeHud.CompactWeatherName(environment.Weather.Active, korean));
            GUI.Label(new Rect(summary.x + 8, summary.y + 2 * row, summary.width - 16, row),
                PrototypeHud.CompactWindStatus(environment.Wind, korean));
        }

        private void DrawTrainingEnvironment()
        {
            if (command.DevelopmentJumpAiming)
                GUILayout.Label(Local("도약 지점을 선택하세요. Esc 또는 우클릭으로 취소합니다.",
                    "Choose a jump destination. Press Esc or right-click to cancel."));
            else if (command.DevelopmentSkillMember is { DevelopmentFallInjuryRemaining: > 0 } member)
                GUILayout.Label($"{UiText.Get("InjuryLegFracture")} {member.DevelopmentFallInjuryRemaining:0.0}s");
            else if (command.DevelopmentJumpRemaining > 0)
                GUILayout.Label($"{Local("도약 재사용", "Jump recharge")} {command.DevelopmentJumpRemaining:0.0}s");
            var environment = command.TrainingEnvironment;
            string time = PrototypeHud.FormatWorldTime(environment.World, korean);
            GUILayout.Label($"{time} · {Local("시야", "Sight")} {command.DevelopmentExplorationRange:0.#}m");

            string notice = FormatTrainingWeatherNotice(environment, korean);
            if (notice != null && environment.Weather.Radio.Kind == WeatherCycle.RadioMessageKind.Forecast) GUILayout.Label(notice);
            string key = command.Display.Shortcuts.KeyLabel(ShortcutAction.Pause);
            string pause = command.DevelopmentTrainingPaused ? Local("훈련 재개", "Resume training") : Local("훈련 일시정지", "Pause training");
            if (GUILayout.Button($"{pause} ({key})")) command.SetDevelopmentTrainingPaused(!command.DevelopmentTrainingPaused);
        }

        internal static string FormatTrainingWeatherNotice(DevelopmentEnvironment environment, bool korean)
        {
            var notice = environment.Weather.Radio;
            return notice.Kind == WeatherCycle.RadioMessageKind.None ? null : PrototypeHud.FormatWeatherRadio(notice, korean);
        }

        internal static string FormatTrainingElapsed(double elapsed, bool korean) =>
            UiText.Format("TrainingElapsed", korean, Math.Floor(elapsed / 60), Math.Floor(elapsed % 60));

        private void DrawRoster(float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            if (!roster.Started)
            {
                rolesScroll = GUILayout.BeginScrollView(rolesScroll, GUILayout.Height(Mathf.Max(100, Screen.height * .32f)));
                foreach (var role in roster.Roles)
                {
                    var design = roster.Design(role.id);
                    string label = design == null ? UiText.Role(role.id, role.label) : korean ? design.Korean : design.English;
                    if (GUILayout.Button($"{label}  [{role.id}]")) Show(roster.Add(role.id));
                }
                GUILayout.EndScrollView();
            }

            GUILayout.Label(Local("편성", "Squad") + $" ({roster.Formation.Members.Count}/{formation.maxSquadSize})");
            foreach (var member in roster.Formation.Members)
            {
                var design = roster.Design(member.RoleId);
                string label = design == null ? UiText.Role(member.RoleId, member.RoleLabel) : korean ? design.Korean : design.English;
                string selected = Training && command.IsDevelopmentMemberSelected(member) ? "✓ " :
                    roster.Selected?.Member == member ? "▸ " : "";
                string leader = roster.Formation.Leader == member ? Local(" (리더)", " (leader)") : "";
                if (GUILayout.Button($"{selected}{member.Id}. {label}{leader}")) SelectRosterMember(member);
            }

            if (roster.Started)
            {
                GUI.enabled = !command.DevelopmentTrainingPaused;
                if (GUILayout.Button(Local("분대 전체 선택", "Select entire squad"))) command.SelectDevelopmentSquad();
                GUI.enabled = true;
                if (GUILayout.Button(Local("새 편성", "New roster"))) ResetRoster();
            }
            else
            {
                permanentNight = GUILayout.Toggle(permanentNight, Local("영구 야간 훈련", "Permanent-night training"));
                expeditionRequested = GUILayout.Toggle(expeditionRequested,
                    Local("비전투 탐사 · 구조선 목표", "Noncombat exploration · rescue objective"));
                GUI.enabled = roster.Selected != null;
                if (GUILayout.Button(Local("선택 대원 제거", "Remove selected"))) roster.RemoveSelected();
                if (GUILayout.Button(Local("선택 대원을 리더로", "Make selected leader"))) roster.Formation.SetLeader(roster.Selected.Member);
                if (GUILayout.Button(Local("훈련 맵 시작", "Start map training"))) TryStartTraining(expeditionRequested);
                GUI.enabled = true;
            }
            GUILayout.EndVertical();
        }

        internal void SelectRosterMember(SquadFormation.Member member)
        {
            roster.Select(member);
            if (Training) command.SelectDevelopmentMember(member);
        }

        internal DevelopmentRosterMember DetailMember => Training ? command.DevelopmentSkillMember : roster.Selected;

        private void DrawTrainingSelectionSummary()
        {
            int selectedCount = command.DevelopmentSelectedUnits.Count;
            if (selectedCount == 0)
            {
                GUILayout.Label(Local("선택된 대원이 없습니다.", "No squad member selected."));
                return;
            }

            GUILayout.Label(Local("대원 선택", "Selected squad members") + $" ({selectedCount})");
            foreach (var unit in command.DevelopmentSelectedUnits)
                if (roster.StateFor(unit.DeploymentMember) is { } member)
                {
                    GUILayout.Label($"{member.Member.Name} · HP {member.Health:0.#}/{member.MaximumHealth} " +
                        $"· MP {member.Energy:0.#}/{member.MaximumEnergy} " +
                        $"· {Local("스태미나", "Stamina")} {member.Stamina:0.#}/{member.StaminaCapacity:0.#}");
                    if (TrainingStarterLine(member, korean) is string starter) GUILayout.Label(starter);
                }
            GUILayout.Label(Local("스킬·장비 상세는 대원 한 명을 선택하세요.", "Select one squad member for skill and gear details."));
        }

        private void DrawSelected()
        {
            detailScroll = GUILayout.BeginScrollView(detailScroll);
            var state = DetailMember;
            if (state == null && Training)
            {
                DrawTrainingSelectionSummary();
                if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
            }
            else if (state == null)
            {
                GUILayout.Label(Local("병과를 선택해 대원을 추가하세요.", "Select a class to add a squad member."));
            }
            else
            {
                GUILayout.Label(Training ? $"{state.Member.Name} · {state.Member.RoleId}" : state.Member.RoleId);
                GUILayout.Label($"HP {state.Health:0.#}/{state.MaximumHealth}   MP {state.Energy:0.#}/{state.MaximumEnergy}");
                if (Training && state.HealthLossByType != null)
                    foreach (var loss in state.HealthLossByType) GUILayout.Label(UiText.ClassifiedHealthLossLine(loss));
                GUILayout.Label($"{Local("스태미나", "Stamina")} {state.Stamina:0.#}/{state.StaminaCapacity:0.#}   {Local("이동", "Move stat")} {state.Move:0.##}");
                var design = state.Design;
                if (design != null)
                {
                    var confirmed = design.ApprovedStats;
                    var suggested = design.SuggestedStats;
                    GUILayout.Label($"{Local("확정 기본값", "Approved base")}: {Stats(confirmed)}");
                    if (suggested.Health.HasValue || suggested.Energy.HasValue || suggested.Move.HasValue)
                        GUILayout.Label($"{Local("추천 기본값", "Suggested base")}: {Stats(suggested)}");
                    GUILayout.Label(UiText.Format("PreReleaseUnlockXp", korean, design.ApprovedUnlockXp));
                    GUILayout.Label(TrainingStarterLine(state, korean) ?? UiText.PreReleaseStartingItem(design, korean));
                    GUILayout.Label(UiText.PreReleaseStartingArmor(command.DevelopmentStartingArmor, korean));
                    GUILayout.Label(UiText.PreReleaseLeaderAura(design, korean));
                    if (design.Resources is { } rules) GUILayout.Label(UiText.Qa21RoleDefaults(rules, korean));
                }
                GUILayout.Label($"{Local("레벨", "Level")} {state.Progression.Level}   AP {state.Progression.AttributePoints}   SP {state.Progression.SkillPoints}");
                bool canGrow = roster.Started && (!Training ||
                    (command.DevelopmentSkillMember == state && !command.DevelopmentTrainingPaused));
                DrawDevelopmentTraits(state);
                if (Training)
                {
                    DrawTrainingExperience(state);
                    DrawTrainingGrowthPreset(state);
                }
                foreach (var attribute in new[] { GrowthAttribute.Health, GrowthAttribute.Energy, GrowthAttribute.Mobility })
                {
                    int rank = state.Progression.AttributeRank(attribute);
                    GUI.enabled = canGrow && state.SupportsAttribute(attribute) &&
                        state.Progression.CheckAttribute(attribute, rank) == InvestmentResult.Applied;
                    string label = $"AP · {attribute}  {rank}/{GrowthInvestment.Limit}";
                    if (state.SupportsAttribute(attribute) && rank < GrowthInvestment.Limit)
                    {
                        var growth = state.Progression.AttributeGrowth;
                        string bonus = attribute == GrowthAttribute.Mobility
                            ? UiText.Format("GrowthMobilityValue", korean,
                                growth.movementStatPerRank * Map01Layout.MetersPerSecondPerStat)
                            : UiText.Format("GrowthVital", korean,
                                growth.CapacityPerRank(attribute), growth.RecoveryPerRank(attribute));
                        label += " · " + Local($"랭크당 {bonus}", $"{bonus} per rank");
                    }
                    if (GUILayout.Button(label))
                        message = InvestTrainingAttribute(attribute, rank).ToString();
                }
                if (Training) DrawTrainingSkills(state);
                else foreach (var slot in SkillSlots)
                {
                    var info = design?.Skill(slot);
                    string slotLabel = slot == GrowthSkill.Training ? "B" : slot.ToString();
                    string label = info == null ? slotLabel : korean ? info.Value.Korean : info.Value.Id;
                    string detail = DescribeTrainingRank(state, slot);
                    if (GUILayout.Button(EffectSlotContent($"{slotLabel} · {label}  {state.Progression.SkillRank(slot)}/4",
                        Local("SP 투자 전용. 스킬 발동은 비활성입니다.", "SP investment only. Skill activation is disabled.") + detail,
                        RosterSkillDamageType(state.Member.RoleId, design, slot), korean)))
                        message = state.Invest(slot).ToString();
                }
                GUI.enabled = true;
                GUILayout.Label(Local("인벤토리", "Inventory") + $" ({state.Inventory.TotalSlots})");
                if (Training) DrawTrainingInventory(state);
                else for (int i = 0; i < state.Inventory.TotalSlots; i++)
                {
                    var item = state.Inventory.At(i);
                    if (item != null)
                    {
                        GUILayout.Label(EffectSlotContent($"{i + 1}. {item.Definition.Id} ×{state.Inventory.Quantity(i)}",
                            "", item.Definition.DamageClassification.Type, korean));
                        continue;
                    }
                    GUILayout.Label($"{i + 1}. {Local("비어 있음", "Empty")}");
                }
                if (!string.IsNullOrEmpty(GUI.tooltip)) GUILayout.Label(GUI.tooltip);
            }
            GUILayout.EndScrollView();
        }

        private void DrawDevelopmentShare(int slot, bool eligible)
        {
            if (!eligible) return;
            foreach (var recipient in roster.Formation.Members)
            {
                if (!command.CanShareDevelopmentItem(slot, recipient.Id)) continue;
                GUI.enabled = true;
                if (GUILayout.Button($"{Local("양도", "Share")} · {recipient.Name}"))
                    command.ShareDevelopmentItem(slot, recipient.Id);
            }
        }

        private void DrawMovementPracticeFrame(DevelopmentRosterMember member, int slot, ItemInstance item,
            bool eligible, InstalledStructure fieldStorage)
        {
            bool active = member.MovementPracticeFrame == item;
            string name = UiText.ItemName(item.Definition, korean);
            GUILayout.Label($"{slot + 1}. {name} · LV{item.Definition.Level} · {Local("이동 연습", "Movement practice")} " +
                $"+{item.Definition.Part.Value.Move:0.##} · {Local("현재 이동", "Current move")} {member.Move:0.##}");
            GUI.enabled = eligible;
            if (GUILayout.Button(active ? Local("이동 보정 해제", "Clear move bonus") : Local("이동 보정 적용", "Apply move bonus")))
                command.ToggleDevelopmentMovementFrame(slot, item.InstanceId);
            DrawDevelopmentStorageDeposit(slot, eligible, fieldStorage);
            GUI.enabled = true;
            DrawDevelopmentShare(slot, eligible);
        }

        private void DrawDevelopmentStorageDeposit(int slot, bool eligible, InstalledStructure fieldStorage)
        {
            GUI.enabled = eligible && command.DevelopmentLockerAvailable;
            if (GUILayout.Button(Local("보관", "Store"))) command.MoveDevelopmentLockerItem(slot, deposit: true);
            if (fieldStorage == null) return;
            GUI.enabled = eligible;
            if (GUILayout.Button(Local("설치 보관함에 넣기", "Store in field locker")))
                command.TransferDevelopmentInstallationStorage(fieldStorage, slot, deposit: true);
        }

        private bool showRecoveryItems;

        private void DrawDevelopmentRecoveryItems(DevelopmentRosterMember member, bool eligible)
        {
            showRecoveryItems = GUILayout.Toggle(showRecoveryItems, UiText.Get("RecoveryItemOptions"));
            if (!showRecoveryItems) return;
            foreach (var item in AutomaticRecoveryItems.Options)
            {
                var settings = member.RecoveryOptions;
                var threshold = settings.Threshold(item);
                GUILayout.BeginHorizontal();
                GUI.enabled = eligible && threshold != RecoveryThreshold.Unset;
                if (GUILayout.Button(UiText.Get("DisplayToggle", UiText.Get("RecoveryItem" + item),
                    UiText.Get((settings.enabled & item) != 0 ? "DisplayOn" : "DisplayOff"))))
                    member.ChangeDevelopmentRecoveryOption(item, threshold: false);
                GUI.enabled = eligible;
                if (GUILayout.Button(threshold == RecoveryThreshold.Unset ? UiText.Get("RecoveryItemThresholdUnset") :
                    UiText.Get("RecoveryItemThreshold", (int)threshold)))
                    member.ChangeDevelopmentRecoveryOption(item, threshold: true);
                GUILayout.EndHorizontal();
            }
            if (eligible)
                foreach (var squadMember in roster.Formation.Members)
                {
                    var target = roster.StateFor(squadMember);
                    if (command.CanCopyDevelopmentRecovery(member, target) &&
                        GUILayout.Button($"{UiText.Get("RecoveryCopyOpen")} · {squadMember.Name}"))
                        command.CopyDevelopmentRecovery(member, target);
                }
            GUI.enabled = true;
        }

        private void DrawDevelopmentAutomaticPickup(DevelopmentRosterMember member, bool eligible)
        {
            if (GUILayout.Button(UiText.Get("AutomaticPickupShort")))
                showDevelopmentAutomaticPickup = !showDevelopmentAutomaticPickup;
            if (!showDevelopmentAutomaticPickup) return;
            var previous = GUI.enabled;
            GUI.enabled = previous && eligible;
            var preference = member.AutomaticPickup;
            bool enabled = GUILayout.Toggle(preference.enabled, UiText.Get("AutomaticPickupShort"));
            uint items = preference.items;
            for (int i = 0; i < AutomaticPickupOptions.Items.Length; i++)
            {
                uint bit = 1u << i;
                if (GUILayout.Toggle((items & bit) != 0, UiText.Get(AutomaticPickupOptions.Items[i].Label))) items |= bit;
                else items &= ~bit;
            }
            if (enabled != preference.enabled || items != preference.items)
                member.AutomaticPickup = AutomaticPickupPreference.Create(enabled, items);
            GUI.enabled = previous;
            GUILayout.Label(UiText.Get("AutomaticPickupConditions"));
        }

        private void DrawTrainingInventory(DevelopmentRosterMember member)
        {
            bool eligible = CurrentSkillMember == member && !command.DevelopmentTrainingPaused &&
                !InvestmentOpen && !member.DevelopmentActionLocked;
            var inventory = member.Inventory;
            DrawDevelopmentRecoveryItems(member, eligible);
            DrawDevelopmentAutomaticPickup(member, eligible);
            var fieldStorage = DrawDevelopmentInstallations(eligible);
            GUILayout.Label($"{Local("과적 기준", "Load threshold")} {inventory.ReserveLimit}");
            if (eligible && command.CanTakeDevelopmentMovementFrame &&
                GUILayout.Button(Local("이동 연습용 경량 프레임 받기", "Take a light frame for movement practice")))
                command.TakeDevelopmentMovementFrame();
            if (inventory.At(UnitInventory.ArmorSlot) is { } armor)
            {
                GUILayout.Label($"{Local("보호 장비", "Protective gear")} · {armor.Definition.Id} · " +
                    $"{Local("방어구 쉴드", "Armor shield")} {member.ArmorShield:0.##}/{member.MaximumArmorShield:0.##}");
                if (armor.Definition.HasTemporaryShield || member.Shield > 0)
                    GUILayout.Label(Local("임시 쉴드와의 결합 규칙 보류", "Combined rules with temporary shields are pending."));
                GUI.enabled = eligible && member.ArmorShield > 0;
                if (GUILayout.Button(Local("방어구 쉴드 소진 연습", "Deplete armor shield for practice")))
                    member.ReduceDevelopmentArmorShield(member.ArmorShield);
                GUI.enabled = eligible && !inventory.IsUsing;
                if (GUILayout.Button(Local("방어구 내려놓기", "Drop armor"))) command.DropDevelopmentArmor();
                DrawDevelopmentShare(UnitInventory.ArmorSlot, eligible && !inventory.IsUsing);
                GUI.enabled = true;
            }
            if (member.NightSightBonus > 0) GUILayout.Label($"{Local("야간 시야", "Night sight")} +{member.NightSightBonus:0.#}m");
            if (member.MedicalRemaining > 0)
                GUILayout.Label($"{Local("의료 키트 회복", "Medical kit recovery")} {member.MedicalRemaining:0.0}s");
            if (member.HealthEnhancementRemaining > 0)
                GUILayout.Label($"{Local("체력 강화", "Health boost")} {member.HealthEnhancementRemaining:0.0}s");
            if (member.MobilityEnhancementRemaining > 0)
                GUILayout.Label($"{Local("이동 강화", "Mobility boost")} {member.MobilityEnhancementRemaining:0.0}s");
            GUI.enabled = eligible && trainingDrop == null && command.CanSortDevelopmentInventory;
            if (GUILayout.Button(UiText.Get("InventorySort")))
                message = UiText.Get(command.SortDevelopmentInventory() ? "InventorySorted" : "InventoryConfirmUnavailable");
            GUI.enabled = true;
            DrawTrainingDropZone(member, eligible);
            if (command.GetComponent<RtsInputController>().AimingManualAid)
                GUILayout.Label(UiText.Get("InventoryAimAid", command.Display.Shortcuts.KeyLabel(ShortcutAction.Cancel)));
            for (int slot = 0; slot < inventory.Capacity; slot++)
            {
                var item = inventory.At(slot);
                if (item == null) continue;
                if (DevelopmentRosterMember.IsMovementPracticeFrame(item.Definition))
                {
                    DrawMovementPracticeFrame(member, slot, item, eligible && !inventory.IsUsing, fieldStorage);
                    continue;
                }
                var slotLabel = EffectSlotContent($"{slot + 1}. {item.Definition.Id} ×{inventory.Quantity(slot)}",
                    "", item.Definition.DamageClassification.Type, korean);
                var slotRect = GUILayoutUtility.GetRect(slotLabel, GUI.skin.label);
                GUI.Label(slotRect, slotLabel);
                ReadTrainingDropSource(member, slot, item, eligible, slotRect);
                GUILayout.BeginHorizontal();
                bool medical = item.Definition.Effect == ItemEffect.Medical;
                if (medical && member.MedicalKitCooldown(slot) is double cooldown && cooldown > 0)
                    GUILayout.Label($"CD {cooldown:0.0}s");
                GUI.enabled = eligible && !inventory.DevelopmentManualItemPending &&
                    (UnitInventory.IsDevelopmentConsumable(item.Definition) || medical);
                if (GUILayout.Button(Local("사용", "Use"))) command.SelectManualInventorySlot(slot);
                if (UnitCommand.DevelopmentSupportKit(item.Definition) || UnitCommand.DevelopmentLightItem(item.Definition))
                {
                    GUI.enabled = eligible && !inventory.DevelopmentManualItemPending && !command.DevelopmentInstallationProgress.HasValue;
                    if (GUILayout.Button(Local("설치", "Place"))) command.AimDevelopmentInstallation(slot);
                }
                if (UnitCommand.DevelopmentStorageItem(item.Definition))
                    DrawDevelopmentStorageDeposit(slot, eligible && !inventory.IsUsing, fieldStorage);
                GUILayout.EndHorizontal();
                DrawDevelopmentShare(slot, eligible && !inventory.IsUsing);
            }
            if (trainingDropQuantity == null && Event.current.rawType == EventType.MouseUp)
                CancelTrainingDrop();
            GUI.enabled = eligible;
            if (inventory.IsUsing && GUILayout.Button(Local("사용 취소", "Cancel item use"))) command.CancelDevelopmentItem();
            if (member.ItemUseResult.HasValue) GUILayout.Label(member.ItemUseResult.Value.ToString());
            if (fieldStorage != null)
            {
                GUILayout.Label(Local("설치 보관함 물품", "Field locker contents"));
                for (int slot = 0; slot < fieldStorage.Storage.Capacity; slot++)
                    if (fieldStorage.Storage.At(slot) is ItemInstance item &&
                        GUILayout.Button($"{Local("꺼내기", "Take")} · {UiText.ItemName(item.Definition)} ×{fieldStorage.Storage.Quantity(slot)}"))
                        command.TransferDevelopmentInstallationStorage(fieldStorage, slot, deposit: false);
            }
            if (command.DevelopmentLockerAvailable)
            {
                GUILayout.Label(Local("공용 보관함", "Shared locker"));
                var locker = command.DevelopmentLocker;
                for (int slot = 0; slot < locker.Capacity; slot++)
                {
                    var item = locker.At(slot);
                    if (item != null && GUILayout.Button(EffectSlotContent($"{Local("꺼내기", "Take")} · {item.Definition.Id} ×{locker.Quantity(slot)}",
                        "", item.Definition.DamageClassification.Type, korean)))
                        command.MoveDevelopmentLockerItem(slot, deposit: false);
                }
            }
            GUI.enabled = true;
        }

        internal bool CancelTrainingDrop()
        {
            if (!trainingDrop.HasValue) return false;
            trainingDrop = null;
            trainingDropQuantity = null;
            return true;
        }

        internal bool TrainingDropFieldFocused => trainingDropQuantity != null;

        private void ReadTrainingDropSource(DevelopmentRosterMember member, int slot, ItemInstance item, bool eligible, Rect slotRect)
        {
            var inputEvent = Event.current;
            if (!eligible || member.Inventory.IsUsing || (uint)slot >= UnitInventory.GeneralSlots ||
                !UnitCommand.CanDropDevelopmentItem(item.Definition) || trainingDropQuantity != null ||
                inputEvent.type != EventType.MouseDown || inputEvent.button != 0 ||
                !slotRect.Contains(inputEvent.mousePosition))
                return;
            bool split = command.GetComponent<RtsInputController>().QueueModifierHeld;
            trainingDrop = (member, slot, item.InstanceId, split);
            inputEvent.Use();
        }

        private void DrawTrainingDropZone(DevelopmentRosterMember member, bool eligible)
        {
            GUILayout.Label(UiText.Get("InventoryDragHint", command.Display.Shortcuts.KeyLabel(ShortcutAction.QueueModifier)));
            var label = new GUIContent(UiText.Get("InventoryDropStack"));
            var area = GUILayoutUtility.GetRect(label, GUI.skin.box);
            GUI.Box(area, label);
            if (!eligible || trainingDrop is not { } drop || drop.Member != member) return;

            var inputEvent = Event.current;
            if (trainingDropQuantity == null && inputEvent.type == EventType.MouseUp && inputEvent.button == 0 &&
                area.Contains(inputEvent.mousePosition))
            {
                int quantity = member.Inventory.Quantity(drop.Slot);
                if (drop.Split && quantity > 1) trainingDropQuantity = "1";
                else FinishTrainingDrop(quantity);
                inputEvent.Use();
                return;
            }
            if (trainingDropQuantity == null) return;

            GUILayout.BeginHorizontal();
            GUILayout.Label(UiText.Get("InventoryQuantity"), GUILayout.ExpandWidth(false));
            trainingDropQuantity = GUILayout.TextField(trainingDropQuantity, 3, GUILayout.Width(40));
            if (GUILayout.Button(UiText.Get("InventoryConfirm")) && int.TryParse(trainingDropQuantity, out int amount))
                FinishTrainingDrop(amount);
            if (GUILayout.Button(UiText.Get("InventoryCancel"))) CancelTrainingDrop();
            GUILayout.EndHorizontal();
        }

        private void FinishTrainingDrop(int quantity)
        {
            var drop = trainingDrop.Value;
            CancelTrainingDrop();
            message = UiText.Get(command.DropDevelopmentItem(drop.Slot, quantity, drop.Item)
                ? "InventoryDropped" : "InventoryConfirmUnavailable");
        }

        internal static GameDamageType? RosterSkillDamageType(string roleId, DevelopmentRole design, GrowthSkill slot) =>
            design != null ? design.DamageClassification(slot).Type :
            SkillCatalog.Resolve(roleId, slot, auxiliary: false)?.DamageClassification.Type;

        internal static GUIContent EffectSlotContent(string title, string detail, GameDamageType? type, bool korean)
        {
            var glyph = UiText.DamageGlyph(type);
            if (glyph == null) return new GUIContent(title, detail);
            return new GUIContent($"{title}  [{glyph}]", UiText.AppendDamageTooltip(detail, UiText.DamageTooltip(type, korean)));
        }

        private static string PreviewText(SkillRankData data)
        {
            string text = $"\nMP {data.Energy} · CD {data.Cooldown:0.##}s";
            if (data.Range > 0) text += $" · {data.Range:0.##}m";
            if (data.AreaRadius > 0) text += $" · r {data.AreaRadius:0.##}m";
            return text;
        }

        private static string Stats((int? Health, int? Energy, float? Move) values) =>
            $"HP {values.Health?.ToString() ?? "—"} / MP {values.Energy?.ToString() ?? "—"} / {values.Move?.ToString("0.##") ?? "—"}";

        private void Show(FormationIssue issue) => message = issue == FormationIssue.None ? null : issue.ToString();
        private string Local(string ko, string en) => korean ? ko : en;

        private void OnDestroy()
        {
            if (command != null) command.CloseDevelopmentRoster();
            if (skin != null) Destroy(skin);
        }
    }
}
