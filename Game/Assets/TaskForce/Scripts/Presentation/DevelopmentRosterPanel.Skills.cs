using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private DevelopmentRosterMember investmentOwner;
        private int lastSkillCommandFrame = -1;
        internal bool InvestmentOpen => investmentOwner != null && CurrentSkillMember == investmentOwner;
        private DevelopmentRosterMember CurrentSkillMember => Training ? command.DevelopmentSkillMember : null;
        internal void CloseSkillInvestment() => investmentOwner = null;

        internal SkillResult UseTrainingResourceExercise()
        {
            if (ActiveGrowthMember is not { } member || InvestmentOpen || lastSkillCommandFrame == Time.frameCount)
                return SkillResult.Blocked;
            lastSkillCommandFrame = Time.frameCount;
            return member.UseResourceExercise();
        }

        internal void OnTrainingSelectionChanged()
        {
            if (!InvestmentOpen) investmentOwner = null;
            message = null;
            ResetTrainingExperienceInput();
            resonanceSelection.Clear();
        }

        internal bool HandleSkillInput(bool investment, bool cancel, GrowthSkill? slot)
        {
            if (!Training || command.DevelopmentTrainingPaused || (!investment && !cancel && !slot.HasValue) || (cancel && !InvestmentOpen)) return false;
            if (lastSkillCommandFrame == Time.frameCount) return true;
            lastSkillCommandFrame = Time.frameCount;
            var member = ActiveGrowthMember;
            if (cancel || (investment && InvestmentOpen))
                investmentOwner = null;
            else if (member == null)
                message = Local("대원 한 명을 선택하세요.", "Select one squad member.");
            else if (investment)
            {
                command.ClearDevelopmentPointAim();
                if (member.Progression.SkillPoints > 0) investmentOwner = member;
                else message = Local("사용 가능한 SP가 없습니다.", "No skill points available.");
            }
            else if (InvestmentOpen)
            {
                var result = member.Invest(slot.Value);
                message = result.ToString();
                if (result == InvestmentResult.Applied && member.Progression.SkillPoints == 0) investmentOwner = null;
            }
            else if (member.ReadSkill(slot.Value).Block == SkillResult.Silenced)
                message = null;
            else if (member.ReadSkill(slot.Value) is { Action: DevelopmentAction.Barricade, Block: SkillResult.None })
                message = command.AimDevelopmentBarricade() ? UiText.Get("MapAimPlacement") : SkillMessage(SkillResult.Blocked);
            else if (member.ReadSkill(slot.Value) is { Action: DevelopmentAction.SupplyRequest or DevelopmentAction.RadioSupply, Block: SkillResult.None })
                message = command.BeginDevelopmentSupply(slot.Value)
                    ? slot == GrowthSkill.R
                        ? Local("훈련용 장비를 먼저 선택하세요.", "Choose a training item first.")
                        : Local("맵에서 보급 위치를 선택하세요.", "Choose a supply location on the map.")
                    : SkillMessage(SkillResult.Blocked);
            else if (member.ReadSkill(slot.Value) is { Block: SkillResult.None, Action: DevelopmentAction.MedicAid or DevelopmentAction.MedicRecovery or
                DevelopmentAction.MedicMovement or DevelopmentAction.Revival })
                message = command.BeginDevelopmentSupport(slot.Value)
                    ? Local("접촉 거리 안의 훈련 대원을 선택하세요.", "Choose a training member within contact range.")
                    : SkillMessage(SkillResult.Blocked);
            else if (member.ReadSkill(slot.Value) is { Block: SkillResult.None, Action: DevelopmentAction.ScoutMarker or DevelopmentAction.ScoutLeap or DevelopmentAction.RadioNetwork or DevelopmentAction.Binoculars or DevelopmentAction.FloorMove or DevelopmentAction.PhaseExercise or DevelopmentAction.StormExercise or DevelopmentAction.InfiltrationExercise })
                message = command.BeginDevelopmentSupport(slot.Value)
                    ? Local("맵에서 위치를 선택하세요.", "Choose a map location.") : SkillMessage(SkillResult.Blocked);
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.TrainingSignal)
                message = command.AimDevelopmentTrainingSignal() ? UiText.Get("Qa21TrainingSignalPlacement", member.Design.Signal.reach)
                    : SkillMessage(member.ReadSkill(slot.Value).Block is SkillResult.None ? SkillResult.Blocked : member.ReadSkill(slot.Value).Block);
            else if (member.ReadSkill(slot.Value).Action is DevelopmentAction.TankSupportSummon or DevelopmentAction.TankSupportRepair)
                message = SkillMessage(command.UseDevelopmentTankSupport(slot.Value));
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.ManaExercise)
                message = SkillMessage(command.UseDevelopmentManaExercise());
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.SourceBuff)
                message = SkillMessage(command.UseDevelopmentSourceBuff());
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.UavSurvey)
                message = SkillMessage(command.UseDevelopmentUavSupport());
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.SupplyScan)
                message = SkillMessage(command.UseDevelopmentSupplyScan());
            else if (member.ReadSkill(slot.Value).Action == DevelopmentAction.OverchargeExercise)
            {
                var result = command.UseDevelopmentOverchargeExercise();
                message = result == SkillResult.NoBenefit ? Local("HP가 남은 중립 표식 하나만 선택하세요.",
                    "Select exactly one neutral marker with remaining HP.") : SkillMessage(result);
            }
            else if (member.ReadSkill(slot.Value).Action is DevelopmentAction.BioExercise or DevelopmentAction.PyroExercise)
            {
                var result = member.ReadSkill(slot.Value).Action == DevelopmentAction.PyroExercise
                    ? command.UseDevelopmentPyroExercise() : command.UseDevelopmentBioExercise();
                message = result == SkillResult.NoBenefit ? Local("범위 안의 연습 표식을 선택하세요.", "Select exercise markers within range.")
                    : SkillMessage(result);
            }
            else message = SkillMessage(member.UseSkill(slot.Value));
            return true;
        }

        private void DrawDevelopmentSourceBuff(DevelopmentRosterMember member, bool eligible)
        {
            if (member.Design?.SourceBuff is not { } rules) return;
            if (member.SourceBuffPercent > 0)
                GUILayout.Label(UiText.Get(rules.UsesPracticeTimers ? "Qa21CooldownPracticeActive" : "Qa21SpeedPracticeActive",
                    member.SourceBuffPercent, member.SourceBuffRemaining));
            if (!rules.UsesPracticeTimers) return;
            GUILayout.Label(UiText.Get("Qa21PracticeTimers", member.PracticeTimerW, member.PracticeTimerR));
            bool canEdit = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused;
            GUILayout.BeginHorizontal();
            GUI.enabled = canEdit && member.PracticeTimerW == 0;
            if (GUILayout.Button(UiText.Get("Qa21StartPracticeTimer", "W"))) command.ChangeDevelopmentPracticeTimers(GrowthSkill.W);
            GUI.enabled = canEdit && member.PracticeTimerR == 0;
            if (GUILayout.Button(UiText.Get("Qa21StartPracticeTimer", "R"))) command.ChangeDevelopmentPracticeTimers(GrowthSkill.R);
            GUI.enabled = canEdit && (member.PracticeTimerW > 0 || member.PracticeTimerR > 0);
            if (GUILayout.Button(UiText.Get("Qa21ResetPracticeTimers"))) command.ChangeDevelopmentPracticeTimers(null);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private void DrawShieldCapacityExercise(DevelopmentRosterMember member, bool eligible)
        {
            if (member.ShieldCapacityBonus <= 0) return;
            string title = Local("B2 독립 쉴드 연습", "B2 standalone shield exercise");
            if (member.ShieldCapacityExercise is double current)
            {
                GUILayout.Label($"{title} {current:0.#}/{member.ShieldCapacityBonus}");
                GUI.enabled = eligible && current > 0;
                if (GUILayout.Button(Local("연습 쉴드 비우기", "Empty exercise shield")))
                    member.ReduceShieldCapacityExercise(current);
                GUI.enabled = eligible;
                if (GUILayout.Button(Local("쉴드 연습 종료", "End shield exercise"))) member.ClearShieldCapacityExercise();
            }
            else
            {
                GUILayout.Label($"{title} · {Local("최대치", "Capacity")} {member.ShieldCapacityBonus}");
                GUI.enabled = eligible && member.CanStartShieldCapacityExercise;
                if (GUILayout.Button(Local("쉴드 연습 시작", "Start shield exercise"))) member.StartShieldCapacityExercise();
            }
            GUI.enabled = true;
        }

        private void DrawReceivedAuraIcons(DevelopmentRosterMember member)
        {
            var units = command.DevelopmentTrainingUnits;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit == null || unit.DeploymentMember != member.Member) continue;
                var state = ReceivedAuraIcons.ReadTraining(roster, member, unit);
                if (state == ReceivedAura.None) return;
                using (new GUILayout.HorizontalScope())
                {
                    foreach (var icon in ReceivedAuraIcons.Badges)
                        if ((state & icon.Effect) != 0)
                            GUILayout.Box(new GUIContent(icon.Badge, UiText.Format(icon.LabelKey, korean)),
                                GUILayout.ExpandWidth(false));
                }
                return;
            }
        }

        private void DrawTrainingSkills(DevelopmentRosterMember member)
        {
            bool eligible = member == ActiveGrowthMember;
            DrawDevelopmentSilence(member, eligible);
            DrawReceivedAuraIcons(member);
            if (roster.Formation.Leader is { } leader)
                GUILayout.Label($"{Local("분대장", "Squad leader")} · {leader.Name}");
            if (command.CanMakeDevelopmentLeader && !InvestmentOpen &&
                GUILayout.Button(Local("선택 대원을 분대장으로 지정", "Make selected member squad leader")))
                command.MakeDevelopmentLeader();
            var aura = member.DevelopmentLeaderAura;
            if (aura.HealthRecovery > 0) GUILayout.Label(Local($"분대장 효과 · HP +{aura.HealthRecovery:0.#}/초",
                $"Leader aura · HP +{aura.HealthRecovery:0.#}/s"));
            if (aura.EnergyRecovery > 0) GUILayout.Label(Local($"분대장 효과 · MP +{aura.EnergyRecovery:0.#}/초",
                $"Leader aura · MP +{aura.EnergyRecovery:0.#}/s"));
            if (aura.Movement > 0) GUILayout.Label(Local($"분대장 효과 · 이동 +{aura.Movement:0.#}",
                $"Leader aura · Movement +{aura.Movement:0.#}"));
            if (aura.Sight > 0) GUILayout.Label(Local($"분대장 효과 · 시야 +{aura.Sight:0}m", $"Leader aura · Sight +{aura.Sight:0}m"));
            if (member.RadioCooldownReduction > 0)
                GUILayout.Label(Local("통신 지원 범위 · 쿨타임 −10%", "Radio support area · cooldown −10%"));
            GUILayout.Label($"{member.Member.Name} · MP {member.Energy:0.#}/{member.MaximumEnergy}");
            GUI.enabled = eligible;
            string binding = command.Display.Shortcuts.KeyLabel(ShortcutAction.SkillInvestment);
            if (GUILayout.Button(InvestmentOpen
                ? Local($"투자 닫기 ({binding} / Esc)", $"Close investment ({binding} / Esc)")
                : Local($"SP 투자 ({binding})", $"Invest SP ({binding})")))
                HandleSkillInput(true, false, null);
            foreach (var slot in SkillSlots)
            {
                var info = member.Design?.Skill(slot);
                string key = slot == GrowthSkill.Training ? "B" : slot.ToString();
                bool sourceRole = member.Design?.Qa21SourceOnly == true;
                var status = member.ReadSkill(slot);
                bool pending = sourceRole && status.Action == DevelopmentAction.Unavailable;
                string label = info == null ? key : korean ? info.Value.Korean : info.Value.Id;
                if (pending) label += " · " + Local("미연결", "Unavailable");
                string text = $"{key} · {label}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                var preview = member.SkillPreview(slot);
                string detail = DescribeTrainingRank(member, slot);
                if (status.Action == DevelopmentAction.TrainingSignal)
                    detail = UiText.Get("Qa21TrainingSignalTooltip", string.Join("/", member.Design.Signal.radius),
                        member.Design.Signal.duration, member.SignalCooldownDuration);
                if (member.Design?.TankSupport is { } tank)
                {
                    if (slot == GrowthSkill.Q) detail = UiText.Get("Qa21TankProtectionPreview", string.Join("/", tank.protectionPercent));
                    if (slot == GrowthSkill.W) detail = UiText.Get("Qa21TankSummonTooltip", tank.health, tank.mana, tank.manaRecovery,
                        tank.defense, tank.criticalDefense, member.TankSupportCooldownDuration(slot));
                    if (slot == GrowthSkill.E) detail = UiText.Get("Qa21TankRepairTooltip", string.Join("/", tank.repair),
                        tank.repairDuration, member.TankSupportCooldownDuration(slot));
                    if (slot == GrowthSkill.R && korean) detail = string.Join(" / ", tank.specializations);
                }
                if (status.Action == DevelopmentAction.ManaExercise)
                {
                    var rules = member.Design.Signal.manaExercise;
                    detail = UiText.Get("Qa21ManaExerciseTooltip", rules.radius, string.Join("/", rules.drain), rules.energy, rules.cooldown);
                }
                if (slot == GrowthSkill.R && member.Design?.Signal?.disruptionPreview is { } previewRules)
                    detail = UiText.Get("Qa21DisruptionPreview", previewRules.radius, string.Join("/", previewRules.duration),
                        string.Join("/", previewRules.speedPercent), previewRules.energy, previewRules.cooldown);
                if (member.Design?.SourceBuff is { } sourceBuff)
                {
                    if (slot == GrowthSkill.Q)
                        detail = UiText.Get(sourceBuff.UsesPracticeTimers ? "Qa21AreaReference" : "Qa21DamageReference",
                            string.Join("/", sourceBuff.qReference));
                    if (slot == GrowthSkill.E)
                        detail = UiText.Get(sourceBuff.UsesPracticeTimers ? "Qa21CooldownPracticeBuff" : "Qa21SpeedPracticeBuff",
                            string.Join("/", sourceBuff.values), sourceBuff.duration, sourceBuff.cost, sourceBuff.cooldown);
                }
                if (member.Design?.UavSupport is { } survey)
                {
                    if (slot == GrowthSkill.Q) detail = UiText.Get("Qa21UavDurationTraining", string.Join("/", survey.qDurationBonus));
                    if (slot == GrowthSkill.W) detail = UiText.Get("Qa21UavSurveyTooltip", string.Join("/", survey.radius),
                        member.UavSupportDuration, member.UavSupportCooldownDuration, survey.healthReference, survey.defenseReference);
                    if (slot == GrowthSkill.R && korean) detail = string.Join(" / ", survey.specializations);
                }
                if (status.Action == DevelopmentAction.SupplyScan)
                    detail = UiText.Get("Qa21SupplyScanTooltip", string.Join("/", member.Design.SupplyScan.radius),
                        member.SupplyScanDuration, member.Design.SupplyScan.energy, member.Design.SupplyScan.cooldown);
                if (member.HasLegacySupportResources && status.Action == DevelopmentAction.Binoculars)
                    text = $"{key} · {UiText.Get(member.BinocularSkill.LabelKey)}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                if (status.Action == DevelopmentAction.RifleMovement)
                {
                    string title = UiText.Get(DevelopmentRosterMember.RifleMovementSkill.LabelKey);
                    text = $"{key} · {title}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (DevelopmentRosterMember.RifleMovementSkill.TryRank(member.Progression, out var movement))
                        detail = UiText.Get("SkillMovementBuffTooltip", title, movement.MovementBonus, movement.Duration, movement.Energy, movement.Cooldown);
                    if (member.MobilityEnhancementRemaining > 0)
                        detail += "\n" + Local("기동 촉진제와의 중첩은 보류입니다.", "Overlap with the mobility item is pending.");
                }
                if (status.Action == DevelopmentAction.SelfAid && (member.HasBasicSelfAid || member.SelfAidHealingOverride.HasValue))
                {
                    string title = UiText.Get(SkillCatalog.SelfAid.LabelKey);
                    text = $"{key} · {title}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (SkillCatalog.SelfAid.TryRank(member.Progression, out var aidRank))
                        detail = UiText.Get("SelfAidTooltip", title, member.SelfAidHealingOverride ??
                            (int)System.Math.Round(aidRank.Healing * ClassSkills.HealingMultiplier(member.Member.RoleId, member.Progression.SkillRank(slot))),
                            aidRank.Energy, aidRank.Cooldown);
                }
                if (sourceRole && slot == GrowthSkill.Training)
                    detail += "\n" + UiText.Get("Qa21TrainingAvailableRanks", member.Design.Qa21TrainingRankLimit) +
                        (korean ? "\n" + string.Join(" / ", member.Design.Training.Select(training => training.Korean)) : "");
                if (status.Action is DevelopmentAction.ScoutMarker or DevelopmentAction.ScoutLeap)
                {
                    var skill = DevelopmentRosterMember.ScoutSupportSkill(slot);
                    string title = UiText.Get(skill.LabelKey);
                    text = $"{key} · {title}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (skill.TryRank(member.Progression, out var scout))
                    {
                        if (status.Action == DevelopmentAction.ScoutLeap)
                            detail = UiText.Get("SkillReconLeapTooltip", title, scout.Range, scout.Energy, scout.Cooldown);
                        else
                        {
                            var (active, next) = command.DevelopmentScoutMarkers(member.Member.Id);
                            detail = $"{title} · {scout.Range:0}m · {scout.AreaRadius:0}m / {scout.Duration:0}s · MP {scout.Energy} · {scout.Cooldown:0}s CD" +
                                "\n" + UiText.Get("SkillReconRadarActive", active, Encounter.ReconRadarLimit);
                            if (next > 0) detail += "\n" + UiText.Get("SkillReconRadarNextExpiry", System.Math.Ceiling(next));
                        }
                    }
                }
                if (status.Action == DevelopmentAction.Barricade)
                {
                    text = $"{key} · {UiText.Get(ClassSkills.EngineerBarricade.LabelKey)}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (member.ReadDevelopmentBarricadeCharges() is { } charges &&
                        ClassSkills.EngineerBarricade.TryRank(member.Progression, out var barricade))
                    {
                        int active = command.DevelopmentBarricadesOwned(member.Member.Id);
                        detail = $"HP {member.DevelopmentBarricadeHealth(barricade):0} · {barricade.Preparation:0.0}s · {Encounter.PlacementReach:0}m\n" +
                            UiText.Get("SkillBarricadeCharges", barricade.Energy, charges.Count, charges.Maximum) + "\n" +
                            UiText.Get("SkillBarricadeActive", active, Encounter.BarricadeLimit);
                        if (charges.Seconds > 0) detail += "\n" + UiText.Get("SkillBarricadeNextCharge", System.Math.Ceiling(charges.Seconds));
                        if (active >= Encounter.BarricadeLimit) detail += " · " + UiText.Get("SkillBarricadeAtLimit");
                    }
                }
                if (status.Action == DevelopmentAction.MedicAid)
                {
                    text = $"{key} · {UiText.Get(ClassSkills.FirstAid.LabelKey)}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (ClassSkills.FirstAid.TryRank(member.Progression, out var firstAid))
                        detail = UiText.Get("SkillMedicAidTooltip", UiText.Get(ClassSkills.FirstAid.LabelKey),
                            System.Math.Round(firstAid.Healing * ClassSkills.HealingMultiplier(member.Member.RoleId,
                                member.Progression.SkillRank(GrowthSkill.Training))), firstAid.Energy, firstAid.Cooldown);
                }
                if (status.Action is DevelopmentAction.MedicRecovery or DevelopmentAction.MedicMovement)
                {
                    var skill = DevelopmentRosterMember.MedicSupportSkill(slot);
                    string title = UiText.Get(skill.LabelKey);
                    text = $"{key} · {title}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (skill.TryRank(member.Progression, out var rank))
                    {
                        detail = slot == GrowthSkill.W
                            ? UiText.Get("SkillMedicRecoveryTooltip", title, rank.HealthRecovery, rank.Duration, rank.Energy, rank.Cooldown)
                            : UiText.Get("SkillMovementBuffTooltip", title, rank.MovementBonus, rank.Duration, rank.Energy, rank.Cooldown);
                        detail += "\n" + UiText.Get("SkillMovementBuffContact", rank.Range);
                    }
                }
                if (status.Action == DevelopmentAction.Revival)
                {
                    text = $"{key} · {UiText.Get(ClassSkills.Resurrection.LabelKey)}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (ClassSkills.Resurrection.TryRank(member.Progression, out var revival))
                        detail = UiText.Get("SkillMedicReviveTooltip", UiText.Get(ClassSkills.Resurrection.LabelKey),
                            revival.RevivalPercent, revival.Preparation, revival.Energy, revival.Cooldown);
                }
                if (status.Action is DevelopmentAction.RadioNetwork or DevelopmentAction.RadioSupply)
                {
                    var radio = DevelopmentRosterMember.RadioSkill(slot);
                    text = $"{key} · {UiText.Get(radio.LabelKey)}  {member.Progression.SkillRank(slot)}/{GrowthInvestment.Limit}";
                    if (radio.TryRank(member.Progression, out var radioRank))
                        detail = status.Action == DevelopmentAction.RadioNetwork
                            ? PreviewText(radioRank) + "\n" + Local("범위 내 쿨타임 −10%", "Cooldown −10% within the area")
                            : Local("훈련 보급: 치료제 2개, 감염치료제 2개.", "Training supply: two treatments and two infection cures.");
                }
                double cost = member.DevelopmentSkillEnergyCost(slot);
                if (cost > 0) text += $" · MP {cost:0.#}";
                if (status.Action == DevelopmentAction.Unavailable)
                    detail += "\n" + Local("이 슬롯의 훈련 동작은 아직 연결되지 않았습니다.",
                        "This slot's training action has not been connected.");
                if (status.Action == DevelopmentAction.Binoculars &&
                    member.BinocularSkill.TryRank(member.Progression, out var binoculars))
                    detail += PreviewText(binoculars);
                if (status.Action == DevelopmentAction.PyroExercise && preview.HasValue)
                {
                    text += $" · {Local("충전", "Charges")} {member.PyroExerciseCharges}/{preview.Value.Charges}";
                    if (member.PyroExerciseRemaining > 0)
                        text += $" · {Local("다음 충전", "Next charge")} {member.PyroExerciseRemaining:0.0}s";
                    detail += "\n" + Local($"전방 {DevelopmentBioExercises.PyroFanAngle}° · Q 투자 필요",
                        $"Forward {DevelopmentBioExercises.PyroFanAngle}° · requires Q investment");
                }
                if (status.Action == DevelopmentAction.OverchargeExercise && preview.HasValue)
                    detail = Local($"선택한 중립 표식 1개 · HP −{preview.Value.AreaHealthLoss} · " +
                        $"MP{preview.Value.Energy} (훈련 전용 권고값) · CD {preview.Value.Cooldown:0}초",
                        $"One selected neutral marker · HP −{preview.Value.AreaHealthLoss} · " +
                        $"MP{preview.Value.Energy} (provisional training cost) · CD {preview.Value.Cooldown:0}s") +
                        "\n" + Local("선택한 표식 1개에 적용됩니다. 거리·반경 판정은 연결 대기입니다.",
                            "Applies to one selected marker. Distance and area checks are pending.");
                if (status.Action == DevelopmentAction.InfiltrationExercise && preview.HasValue)
                    detail += "\n" + Local($"즉시 {preview.Value.DirectHealthLoss} HP · 초당 {preview.Value.AreaHealthLoss} HP",
                        $"Initial {preview.Value.DirectHealthLoss} HP · {preview.Value.AreaHealthLoss} HP/s");
                if (!InvestmentOpen)
                {
                    string state = status.Action == DevelopmentAction.Passive && status.Block != SkillResult.Locked
                        ? Local("패시브", "Passive") : status.Active ? Local("활성", "Active") : SkillMessage(status.Block);
                    if (status.Cooldown > 0) state += $" · {status.Cooldown:0.0}s";
                    text += $" · {state}";
                }
                GUI.enabled = eligible && !pending && (InvestmentOpen
                    ? member.CheckSkillInvestment(slot) == InvestmentResult.Applied
                    : status.Block == SkillResult.None);
                // A support action displayed in place of an original slot keeps its own metadata.
                var type = member.Design != null || InvestmentOpen || status.Action == DevelopmentAction.Unavailable
                    ? RosterSkillDamageType(member.Member.RoleId, member.Design, slot) : null;
                if (GUILayout.Button(EffectSlotContent(text, detail, type, korean))) HandleSkillInput(false, false, slot);
            }
            if (!InvestmentOpen && (member.HasBasicSelfAid && member.ReadSkill(GrowthSkill.Training).Action != DevelopmentAction.SelfAid ||
                member.Member.RoleId is ("infiltration-specialist" or "designated-marksman" or DevelopmentRoleCatalog.LogisticsRoleId) &&
                    member.Progression.SkillRank(GrowthSkill.Training) >= 2))
            {
                var aid = member.ReadSkill(GrowthSkill.Training, selfAid: true);
                GUI.enabled = eligible && aid.Block == SkillResult.None;
                if (GUILayout.Button(Local("B1 자가회복", "B1 self aid")) && lastSkillCommandFrame != Time.frameCount)
                {
                    lastSkillCommandFrame = Time.frameCount;
                    message = SkillMessage(member.UseSkill(GrowthSkill.Training, selfAid: true));
                }
            }
            if (member.ResourceExerciseStatus is { } resource)
            {
                string timing = $"↻ {resource.Charges}/{resource.Maximum} · MP {resource.EnergyCost} · " +
                    Local($"충전당 {resource.Recharge:0}초", $"{resource.Recharge:0}s per charge");
                if (resource.Remaining > 0)
                    timing += " · " + Local($"다음 회복 {resource.Remaining:0.0}초", $"Next charge {resource.Remaining:0.0}s");
                GUILayout.Label(timing);
                GUI.enabled = eligible && !InvestmentOpen && !member.DevelopmentActionLocked && resource.Block == SkillResult.None;
                if (GUILayout.Button(new GUIContent(Local("자원 연습", "Resource exercise"),
                    Local("QA16 전용 MP·충전 연습. 기존 슬롯 효과는 미연결입니다.",
                        "QA16 MP and charge exercise. Slot effects remain disconnected."))))
                    message = SkillMessage(UseTrainingResourceExercise());
            }
            if (eligible && command.DevelopmentMedicSupportAiming)
            {
                GUI.enabled = true;
                foreach (var recipient in roster.Formation.Members)
                    if (GUILayout.Button(recipient.Name))
                    {
                        var result = command.ConfirmDevelopmentMedicSupport(recipient.Id);
                        message = result == SkillResult.NoBenefit
                            ? Local("대상 상태를 갱신할 수 없습니다.", "The target's status would not be refreshed.")
                            : SkillMessage(result);
                        break;
                    }
            }
            if (eligible && command.DevelopmentRevivalAiming)
            {
                GUI.enabled = true;
                foreach (var recipient in roster.Formation.Members)
                {
                    if (!roster.StateFor(recipient).PracticeInactive) continue;
                    if (GUILayout.Button(recipient.Name))
                    {
                        var result = command.ConfirmDevelopmentRevival(recipient.Id);
                        message = result == SkillResult.Preparing ? null : SkillMessage(result);
                        break;
                    }
                }
            }
            if (member.DevelopmentMedicRecovery is { Rate: > 0 } recoveryEffect)
                GUILayout.Label(Local($"의무장교 지원 HP +{recoveryEffect.Rate}/초 · {recoveryEffect.Remaining:0.0}초",
                    $"Medic support HP +{recoveryEffect.Rate}/s · {recoveryEffect.Remaining:0.0}s"));
            if (member.DevelopmentMedicMovement is { Remaining: > 0 } movementEffect)
                GUILayout.Label(Local($"의무장교 이동 +{movementEffect.Bonus:0.##} · {movementEffect.Remaining:0.0}초",
                    $"Medic move +{movementEffect.Bonus:0.##} · {movementEffect.Remaining:0.0}s"));
            if (member.Member.RoleId is "bio-enhanced-operative" or "pyro-specialist")
                GUILayout.Label(Local("같은 종류의 의무장교·자가 시간 효과 중첩은 보류입니다.",
                    "Overlapping medic and personal timed effects of the same kind are pending."));
            if (member.RevivalTarget.HasValue)
            {
                GUILayout.Label(Local($"소생 준비 {member.RevivalRemaining:0.0}초", $"Revival preparation {member.RevivalRemaining:0.0}s"));
                GUI.enabled = eligible;
                if (GUILayout.Button(Local("소생 취소", "Cancel revival"))) command.CancelSelectedDevelopmentRevival();
            }
            GUI.enabled = eligible && (member.CanExerciseRecovery || member.HasLegacySupportResources) && !InvestmentOpen;
            if (GUILayout.Button(Local("소생 연습용 비활성 대원으로 설정", "Mark as inactive for revival practice")))
                command.MarkSelectedDevelopmentInactive();
            if (GUILayout.Button(Local("회복 연습용 HP 감소", "Set a recovery exercise HP deficit")) &&
                lastSkillCommandFrame != Time.frameCount)
            {
                lastSkillCommandFrame = Time.frameCount;
                member.ExerciseRecovery();
            }
            GUI.enabled = true;
            if (member.Shield > 0) GUILayout.Label($"{Local("쉴드", "Shield")} {member.Shield:0.#}");
            DrawShieldCapacityExercise(member, eligible && !InvestmentOpen);
            if (member.EnergyRecovery is double mp)
            {
                double surveyRecovery = command.DevelopmentUavRecovery(member);
                double additional = System.Math.Max(0, surveyRecovery - member.DevelopmentLeaderAura.EnergyRecovery);
                GUILayout.Label($"MP +{mp + additional:0.##}/s");
            }
            if (member.ActiveUavSurvey(roster.Clock) is { } activeSurvey)
                GUILayout.Label(UiText.Get("Qa21UavSurveyActive", activeSurvey.ExpiresAt - roster.Clock));
            if (member.HealthRecovery is double hp) GUILayout.Label($"HP +{hp:0.##}/s");
            if (member.ImmuneToGameInfection) GUILayout.Label(Local("가상 감염 면역", "Game infection immunity"));
            if (member.Concealed) GUILayout.Label(Local("은신 상태 활성", "Concealment active"));
            if (member.FocusActionRate > 0)
                GUILayout.Label($"{Local("집중 태세", "Focus")} +{member.FocusRange}m / +{member.FocusActionRate:P0}");
            DrawDevelopmentStatuses(member, eligible);
            DrawTrainingSupply(member);
            DrawDevelopmentSourceBuff(member, eligible);
            if (member.TrainingTankSupport is { Active: true } tankSite)
            {
                GUILayout.Label(UiText.Get("Qa21TankSupportStatus", tankSite.Health, tankSite.MaximumHealth,
                    tankSite.Energy, tankSite.MaximumEnergy, tankSite.TrainingTankRepairRemaining(roster.Clock)));
                GUI.enabled = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused;
                if (GUILayout.Button(UiText.Get("Qa21TankSetRepairFixture"))) command.PrepareDevelopmentTankSupportFixture();
                if (GUILayout.Button(UiText.Get("Qa21TankRemoveFixture"))) command.RemoveDevelopmentTankSupport();
                GUI.enabled = true;
            }
            if (member.Design?.Signal != null)
            {
                GUI.enabled = eligible && !InvestmentOpen && !command.DevelopmentTrainingPaused;
                if (GUILayout.Button(UiText.Get("Qa21AddSignalPracticeMarker"))) command.BeginDevelopmentSignalPracticeMarker();
                DrawManaPractice();
                if (command.DevelopmentBioMarkerAiming) GUILayout.Label(UiText.Get("Qa21ChooseSignalPracticePoint"));
                GUI.enabled = true;
            }
            if (member.Member.RoleId is "bio-enhanced-operative" or "infiltration-specialist" or "advanced-weapons-specialist" or "pyro-specialist")
                DrawBioExercise(eligible);
            if (member.Member.RoleId == "pyro-specialist")
            {
                var exercise = roster.BurnExercise;
                var (stacks, rate, remaining) = exercise.Status;
                GUILayout.Label($"{Local("화상 상태 연습 개체", "Burn exercise target")} HP {exercise.Health:0.#}" +
                    $" · {stacks}/9 · {rate} HP/s · {remaining:0.0}s");
                GUI.enabled = eligible && !InvestmentOpen && exercise.Health > 0 &&
                    member.Progression.SkillRank(GrowthSkill.Q) > 0;
                if (GUILayout.Button(Local("연습 개체에 상태 추가", "Attach status to exercise target")) &&
                    lastSkillCommandFrame != Time.frameCount)
                {
                    lastSkillCommandFrame = Time.frameCount;
                    exercise.Attach(member);
                }
                GUI.enabled = true;
            }
            var (sources, bonus) = command.DevelopmentAura(member);
            if (!bonus.HasValue) GUILayout.Label(Local($"오라 {sources}개 중첩 · 합산 미정", $"{sources} overlapping auras · combination pending"));
            else if (sources > 0) GUILayout.Label($"{Local("분대 오라 치명타 보정", "Squad aura critical bonus")} +{bonus.Value * 100:0.#}%p");
            var critical = command.DevelopmentCriticalChance(member);
            GUILayout.Label($"{Local("치명타 스탯", "Critical chance stat")} {(critical.HasValue ? critical.Value.ToString("P1") : Local("합산 미정", "pending"))}");
            if (command.DevelopmentSupportAiming)
                GUILayout.Label(Local("맵 좌클릭 위치 지정 · 우클릭 또는 Esc 취소", "Left click a map position · right click or Esc to cancel"));
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message);
        }

        internal string DescribeTrainingRank(DevelopmentRosterMember member, GrowthSkill slot)
        {
            if (member.Progression.SkillRank(slot) == 0) return "";
            if (slot == GrowthSkill.Q)
            {
                if (member.HealthTrainingBonus > 0)
                    return $"\nHP +{member.HealthTrainingBonus:0.##}/s · " + Local("게임 감염 면역", "Game infection immunity");
                if (member.EnergyTrainingBonus > 0) return $"\nMP +{member.EnergyTrainingBonus:0.##}/s";
                if (member.MovementTrainingBonus > 0)
                    return Local($"\n이동 +{member.MovementTrainingBonus:0.##}", $"\nMovement +{member.MovementTrainingBonus:0.##}");
                if (member.Logistics != null)
                {
                    int rank = member.Progression.SkillRank(slot);
                    var (reserve, stack) = SupplyTrainingRules.Bonuses(rank);
                    return Local($"\n과적 기준 +{reserve} · 기본 소모품 중첩 +{stack}",
                        $"\nLoad threshold +{reserve} · Basic supply stack +{stack}");
                }
            }
            if (slot == GrowthSkill.W && member.VitalWPreview is { } vital)
            {
                string effect = vital.Shield > 0 ? Local($"쉴드 {vital.Shield}", $"Shield {vital.Shield}") :
                    Local($"HP 총 +{vital.Recovery}", $"HP +{vital.Recovery} total");
                return $"\nMP {vital.Energy} · CD {vital.Cooldown}s · {effect} · {vital.Duration:0.##}s";
            }
            if (slot == GrowthSkill.E && member.VitalMovementPreview is SkillRankData movement)
                return PreviewText(movement) + Local($" · 이동 +{movement.MovementBonus:0.##} · {movement.Duration:0.##}s",
                    $" · Movement +{movement.MovementBonus:0.##} · {movement.Duration:0.##}s");
            if (slot == GrowthSkill.E && member.VitalProtectionPreview is { } protection)
            {
                double speedReduction = (1 - protection.MoveMultiplier) * 100;
                return $"\nMP {protection.Drain:0.##}/s · " +
                    Local($"받는 효과 −{protection.Reduction * 100:0.#}% · 이동 −{speedReduction:0.#}%",
                        $"Incoming loss −{protection.Reduction * 100:0.#}% · Movement −{speedReduction:0.#}%");
            }
            if (slot == GrowthSkill.E && member.FocusPreview is { } focus)
                return $"\nMP {focus.Energy} · CD {focus.Cooldown}s · {focus.Duration:0.##}s · " +
                    Local($"사거리 +{focus.RangeBonus}m · 행동 속도 +{focus.ActionBonus * 100:0.#}%",
                        $"Range +{focus.RangeBonus}m · Action rate +{focus.ActionBonus * 100:0.#}%");
            if (slot == GrowthSkill.R && member.AuraPreview is { } aura)
                return $"\nMP {aura.Energy} · CD {aura.Cooldown}s · {aura.Duration:0.##}s · r {aura.Radius:0.##}m · " +
                    Local($"치명타율 +{aura.CriticalBonus * 100:0.#}%p", $"Critical chance +{aura.CriticalBonus * 100:0.#} pp");
            if (member.SkillPreview(slot) is not SkillRankData preview) return "";
            return PreviewText(preview) + (preview.Delay > 0
                ? Local($" · 도착 {preview.Delay:0.##}s", $" · Arrival {preview.Delay:0.##}s") : "");
        }

        private string SkillMessage(SkillResult result) => result switch
        {
            SkillResult.None => Local("사용 가능", "Ready"),
            SkillResult.Applied => Local("적용됨", "Applied"),
            SkillResult.Locked => Local("훈련 또는 스킬 투자가 필요합니다", "Requires investment"),
            SkillResult.Unsupported => Local("훈련에서 미연결", "Unavailable in training"),
            SkillResult.NoBenefit => Local("현재 HP가 가득 찼습니다", "HP is full"),
            SkillResult.Energy => Local("MP 부족", "Not enough MP"),
            SkillResult.Silenced => UiText.Get("SkillSilenced"),
            SkillResult.Preparing => Local("보급 도착 대기", "Delivery pending"),
            SkillResult.Cooldown => Local("재사용 대기", "Recharging"),
            _ => Local("현재 사용할 수 없습니다", "Unavailable now")
        };
    }
}
