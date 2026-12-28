using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace TaskForce.Rts
{
    internal static class UiText
    {
        internal const string LanguagePreference = "taskforce.ui-language";
        internal const string EnglishCode = "en";
        internal const string KoreanCode = "ko";
        private static string preferredLanguage;
        private static Font koreanFont;
        private static bool checkedFont;
        private static GUIStyle markerStyle;

        private static readonly Dictionary<string, (string English, string Korean)> Catalog = new()
        {
            ["FormationTitle"] = ("Squad formation", "분대 편성"),
            ["TrainingMap"] = ("Training map   |   Capacity {0}", "훈련 맵   |   최대 {0}명"),
            ["TeamName"] = ("Team name", "팀 이름"),
            ["AddRole"] = ("Add {0} ({1} max)", "{0} 추가 (최대 {1}명)"),
            ["DefaultSquad"] = ("Use default squad", "기본 분대 사용"),
            ["StartCombat"] = ("Start combat", "전투 시작"),
            ["ReadyDeploy"] = ("Ready to deploy.", "출격 준비 완료"),
            ["RosterMember"] = ("{0}. {1}   |   {2}", "{0}. {1}   |   {2}"),
            ["TeamLeader"] = ("Team leader", "팀장"),
            ["MakeLeader"] = ("Make leader", "팀장 지정"),
            ["Remove"] = ("Remove", "제거"),
            ["UnknownRole"] = ("Unknown role.", "알 수 없는 병과입니다."),
            ["MapFull"] = ("Map capacity reached.", "맵 최대 인원에 도달했습니다."),
            ["RoleLimit"] = ("Role limit reached.", "병과 최대 인원에 도달했습니다."),
            ["EnterTeamName"] = ("Enter a team name.", "팀 이름을 입력하세요."),
            ["TeamNameLength"] = ("Use up to {0} characters with no control characters.", "제어 문자 없이 {0}자까지 입력하세요."),
            ["AddMember"] = ("Add at least one member.", "대원을 한 명 이상 추가하세요."),
            ["ChooseLeader"] = ("Choose one leader from the roster.", "명단에서 팀장을 한 명 지정하세요."),
            ["Rifleman"] = ("Rifleman", "소총수"),
            ["Medic"] = ("Medic", "의무병"),
            ["Officer"] = ("Officer", "장교"),
            ["Enlisted"] = ("Enlisted", "병사"),
            ["Unspecified"] = ("Unspecified", "미지정"),
            ["Survival"] = ("Survival", "생존"),
            ["Controls"] = ("Arrows Pan   Wheel Tilt   + / - Zoom\nLeft click / Drag  Select     Shift  Toggle\nRMB Move   A Attack   S Stop   H Hold", "방향키 이동   휠 각도   + / - 확대·축소\n좌클릭 / 드래그 선택   Shift 선택 전환\n우클릭 이동   A 공격   S 정지   H 대기"),
            ["ResetCamera"] = ("RESET CAMERA", "카메라 초기화"),
            ["PlaceFlare"] = ("Place test flare", "시험 조명탄"),
            ["MapAutoFloor"] = ("Auto floor {0}", "자동 · {0}층"),
            ["MapFloor"] = ("View floor {0}", "표시 · {0}층"),
            ["MapAimPlacement"] = ("Click to place", "지면 클릭"),
            ["MapTestPlacement"] = ("Test placement", "시험 설치"),
            ["MapMarkerPlaced"] = ("Test marker placed", "시험 표식 설치"),
            ["MapOutside"] = ("Outside Map01", "맵 경계 밖"),
            ["MapOccupied"] = ("Placement overlaps", "설치 위치 중복"),
            ["MapForbidden"] = ("Terrain forbids placement", "설치 금지 지형"),
            ["MapUnsupported"] = ("No valid floor surface", "유효한 층 바닥 없음"),
            ["AimFlare"] = ("Click ground to place test flare", "지면 클릭으로 배치"),
            ["WaveDemo"] = ("Start wave demo", "웨이브 데모 시작"),
            ["ExtractionDemo"] = ("Start extraction demo", "탈출 데모 시작"),
            ["SurvivalPreset"] = ("Start 50-minute survival", "50분 생존 시작"),
            ["TakeSupply"] = ("Take nearby supply", "근처 보급품 획득"),
            ["UseTreatment"] = ("Use treatment", "치료제 사용"),
            ["UseCure"] = ("Use infection cure", "감염치료제 사용"),
            ["WaveUnavailable"] = ("Wave demo settings are unavailable.", "웨이브 설정을 확인하세요."),
            ["WaveShortage"] = (" ({0}/{1} spawned)", " ({0}/{1} 등장)"),
            ["Wave"] = ("Wave {0} | Next {1}s | Left {2}{3}", "웨이브 {0} | 다음 {1}초 | 적 {2}{3}"),
            ["SurviveUntil"] = ("Survive | Final wave in {0}", "생존 | 최종 웨이브까지 {0}"),
            ["FinalInSeconds"] = ("Final wave in {0}s", "최종 웨이브까지 {0}초"),
            ["FinalWave"] = ("Final wave {0} | Left {1}", "최종 웨이브 {0} | 적 {1}"),
            ["Board"] = ("Board rescue boat | {0}/{1}", "구조선 탑승 | {0}/{1}"),
            ["ExtractionComplete"] = ("Extraction complete", "탈출 완료"),
            ["MissingRescue"] = ("Setup error: no valid rescue point", "설정 오류: 유효한 구조선 위치 없음"),
            ["Ready"] = ("Ready", "준비"),
            ["PlanTitle"] = ("Growth plan · {0}", "성장 계획 · {0}"),
            ["PlanOpen"] = ("Auto plan", "자동 성장"),
            ["PlanLiveHint"] = ("Choose cells, then apply the plan. The auto toggle also applies edits.", "칸을 고른 뒤 계획을 적용하세요. 자동 투자 전환 시에도 적용됩니다."),
            ["PlanApply"] = ("Apply plan", "계획 적용"),
            ["PlanUltimateGates"] = ("Ultimate ranks require levels 6 / 11 / 16 / 20.", "궁극기 단계는 레벨 6 / 11 / 16 / 20에 열립니다."),
            ["PlanClose"] = ("Close", "닫기"),
            ["PlanOn"] = ("Auto: ON", "자동 투자: 켬"),
            ["PlanOff"] = ("Auto: OFF", "자동 투자: 끔"),
            ["PlanTemplateLoad"] = ("Load class template", "병과 템플릿 불러오기"),
            ["PlanTemplateSave"] = ("Save class template", "병과 템플릿 저장"),
            ["PlanTemplateLoaded"] = ("Class template applied to this member.", "이 대원에게 병과 템플릿을 적용했습니다."),
            ["PlanTemplateSaved"] = ("Class template saved locally.", "병과 템플릿을 저장했습니다."),
            ["PlanSavedDataUnavailable"] = ("Saved data is missing or incompatible.", "저장 데이터가 없거나 호환되지 않습니다."),
            ["PlanHint"] = ("Click an AP or SP cell to cycle choices. — skips that level.", "AP/SP 칸을 눌러 선택을 바꿉니다. —는 해당 레벨을 건너뜁니다."),
            ["PlanPendingSkills"] = ("SP ranks only. Skill actions are pending.", "SP는 단계만 기록됩니다. 스킬 사용은 준비 중입니다."),
            ["PlanHold"] = ("{0} on hold at Lv {1}: {2}", "{0} 레벨 {1} 보류: {2}"),
            ["PlanInactive"] = ("unit or match inactive", "대원 또는 경기 비활성"),
            ["PlanInvalidTarget"] = ("invalid choice", "유효하지 않은 항목"),
            ["PlanStaleRank"] = ("rank changed", "단계가 변경됨"),
            ["PlanMaximumRank"] = ("maximum rank", "최대 단계 도달"),
            ["PlanInsufficientPoints"] = ("no points available", "포인트 부족"),
            ["PlanLevelLocked"] = ("level requirement unmet", "레벨 조건 미충족"),
            ["PlanHealth"] = ("Health", "체력"),
            ["PlanEnergy"] = ("Energy", "에너지"),
            ["PlanMobility"] = ("Mobility", "기동력"),
            ["PlanDefense"] = ("Defense", "일반방어"),
            ["PlanAccuracy"] = ("Accuracy", "명중"),
            ["PlanCriticalChance"] = ("Crit chance", "치명타 확률"),
            ["PlanCriticalDamage"] = ("Crit damage", "치명타 피해"),
            ["PlanMastery"] = ("Mastery", "숙련도"),
            ["PlanTraining"] = ("Training", "군사훈련"),
            ["PlanShort"] = ("Plan", "계획"),
            ["PlanSaveSquad"] = ("Save squad preset", "공격대 프리셋 저장"),
            ["PlanLoadSquad"] = ("Load squad preset", "공격대 프리셋 불러오기"),
            ["PlanSquadSaved"] = ("Squad preset saved.", "공격대 프리셋을 저장했습니다."),
            ["PlanSquadLoaded"] = ("Squad preset loaded.", "공격대 프리셋을 불러왔습니다."),
            ["Growth"] = ("Growth", "성장"),
            ["HideGrowth"] = ("Hide growth", "성장 닫기"),
            ["GrowthPoints"] = ("{0}   AP {1}   SP {2}", "{0}   AP {1}   SP {2}"),
            ["GrowthTrack"] = ("{0}  {1}/4  ·  {2}", "{0}  {1}/4  ·  {2}"),
            ["GrowthInvest"] = ("Invest", "투자"),
            ["GrowthMax"] = ("Max rank", "최고 단계"),
            ["GrowthNextRank"] = ("Next rank {0}", "다음 {0}단계"),
            ["GrowthSkillLevel"] = ("Next rank {0}, level {1} required", "다음 {0}단계, 레벨 {1} 필요"),
            ["GrowthSkillNote"] = ("Skill ranks are recorded. Skill actions are pending.", "투자 단계가 기록됩니다. 스킬 사용은 준비 중입니다."),
            ["GrowthDataNote"] = ("* Mastery effect is pending.", "* 숙련도 효과는 준비 중입니다."),
            ["InjuryCritical"] = ("Critical injury", "중상"),
            ["InjuryInfection"] = ("Infection", "하급 감염"),
            ["InjuryAdvancedInfection"] = ("Advanced infection", "상급 감염"),
            ["InjuryBleeding"] = ("Bleeding", "하급 출혈"),
            ["InjuryAdvancedBleeding"] = ("Severe bleeding", "상급 출혈"),
            ["InjuryArmFracture"] = ("Arm fracture", "팔 골절"),
            ["InjuryLegFracture"] = ("Leg fracture", "다리 골절"),
            ["InjuryConcussion"] = ("Concussion", "뇌진탕"),
            ["InjuryMinor"] = ("Minor injury", "경상"),
            ["InjuryTimer"] = ("{0}  {1}s", "{0}  {1}초"),
            ["InjuryCriticalTimer"] = ("Critical injury · {0}s to death", "중상 · 사망까지 {0}초"),
            ["InjuryTreating"] = ("Using treatment…", "치료 중…"),
            ["InjuryActionBlocked"] = ("Unit is critically injured", "중상으로 행동할 수 없습니다."),
            ["ItemTreatment"] = ("Treatment", "치료제"),
            ["ItemCure"] = ("Infection cure", "감염치료제"),
            ["ItemMagazine"] = ("Reserve", "예비 탄창"),
            ["ItemRifle"] = ("Rifle", "소총"),
            ["ItemPrecision"] = ("Precision", "정밀 장비"),
            ["ItemSupport"] = ("Support", "지원 장비"),
            ["ItemCloseRange"] = ("Close-range", "근접 장비"),
            ["ItemArmorBasic"] = ("Basic armor", "기본 방어구"),
            ["ItemArmorLight"] = ("Light armor", "경량 방어구"),
            ["ItemArmorReinforced"] = ("Reinforced", "강화 방어구"),
            ["ItemArmorSpecial"] = ("Special armor", "특수 방어구"),
            ["ItemArmorSpecialSuit"] = ("Special suit", "특수 강화복"),
            ["InventoryTitle"] = ("Inventory", "인벤토리"),
            ["InventoryEmpty"] = ("Empty", "빈칸"),
            ["InventoryOther"] = ("Other item", "기타 아이템"),
            ["InventoryStack"] = ("{0} ×{1}", "{0} ×{1}"),
            ["InventoryLoaded"] = ("{0} · {1}/{2}", "{0} · 장전 {1}/{2}"),
            ["InventoryArmor"] = ("{0} · Lv{1}", "{0} · Lv{1}"),
            ["ItemEnergy"] = ("Energy recovery", "에너지 회복제"),
            ["ItemHealthUp"] = ("Health boost", "체력 강화제"),
            ["ItemMobilityUp"] = ("Mobility boost", "기동 촉진제"),
            ["ItemGuardUp"] = ("Defense boost", "방호 강화제"),
            ["ItemStamina"] = ("Stamina recovery", "스태미나 회복제"),
            ["ItemFlare"] = ("Flare", "조명탄"),
            ["ItemFlareTool"] = ("Flare tool", "조명총"),
            ["ItemFuel"] = ("Fuel", "연료"),
            ["PartSight"] = ("Sight", "조준경"),
            ["PartScope"] = ("Scope", "배율 스코프"),
            ["PartAdvanced"] = ("Advanced sight", "고급 조준 장치"),
            ["PartGrip"] = ("Grip", "손잡이"),
            ["PartMagazine"] = ("Extended capacity", "확장 탄창"),
            ["PartFrame"] = ("Light frame", "경량 프레임"),
            ["ItemBackpack"] = ("Tactical backpack", "전술 배낭"),
            ["ItemMedical"] = ("Medical kit", "응급 의료 키트"),
            ["ItemEnergyPack"] = ("Energy pack", "에너지 팩"),
            ["ItemComms"] = ("Tactical comms", "전술 통신 장비"),
            ["ItemVitalModule"] = ("Vital module", "강화 장비 모듈"),
            ["ItemRifleLight"] = ("Light rifle", "경량소총"),
            ["InventoryItemApplied"] = ("Item applied", "아이템 사용 완료"),
            ["InventoryUsing"] = ("Using item · Esc to cancel", "아이템 사용 중 · Esc 취소"),
            ["Skills"] = ("Skills", "스킬"),
            ["SkillAux"] = ("B · Training", "B · 군사훈련"),
            ["SkillMain"] = ("B · Class", "B · 병과"),
            ["SkillSelfAid"] = ("Self first aid", "자가 응급치료"),
            ["SkillResurrection"] = ("Revive", "소생"),
            ["SkillAimSupport"] = ("Click an ally or press again for self", "아군 클릭 · 다시 누르면 자기 대상"),
            ["CorpseMarker"] = ("† Fallen ally", "† 쓰러진 아군"),
            ["SkillNoLoot"] = ("No compatible item or space", "회수 가능한 물품 또는 빈칸 없음"),
            ["SupplyApproaching"] = ("Moving to pick up supplies", "물품 습득을 위해 이동 중"),
            ["SupplyUnreachable"] = ("No route to the supplies", "물품까지 유효한 경로 없음"),
            ["SupplyCancelled"] = ("Pickup cancelled", "습득 취소"),
            ["Scout"] = ("Scout", "정찰병"),
            ["RadioOperator"] = ("Radio Operator", "통신병"),
            ["SkillGroupAid"] = ("Group first aid", "집단 응급처치"),
            ["SkillSuppression"] = ("Suppressing fire", "제압 사격술"),
            ["SkillAmmoManagement"] = ("Ammo management", "탄약 관리"),
            ["TraitsShort"] = ("Traits", "특성"),
            ["TraitsTitle"] = ("{0} traits", "{0} 특성"),
            ["TraitBalance"] = ("Unlock XP {0} · Equipped {1}/2", "해금 XP {0} · 장착 {1}/2"),
            ["TraitUnlock"] = ("Unlock · {0} XP", "{0} XP로 해금"),
            ["TraitUnlocked"] = ("Unlocked", "해금됨"),
            ["TraitEquip"] = ("Equip", "장착"),
            ["TraitUnequip"] = ("Unequip", "해제"),
            ["TraitLastStand"] = ("Last stand", "구사일생"),
            ["TraitEscape"] = ("Escape", "위기탈출"),
            ["TraitQuickHands"] = ("Quick hands", "재빠른 손"),
            ["TraitEnergyCycle"] = ("Energy cycle", "에너지 순환"),
            ["TraitSurvivalInstinct"] = ("Survival instinct", "생존 본능"),
            ["TraitResourceRecovery"] = ("Resource recovery", "자원 회수"),
            ["TraitLastStandInfo"] = ("Survive lethal damage at 1 HP", "치명 피해 때 HP 1로 생존"),
            ["TraitEscapeInfo"] = ("Restore stamina at 20% HP", "HP 20% 이하에서 스태미나 회복"),
            ["TraitQuickHandsInfo"] = ("Instant reload · 60s", "즉시 재장전 · 60초"),
            ["TraitEnergyCycleInfo"] = ("Next skill costs half MP · 60s", "다음 스킬 MP 절반 · 60초"),
            ["TraitSurvivalInstinctInfo"] = ("Block one condition · 90s", "상태이상 1회 방지 · 90초"),
            ["TraitResourceRecoveryInfo"] = ("New ammo box contains +2", "새 탄창박스에 탄창 +2"),
            ["TraitHellClear"] = ("Role Hell clear", "해당 병과 Hell 클리어"),
            ["TraitPending"] = ("Pending", "연동 예정"),
            ["TraitCombatInstinct"] = ("Combat instinct", "전투 본능"),
            ["TraitCombatInstinctInfo"] = ("Defeat: +1% attack, up to 50%", "처치마다 공격력 +1%, 최대 50%"),
            ["TraitHealingCharges"] = ("Reserve treatment", "치료 충전"),
            ["TraitHealingChargesInfo"] = ("Healing skills have two charges", "치료 스킬 최대 2충전"),
            ["TraitBandolier"] = ("Bandolier", "탄띠 장착"),
            ["TraitBandolierInfo"] = ("Reserve limit +5, magazine +50", "과적 기준 +5, 탄창당 +50"),
            ["TraitRiotStun"] = ("Stun hit", "스턴건"),
            ["TraitRiotStunInfo"] = ("Hit: stun enemies for 0.5s", "적 명중 시 0.5초 스턴"),
            ["TraitJavelinEfficiency"] = ("Skill efficiency", "스킬 효율"),
            ["TraitJavelinEfficiencyInfo"] = ("Skill MP −20, cooldown −10s", "스킬 MP −20, 쿨타임 −10초"),
            ["TraitEfficientRadar"] = ("Efficient radar", "레이더 효율"),
            ["TraitEfficientRadarInfo"] = ("Item radar uses half MP", "아이템 레이더 MP 소모 반감"),
            ["TraitFocusRecharge"] = ("Focus recharge", "집중사격 충전"),
            ["TraitFocusRechargeInfo"] = ("Focused shot defeat: next charge −{0}s", "집중사격 처치 시 다음 충전 −{0}초"),
            ["TraitEngineerRebuild"] = ("Rapid rebuilding", "신속 재설치"),
            ["TraitEngineerRebuildInfo"] = ("Destroyed structure: remaining cooldown halved", "설치물 파괴 시 남은 쿨타임 절반"),
            ["TraitRadioSupportEnergy"] = ("Support energy", "지원 에너지"),
            ["TraitRadioSupportEnergyInfo"] = ("Support skills restore {0} MP to allies", "지원 스킬 시 아군 MP {0} 회복"),
            ["TraitUsed"] = ("{0} used", "{0} 사용 완료"),
            ["TraitCooldown"] = ("{0} {1}s", "{0} {1}초"),
            ["LeaderAuraProvides"] = ("Providing leader aura", "대장 오라 제공 중"),
            ["LeaderAuraStatus"] = ("Leader aura ({0})", "대장 오라 ({0})"),
            ["Javelin"] = ("Javelin", "재블린"),
            ["MagazineCounts"] = ("Loaded {0}/{1} · Spare {2}", "장전 {0}/{1} · 예비 {2}"),
            ["MagazineReloading"] = ("Reloading {0:0.0}s", "재장전 {0:0.0}초"),
            ["MagazineRepairing"] = ("Clearing malfunction {0:0.0}s", "고장 해제 {0:0.0}초"),
            ["MagazineMalfunction"] = ("Malfunction", "고장"),
            ["MagazineClear"] = ("X  Clear malfunction", "X  고장 해제"),
            ["MagazineReload"] = ("R  Reload", "R  재장전"),
            ["SkillReloadReduction"] = ("Reload time −{0}%", "재장전 시간 −{0}%"),
            ["SkillFirepower"] = ("Firepower", "화력 강화"),
            ["SkillFirepowerRemaining"] = ("Firepower {0}s", "화력 강화 {0}초"),
            ["SkillRiotTraining"] = ("Riot training", "진압훈련"),
            ["ReconRadarMarker"] = ("Radar {0}s", "레이더 {0}초"),
            ["SkillBarricade"] = ("Build barricade", "바리케이드 설치"),
            ["SkillInstallationRepair"] = ("Repair structure", "설치물 수리"),
            ["InstallationBarricade"] = ("Barricade", "바리케이드"),
            ["InstallationLight"] = ("Field light", "조명기구"),
            ["InstallationGenerator"] = ("Generator", "발전기"),
            ["InventoryInstalling"] = ("Installing…", "설치 중…"),
            ["Engineer"] = ("Engineer", "공병"),
            ["InstallationStatus"] = ("{0} · {1}\nHP {2}/{3} · MP {4}/{5}", "{0} · {1}\nHP {2}/{3} · MP {4}/{5}"),
            ["InstallationLightOn"] = ("Turn light on", "조명 켜기"),
            ["InstallationLightOff"] = ("Turn light off", "조명 끄기"),
            ["InstallationCharge"] = ("Charge unit", "대원 충전"),
            ["InstallationRecover"] = ("Recover / dismantle", "회수 / 해체"),
            ["InstallationRecovering"] = ("Recovering…", "회수 중…"),
            ["InstallationRepairing"] = ("Repairing…", "수리 중…"),
            ["InstallationCharging"] = ("Charging…", "충전 중…"),
            ["InstallationCancel"] = ("Cancel action", "작업 취소"),
            ["InstallationRotate"] = ("R  Rotate placement", "R  설치 방향 회전"),
            ["SkillReconRadar"] = ("Place search radar", "탐색 레이더 설치"),
            ["SkillReconLeap"] = ("Leap", "도약"),
            ["SkillReconStealth"] = ("Stealth", "은신"),
            ["SkillReconStealthOn"] = ("Concealed", "은신 중"),
            ["SkillReconStealthOff"] = ("Off", "꺼짐"),
            ["SkillReconStealthRecovering"] = ("Re-concealing", "재은신 대기"),
            ["SkillReconStealthDetected"] = ("Detected", "탐지됨"),
            ["SkillTrainingBinoculars"] = ("Binoculars", "쌍안경"),
            ["MachineGunner"] = ("Machine Gunner", "기관총병"),
            ["Sniper"] = ("Sniper", "스나이퍼"),
            ["RiotControl"] = ("Riot Control", "진압병"),
            ["SkillRadioNetwork"] = ("Radio network", "통신망 구축"),
            ["SkillTrainingFlare"] = ("Flare", "조명탄"),
            ["SkillNetworkRemaining"] = ("Radio {0}s", "통신망 {0}초"),
            ["SkillMarksmanship"] = ("Marksmanship training", "사격술 훈련"),
            ["SkillSniperTraining"] = ("Sniper training", "저격훈련"),
            ["TrainingTooltip"] = ("{0} Lv {1}\nAccuracy +{2:0} pp · Critical +{3:0} pp · Critical damage +{4:0} pp",
                "{0} Lv {1}\n명중 +{2:0}%p · 치명타율 +{3:0}%p · 치명타 피해 +{4:0}%p"),
            ["WorldDay"] = ("Day", "낮"),
            ["WorldNight"] = ("Night", "밤"),
            ["WorldPermanentNight"] = ("Permanent night", "영구 야간"),
            ["WorldClock"] = ("{0} {1:00}:{2:00} · {3:00}:{4:00} to {5}", "{0} {1:00}:{2:00} · {5}까지 {3:00}:{4:00}"),
            ["WorldClockPermanent"] = ("{0} {1:00}:{2:00}", "{0} {1:00}:{2:00}"),
            ["CombatStatsDay"] = ("Hit {0:0.##%} · Crit {1:0.##%} · Crit damage {2:0.##%}",
                "명중 {0:0.##%} · 치명타율 {1:0.##%} · 치명타 피해 {2:0.##%}"),
            ["CombatStatsNight"] = ("Night · Hit {0:0.##%} · Crit {1:0.##%} · Crit damage {2:0.##%}",
                "야간 · 명중 {0:0.##%} · 치명타율 {1:0.##%} · 치명타 피해 {2:0.##%}"),
            ["SkillStimulant"] = ("Stimulant", "각성제"),
            ["SkillMedicAid"] = ("First aid", "응급치료"),
            ["SkillMedicInfection"] = ("Infection aid", "감염치료"),
            ["SkillMedicStimulant"] = ("Stimulant aid", "각성제 투약"),
            ["SkillItemRadar"] = ("Item radar", "아이템 레이더"),
            ["SkillRadarOn"] = ("ON", "켜짐"),
            ["SkillRadarOff"] = ("OFF", "꺼짐"),
            ["SkillRadarRate"] = ("{0} MP/s", "초당 {0} MP"),
            ["SkillPassive"] = ("Passive", "패시브"),
            ["RadarItemMarker"] = ("Radar item", "레이더 탐지 물자"),
            ["SkillStatus"] = ("{0} · {1} queued · {2}", "{0} · 예약 {1} · {2}"),
            ["SkillSlot"] = ("{0} {1}\n{2} MP · {3}/{4} · {5:0}s", "{0} {1}\n{2} MP · {3}/{4} · {5:0}초"),
            ["SkillAim"] = ("Select a target · Esc cancels", "대상 선택 · Esc 취소"),
            ["SkillNone"] = ("Ready", "사용 가능"),
            ["SkillQueued"] = ("Queued", "예약됨"),
            ["SkillMoving"] = ("Moving into position", "이동 중"),
            ["SkillPreparing"] = ("Preparing", "시전 준비"),
            ["SkillActive"] = ("In progress", "발동 중"),
            ["SkillApplied"] = ("Applied", "완료"),
            ["SkillCancelled"] = ("Cancelled", "취소됨"),
            ["SkillUnsupported"] = ("Unavailable", "미구현"),
            ["SkillLocked"] = ("Training required", "해금 필요"),
            ["SkillBlocked"] = ("Cannot act", "행동 불가"),
            ["SkillEnergy"] = ("Not enough MP", "MP 부족"),
            ["SkillCooldown"] = ("Recharging", "쿨타임"),
            ["SkillInvalidTarget"] = ("Invalid target", "유효하지 않은 대상"),
            ["SkillNoPath"] = ("No route", "경로 없음"),
            ["SkillNoBenefit"] = ("No treatment needed", "치료 필요 없음"),
            ["SkillLastFailure"] = ("Last failure · {0}", "최근 실패 · {0}"),
            ["InventoryItemUnavailable"] = ("Item unavailable here", "지금 사용할 수 없습니다"),
            ["InventoryShieldActive"] = ("Temporary shield active", "임시 쉴드 발동"),
            ["InventoryAimItem"] = ("Select ground for shared vision · Esc cancels", "공유 시야 지점을 클릭하세요 · Esc 취소"),
            ["InventoryPartDetach"] = ("Remove {0}", "{0} 해제"),
            ["InventoryPrimaryDetail"] = ("Capacity {0} · Parts {1}", "탄창 용량 {0} · 장착 파츠 {1}"),
            ["InventoryArmorActive"] = ("Special armor · Ready", "특수 방어구 · 준비"),
            ["InventoryArmorCooldown"] = ("Special armor · {0}s", "특수 방어구 · {0}초"),
            ["InventoryArmorShield"] = ("Temporary shield {0}", "임시 쉴드 {0}"),
            ["InventoryDropPrimary"] = ("Drop primary", "주무기 내려놓기"),
            ["InventoryDropArmor"] = ("Drop armor", "방어구 내려놓기"),
            ["InventorySlotEmpty"] = ("Inventory slot is empty", "빈 인벤토리 슬롯입니다"),
            ["InventoryPassive"] = ("Equipment action unavailable", "장비 발동을 지원하지 않습니다"),
            ["InventoryEquipmentUnavailable"] = ("Equipment cannot be changed", "장비를 변경할 수 없습니다"),
            ["InventoryEquipmentDropped"] = ("Equipment placed on ground", "장비를 바닥에 내려놓았습니다"),
            ["ItemMagazineBox"] = ("Box", "탄창박스"),
            ["InventoryBoxContents"] = ("{0} {1}/{2}", "{0} {1}/{2}"),
            ["InventorySummary"] = ("Squad supply {0} · Reserve {1}", "분대 물자 {0} · 예비 {1}"),
            ["InventorySummaryOver"] = ("Overload +{0} · Walk {1:0.##} m/s", "과적 +{0} · 이동 {1:0.##} m/s"),
            ["InventoryLow"] = ("Reserve empty", "예비 탄창 없음"),
            ["InventoryChooseSource"] = ("Select one living sender", "보낼 생존 대원 한 명을 선택하세요"),
            ["InventoryCycleRecipient"] = ("Give to {0}", "{0}에게 양도"),
            ["InventoryNoRecipient"] = ("No recipient", "받을 대원 없음"),
            ["InventoryDropStack"] = ("Drop here", "여기에 버리기"),
            ["InventorySort"] = ("Sort supplies", "기타칸 정리"),
            ["InventoryDragHint"] = ("Drag to move · Shift+drag to split", "드래그로 이동 · Shift+드래그로 분할"),
            ["InventoryQuantity"] = ("Quantity", "수량"),
            ["InventoryConfirm"] = ("Apply", "적용"),
            ["InventoryCancel"] = ("Cancel", "취소"),
            ["InventoryMoved"] = ("Items moved", "아이템 이동 완료"),
            ["InventoryTransferTooFar"] = ("Recipient is beyond 9 m", "받을 대원이 9m 밖에 있습니다"),
            ["InventoryTransferUnavailable"] = ("Move unavailable", "아이템을 이동할 수 없습니다"),
            ["InventorySorted"] = ("Supplies sorted", "기타칸을 정리했습니다"),
            ["InventoryBoxEmpty"] = ("The box is empty", "빈 탄창박스입니다"),
            ["InventoryBoxUsed"] = ("Box moved to reserve", "탄창박스를 예비 슬롯에 옮겼습니다"),
            ["InventoryDropped"] = ("Placed on ground", "바닥에 내려놓았습니다"),
            ["CoreShield"] = ("Shield {0:0}/{1:0}", "쉴드 {0:0}/{1:0}"),
            ["GrowthHealth"] = ("Health", "체력"),
            ["GrowthEnergy"] = ("Energy", "에너지"),
            ["GrowthMobility"] = ("Mobility", "기동력"),
            ["GrowthDefense"] = ("Defense", "일반방어"),
            ["GrowthAccuracy"] = ("Accuracy*", "명중*"),
            ["GrowthCriticalChance"] = ("Crit chance*", "치명타 확률*"),
            ["GrowthCriticalDamage"] = ("Crit damage*", "치명타 피해*"),
            ["GrowthMastery"] = ("Mastery*", "숙련도*"),
            ["GrowthTraining"] = ("Training", "군사훈련"),
            ["GrowthVital"] = ("{0:0} max, +{1:0.##}/s", "최대 {0:0}, +{1:0.##}/초"),
            ["GrowthMobilityValue"] = ("{0:0.##} m/s", "{0:0.##} m/s"),
            ["GrowthDefenseValue"] = ("{0:0}, status −{1:0.#}%p", "{0:0}, 상태이상 −{1:0.#}%p"),
            ["GrowthPercent"] = ("{0:P1}", "{0:P1}"),
            ["GrowthScalar"] = ("×{0:0.##}", "×{0:0.##}"),
            ["GrowthChange"] = ("{0} → {1}", "{0} → {1}"),
            ["GrowthCooldown"] = ("−{0:P0} cooldown", "재사용 대기시간 −{0:P0}"),
            ["GrowthSelection"] = ("Select one living unit to invest.", "투자할 생존 대원 한 명을 선택하세요."),
            ["Selected"] = ("Selected {0} / {1}", "선택 {0} / {1}"),
            ["Details"] = ("Details", "상세"),
            ["HideDetails"] = ("Hide details", "상세 닫기"),
            ["CoreHealthSupply"] = ("HP {0}/{1}  MP {2}/{3}  Med {4}/{5}", "체력 {0}/{1}  MP {2}/{3}  치료 {4}/{5}"),
            ["CoreMaxProgression"] = ("{0}  Lv {1} MAX  SP {2}  AP {3}  Extra XP {4}", "{0}  레벨 {1} 최대  SP {2}  AP {3}  추가 XP {4}"),
            ["HealthSupply"] = ("HP {0}/{1}  |  Treatment {2}/{3}", "체력 {0}/{1}  |  치료제 {2}/{3}"),
            ["InfectionSupply"] = ("Infection: {0}  |  Cure {1}", "감염 {0}  |  감염치료제 {1}"),
            ["InfectionActive"] = ("Active", "진행 중"),
            ["InfectionNone"] = ("None", "없음"),
            ["SupplyCollected"] = ("Supply collected", "보급품 획득"),
            ["InfectionCured"] = ("Infection cured", "감염 치료 완료"),
            ["NotInfected"] = ("Member is not infected", "감염 상태가 아닙니다"),
            ["TreatmentUsed"] = ("Treatment used", "치료제 사용 완료"),
            ["EmptyNearby"] = ("Nearby supply crate is empty", "근처 보급 상자가 비었습니다"),
            ["NoCrate"] = ("No supply crate in reach", "범위 내 보급 상자 없음"),
            ["InventoryFull"] = ("General inventory is full", "일반 인벤토리가 가득 찼습니다"),
            ["ItemUnavailable"] = ("Item unavailable in inventory", "인벤토리에 아이템이 없습니다"),
            ["FullHealth"] = ("Health is already full", "체력이 이미 최대입니다"),
            ["SelectOne"] = ("Select one living member first", "살아 있는 대원 한 명을 선택하세요"),
            ["MemberSummary"] = ("{0}  |  Lv {1}", "{0}  |  레벨 {1}"),
            ["Progression"] = ("{0}  Lv {1}  XP {2}/{3}  SP {4}  AP {5}", "{0}  레벨 {1}  경험치 {2}/{3}  SP {4}  AP {5}"),
            ["Sprinting"] = ("Sprinting", "달리는 중"),
            ["SprintReady"] = ("Sprint ready", "달리기 준비"),
            ["Walking"] = ("Walking", "걷기"),
            ["SprintStatus"] = ("{0}   |   Stamina {1}%   |   T Toggle", "{0}   |   기력 {1}%   |   T 전환"),
            ["Prone"] = ("Prone", "포복"),
            ["Standing"] = ("Standing", "서기"),
            ["Stance"] = ("{0}   |   Range {1:0.##}   |   C Toggle", "{0}   |   사거리 {1:0.##}   |   C 전환"),
            ["MoveOrdered"] = ("Move ordered  {0}", "이동 명령  {0}명"),
            ["SelectUnit"] = ("Select a unit first", "대원을 먼저 선택하세요"),
            ["InvalidDestination"] = ("Invalid destination", "이동할 수 없는 위치"),
            ["NoRoute"] = ("No complete route", "이동 경로 없음"),
            ["MoveApplied"] = ("Move applied  {0} / {1}", "이동 적용  {0} / {1}"),
            ["RescueBoat"] = ("Rescue boat", "구조선"),
            ["Boarded"] = ("Boarded", "탑승 완료"),
            ["EmptyCrate"] = ("Empty crate", "빈 상자"),
            ["CureCrate"] = ("Cure crate", "감염치료 상자"),
            ["SupplyCrate"] = ("Supply crate", "보급 상자"),
            ["SwitchLanguage"] = ("Korean", "English"),
            ["KoreanUnavailable"] = ("Korean font unavailable", null),
        };

        internal static event Action Changed;
        internal static bool KoreanAvailable => KoreanFont != null;
        internal static bool IsKorean => PreferredLanguage == KoreanCode && KoreanAvailable;
        internal static string PreferredLanguage => preferredLanguage ??= ReadLanguage();
        internal static Font DisplayFont => IsKorean ? KoreanFont : EnglishFont;
        internal static Font UserInputFont => KoreanFont ?? EnglishFont;
        private static Font EnglishFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        private static Font KoreanFont
        {
            get
            {
                if (checkedFont) return koreanFont;
                checkedFont = true;
                string[] installedFonts = Font.GetOSInstalledFontNames();
                foreach (string family in new[] { "Malgun Gothic", "맑은 고딕", "Gulim" })
                {
                    if (Array.IndexOf(installedFonts, family) < 0) continue;
                    var candidate = Font.CreateDynamicFontFromOSFont(family, 16);
                    if (candidate != null && candidate.HasCharacter('한'))
                    {
                        koreanFont = candidate;
                        break;
                    }
                }
                return koreanFont;
            }
        }

        internal static string ReadLanguage() =>
            PlayerPrefs.GetString(LanguagePreference, EnglishCode) == KoreanCode ? KoreanCode : EnglishCode;

        internal static void SetLanguage(string code)
        {
            string language = code == KoreanCode ? KoreanCode : EnglishCode;
            if (preferredLanguage == language) return;
            preferredLanguage = language;
            PlayerPrefs.SetString(LanguagePreference, language);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        internal static void ToggleLanguage() => SetLanguage(IsKorean ? EnglishCode : KoreanCode);

        internal static string Get(string key, params object[] args) =>
            Format(key, IsKorean, args);

        internal static string English(string key, params object[] args) =>
            Format(key, false, args);

        internal static string Format(string key, bool korean, params object[] args)
        {
            if (!Catalog.TryGetValue(key, out var entry)) return key;
            string template = korean && !string.IsNullOrEmpty(entry.Korean) ? entry.Korean : entry.English;
            return args.Length == 0 ? template : string.Format(CultureInfo.InvariantCulture, template, args);
        }

        internal static string MinutesSeconds(int seconds) =>
            string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", seconds / 60, seconds % 60);

        internal static string Role(string id, string defaultLabel)
        {
            if (!IsKorean) return defaultLabel;
            return id switch
            {
                "rifleman" => Get("Rifleman"),
                "medic" => Get("Medic"),
                "scout" => Get("Scout"),
                "radio-operator" => Get("RadioOperator"),
                ClassSkills.MachineGunner => Get("MachineGunner"),
                ClassSkills.Sniper => Get("Sniper"),
                ClassSkills.Riot => Get("RiotControl"),
                ClassSkills.Engineer => Get("Engineer"),
                "javelin" => Get("Javelin"),
                _ => defaultLabel
            };
        }

        internal static string LanguageButtonLabel => KoreanAvailable ? Get("SwitchLanguage") : Get("KoreanUnavailable");

        internal static void DrawMarker(Rect rect, string key, params object[] args)
        {
            markerStyle ??= new GUIStyle(GUI.skin.label);
            markerStyle.font = IsKorean ? KoreanFont : GUI.skin.label.font;
            GUI.Label(rect, Get(key, args), markerStyle);
        }
    }
}
