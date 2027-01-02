using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class Map01Probe : MonoBehaviour
    {
        [SerializeField] private Map01Layout layout;

        private static bool CoreSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01A") >= 0;
        private static bool LayerSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfMap01Floors") >= 0;
        private static bool GrowthSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01B") >= 0;
        private static bool PresetSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore01C") >= 0;
        private static bool DamageSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore02A") >= 0;
        private static bool InjurySmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore02B") >= 0;
        private static bool InventorySmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03A") >= 0;
        private static bool LogisticsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03B") >= 0;
        private static bool FarmSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03C") >= 0;
        private static bool EquipmentSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore03D") >= 0;
        private static bool SkillSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04A") >= 0;
        private static bool MedicBalanceSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore09B") >= 0;
        private static bool ClassSkillSmokeRequested => MedicBalanceSmokeRequested ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04B") >= 0;
        private static bool RevivalSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04C") >= 0;
        private static bool MovementPickupSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04D") >= 0;
        private static bool SupportSkillsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04E") >= 0;
        private static bool ClassBalanceSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore09A") >= 0;
        private static bool CombatPassivesSmokeRequested => ClassBalanceSmokeRequested || Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04F") >= 0;
        private static bool ReconBalanceSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore09C") >= 0;
        private static bool ReconFloorsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore09CFloors") >= 0;
        private static bool ReconSmokeRequested => ReconBalanceSmokeRequested || ReconFloorsSmokeRequested ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04G") >= 0;
        private static bool EngineerBalanceSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore09D") >= 0;
        private static bool InstallationSmokeRequested => EngineerBalanceSmokeRequested ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04H") >= 0;
        private static bool MagazineSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04I") >= 0;
        private static bool LeaderAuraSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04J") >= 0;
        private static bool TraitSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04K") >= 0;
        private static bool SharedSkillSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04L") >= 0;
        private static bool RoleTraitsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04M") >= 0;
        private static bool CombatBalanceSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore04N") >= 0;
        private static bool WorldTimeSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore05A") >= 0;
        private static bool WeatherSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore05B") >= 0;
        private static bool RegionalWeatherSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore05C") >= 0;
        private static bool MonsterCatalogSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore06A") >= 0;
        private static bool SurvivalWavesSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore06B") >= 0;
        private static bool WeatherRadioSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore05D") >= 0;
        private static bool StatisticsSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore07C") >= 0;
        private static bool SettlementSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore07B") >= 0;
        private static bool EvacuationSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore07A") >= 0;
        private static bool RoamingSmokeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-tfCore06C") >= 0;
        internal static bool Requested => InjurySmokeRequested || DamageSmokeRequested || GrowthSmokeRequested || LayerSmokeRequested || CoreSmokeRequested ||
            Array.IndexOf(Environment.GetCommandLineArgs(), "-tfMap01Measure") >= 0;

        private void Start()
        {
#if TF_INTERNAL_QA
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa62BClockCapture") >= 0)
            {
                StartCoroutine(CaptureQa62BClock());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa60HGameSmoke") >= 0)
            {
                StartCoroutine(VerifyQa60H());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa57EUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa57E());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa56EUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa56E());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa55EUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa55E());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa53FUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa53F());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa52EUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa52E());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa51GUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa51G());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa50FUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa49GRecovery(includePresentation: true));
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa49GRecoverySmoke") >= 0)
            {
                StartCoroutine(VerifyQa49GRecovery());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa45HSmoke") >= 0)
            {
                StartCoroutine(VerifyQa45H());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa44GSmoke") >= 0)
            {
                StartCoroutine(VerifyQa44G());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa43FUiSmoke") >= 0)
            {
                StartCoroutine(VerifyQa43FFormation());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa43ASmoke") >= 0)
            {
                StartCoroutine(VerifyQa43ASandbox());
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa41ASmoke") >= 0)
            {
                StartCoroutine(VerifyQaSupplyPackage("41A"));
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa39ASmoke") >= 0)
            {
                StartCoroutine(VerifyQaSupplyPackage("39A"));
                return;
            }
            if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-tfQa37ASmoke") >= 0)
            {
                StartCoroutine(VerifyQaSupplyPackage("37A"));
                return;
            }
#endif
            if ((!Requested && !RosterAllocationsRequested && !CrowdPerformanceRequested && !CameraSceneSmokeRequested && !GraphicsSmokeRequested && !AppearanceSmokeRequested && !PerformanceRequested && !ContextHelpSmokeRequested && !ShortcutsSmokeRequested && !PlacementToolsSmokeRequested && !AccountSmokeRequested && !MissionDialogueSmokeRequested && !OperationReturnSmokeRequested && !SupplySupportSmokeRequested && !EnvironmentKitSmokeRequested && !EncyclopediaSmokeRequested && !PassageSmokeRequested && !InstallationResumeSmokeRequested && !ReadinessSmokeRequested && !AlertsSmokeRequested && !DisplayOptionsSmokeRequested && !SideObjectivesSmokeRequested && !AutoMedicineSmokeRequested && !GrowthPresetSmokeRequested && !RosterSmokeRequested && !DifficultySmokeRequested && !PresetSmokeRequested && !InventorySmokeRequested && !LogisticsSmokeRequested && !FarmSmokeRequested && !EquipmentSmokeRequested && !SkillSmokeRequested && !ClassSkillSmokeRequested && !RevivalSmokeRequested && !MovementPickupSmokeRequested && !SupportSkillsSmokeRequested && !CombatPassivesSmokeRequested && !ReconSmokeRequested && !InstallationSmokeRequested && !MagazineSmokeRequested && !LeaderAuraSmokeRequested && !TraitSmokeRequested && !SharedSkillSmokeRequested && !RoleTraitsSmokeRequested && !CombatBalanceSmokeRequested && !WorldTimeSmokeRequested && !WeatherSmokeRequested && !RegionalWeatherSmokeRequested && !MonsterCatalogSmokeRequested && !SurvivalWavesSmokeRequested && !WeatherRadioSmokeRequested && !RoamingSmokeRequested && !EvacuationSmokeRequested && !SettlementSmokeRequested && !StatisticsSmokeRequested && !CheckpointSmokeRequested && !SquadCheckpointSmokeRequested && !WorldCheckpointSmokeRequested && !ResumeSmokeRequested && !SaveSmokeRequested) || Application.isEditor) return;
            Application.runInBackground = true;
            if (RosterAllocationsRequested)
            {
                StartCoroutine(RunRosterAllocations());
                return;
            }
            if (CrowdPerformanceRequested)
            {
                StartCoroutine(RunCrowdPerformance());
                return;
            }
            if (CameraSceneSmokeRequested)
            {
                StartCoroutine(VerifyCameraScenePlayer());
                return;
            }
            if (GraphicsSmokeRequested)
            {
                StartCoroutine(VerifyGraphicsPlayer());
                return;
            }
            if (AppearanceSmokeRequested)
            {
                if (!appearanceNativeRunning)
                {
                    appearanceNativeRunning = true;
                    DontDestroyOnLoad(new GameObject("Appearance verification").AddComponent<AppearanceProbeRunner>().gameObject);
                }
                return;
            }
            if (PerformanceRequested)
            {
                StartCoroutine(RunPerformancePlayer());
                return;
            }
            if (ContextHelpSmokeRequested)
            {
                StartCoroutine(VerifyContextHelpPlayer());
                return;
            }
            if (ShortcutsSmokeRequested)
            {
                StartCoroutine(VerifyShortcutPlayer());
                return;
            }
            if (PlacementToolsSmokeRequested)
            {
                StartCoroutine(VerifyPlacementToolsPlayer());
                return;
            }
            if (AccountSmokeRequested)
            {
                StartCoroutine(VerifyAccountPlayer());
                return;
            }
            if (MissionDialogueSmokeRequested)
            {
                StartCoroutine(VerifyMissionDialoguePlayer());
                return;
            }
            if (OperationReturnSmokeRequested)
            {
                StartCoroutine(operationReturnHistory.HasValue ? VerifyOperationReturnHistory() : VerifyOperationReturnPlayer());
                return;
            }
            if (SupplySupportSmokeRequested)
            {
                StartCoroutine(VerifySupplySupportPlayer());
                return;
            }
            if (EnvironmentKitSmokeRequested)
            {
                StartCoroutine(VerifyEnvironmentKitPlayer());
                return;
            }
            if (EncyclopediaSmokeRequested)
            {
                StartCoroutine(VerifyEncyclopediaPlayer());
                return;
            }
            if (PassageSmokeRequested)
            {
                StartCoroutine(VerifyPassagePlayer());
                return;
            }
            if (InstallationResumeSmokeRequested)
            {
                StartCoroutine(VerifyInstallationResumePlayer());
                return;
            }
            if (ReadinessSmokeRequested)
            {
                StartCoroutine(VerifyReadinessPlayer());
                return;
            }
            if (AlertsSmokeRequested)
            {
                StartCoroutine(VerifyAlertsPlayer());
                return;
            }
            if (DisplayOptionsSmokeRequested)
            {
                StartCoroutine(VerifyDisplayOptionsPlayer());
                return;
            }
            if (SideObjectivesSmokeRequested)
            {
                StartCoroutine(VerifySideObjectivesPlayer());
                return;
            }
            if (AutoMedicineSmokeRequested)
            {
                StartCoroutine(VerifyAutoMedicinePlayer());
                return;
            }
            if (GrowthPresetSmokeRequested)
            {
                StartCoroutine(VerifyGrowthPresetPlayer());
                return;
            }
            if (RosterSmokeRequested)
            {
                StartCoroutine(VerifyRosterPlayer());
                return;
            }
            if (DifficultySmokeRequested)
            {
                StartCoroutine(VerifyDifficultyPlayer());
                return;
            }
            if (SaveSmokeRequested)
            {
                StartCoroutine(VerifyPlayerSaves());
                return;
            }
            if (ResumeSmokeRequested)
            {
                StartCoroutine(VerifyResumePlayer());
                return;
            }
            if (CheckpointSmokeRequested || SquadCheckpointSmokeRequested || WorldCheckpointSmokeRequested)
            {
                StartCoroutine(VerifyCheckpointPlayer());
                return;
            }
            if (SettlementSmokeRequested || EvacuationSmokeRequested || StatisticsSmokeRequested)
            {
                bool settle = SettlementSmokeRequested || StatisticsSmokeRequested;
                bool replay = settle &&
                    Array.IndexOf(Environment.GetCommandLineArgs(), "-tfSettlementReplay") >= 0;
                StartCoroutine(replay ? VerifySettlementReplay() : VerifyEvacuationPlayer(settle));
                return;
            }
            StartCoroutine(RoamingSmokeRequested ? VerifyRoamingPlayer() : WeatherRadioSmokeRequested ? VerifyWeatherRadioPlayer() : SurvivalWavesSmokeRequested ? VerifySurvivalWavesPlayer() : MonsterCatalogSmokeRequested ? VerifyMonsterCatalogPlayer() : RegionalWeatherSmokeRequested ? VerifyRegionalWeatherPlayer() : WeatherSmokeRequested ? VerifyWeatherPlayer() : WorldTimeSmokeRequested ? VerifyWorldTimePlayer() : CombatBalanceSmokeRequested ? VerifyCombatBalancePlayer() : RoleTraitsSmokeRequested ? VerifyRoleTraitsPlayer() : SharedSkillSmokeRequested ? VerifySharedSkillPlayer() : TraitSmokeRequested ? VerifyCommonTraitsPlayer() : LeaderAuraSmokeRequested ? VerifyLeaderAuraPlayer() : MagazineSmokeRequested ? VerifyMagazinePlayer() : InstallationSmokeRequested ? VerifyInstallationsPlayer() : ReconSmokeRequested ? VerifyReconPlayer() : CombatPassivesSmokeRequested ? VerifyCombatPassivesPlayer() : SupportSkillsSmokeRequested ? VerifySupportSkillsPlayer() : MovementPickupSmokeRequested ? VerifyMovementPickupPlayer() : RevivalSmokeRequested ? VerifyRevivalPlayer() : ClassSkillSmokeRequested ? VerifyClassSkillPlayer() : SkillSmokeRequested ? VerifySkillPlayer() : EquipmentSmokeRequested ? VerifyEquipmentPlayer() : FarmSmokeRequested ? VerifyFarmPlayer() :
                LogisticsSmokeRequested ? VerifyLogisticsPlayer() : InventorySmokeRequested ? VerifyInventoryPlayer() :
                InjurySmokeRequested ? VerifyInjuryPlayer() : DamageSmokeRequested ? VerifyDamagePlayer() :
                PresetSmokeRequested ? VerifyPresetPlayer() : GrowthSmokeRequested ? VerifyGrowthPlayer() :
                CoreSmokeRequested ? VerifyCorePlayer() : LayerSmokeRequested ? VerifyLayeredPlayer() : Measure());
        }

        private static string SettlementProbeKey(string[] args)
        {
            int index = Array.IndexOf(args, "-tfSettlementFixture");
            if (index < 0 || index + 1 >= args.Length || !Guid.TryParseExact(args[index + 1], "N", out var id)) return null;
            return "taskforce.qa-07b." + id.ToString("N");
        }

        private IEnumerator VerifySettlementReplay()
        {
            yield return null;
            string fixture = SettlementProbeKey(Environment.GetCommandLineArgs());
            string regular = PlayerPrefs.GetString(TraitProfile.SaveKey);
            var profile = fixture != null && PlayerPrefs.HasKey(fixture) ? TraitProfile.Load(fixture) : null;
            var entry = profile?.MatchFromNewest(0);
            var formation = FindFirstObjectByType<FormationPanel>();
            if (entry == null || formation == null)
            {
                Debug.LogError("TFCORE07B replay: isolated fixture or formation missing.");
                Application.Quit(2);
                yield break;
            }
            formation.UseTraitProfile(profile);
            string before = profile.Encode();
            bool opened = Press("Open Match History") && GameObject.Find("Match History") != null;
            bool unchanged = ReferenceEquals(profile.Settle(entry.match), entry) && profile.Encode() == before;
            bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
            bool passed = opened && unchanged && isolated && profile.MatchHistoryCount == 1;
            if (StatisticsSmokeRequested)
            {
                bool statistics = VerifyMatchStatistics(entry.match);
                bool details = Press("Open History Statistics") &&
                    GameObject.Find("Statistics Text")?.GetComponent<Text>().text.Contains("LV4") == true;
                passed &= statistics && details;
                Debug.Log($"TFCORE07C replay statistics={statistics} details={details} isolated={isolated} pass={passed}");
            }
            if (passed)
            {
                PlayerPrefs.DeleteKey(fixture);
                PlayerPrefs.Save();
            }
            Debug.Log($"TFCORE07B replay={entry.match.outcome} history={opened} duplicateBlocked={unchanged} isolated={isolated} count={profile.MatchHistoryCount} pass={passed}");
            Application.Quit(passed ? 0 : 2);
        }

        internal static bool ExerciseMatchStatistics(Encounter encounter)
        {
            var first = encounter.SquadCombatants[0];
            var second = encounter.SquadCombatants[1];
            var point = first.transform.position;
            var giant = encounter.SpawnMonster(point + Vector3.right * 6, "experiment-giant");
            var titan = encounter.SpawnMonster(point + Vector3.right * 8, "titan");
            var neutral = encounter.SpawnMonster(point + Vector3.right * 10, "infected-standard");
            if (giant == null || titan == null || neutral == null) return false;

            giant.ReceiveAttack(new AttackProfile(135, 135), 1, 0, 0, 1, 0, source: first);
            giant.ReceiveAttack(new AttackProfile(9000, 9000), 1, 0, 0, 1, 0, source: second);
            giant.ReceiveAttack(new AttackProfile(9000, 9000), 1, 0, 0, 1, 0, source: first);
            titan.ReceiveAttack(new AttackProfile(170, 170), 1, 0, 0, 1, 0, source: first);
            var source = new GameObject("Statistics ownership fixture").AddComponent<InstalledStructure>();
            source.Initialize(encounter, InstallationKind.Barricade, first.InstallationOwner, null, 100, _ => { });
            titan.ReceiveFixedAreaDamage(9000, source);
            Destroy(source.gameObject);
            neutral.ReceiveTornadoDamage(9000);

            first.ReceiveAttack(new AttackProfile(50, 50), 1, 0, 0, 1, 0, source: second);
            first.ReceiveDirectHealthDamage(13);
            bool healed = first.TryHeal(20, second);
            bool spent = first.TrySpendEnergy(5);
            first.ReceiveInstallationEnergy(7, second.InstallationOwner);
            second.ReceiveDirectHealthDamage(9000, allowLastStand: false);
            bool revived = second.Revive(25, first);
            return healed && spent && revived;
        }

        internal static bool VerifyMatchStatistics(SurvivalMatchRecord record)
        {
            var stats = MatchStatistics.Read(record?.detailedStatistics);
            if (stats?.members.Length < 2 || stats == null) return false;
            var first = stats.members[0];
            var second = stats.members[1];
            return first.direct[3].hp == 100 && first.direct[3].kills == 0 && second.direct[3].kills == 1 &&
                stats.team.direct[3].hp == 1800 && stats.team.direct[4].hp == 100 &&
                stats.team.installation[4].hp == 6900 && first.installation[4].kills == 1 &&
                stats.environmentMonsters[1].kills == 1 && first.friendlyTaken.shield > 0 &&
                first.environmentTaken.hp == 13 && second.allyHp == 13 && second.installationMp == 5 &&
                first.revivedOthers == 1 && second.deaths == 1 && second.revivalsReceived == 1;
        }

        private IEnumerator VerifyEvacuationPlayer(bool settle)
        {
            yield return null;
            string[] args = Environment.GetCommandLineArgs();
            int outcomeArg = Array.IndexOf(args, "-tfRescueOutcome") + 1;
            string target = outcomeArg > 0 && outcomeArg < args.Length ? args[outcomeArg] : "all";
            var command = GetComponent<UnitCommand>();
            string fixture = settle ? SettlementProbeKey(args) : null;
            string regular = settle ? PlayerPrefs.GetString(TraitProfile.SaveKey) : null;
            if (settle)
            {
                if (fixture == null || PlayerPrefs.HasKey(fixture) || TraitProfile.RegularProfileAllowed)
                {
                    Debug.LogError("TFCORE07B: a new isolated profile fixture is required.");
                    Application.Quit(2);
                    yield break;
                }
                command.ProbeProfile = TraitProfile.Load(fixture);
            }
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            if (!deployed || encounter?.Evacuation == null || target is not ("all" or "partial" or "failed"))
            {
                Debug.LogError("TFCORE07A: deployment or scenario setup failed.");
                Application.Quit(2);
                yield break;
            }

            bool statisticsSample = !StatisticsSmokeRequested || ExerciseMatchStatistics(encounter);
            encounter.StartMapEvacuation(layout, new MapEvacuationSettings
            {
                revealSeconds = .25f, arrivalSeconds = .8f, closeSeconds = 4f
            });
            var run = encounter.Evacuation;
            bool hidden = run.VisibleSite == null;
            var selection = GetComponent<UnitSelection>();
            var input = GetComponent<RtsInputController>();
            var camera = FindFirstObjectByType<RtsCameraController>();
            var first = selection.Units[0];
            selection.SelectSingle(first, false);
            double limit = Time.realtimeSinceStartupAsDouble + 8;
            while (run.Phase == EvacuationPhase.Hidden && Time.realtimeSinceStartupAsDouble < limit)
                yield return null;

            if (run.VisibleSite is not Vector3 boat)
            {
                Debug.LogError("TFCORE07A: no reachable rescue candidate.");
                Application.Quit(2);
                yield break;
            }
            string siteId = run.VisibleSiteId;
            // The reveal state is advanced in Update and the HUD enables its button in LateUpdate.
            yield return null;
            bool located = Press("Locate Rescue Site") && camera.Focus == MapRoute.Flat(boat);
            Vector2 marker = camera.ViewCamera.WorldToScreenPoint(boat + Vector3.up);
            input.IssueWorldMove(marker);
            bool beforeArrival = !run.CanBoard && first.SkillOrders.Pending == 0 && !first.HasExtracted;

            double pausedAt = run.Elapsed;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.1f);
            bool paused = run.Elapsed == pausedAt;
            Time.timeScale = 1;
            while (run.Phase == EvacuationPhase.Incoming && Time.realtimeSinceStartupAsDouble < limit)
                yield return null;
            bool arrived = run.CanBoard && run.VisibleSiteId == siteId;
            bool approaching = target == "failed";
            if (target != "failed" && MapRoute.TryGround(MapRoute.Flat(boat) + Vector2.right * 8, out var nearby) &&
                first.Navigation.Agent.Warp(nearby))
            {
                input.IssueWorldMove(marker);
                approaching = first.SkillOrders.Result == SkillResult.Moving;
                while (!first.HasExtracted && !encounter.MatchEnded && Time.realtimeSinceStartupAsDouble < limit)
                    yield return null;

                if (target == "all")
                    foreach (var unit in selection.Units)
                    {
                        if (unit.HasExtracted) continue;
                        if (!unit.Navigation.Agent.Warp(boat)) break;
                        selection.SelectSingle(unit, false);
                        input.IssueWorldMove(marker);
                    }
            }

            while (!encounter.MatchEnded && Time.realtimeSinceStartupAsDouble < limit) yield return null;
            var result = run.Result;
            yield return null;
            bool overlay = GameObject.Find("Evacuation Result Title")?.GetComponent<Text>().text ==
                UiText.Get("EvacuationResult" + result?.Outcome);
            int boardedExpected = target == "all" ? selection.Units.Count : target == "partial" ? 1 : 0;
            bool correct = result != null && result.Extracted == boardedExpected && result.Dead == 0 &&
                result.Missing == selection.Units.Count - boardedExpected &&
                result.Outcome.ToString().ToLowerInvariant() == target;
            bool passed = hidden && located && beforeArrival && paused && arrived && approaching && correct &&
                overlay && !command.AcceptsWorldInput;
            Debug.Log($"TFCORE07A scenario={target} site={siteId} hidden={hidden} locate={located} earlyBlocked={beforeArrival} pause={paused} arrive={arrived} approach={approaching} outcome={result?.Outcome} boarded={result?.Extracted} dead={result?.Dead} missing={result?.Missing} hud={overlay} pass={passed}");
            if (settle)
            {
                var record = encounter.Settlement;
                var profile = command.ProbeProfile;
                bool isolated = regular == PlayerPrefs.GetString(TraitProfile.SaveKey);
                bool components = record != null && record.match.Extracted == boardedExpected &&
                    record.bonus == (target == "all" ? 100 : target == "partial" ? 50 : 0) * SurvivalRewards.UnitsPerExperience &&
                    record.boarding == boardedExpected * 10 * SurvivalRewards.UnitsPerExperience &&
                    record.time == record.match.elapsedMilliseconds * 20 && profile.MatchHistoryCount == 1;
                bool shown = record != null && GameObject.Find("Survival Settlement Details")?.GetComponent<Text>().text
                    .Contains(SurvivalSettlementText.Experience(SurvivalRewards.Experience(record.earned))) == true;
                passed &= isolated && components && shown;
                passed &= PlayerPrefs.HasKey(fixture);
                if (StatisticsSmokeRequested)
                {
                    bool statistics = statisticsSample && VerifyMatchStatistics(record?.match);
                    bool details = Press("Open Result Statistics") &&
                        GameObject.Find("Statistics Text")?.GetComponent<Text>().text.Contains("LV3") == true;
                    passed &= statistics && details;
                    Debug.Log($"TFCORE07C statistics={statistics} details={details} isolated={isolated} pass={passed}");
                }
                Debug.Log($"TFCORE07B scenario={target} outcome={record?.match.outcome} xp={record?.earned / (decimal)SurvivalRewards.UnitsPerExperience} balance={profile.ExactExperience} isolated={isolated} components={components} hud={shown} pass={passed}");
            }
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyRoamingPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var roam = encounter?.Roaming;
            if (!deployed || roam == null)
            {
                Debug.LogError("TFCORE06C: formation or roaming setup failed.");
                Application.Quit(2);
                yield break;
            }

            double deadline = Time.realtimeSinceStartupAsDouble + 25;
            while (roam.Created + roam.Skipped < 300 && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;

            int initial = roam.Created, skipped = roam.Skipped;
            var regions = new System.Collections.Generic.HashSet<string>();
            Combatant first = null;
            bool gradeAndRegion = true;
            foreach (var actor in encounter.Actors)
            {
                if (!actor.IsRoaming || !actor.Alive) continue;
                first ??= actor;
                regions.Add(actor.RoamingRegion);
                gradeAndRegion &= actor.MonsterGrade == 1 && actor.RoamingRegion != "forward-base";
            }
            bool patrolling = false;
            double patrolDeadline = Time.realtimeSinceStartupAsDouble + 8;
            while (!patrolling && Time.realtimeSinceStartupAsDouble < patrolDeadline)
            {
                foreach (var actor in encounter.Actors)
                    if (actor.IsRoaming && actor.Alive && actor.Target == null &&
                        actor.GetComponent<UnityEngine.AI.NavMeshAgent>().hasPath)
                    {
                        patrolling = true;
                        break;
                    }
                if (!patrolling) yield return null;
            }

            double saved = roam.Elapsed;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.13f);
            bool paused = roam.Elapsed == saved && roam.Created == initial;
            Time.timeScale = 1;

            first?.Damage(int.MaxValue);
            bool independent = roam.Defeated == 1 && encounter.SurvivalWaves.Generated.Total == 0 &&
                encounter.SurvivalWaves.Defeated.Total == 0;
            encounter.AdvanceRoaming(120.01 - roam.Elapsed);
            int added = roam.Created - initial;
            yield return null;
            bool hud = GameObject.Find("Roaming Enemy Counts") != null;
            bool passed = initial + skipped == 300 && initial > 275 && regions.Count == 6 && gradeAndRegion &&
                paused && independent && patrolling && added > 0 && roam.Planned == 400 && hud;
            Debug.Log($"TFCORE06C: passed={passed} initial={initial} skipped={skipped} regions={regions.Count} planned={roam.Planned} firstPeriodicTick={added} patrol={patrolling} paused={paused} independent={independent} hud={hud}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyWeatherRadioPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var weather = encounter?.Weather;
            if (!deployed || weather == null)
            {
                Debug.LogError("TFCORE05D: formation failed.");
                Application.Quit(2);
                yield break;
            }
            bool current = weather.Radio.Kind == WeatherCycle.RadioMessageKind.Current &&
                weather.Active.Kind == weather.Radio.Weather.Kind && GameObject.Find("Weather Radio Message") != null;
            var saved = weather.Snapshot;
            saved.options.fixedKind = WeatherKind.Earthquake;
            saved.options.fixedLevel = 2;
            saved.elapsed = 539.94;
            bool restored = encounter.RestoreWeather(saved);
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.13f);
            bool paused = weather.Snapshot.elapsed == 539.94 && weather.Radio.Kind == WeatherCycle.RadioMessageKind.None;
            Time.timeScale = 1;
            yield return new WaitForSeconds(.16f);
            var forecast = weather.Radio;
            var radio = GameObject.Find("Weather Radio Message")?.GetComponent<Text>().text;
            bool announced = forecast.Kind == WeatherCycle.RadioMessageKind.Forecast &&
                radio == PrototypeHud.FormatWeatherRadio(forecast, UiText.IsKorean) && radio != null;
            bool translated = PrototypeHud.FormatWeatherRadio(forecast, false).Contains("Prepare.") &&
                PrototypeHud.FormatWeatherRadio(forecast, true).Contains("\uB300\uBE44\uD558\uB77C");
            saved = weather.Snapshot;
            saved.elapsed = 590;
            restored &= encounter.RestoreWeather(saved);
            yield return null;
            bool warning = weather.Warning.RegionId == forecast.Weather.RegionId &&
                GameObject.Find("Weather Radio Message") != null && GameObject.Find("Regional Weather Alert") != null;
            saved.elapsed = 599.94;
            restored &= encounter.RestoreWeather(saved);
            yield return new WaitForSeconds(.16f);
            var active = weather.Active;
            bool same = active.Kind == forecast.Weather.Kind && active.Level == forecast.Weather.Level &&
                active.RegionId == forecast.Weather.RegionId && active.PathSeed == forecast.Weather.PathSeed;
            bool cleared = GameObject.Find("Weather Radio Message") == null && GameObject.Find("Regional Weather Alert") == null;
            bool passed = current && restored && paused && announced && translated && warning && same && cleared;
            Debug.Log($"TFCORE05D: passed={passed} current={current} paused={paused} forecast={announced} enKo={translated} restored={restored} regional={warning} same={same} cleared={cleared}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifySurvivalWavesPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var waves = encounter?.SurvivalWaves;
            if (!deployed || waves == null)
            {
                Debug.LogError($"TFCORE06B: formation or candidate validation failed ({encounter?.ValidSurvivalPoints}).");
                Application.Quit(2);
                yield break;
            }

            double saved = waves.Snapshot.elapsed;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.12f);
            bool paused = saved == waves.Snapshot.elapsed && waves.Generated.Total == 0;
            Time.timeScale = 1;
            encounter.AdvanceSurvivalWaves(301.05 - waves.Snapshot.elapsed);
            var positions = new System.Collections.Generic.HashSet<Vector3>();
            Combatant first = null;
            foreach (var actor in encounter.Actors)
            {
                if (!actor.Enemy || !actor.Alive || actor.IsRoaming || actor.Monster?.CanSpawn != true) continue;
                actor.SetOrder(Order.Stop);
                positions.Add(actor.transform.position);
                first ??= actor;
            }
            bool initial = waves.Generated.level1 == 5 && waves.Planned.Equals(new WaveGradeCounts(300, 0, 3, 1)) &&
                positions.Count == 5;
            first?.Damage(int.MaxValue);
            bool defeat = waves.Defeated.level1 == 1 && waves.Active.level1 == 4;
            yield return null;
            var hud = GameObject.Find("Survival Wave Timer")?.GetComponent<Text>().text;
            bool next = hud?.Contains(UiText.Get("SurvivalWavesNext", 2, 4, 59)) == true;
            bool passed = encounter.ValidSurvivalPoints == 20 && initial && defeat && paused && next;
            Debug.Log($"TFCORE06B: passed={passed} candidates={encounter.ValidSurvivalPoints} selected={positions.Count} actual={waves.Generated.Total} defeated={waves.Defeated.Total} paused={paused} hud={next}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyMonsterCatalogPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            if (!deployed || encounter == null || selection.Units.Count == 0)
            {
                Debug.LogError("TFCORE06A: formation failed.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            ApplyProbeWeather(encounter, WeatherKind.Clear, 400);
            var origin = new Vector3(-1050, 0, -1200);
            var point = origin + Vector3.right * 8;
            bool valid = unit.Navigation.Agent.Warp(origin);
            int ground = 0, airDeferred = 0, gradeMask = 0;
            Combatant previous = null;
            foreach (var definition in MonsterCatalog.Live.Definitions)
            {
                var enemy = encounter.SpawnMonster(point, definition.Id);
                if (!definition.CanSpawn)
                {
                    if (enemy == null) airDeferred++;
                    continue;
                }
                if (enemy == null)
                {
                    valid = false;
                    break;
                }

                valid &= previous == null || previous == enemy;
                enemy.SetOrder(Order.Stop);
                var attack = enemy.AttackProfile;
                valid &= enemy.Monster == definition && enemy.Health == definition.Health &&
                    enemy.GetComponent<UnityEngine.AI.NavMeshAgent>().speed == definition.Speed &&
                    attack.Minimum == definition.Attack.Value.Minimum && attack.Maximum == definition.Attack.Value.Maximum &&
                    enemy.AttackInterval == definition.AttackInterval &&
                    UiText.Get(definition.LabelKey) != definition.LabelKey;
                gradeMask |= 1 << definition.Grade;
                ground++;
                previous = enemy;
                enemy.Damage(int.MaxValue);
            }
            var legacy = encounter.Spawn(point);
            bool legacyReuse = legacy != null && legacy == previous && legacy.Monster == null &&
                legacy.Maximum == encounter.Config.infected.health &&
                legacy.GetComponent<UnityEngine.AI.NavMeshAgent>().speed == encounter.Config.speed;
            bool xp = unit.Progression.Level == 2 && unit.Progression.Experience == 44.5m;
            bool passed = valid && ground == 15 && airDeferred == 4 && gradeMask == 30 && legacyReuse && xp;
            Debug.Log($"TFCORE06A: passed={passed} ground={ground} airDeferred={airDeferred} gradeMask={gradeMask} reuse={legacyReuse} level={unit.Progression.Level} xp={unit.Progression.Experience}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyRegionalWeatherPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            if (!deployed || encounter?.RegionalWeather == null || selection.Units.Count == 0)
            {
                Debug.LogError("TFCORE05C: formation failed.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var pad = new Vector3(-1096, 0, -1165);
            ApplyProbeWeather(encounter, WeatherKind.Clear, 400);
            bool installed = unit.Navigation.Agent.Warp(pad + Vector3.back * 4) &&
                encounter.PlaceSkillBarricade(actor, pad, 0, 40);

            var state = encounter.Weather.Snapshot;
            state.options.fixedKind = WeatherKind.Earthquake;
            state.options.fixedLevel = 4;
            state.elapsed = 599.72;
            for (int seed = 0; seed < 100; seed++)
            {
                state.seed = seed;
                encounter.RestoreWeather(state);
                if (encounter.Weather.Warning.RegionId == "forward-base") break;
            }
            yield return null;
            bool warning = GameObject.Find("Regional Weather Alert") != null &&
                encounter.Weather.Warning.RegionId == "forward-base";
            double pausedAt = encounter.Weather.Snapshot.elapsed;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.15f);
            bool paused = encounter.Weather.Snapshot.elapsed == pausedAt;
            Time.timeScale = 1;
            yield return new WaitForSeconds(.68f);
            bool quake = encounter.Weather.Active.Kind == WeatherKind.Earthquake &&
                GameObject.Find("Regional Weather Extent") != null && encounter.Installations.Count == 0 &&
                encounter.CanPlaceInstallation(actor, pad);

            state.options.fixedKind = WeatherKind.Tornado;
            state.elapsed = 30;
            encounter.RestoreWeather(state);
            var runtime = encounter.RegionalWeather;
            var position = runtime.Positions[0];
            yield return new WaitForSeconds(.12f);
            bool tornado = runtime.ActiveCount == 4 && runtime.Positions[0] != position &&
                GameObject.Find("Tornado 4") != null;
            state.elapsed = 190;
            encounter.RestoreWeather(state);
            yield return null;
            bool cleared = GameObject.Find("Map01 Minimap") != null &&
                GameObject.Find("Regional Weather Extent") == null && runtime.ActiveCount == 0;
            bool passed = installed && warning && paused && quake && tornado && cleared;
            Debug.Log($"TFCORE05C: passed={passed} installation={installed} warning={warning} pause={paused} quake={quake} tornado={tornado} cleared={cleared}");
            Application.Quit(passed ? 0 : 2);
        }

        private static bool ApplyProbeWeather(Encounter encounter, WeatherKind kind, double time)
        {
            var state = encounter.Weather.Snapshot;
            state.options.fixedKind = kind;
            state.options.fixedLevel = 0;
            state.elapsed = time;
            return encounter.RestoreWeather(state);
        }

        private IEnumerator VerifyWeatherPlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var weather = encounter?.Weather;
            if (!deployed || weather == null || selection.Units.Count == 0)
            {
                Debug.LogError("TFCORE05B: formation failed.");
                Application.Quit(2);
                yield break;
            }
            var initial = weather.Active.Kind;
            var soldier = selection.Units[0];
            var actor = soldier.GetComponent<Combatant>();
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            var origin = new Vector3(-1050, 0, -1200);
            bool positioned = soldier.Navigation.Agent.Warp(origin);
            var target = origin + Vector3.right * 175;
            encounter.WorldTime.TryRestore(new WorldTimeState(180));
            ApplyProbeWeather(encounter, WeatherKind.Clear, 0);
            bool clear = encounter.CanSquadSee(target);
            ApplyProbeWeather(encounter, WeatherKind.Fog, 0);
            bool fog = encounter.CanSquadSee(target);
            encounter.AddTestFlare(target);
            bool flare = encounter.CanSquadSee(target);
            float walk = soldier.Navigation.Agent.speed;
            ApplyProbeWeather(encounter, WeatherKind.Snow, 299.95);
            bool snow = Math.Abs(soldier.Navigation.Agent.speed - (walk - 1)) < .001;
            double hp = actor.CurrentHealth, shield = actor.Shield;
            actor.ApplyWeatherExposure(.5, 0);
            bool direct = actor.CurrentHealth == hp - .5 && actor.Shield == shield;
            yield return new WaitForSeconds(.15f);
            bool expired = weather.Active.Kind == WeatherKind.None && Math.Abs(soldier.Navigation.Agent.speed - walk) < .001;
            ApplyProbeWeather(encounter, WeatherKind.Thunderstorm, 599.95);
            double saved = weather.Snapshot.elapsed;
            double mp = actor.Energy;
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.15f);
            bool paused = weather.Snapshot.elapsed == saved;
            Time.timeScale = 1;
            yield return new WaitForSeconds(.3f);
            double accuracy = actor.AttackProfile.Accuracy;
            bool thunder = weather.Active.Kind == WeatherKind.Thunderstorm && actor.Energy < mp;
            string label = GameObject.Find("Weather Status")?.GetComponent<Text>().text;
            bool hud = label?.Contains(UiText.Get("WeatherThunderstorm")) == true;
            bool passed = initial != WeatherKind.None && positioned && clear && !fog && flare && snow &&
                direct && expired && paused && thunder && Math.Abs(accuracy - .65) < .0001 && hud;
            Debug.Log($"TFCORE05B: passed={passed} initial={initial} sight={clear}/{fog}/{flare} snow={snow}/{direct}/{expired} pause={paused} thunder={thunder} accuracy={accuracy:P0} hud={hud}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyWorldTimePlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            bool deployed = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var clock = encounter?.WorldTime;
            if (!deployed || clock == null || selection.Units.Count == 0)
            {
                Debug.LogError("TFCORE05A: formation failed.");
                Application.Quit(2);
                yield break;
            }

            ApplyProbeWeather(encounter, WeatherKind.Clear, 400);
            double initial = clock.Snapshot.cycleSeconds;
            var soldier = selection.Units[0];
            var actor = soldier.GetComponent<Combatant>();
            for (int i = 1; i < selection.Units.Count; i++) selection.Units[i].gameObject.SetActive(false);
            var origin = new Vector3(-1050, 0, -1200);
            bool positioned = soldier.Navigation.Agent.Warp(origin);
            var target = origin + Vector3.right * 175;
            bool restored = clock.TryRestore(new WorldTimeState(179.95));
            double daylightAccuracy = actor.AttackProfile.Accuracy;
            bool daylightSight = encounter.CanSquadSee(target);
            Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.15f);
            bool paused = clock.Snapshot.cycleSeconds == 179.95;
            Time.timeScale = 1;
            yield return new WaitForSeconds(.15f);
            double nightAccuracy = actor.AttackProfile.Accuracy;
            bool nightSight = encounter.CanSquadSee(target);
            var display = GameObject.Find("World Clock")?.GetComponent<Text>().text;
            bool hud = display == UiText.Get("WorldClock", UiText.Get("WorldNight"), 3, 0, 7, 0, UiText.Get("WorldDay"));
            encounter.AddTestFlare(target);
            bool flare = encounter.CanSquadSee(target);
            clock.TryRestore(new WorldTimeState(599.95));
            yield return new WaitForSeconds(.15f);
            bool wrapped = !clock.IsNight && clock.Snapshot.cycleSeconds < 1;
            bool passed = initial >= 0 && initial < 600 && positioned && restored && paused && wrapped &&
                daylightAccuracy == .90 && Math.Abs(nightAccuracy - .85) < .0001 && daylightSight && !nightSight && flare && hud;
            Debug.Log($"TFCORE05A: passed={passed} initial={initial:F2} day={daylightAccuracy:P0} night={nightAccuracy:P0} sight={daylightSight}/{nightSight} flare={flare} paused={paused} wrapped={wrapped} hud={hud}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyCombatBalancePlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Combat balance probe";
            bool deployed = name != null && Press("Add Rifleman (3 max)") && Press("Add Scout (4 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04N: formation failed.");
                Application.Quit(2);
                yield break;
            }

            var rifle = selection.Units[0];
            var scout = selection.Units[1].GetComponent<Combatant>();
            selection.SelectSingle(rifle, false);
            var actor = rifle.GetComponent<Combatant>();
            var clock = command.ActiveEncounter.WorldTime;
            ApplyProbeWeather(command.ActiveEncounter, WeatherKind.Clear, 400);
            clock.TryRestore(new WorldTimeState(0));
            var baseline = actor.AttackProfile;
            clock.TryRestore(new WorldTimeState(180));
            var night = actor.AttackProfile;
            rifle.Progression.AwardExperience(100000);
            bool invested = true;
            for (int i = 0; i < 4; i++)
                invested &= command.InvestSkill(rifle, GrowthSkill.Q, i) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.25f);
            var trained = actor.AttackProfile;
            var display = GameObject.Find("Combat Stats")?.GetComponent<Text>().text;
            bool hud = display == UiText.Get("CombatStatsNight", .95, .25, 9.5);
            bool independent = scout.MarksmanshipRank == 0 && scout.AttackProfile.CriticalMultiplier == 1.5;
            bool passed = (baseline.Accuracy, baseline.CriticalChance, baseline.CriticalMultiplier) == (.90, .05, 1.5) &&
                Math.Abs(night.Accuracy - .85) < .0001 && invested && independent && hud &&
                Math.Abs(trained.Accuracy - .95) < .0001 && trained.CriticalChance == .25 && trained.CriticalMultiplier == 9.5;
            Debug.Log($"TFCORE04N: passed={passed} day={baseline.Accuracy:P0}/{baseline.CriticalChance:P0}/{baseline.CriticalMultiplier:P0} night={night.Accuracy:P0} ranked={trained.Accuracy:P0}/{trained.CriticalChance:P0}/{trained.CriticalMultiplier:P0} independent={independent} hud={hud}");
            Application.Quit(passed ? 0 : 2);
        }

        private IEnumerator VerifyRoleTraitsPlayer()
        {
            yield return null;
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            var panel = FindFirstObjectByType<FormationPanel>();
            var profile = new TraitProfile(100);
            bool verified = profile.RecordRoleClear(new TraitClearResult(ClassSkills.MachineGunner, TraitClearDifficulty.Hell, true)) &&
                profile.RecordRoleClear(new TraitClearResult(ClassSkills.Scout, TraitClearDifficulty.Hell, true));
            if (panel != null) PurchaseProbeRoles(panel, profile, ClassSkills.MachineGunner);
            if (name != null) name.text = "Role trait probe";
            bool deployed = name != null && panel != null && Press("Add Machine Gunner (4 max)") &&
                Press("Add Scout (4 max)") && Press("Formation Traits 1") && Press("Equip machine-bandolier") &&
                Press("Close Traits") && Press("Formation Traits 2") && Press("Equip scout-efficient-radar") &&
                Press("Close Traits") && Press("Leader 1") && Press("Start combat");
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04M: specialization loadout failed.");
                Application.Quit(2);
                yield break;
            }

            var machine = selection.Units[0];
            var scout = selection.Units[1];
            var gunner = machine.GetComponent<Combatant>();
            var observer = scout.GetComponent<Combatant>();
            selection.SelectSingle(machine, false);
            yield return new WaitForSeconds(.15f);
            var hud = GameObject.Find("Trait Status")?.GetComponent<Text>();
            bool bandolier = gunner.HasTrait(CommonTrait.Bandolier) && !observer.HasTrait(CommonTrait.Bandolier) &&
                gunner.LoadedRounds == 150 && machine.Inventory.ReserveLimit == 20 && hud != null &&
                hud.text.Contains(UiText.Get("TraitBandolier"));

            selection.SelectSingle(scout, false);
            bool trained = scout.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied;
            bool radar = Press("Skill E") && observer.ItemRadarActive;
            double mp = observer.Energy;
            observer.AdvanceClassSkills(Time.timeAsDouble, 2);
            double spent = mp - observer.Energy;
            bool ok = verified && bandolier && trained && radar && Math.Abs(spent - 1) < .01;
            Debug.Log($"TFCORE04M: fixtureClear={verified}; bandolier={bandolier}; magazine={gunner.LoadedRounds}; reserveLimit={machine.Inventory.ReserveLimit}; radar={radar}; twoSecondMP={spent:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifySharedSkillPlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Shared skill probe";
            bool deployed = name != null && Press("Add Rifleman (3 max)") && Press("Add Scout (4 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04L: skill probe formation failed.");
                Application.Quit(2);
                yield break;
            }

            var rifle = selection.Units[0];
            var scout = selection.Units[1];
            var first = rifle.GetComponent<Combatant>();
            var second = scout.GetComponent<Combatant>();
            first.ReceiveDirectHealthDamage(50);
            second.ReceiveDirectHealthDamage(50);
            selection.SelectSingle(rifle, false);
            bool trained = rifle.Progression.InvestSkill(GrowthSkill.Training, 0) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.15f);

            bool auxiliary = Press("Toggle Skills");
            var definition = command.ActiveDefinition(GrowthSkill.Q);
            double hp1 = first.CurrentHealth;
            bool cast1 = Press("Skill Q") && rifle.SkillOrders.Result == SkillResult.Applied;
            double healed1 = first.CurrentHealth - hp1;
            double now = Time.timeAsDouble;
            bool locked = scout.SkillOrders.Read(definition, now).Status == SkillResult.Locked;
            bool trainedSecond = scout.Progression.InvestSkill(GrowthSkill.Training, 0) == InvestmentResult.Applied;
            selection.SelectSingle(scout, false);
            bool same = definition != null && definition.Id == "self-aid" && command.ActiveDefinition(GrowthSkill.Q) == definition;
            bool independent = rifle.SkillOrders.Read(definition, now).Charges == 0 &&
                scout.SkillOrders.Read(definition, now).Charges == 1;
            double hp2 = second.CurrentHealth;
            bool cast2 = Press("Skill Q") && scout.SkillOrders.Result == SkillResult.Applied;
            double healed2 = second.CurrentHealth - hp2;
            double cooldown = scout.SkillOrders.Read(definition, now).Seconds;
            bool ok = auxiliary && trained && locked && trainedSecond && same && independent &&
                cast1 && cast2 && healed1 == 25 && healed2 == 25 && Math.Abs(cooldown - 30) < .01;
            Debug.Log($"TFCORE04L: shared={same}; initiallyLocked={locked}; independent={independent}; heal1={healed1:F0}; heal2={healed2:F0}; CD={cooldown:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyCommonTraitsPlayer()
        {
            yield return null;
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            var panel = FindFirstObjectByType<FormationPanel>();
            if (name != null) name.text = "Common traits probe";
            panel?.UseTraitProfile(new TraitProfile(350));
            bool deployed = name != null && panel != null && Press("Add Rifleman (3 max)") &&
                Press("Formation Traits 1") && Press("Unlock quick-hands") && Press("Equip quick-hands") &&
                Press("Unlock energy-cycle") && Press("Equip energy-cycle") &&
                Press("Close Traits") && Press("Leader 1") && Press("Start combat");
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 1)
            {
                Debug.LogError("TFCORE04K: trait formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            bool equipped = actor.RunTraits.Equipped(CommonTrait.QuickHands) && actor.RunTraits.Equipped(CommonTrait.EnergyCycle);
            bool trained = unit.Progression.InvestSkill(GrowthSkill.Training, 0) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.15f);

            var hud = GameObject.Find("Trait Status")?.GetComponent<Text>();
            bool hudReady = hud != null && hud.text.Contains(UiText.Get("TraitQuickHands")) && hud.text.Contains(UiText.Get("TraitEnergyCycle"));
            unit.Inventory.At(UnitInventory.PrimarySlot).SpendRound();
            bool reload = Press("Toggle Skills") && Press("Skill R") && actor.LoadedRounds == 40 &&
                actor.SpareMagazines == 7 && actor.CurrentMagazineAction == MagazineAction.None;
            actor.ReceiveDirectHealthDamage(45);
            double mp = actor.Energy;
            bool aid = Press("Skill Q") && unit.SkillOrders.Result == SkillResult.Applied;
            double aidCost = mp - actor.Energy;
            double now = Time.timeAsDouble;
            double quickCd = actor.RunTraits.Seconds(CommonTrait.QuickHands, now);
            double energyCd = actor.RunTraits.Seconds(CommonTrait.EnergyCycle, now);
            bool ok = equipped && trained && hudReady && reload && aid && aidCost == 10 &&
                Math.Abs(quickCd - 60) < .01 && Math.Abs(energyCd - 60) < .01;
            Debug.Log($"TFCORE04K: equipped={equipped}; trained={trained}; HUD={hudReady}; instantReload={reload}; reserve={actor.SpareMagazines}; aid={aid}; MP={aidCost:F0}; reloadCD={quickCd:F2}; energyCD={energyCd:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyLeaderAuraPlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Leader aura probe";
            PurchaseProbeRoles(GetComponent<FormationPanel>(), new TraitProfile(100), ClassSkills.MachineGunner);
            bool deployed = name != null && Press("Add Machine Gunner (4 max)") && Press("Add Rifleman (3 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04J: leader formation failed.");
                Application.Quit(2);
                yield break;
            }

            var leader = selection.Units[0];
            var source = leader.GetComponent<Combatant>();
            var recipient = selection.Units[1];
            var actor = recipient.GetComponent<Combatant>();
            selection.SelectSingle(recipient, false);
            var point = new Vector3(-1050, 0, -1200);
            bool standing = recipient.Navigation.Agent.Warp(point) &&
                leader.Navigation.Agent.Warp(point + Vector3.left * 200);
            yield return new WaitForSeconds(.15f);
            var hud = GameObject.Find("Skill Status")?.GetComponent<Text>();
            bool hudReported = hud != null &&
                hud.text.Contains(UiText.Get("LeaderAuraStatus", UiText.Role(ClassSkills.MachineGunner, ClassSkills.MachineGunner)));
            bool affected = actor.ActiveLeaderAura.Role == ClassSkills.MachineGunner && source.ActiveLeaderAura.Role == null;

            recipient.Inventory.At(UnitInventory.PrimarySlot).SpendRound();
            bool started = Press("Toggle Skills") && Press("Skill R") && actor.CurrentMagazineAction == MagazineAction.Reload;
            double now = Time.timeAsDouble;
            double reload = actor.MagazineActionSeconds(now);
            bool moved = leader.Navigation.Agent.Warp(point + Vector3.left * 201);
            bool removed = actor.ActiveLeaderAura.Role == null;
            bool retained = Math.Abs(actor.MagazineActionSeconds(now) - reload) < .001;
            yield return new WaitForSeconds(1.5f);
            bool reloaded = actor.LoadedRounds == 40 && actor.SpareMagazines == 7;

            bool returned = leader.Navigation.Agent.Warp(point + Vector3.left * 10) &&
                actor.ActiveLeaderAura.Role == ClassSkills.MachineGunner;
            source.ReceiveDirectHealthDamage(source.CurrentHealth);
            bool inactiveOnDeath = actor.ActiveLeaderAura.Role == null;
            bool revived = source.Revive(25) && actor.ActiveLeaderAura.Role == ClassSkills.MachineGunner;
            bool ok = standing && hudReported && affected && started && Math.Abs(reload - 1.35) < .001 &&
                moved && removed && retained && reloaded && returned && inactiveOnDeath && revived;
            Debug.Log($"TFCORE04J: HUD={hudReported}; aura={affected}; reload={reload:F2}; rangeExit={removed}; frozenTimer={retained}; reloaded={reloaded}; death={inactiveOnDeath}; revival={revived}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyMagazinePlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Magazine probe";
            PurchaseProbeRoles(GetComponent<FormationPanel>(), new TraitProfile(100), ClassSkills.MachineGunner);
            bool deployed = name != null && Press("Add Machine Gunner (4 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 1)
            {
                Debug.LogError("TFCORE04I: machine gunner formation failed.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            var point = new Vector3(-1050, 0, -1200);
            bool standing = unit.Navigation.Agent.Warp(point);
            var target = command.ActiveEncounter.SpawnResolved(point + Vector3.right * 20, 10000);
            target.SetOrder(Order.Stop);
            unit.Progression.AwardExperience(100000);
            bool rank = unit.Progression.InvestSkill(GrowthSkill.Training, 0) == InvestmentResult.Applied &&
                unit.Progression.InvestSkill(GrowthSkill.Training, 1) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.15f);
            var hud = GameObject.Find("Magazine Status")?.GetComponent<Text>();
            bool initial = actor.LoadedRounds == 100 && actor.SpareMagazines == 8 && hud != null && hud.text.Contains("100/100");

            bool shot = actor.Strike(target, 0, 0, 1, 1, 1).Hit && actor.LoadedRounds == 99;
            bool request = Press("Toggle Skills") && Press("Skill R") && actor.CurrentMagazineAction == MagazineAction.Reload;
            double reloadSeconds = actor.MagazineActionSeconds(Time.timeAsDouble);
            bool cancelled = command.CancelSelectedTreatment() && actor.SpareMagazines == 8 && actor.LoadedRounds == 99;
            bool restarted = Press("Skill R") && actor.CurrentMagazineAction == MagazineAction.Reload;
            yield return new WaitForSeconds(2.85f);
            bool reloaded = actor.LoadedRounds == 100 && actor.SpareMagazines == 7 &&
                hud != null && hud.text.Contains(UiText.Get("MagazineCounts", 100, 100, 7));

            bool jammed = !actor.Strike(target, 0, 0, 1, 1, 1, malfunctionRoll: 0).Hit &&
                actor.HasGameMalfunction && actor.LoadedRounds == 100;
            yield return new WaitForSeconds(.15f);
            bool repairStarted = Press("Clear Malfunction") && actor.CurrentMagazineAction == MagazineAction.Repair;
            double repairSeconds = actor.MagazineActionSeconds(Time.timeAsDouble);
            yield return new WaitForSeconds(2.15f);
            bool repaired = !actor.HasGameMalfunction && actor.SpareMagazines == 7;

            bool ok = standing && rank && initial && shot && request && Math.Abs(reloadSeconds - 2.1) < .001 &&
                cancelled && restarted && reloaded && jammed && repairStarted && Math.Abs(repairSeconds - 2) < .001 && repaired;
            Debug.Log($"TFCORE04I: initialHUD={initial}; shot={shot}; reload={reloadSeconds:F2}; cancelled={cancelled}; reloaded={reloaded}; jammed={jammed}; repair={repairSeconds:F2}; repaired={repaired}; reserve={actor.SpareMagazines}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyInstallationsPlayer()
        {
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var input = FindFirstObjectByType<RtsInputController>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Installation probe";
            PurchaseProbeRoles(GetComponent<FormationPanel>(), new TraitProfile(250), ClassSkills.Engineer);
            bool deployed = name != null && Press("Add Engineer (4 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 1 || input == null)
            {
                Debug.LogError("TFCORE04H: engineer formation failed.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            var pad = new Vector3(-1096, 0, -1165);
            bool standing = unit.Navigation.TrySpawnPosition(pad + Vector3.back * .5f, 1, out var position) &&
                unit.Navigation.Agent.Warp(position);
            selection.SelectSingle(unit, false);
            bool trained = unit.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.15f);

            double now = Time.timeAsDouble;
            bool preparing = Press("Skill Q") && input.SubmitAimedSkill(new SkillTarget(pad, yaw: 45)) == SkillResult.Preparing;
            if (EngineerBalanceSmokeRequested)
            {
                double energy = actor.Energy;
                unit.SkillOrders.Advance(now + 1.49);
                bool early = encounter.Installations.Count != 0 || actor.Energy != energy;
                unit.SkillOrders.Advance(now + 1.5);
                var structure = encounter.Installations.SingleOrDefault();
                var recharge = unit.SkillOrders.Read(ClassSkills.EngineerBarricade, now + 1.5);
                double spent = energy - actor.Energy;
                unit.Progression.AwardExperience(100000);
                bool defenseTrained = true;
                for (int rank = 0; rank < 4; rank++)
                    defenseTrained &= unit.Progression.InvestSkill(GrowthSkill.Training, rank) == InvestmentResult.Applied;
                double damage = 0;
                if (structure != null)
                {
                    double before = structure.Health;
                    structure.Damage(100);
                    damage = before - structure.Health;
                    input.SelectInstallation(structure);
                }
                yield return null;
                bool hud = GameObject.Find("Installation status")?.GetComponent<Text>()?.text.Contains(
                    UiText.Get("InstallationDamageReduction", .15)) == true;
                bool pass = standing && trained && preparing && !early && structure?.BaseMaximumHealth == 500 &&
                    spent == 40 && recharge is { Charges: 0, Maximum: 1, Seconds: 15 } &&
                    defenseTrained && damage == 85 && hud;
                Debug.Log($"TFCORE09D: warp={standing}; rank={trained}; preparing={preparing}; early={early}; MP={spent}; " +
                    $"recharge={recharge.Seconds}; damage={damage}; HUD={hud}; pass={pass}.");
                Application.Quit(pass ? 0 : 2);
                yield break;
            }
            unit.SkillOrders.Advance(now + 2);
            bool barricade = encounter.Installations.Count == 1 && encounter.Installations[0].MaximumHealth == 500;
            var lightItem = new ItemInstance(InventoryCatalog.FindPickup("placed-light"));
            bool storedLight = unit.Inventory.TryStore(lightItem);
            var lightPoint = pad + Vector3.forward * 3;
            bool installingLight = unit.Navigation.Agent.Warp(lightPoint + Vector3.right * .8f) &&
                command.PlaceInventoryFlare(unit, 0, lightItem, lightPoint, 90) == SupplyActionResult.Installing;
            encounter.AdvanceInstallations(now + 2, .01f);
            bool lit = false;
            if (encounter.Installations.Count == 2)
            {
                var light = encounter.Installations[1];
                input.SelectInstallation(light);
                yield return null;
                lit = Press("Operate installation") && light.LightOn &&
                    encounter.CanSquadSee(light.transform.position + light.transform.forward * 390);
            }

            var generatorItem = new ItemInstance(InventoryCatalog.FindPickup("generator"));
            bool storedGenerator = unit.Inventory.TryStore(generatorItem);
            bool installingGenerator = unit.Navigation.Agent.Warp(pad + Vector3.back * 3 + Vector3.right * .8f) &&
                command.PlaceInventoryFlare(unit, 0, generatorItem, pad + Vector3.back * 3) == SupplyActionResult.Installing;
            encounter.AdvanceInstallations(Time.timeAsDouble + 3, .01f);
            bool charging = false;
            double received = 0;
            if (encounter.Installations.Count == 3)
            {
                var generator = encounter.Installations[2];
                input.SelectInstallation(generator);
                actor.TrySpendEnergy(20);
                yield return null;
                double before = actor.Energy;
                charging = Press("Operate installation");
                encounter.AdvanceInstallations(Time.timeAsDouble, 1);
                received = actor.Energy - before;
            }
            bool ok = standing && trained && preparing && barricade && storedLight && installingLight && lit &&
                storedGenerator && installingGenerator && charging && Math.Abs(received - 10) < .01;
            Debug.Log($"TFCORE04H: warp={standing}; rank={trained}; preparing={preparing}; barricade={barricade}; light={lit}; generator={charging}; chargeMP={received:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyReconPlayer()
        {
            if (ReconFloorsSmokeRequested && gameObject.scene.name != "Map01Floors")
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Map01Floors");
                yield break;
            }
            yield return null;
            var selection = GetComponent<UnitSelection>();
            var command = GetComponent<UnitCommand>();
            var input = FindFirstObjectByType<RtsInputController>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Recon probe";
            bool deployed = name != null && Press("Add Scout (4 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || selection.Units.Count != 1 || input == null)
            {
                Debug.LogError("TFCORE04G: scout formation failed.");
                Application.Quit(2);
                yield break;
            }

            var scout = selection.Units[0];
            var actor = scout.GetComponent<Combatant>();
            var origin = new Vector3(-1096, 0, -1165);
            bool placed = scout.Navigation.TrySpawnPosition(origin + Vector3.right * .5f, 1, out var standing) &&
                scout.Navigation.Agent.Warp(standing);
            selection.SelectSingle(scout, false);
            scout.Progression.AwardExperience(100000);
            bool trained = Train(scout, 4) &&
                scout.Progression.InvestSkill(GrowthSkill.W, 0) == InvestmentResult.Applied &&
                scout.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied &&
                scout.Progression.InvestSkill(GrowthSkill.R, 0) == InvestmentResult.Applied;
            yield return new WaitForSeconds(.15f);

            var encounter = command.ActiveEncounter;
            double mp = actor.Energy;
            bool radar = Press("Skill W") && input.AimingSkill &&
                input.SubmitAimedSkill(new SkillTarget(origin)) == SkillResult.Applied &&
                encounter.Installations.Count == 1 && encounter.Installations[0].Health == 150 &&
                encounter.ReconRadar.Covers(origin + Vector3.right * 300, Time.timeAsDouble) &&
                !encounter.ReconRadar.Covers(origin + Vector3.right * 301, Time.timeAsDouble);
            double radarCost = mp - actor.Energy;
            bool itemRadar = Press("Skill E") && actor.ItemRadarActive;
            bool stealth = Press("Toggle Skills") && Press("Skill W") && actor.IsConcealed(Time.timeAsDouble);
            bool binocular = command.ActiveDefinition(GrowthSkill.E) == ClassSkills.ReconBinoculars;

            mp = actor.Energy;
            bool layered = command.FloorRules != null;
            var landing = origin + new Vector3(6, 5, 0);
            bool landingFound = layered;
            if (!layered)
            {
                foreach (var direction in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                {
                    if (!scout.Navigation.TrySpawnPosition(standing + direction * 12, 2, out landing) ||
                        !encounter.PlacementFloors.SupportsLanding(landing)) continue;
                    landingFound = true;
                    break;
                }
            }
            bool leap = landingFound && Press("Toggle Skills") && Press("Skill R") &&
                input.SubmitAimedSkill(new SkillTarget(landing)) == SkillResult.Applied &&
                Vector3.Distance(scout.transform.position, landing) < .2f;
            if (!leap) Debug.Log($"Recon leap probe: validLanding={landingFound}; result={input.SkillInputResult}; point={landing:F3}");
            double leapCost = mp - actor.Energy;
            double leapCd = scout.SkillOrders.Read(ClassSkills.ReconLeap, Time.timeAsDouble).Seconds;
            bool down = !layered;
            if (layered && leap && command.FloorRules.FloorAt(scout.transform.position) == 2)
            {
                scout.SkillOrders.AdvanceCooldowns(Time.timeAsDouble + 45.01);
                down = Press("Skill R") && input.SubmitAimedSkill(new SkillTarget(origin)) == SkillResult.Applied &&
                    command.FloorRules.FloorAt(scout.transform.position) == 1;
            }
            bool ok = placed && trained && radar && radarCost == 30 && itemRadar && stealth && binocular &&
                leap && down && leapCost == 40 && Math.Abs(leapCd - 45) < .01;
            Debug.Log($"TFCORE{(ReconBalanceSmokeRequested || ReconFloorsSmokeRequested ? "09C" : "04G")}: placement={placed}; ranks={trained}; radar={radar}; radarMP={radarCost:F0}; itemRadar={itemRadar}; stealth={stealth}; binocular={binocular}; leap={leap}; layered={layered}; returned={down}; leapMP={leapCost:F0}; leapCD={leapCd:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyCombatPassivesPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = FindFirstObjectByType<RtsInputController>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Combat passives probe";
            PurchaseProbeRoles(GetComponent<FormationPanel>(), new TraitProfile(800),
                ClassSkills.MachineGunner, ClassSkills.Sniper, ClassSkills.Riot);
            bool deployed = name != null && Press("Add Machine Gunner (4 max)") &&
                Press("Add Sniper (4 max)") && Press("Add Riot Control (4 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!deployed || !command.AcceptsWorldInput || input == null || selection.Units.Count != 3)
            {
                Debug.LogError("TFCORE04F: the three-role formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var machine = selection.Units[0];
            var sniper = selection.Units[1];
            var riot = selection.Units[2];
            var gunner = machine.GetComponent<Combatant>();
            var guard = riot.GetComponent<Combatant>();
            Vector3 origin = new(-1050, 0, -1200);
            bool placed = machine.Navigation.Agent.Warp(origin + Vector3.back * 8) &&
                sniper.Navigation.Agent.Warp(origin) && riot.Navigation.Agent.Warp(origin + Vector3.left * 8);
            float speed = gunner.WalkSpeed;
            float stamina = machine.Navigation.StaminaCapacity;
            double shield = guard.MaximumShield;
            foreach (var unit in selection.Units) unit.Progression.AwardExperience(100000);
            bool trained = Train(machine, 3) && Train(sniper, 2) && Train(riot, 2) &&
                machine.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied &&
                machine.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied &&
                riot.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied;

            var encounter = command.ActiveEncounter;
            var foe = encounter.SpawnResolved(origin + Vector3.right * 12, 10000);
            foe.SetOrder(Order.Stop);
            var agent = foe.GetComponent<UnityEngine.AI.NavMeshAgent>();
            float originalSpeed = agent.speed;
            bool miss = !gunner.Strike(foe, 1, 0, 1, 1, 1).Hit && agent.speed == originalSpeed;
            guard.Strike(foe, 0, 0, 1, 1, 1);
            gunner.Strike(foe, 0, 0, 1, 1, 1);
            float slow = 1 - agent.speed / originalSpeed;

            selection.SelectSingle(machine, false);
            yield return new WaitForSeconds(.15f);
            double baseDamage = gunner.AttackProfile.Minimum;
            double energy = gunner.Energy;
            bool cast = Press("Skill E") && machine.SkillOrders.Result == SkillResult.Applied;
            double now = Time.timeAsDouble;
            double boost = gunner.AttackProfile.Minimum / baseDamage;
            double firepowerCost = energy - gunner.Energy;
            double firepowerCd = machine.SkillOrders.Read(ClassSkills.Firepower, now).Seconds;

            selection.SelectSingle(sniper, false);
            var point = sniper.transform.position + Vector3.forward * 590;
            bool aimed = Press("Toggle Skills") && Press("Skill E") && input.AimingSkill;
            var binocularResult = aimed ? input.SubmitAimedSkill(new SkillTarget(point)) : SkillResult.Unsupported;
            double revealedAt = Time.timeAsDouble;
            var area = encounter.FlareVision.Areas.LastOrDefault();
            bool reveal = binocularResult == SkillResult.Applied &&
                encounter.FlareVision.Covers(point + Vector3.right * 99, revealedAt) &&
                !encounter.FlareVision.Covers(point + Vector3.right * 101, revealedAt) &&
                !encounter.FlareVision.Covers(point, revealedAt + 5);
            if (!reveal) Debug.Log($"Binocular probe: aimed={aimed}; result={binocularResult}; areas={encounter.FlareVision.Areas.Count}; area={area}");
            bool stats = Math.Abs(gunner.WalkSpeed - speed - 1) < .001f &&
                machine.Navigation.StaminaCapacity == stamina + 20 && guard.MaximumShield == shield + 20;
            bool ok = placed && trained && miss && Math.Abs(slow - .1) < .001 && cast &&
                Math.Abs(boost - 1.1) < .001 && firepowerCost == 40 && Math.Abs(firepowerCd - 60) < .01 && reveal && stats;
            Debug.Log($"TFCORE{(ClassBalanceSmokeRequested ? "09A" : "04F")}: placed={placed}; trained={trained}; miss={miss}; slow={slow:P0}; firepower={cast}; multiplier={boost:F2}; MP={firepowerCost:F0}; cooldown={firepowerCd:F2}; reveal={reveal}; trainingStats={stats}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifySupportSkillsPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = FindFirstObjectByType<RtsInputController>();
            var name = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (name != null) name.text = "Support skills probe";
            bool opened = name != null && Press("Add Medic (2 max)") && Press("Add Radio Operator (4 max)") &&
                Press("Add Rifleman (3 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!opened || !command.AcceptsWorldInput || input == null || selection.Units.Count != 3)
            {
                Debug.LogError("TFCORE04E: the three-role formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var medic = selection.Units[0];
            var radio = selection.Units[1];
            var rifle = selection.Units[2];
            var medicActor = medic.GetComponent<Combatant>();
            var radioActor = radio.GetComponent<Combatant>();
            var target = rifle.GetComponent<Combatant>();
            Vector3 center = new(-1050, 0, -1200);
            bool placed = medic.Navigation.Agent.Warp(center) &&
                radio.Navigation.Agent.Warp(center + Vector3.back * 5) &&
                rifle.Navigation.Agent.Warp(center + Vector3.left * 30);
            medic.Progression.AwardExperience(450);
            radio.Progression.AwardExperience(450);
            bool trained = Train(medic, 4) && Train(radio, 3) &&
                radio.Progression.InvestSkill(GrowthSkill.W, 0) == InvestmentResult.Applied;

            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            target.ReceiveFixedAreaDamage(150);
            InflictProbeInjury(target, Injury.Bleeding);
            InflictProbeInjury(target, Injury.Minor);
            InflictProbeInjury(target, Injury.Infection);
            double hp = target.CurrentHealth;
            double mp = medicActor.Energy;
            bool aid = Press("Toggle Skills") && Press("Skill W") && medic.SkillOrders.Result == SkillResult.Applied;
            double healed = target.CurrentHealth - hp;
            double aidCost = mp - medicActor.Energy;
            bool injuries = !target.HasInjury(Injury.Bleeding) && !target.HasInjury(Injury.Minor) && target.HasInjury(Injury.Infection);

            selection.SelectSingle(radio, false);
            bool network = Press("Toggle Skills") && Press("Skill W") &&
                input.SubmitAimedSkill(new SkillTarget(radio.transform.position)) == SkillResult.Preparing;
            if (network)
            {
                double deadline = Time.realtimeSinceStartupAsDouble + 4;
                while (radio.SkillOrders.Result == SkillResult.Preparing && Time.realtimeSinceStartupAsDouble < deadline)
                    yield return null;
                network = radio.SkillOrders.Result == SkillResult.Applied;
            }
            double now = Time.timeAsDouble;
            double networkSeconds = target.RadioNetworkSeconds(now);
            double sourceCd = radio.SkillOrders.Read(ClassSkills.RadioNetwork, now).Seconds;
            double factor = target.SkillCooldownFactorAt(now);

            Vector3 point = radio.transform.position + Vector3.forward * 300;
            int oldAreas = command.ActiveEncounter.FlareVision.Areas.Count;
            bool flare = Press("Toggle Skills") && Press("Skill W") &&
                input.SubmitAimedSkill(new SkillTarget(point)) == SkillResult.Applied &&
                command.ActiveEncounter.FlareVision.Areas.Count == oldAreas + 1;
            double flareCd = radio.SkillOrders.Read(ClassSkills.TrainingFlare, Time.timeAsDouble).Seconds;
            bool ok = placed && trained && aid && healed == 48 && aidCost == 60 && injuries && network &&
                networkSeconds >= 29.9 && sourceCd >= 59.9 && System.Math.Abs(factor - .9) < .001 &&
                flare && command.ActiveEncounter.CanSquadSee(point) && System.Math.Abs(flareCd - 36) < .01;
            Debug.Log($"TFCORE04E: aid={aid}; heal={healed:F0}; aidMP={aidCost:F0}; injuries={injuries}; network={network}; seconds={networkSeconds:F2}; castCD={sourceCd:F2}; factor={factor:F2}; flare={flare}; flareCD={flareCd:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private static bool Train(SquadUnit unit, int stages)
        {
            for (int rank = 0; rank < stages; rank++)
                if (unit.Progression.InvestSkill(GrowthSkill.Training, rank) != InvestmentResult.Applied) return false;
            return true;
        }

        private IEnumerator VerifyMovementPickupPlayer()
        {
            yield return null;
            if (Environment.GetCommandLineArgs().Contains("-tfMovementFloors") &&
                SceneManager.GetActiveScene().name != "Map01Floors")
            {
                if (Application.CanStreamedLevelBeLoaded("Map01Floors")) SceneManager.LoadScene("Map01Floors");
                else
                {
                    Debug.LogError("TFCORE04D: Map01Floors is not included in this build.");
                    Application.Quit(2);
                }
                yield break;
            }
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = FindFirstObjectByType<RtsInputController>();
            var camera = Camera.main;
            bool opened = Press("Use default squad");
            yield return null;
            if (!opened || !command.AcceptsWorldInput || selection.Units.Count < 2 || input == null || camera == null)
            {
                Debug.LogError("TFCORE04D: Map01 did not deploy two units for calibration.");
                Application.Quit(2);
                yield break;
            }

            Application.targetFrameRate = 60;
            Time.captureDeltaTime = 1f / 60;
            var first = selection.Units[0];
            var second = selection.Units[1];
            if (!TryCalibrationGround(first.Navigation, layout.timingStart, out var startOnMesh) ||
                !TryCalibrationGround(first.Navigation, layout.timingEnd, out var endOnMesh) ||
                !TryCalibrationGround(second.Navigation, layout.timingStart + Vector3.right * 8, out var groupStart) ||
                !first.Navigation.Agent.Warp(startOnMesh))
            {
                Debug.LogError($"TFCORE04D: invalid calibration start, end or group point in {SceneManager.GetActiveScene().name}.");
                Application.Quit(2);
                yield break;
            }

            selection.SelectSingle(first, false);
            yield return null;
            Vector2 start = MapRoute.Flat(first.transform.position);
            Debug.Log($"TFCORE04D fixture: scene={SceneManager.GetActiveScene().name}; start={startOnMesh:F3}; " +
                $"actual={first.transform.position:F3}; end={endOnMesh:F3}; weather={command.ActiveEncounter.Weather.Active.Kind}; " +
                $"cap={first.Navigation.Agent.speed:F3}.");
            Vector2 destination = FocusProbeCamera(camera, endOnMesh);
            double issuedAt = -1;
            command.MoveIssued += RecordAcceptance;
            double click = Time.realtimeSinceStartupAsDouble;
            double started = Time.timeAsDouble;
            int clickFrame = Time.frameCount;
            input.IssueWorldMove(destination);
            command.MoveIssued -= RecordAcceptance;

            double firstMotion = -1;
            double firstMotionSim = -1;
            float firstSpeed = 0;
            int firstFrames = -1;
            Vector2 previous = start;
            double previousTime = started;
            while (Time.timeAsDouble - started < 14)
            {
                yield return null;
                var current = MapRoute.Flat(first.transform.position);
                double now = Time.timeAsDouble;
                float step = Vector2.Distance(previous, current);
                if (firstMotion < 0 && step > .01f)
                {
                    firstMotion = Time.realtimeSinceStartupAsDouble;
                    firstMotionSim = now;
                    // Ignore vertical mesh settling; measure the first horizontal simulation step.
                    firstSpeed = step / (float)(now - previousTime);
                    firstFrames = Time.frameCount - clickFrame;
                }
                previous = current;
                previousTime = now;
                if (Vector3.Distance(first.transform.position, endOnMesh) <= .35f) break;
            }

            double travel = Time.timeAsDouble - started;
            float actualDistance = Vector2.Distance(start, MapRoute.Flat(first.transform.position));
            float remaining = Vector3.Distance(first.transform.position, endOnMesh);
            bool moved = issuedAt >= click && firstFrames is >= 1 and <= 2 && firstSpeed >= 29.5f &&
                travel >= 9.8 && travel <= 10.3 && remaining <= .35f;
            command.Issue(Order.Stop);
            Vector3 stoppedAt = first.transform.position;
            yield return null;
            bool stopped = (first.transform.position - stoppedAt).sqrMagnitude < .001f &&
                first.Navigation.Agent.velocity.sqrMagnitude < .001f;

            if (!first.Navigation.Agent.Warp(startOnMesh) || !second.Navigation.Agent.Warp(groupStart))
            {
                Debug.LogError("TFCORE04D: failed to place the calibration group on the resolved NavMesh points.");
                Application.Quit(2);
                yield break;
            }

            selection.SelectSingle(second, true);
            yield return null;
            Vector2 groupFirstBefore = MapRoute.Flat(first.transform.position);
            Vector2 groupSecondBefore = MapRoute.Flat(second.transform.position);
            double groupTime = Time.timeAsDouble;
            var group = command.MoveSelected(layout.timingStart + Vector3.forward * 35);
            float groupFirstSpeed = 0, groupSecondSpeed = 0;
            for (int frame = 0; frame < 3 && (groupFirstSpeed == 0 || groupSecondSpeed == 0); frame++)
            {
                yield return null;
                double now = Time.timeAsDouble;
                float stepTime = (float)(now - groupTime);
                var firstPosition = MapRoute.Flat(first.transform.position);
                var secondPosition = MapRoute.Flat(second.transform.position);
                float firstStep = Vector2.Distance(groupFirstBefore, firstPosition);
                float secondStep = Vector2.Distance(groupSecondBefore, secondPosition);
                if (groupFirstSpeed == 0 && firstStep > .01f) groupFirstSpeed = firstStep / stepTime;
                if (groupSecondSpeed == 0 && secondStep > .01f) groupSecondSpeed = secondStep / stepTime;
                groupFirstBefore = firstPosition;
                groupSecondBefore = secondPosition;
                groupTime = now;
            }
            bool groupMoved = group.MovedCount == 2 && groupFirstSpeed > 29 && groupSecondSpeed > 29 &&
                Vector3.Distance(first.Navigation.Destination, second.Navigation.Destination) > 1.3f;
            command.Issue(Order.Stop);

            var encounter = command.ActiveEncounter;
            var crate = encounter.SupplyCrates.FirstOrDefault(item => !item.IsEmpty && item.Equipment == null && !item.ContainsInfectionCure);
            bool pickupWarp = crate != null && first.Navigation.Agent.Warp(crate.Position + Vector3.back * 9);
            bool picked = false;
            bool failureReported = false;
            bool approached = false;
            if (pickupWarp)
            {
                SupplyActionResult latest = default;
                void TrackPickup(SupplyActionResult result, SquadUnit _) => latest = result;
                command.TargetedSupplyChanged += TrackPickup;
                var marker = FocusProbeCamera(camera, crate.Position + Vector3.up * .5f);
                input.IssueWorldMove(marker);
                approached = latest == SupplyActionResult.ApproachingPickup && !crate.IsEmpty && !second.Navigation.HasDestination;
                for (float limit = Time.time + 6; first.SkillOrders.Pending > 0 && Time.time < limit;) yield return null;
                picked = latest == SupplyActionResult.Collected && crate.IsEmpty && first.Inventory.Count(command.TreatmentId) == 1 &&
                    second.Inventory.Count(command.TreatmentId) == 0 && crate.InRange(first.transform.position);
                input.IssueWorldMove(marker);
                failureReported = latest == SupplyActionResult.EmptyCrate && first.Inventory.Count(command.TreatmentId) == 1;
                command.TargetedSupplyChanged -= TrackPickup;
            }
            bool ok = moved && stopped && groupMoved && approached && picked && failureReported;
            Debug.Log(FormattableString.Invariant($"TFCORE04D: commandMs={(issuedAt - click) * 1000:F3}; motionMs={(firstMotion - click) * 1000:F3}; motionSimMs={(firstMotionSim - started) * 1000:F3}; firstMotionFrames={firstFrames}; firstSpeed={firstSpeed:F3}; distance={actualDistance:F3}; travelSim={travel:F3}; stopped={stopped}; group={groupMoved}; groupFirstSpeed={groupFirstSpeed:F3}; groupSecondSpeed={groupSecondSpeed:F3}; approach={approached}; pickup={picked}; emptyRejected={failureReported}; pass={ok}."));
            Application.Quit(ok ? 0 : 2);

            void RecordAcceptance(MoveCommandResult result)
            {
                if (result.Status == MoveCommandStatus.Success) issuedAt = Time.realtimeSinceStartupAsDouble;
            }
        }

        internal static bool TryCalibrationGround(UnitNavigation navigation, Vector3 marker, out Vector3 point)
        {
            point = default;
            // Layout markers sit on the authored plane; baked ground can be higher.
            // Use the route audit's vertical lookup and keep the original 0.2 m horizontal tolerance.
            Vector2 authored = MapRoute.Flat(marker);
            if (!MapRoute.TryGround(authored, out var bakedGround) ||
                !navigation.TrySpawnPosition(bakedGround, .2f, out var candidate) ||
                (MapRoute.Flat(candidate) - authored).sqrMagnitude > .2f * .2f) return false;
            point = candidate;
            return true;
        }

        private static Vector2 FocusProbeCamera(Camera camera, Vector3 point)
        {
            camera.transform.SetPositionAndRotation(point + Vector3.up * 120, Quaternion.Euler(90, 0, 0));
            return camera.WorldToScreenPoint(point);
        }

        private IEnumerator VerifyRevivalPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = FindFirstObjectByType<RtsInputController>();
            var nameField = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (nameField != null) nameField.text = "Revival probe";
            bool chosen = nameField != null && Press("Add Medic (2 max)") && Press("Add Rifleman (3 max)") &&
                Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!chosen || !command.AcceptsWorldInput || selection.Units.Count != 2)
            {
                Debug.LogError("TFCORE04C: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var medic = selection.Units[0];
            var ally = selection.Units[1];
            var target = ally.GetComponent<Combatant>();
            var healer = medic.GetComponent<Combatant>();
            var box = new ItemInstance(ItemDefinition.MagazineBox);
            medic.Progression.AwardExperience(1000);
            bool setup = medic.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied &&
                medic.Progression.InvestSkill(GrowthSkill.R, 0) == InvestmentResult.Applied &&
                medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200)) &&
                ally.Navigation.Agent.Warp(new Vector3(-1050, 0, -1194)) && ally.Inventory.TryStore(box);
            selection.SelectSingle(medic, false);
            yield return new WaitForSeconds(.15f);
            target.ReceiveFixedAreaDamage(130);
            InflictProbeInjury(target, Injury.Critical);
            double health = target.CurrentHealth;
            bool aimed = setup && input != null && Press("Skill Q") &&
                input.SubmitAimedSkill(new SkillTarget(default, target)) == SkillResult.Moving;
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;) yield return null;
            float treatmentDistance = Vector3.Distance(healer.transform.position, target.transform.position);
            bool treated = aimed && medic.SkillOrders.Result == SkillResult.Applied && !target.ActionBlocked &&
                target.CurrentHealth >= Math.Min(target.Maximum, health + 150) && treatmentDistance <= 1;

            target.Damage(99999);
            var position = Camera.main.WorldToScreenPoint(target.transform.position + Vector3.up * .25f);
            bool picked = command.ActiveEncounter.PickCorpse(Camera.main, position) == target;
            var corpse = new SkillTarget(default, target);
            bool recovered = picked && command.RecoverCorpse(target, false) == SkillResult.Applied && medic.Inventory.At(0) == box;
            bool moved = medic.Navigation.Agent.Warp(new Vector3(-1050, 0, -1200));
            double reviveMp = healer.Energy;
            bool started = moved && Press("Skill R") && input.SubmitAimedSkill(corpse) == SkillResult.Moving;
            bool prepared = false;
            for (float end = Time.time + 8; medic.SkillOrders.Pending > 0 && Time.time < end;)
            {
                if (medic.SkillOrders.Result == SkillResult.Preparing && target.IsSquadCorpse && healer.Energy >= reviveMp &&
                    medic.SkillOrders.Read(ClassSkills.Resurrection, Time.timeAsDouble).Seconds == 0)
                    prepared = true;
                yield return null;
            }
            float revivalDistance = Vector3.Distance(healer.transform.position, target.transform.position);
            bool revived = started && prepared && medic.SkillOrders.Result == SkillResult.Applied && target.Alive &&
                System.Math.Abs(target.CurrentHealth - 75) < .2 && target.Shield == 0 && target.Energy < .15 && ally.Inventory.At(0) == null &&
                medic.Inventory.At(0) == box && revivalDistance <= 1;
            bool ok = treated && recovered && revived;
            Debug.Log($"TFCORE04C: treatment={treated}; treatmentDistance={treatmentDistance:F3}; corpseMarker={picked}; recovery={recovered}; unpaidCast={prepared}; revival={revived}; revivalDistance={revivalDistance:F3}; HP={target.Health}; MP={target.Energy:F2}; shield={target.Shield:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyClassSkillPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var nameField = GameObject.Find("Team Name")?.GetComponent<InputField>();
            if (nameField != null) nameField.text = "Class skill probe";
            bool chosen = nameField != null && Press("Add Rifleman (3 max)") && Press("Add Medic (2 max)") &&
                Press("Add Scout (4 max)") && Press("Leader 1") && Press("Start combat");
            yield return null;
            if (!chosen || !command.AcceptsWorldInput || selection.Units.Count != 3)
            {
                Debug.LogError("TFCORE04B: formation did not deploy with three roles.");
                Application.Quit(2);
                yield break;
            }

            var member = selection.Units[1];
            var medic = member.GetComponent<Combatant>();
            member.Progression.AwardExperience(250);
            bool trained = member.Progression.InvestSkill(GrowthSkill.Q, 0) == InvestmentResult.Applied &&
                member.Progression.InvestSkill(GrowthSkill.W, 0) == InvestmentResult.Applied &&
                member.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied;
            selection.SelectSingle(member, false);
            yield return new WaitForSeconds(.15f);
            medic.ReceiveFixedAreaDamage(220);
            InflictProbeInjury(medic, Injury.Infection);
            InflictProbeInjury(medic, Injury.LegFracture);
            double hp = medic.CurrentHealth;
            double mp = medic.Energy;
            bool treated = Press("Skill Q") && Press("Skill Q") && medic.HasInjury(Injury.Infection) && !medic.HasInjury(Injury.LegFracture);
            double healing = medic.CurrentHealth - hp;
            double aidCost = mp - medic.Energy;
            double cooldown = member.SkillOrders.Read(ClassSkills.FirstAid, Time.timeAsDouble).Seconds;
            hp = medic.CurrentHealth;
            bool cured = Press("Skill W") && Press("Skill W") && !medic.HasInjury(Injury.Infection) && medic.CurrentHealth == hp && medic.MedicRecoveryAt(Time.timeAsDouble).Rate == 2;
            float movement = medic.WalkSpeed;
            float interval = medic.AttackInterval;
            bool stimulated = Press("Skill E") && Press("Skill E") && Mathf.Approximately(medic.WalkSpeed, movement + .5f) &&
                Mathf.Approximately(medic.AttackInterval, interval - .05f);

            var scout = selection.Units[2];
            var scoutActor = scout.GetComponent<Combatant>();
            bool unlocked = scout.Progression.InvestSkill(GrowthSkill.E, 0) == InvestmentResult.Applied;
            selection.SelectSingle(scout, false);
            yield return new WaitForSeconds(.15f);
            double initial = scoutActor.Energy;
            bool radar = Press("Skill E") && scoutActor.ItemRadarActive && scoutActor.Energy == initial &&
                command.ActiveEncounter.SupplyCrates.Any(command.ActiveEncounter.DetectsSupplyWithRadar);
            scoutActor.AdvanceClassSkills(Time.timeAsDouble, 2);
            double drained = initial - scoutActor.Energy;
            bool radarOff = Press("Skill E") && !scoutActor.ItemRadarActive;
            bool ok = trained && treated && healing == 150 && aidCost == 60 && cooldown >= 19.9 &&
                cured && stimulated && unlocked && radar && drained == 2 && radarOff;
            Debug.Log($"TFCORE{(MedicBalanceSmokeRequested ? "09B" : "04B")}: firstAid={treated}; healing={healing:F0}; MP={aidCost:F0}; CD={cooldown:F2}; infectionSeparate={cured}; stimulant={stimulated}; radar={radar}; radarDrain={drained:F0}; radarOff={radarOff}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private static void InflictProbeInjury(Combatant actor, Injury injury)
        {
            float[] weights = new float[InjuryRules.Count];
            weights[(int)injury] = 1;
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true,
                injuryProfile: new InjuryProfile { overrideChance = true, chance = 1, weights = weights });
        }

        private IEnumerator VerifySkillPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            yield return new WaitForSeconds(.15f);
            bool unlocked = command.InvestSkill(unit, GrowthSkill.Training, 0) == InvestmentResult.Applied;
            actor.ReceiveDirectHealthDamage(60);
            double health = actor.CurrentHealth;
            double energy = actor.Energy;
            bool activated = Press("Toggle Skills") && Press("Skill Q");
            var state = unit.SkillOrders.Read(SkillCatalog.SelfAid, Time.timeAsDouble);
            bool ok = opened && command.AcceptsWorldInput && unlocked && activated &&
                unit.SkillOrders.Result == SkillResult.Applied && actor.CurrentHealth == health + 25 &&
                actor.Energy == energy - 20 && state.Charges == 0 && state.Seconds >= 29.9;
            Debug.Log($"TFCORE04A: formation={opened}; unlocked={unlocked}; activated={activated}; healing={actor.CurrentHealth - health}; MP={energy - actor.Energy}; cooldown={state.Seconds:F2}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyEquipmentPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var farm = encounter?.Farming;
            if (!opened || !command.AcceptsWorldInput || farm == null)
            {
                Debug.LogError("TFCORE03D: formation did not deploy with farming.");
                Application.Quit(2);
                yield break;
            }

            int initial = farm.Spawned;
            int initialConsumables = farm.SpawnedConsumables;
            int fixedCount = encounter.SupplyCrates.Count - initial;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            var crate = encounter.SupplyCrates.Skip(fixedCount).FirstOrDefault(item => item.Equipment?.Kind == ItemKind.Part);
            bool pickup = crate != null && unit.Navigation.Agent.Warp(crate.Position) && Press("Take Treatment Button") && crate.IsEmpty;
            var part = unit.Inventory.At(0);
            bool started = pickup && part?.Definition.Part != null && Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(1.1f);
            bool mounted = started && part == unit.Inventory.At(UnitInventory.PrimarySlot).Attached(part.Definition.Part.Value.Class);
            var boost = new ItemInstance(EquipmentContent.Find("guard-up"));
            double baseline = actor.Defense;
            bool used = unit.Inventory.TryStore(boost) && Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(.6f);
            bool boosted = used && actor.Defense == baseline + 20 && boost.Owner == null;
            encounter.AdvanceFarm(210);
            bool ok = mounted && boosted && fixedCount == command.EncyclopediaEquipment.Supplies.FixedPlacementCount && farm.GuaranteedRolls == 140 && farm.Cycles == 2;
            Debug.Log($"TFCORE03D: start={initial}; start consumables={initialConsumables}; fixed={fixedCount}; total={farm.Spawned}; total consumables={farm.SpawnedConsumables}; draws={farm.GuaranteedRolls}; missing={farm.MissingDefinitions}; unplaced={farm.Unplaced}; pickup={pickup}; mounted={mounted}; boosted={boosted}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyFarmPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            var encounter = command.ActiveEncounter;
            var farm = encounter?.Farming;
            if (!opened || !command.AcceptsWorldInput || farm == null)
            {
                Debug.LogError("TFCORE03C: formation did not deploy with farming.");
                Application.Quit(2);
                yield break;
            }

            int initial = farm.Spawned;
            int initialConsumables = farm.SpawnedConsumables;
            int fixedCount = encounter.SupplyCrates.Count - initial;
            var crate = encounter.SupplyCrates.Skip(fixedCount).FirstOrDefault(item => item.Equipment == ItemDefinition.MagazineBox);
            var member = selection.Units[0];
            selection.SelectSingle(member, false);
            bool pickup = crate != null && member.Navigation.Agent.Warp(crate.Position) &&
                Press("Take Treatment Button") && crate.IsEmpty && member.Inventory.At(0)?.BoxCount == 4;
            encounter.AdvanceFarm(210);
            bool ok = pickup && fixedCount == command.EncyclopediaEquipment.Supplies.FixedPlacementCount && initial > 0 &&
                farm.GuaranteedRolls == 140 && farm.Spawned > initial && farm.Cycles == 2;
            Debug.Log($"TFCORE03C: start={initial}; start consumables={initialConsumables}; fixed={fixedCount}; total={farm.Spawned}; total consumables={farm.SpawnedConsumables}; draws={farm.GuaranteedRolls}; missing={farm.MissingDefinitions}; unplaced={farm.Unplaced}; pickup={pickup}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyLogisticsPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            if (!opened || !command.AcceptsWorldInput)
            {
                Debug.LogError("TFCORE03B: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }

            var source = selection.Units[0];
            var target = selection.Units[1];
            selection.SelectSingle(source, false);
            bool picked = source.Navigation.Agent.Warp(new Vector3(-1055, 0, -1106)) &&
                Press("Take Treatment Button") && source.Inventory.At(0)?.BoxCount == 4;
            bool used = picked && Press("Inventory F1") && source.Inventory.ReserveCount == 12 &&
                source.Inventory.At(0).BoxCount == 0;
            bool stocked = used && source.Navigation.Agent.Warp(new Vector3(-1053, 0, -1112)) &&
                Press("Take Treatment Button") && source.Inventory.At(0).BoxCount == 15;
            float speed = source.Navigation.Agent.speed;
            target.Navigation.Agent.Warp(source.transform.position + Vector3.right * 7);
            bool moved = stocked && command.TransferInventory(source, target, 0, 1) == SupplyActionResult.ItemsTransferred &&
                target.Inventory.At(0)?.BoxCount == 15;
            bool ok = moved && source.Inventory.ReserveCount == 17 && Mathf.Approximately(speed, 29);
            Debug.Log($"TFCORE03B: box picked={picked}; used={used}; reserve={source.Inventory.ReserveCount}; speed={speed}; transferred={moved}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyInventoryPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            bool opened = Press("Use default squad");
            yield return null;
            if (!opened || !command.AcceptsWorldInput)
            {
                Debug.LogError("TFCORE03A: formation did not deploy.");
                Application.Quit(2);
                yield break;
            }
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            bool picked = Press("Take Treatment Button") && unit.Inventory.Quantity(0) == 1;
            actor.ReceiveDirectHealthDamage(50);
            bool used = Press("Inventory F1") && unit.Inventory.IsUsing;
            yield return new WaitForSeconds(1.1f);
            bool ok = picked && used && actor.CurrentHealth == actor.Maximum && unit.Inventory.Quantity(0) == 0 &&
                unit.Inventory.TotalSlots == 8 && unit.Inventory.Quantity(UnitInventory.ReserveSlot) == 8 &&
                unit.Inventory.At(UnitInventory.PrimarySlot).LoadedMagazines == 1;
            Debug.Log($"TFCORE03A: slots={unit.Inventory.TotalSlots}; reserves={unit.Inventory.Quantity(UnitInventory.ReserveSlot)}; pickup={picked}; treatment={used}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyInjuryPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            actor.ReceiveFixedAreaDamage(40);
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true, injuryDraw: .68);
            bool injured = actor.HasInjury(Injury.LegFracture) && !actor.CanSprintOrJump;
            yield return new WaitForSeconds(.15f);
            double before = actor.InjuryRemaining(Injury.LegFracture);
            actor.ReceiveAttack(new AttackProfile(1, 1), 1, 0, 0, 1, 0, true, injuryDraw: .68);
            bool refreshed = actor.InjuryRemaining(Injury.LegFracture) > before;
            float injuredSpeed = unit.Navigation.Agent.speed;
            var item = new TreatmentDefinition { id = command.TreatmentId, healthRestored = 150 };
            bool started = injured && unit.Inventory.TryStore(item) && command.UseTreatment() == SupplyActionResult.Treating;
            yield return new WaitForSeconds(1.1f);
            bool ok = started && refreshed && !actor.HasInjury(Injury.LegFracture) && unit.Inventory.Count(item.id) == 0 &&
                Mathf.Approximately(injuredSpeed, 27) && Mathf.Approximately(unit.Navigation.Agent.speed, 30);
            Debug.Log($"TFCORE02B: same injury refreshed={refreshed}; injured speed={injuredSpeed}; treated speed={unit.Navigation.Agent.speed}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyDamagePlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var actor = selection.Units[0].GetComponent<Combatant>();
            var attack = actor.ReceiveAttack(new AttackProfile(300, 300), 1, 0, 0, 1, 0);
            var area = selection.Units[1].GetComponent<Combatant>().ReceiveFixedAreaDamage(300);
            bool ok = attack.HealthLoss == 0 && actor.CurrentHealth == 300 && actor.Shield == 0 && area.HealthLoss == 260;
            Debug.Log($"TFCORE02A: defense={actor.Defense}; shield after attack={actor.Shield}; HP after attack={actor.CurrentHealth}; fixed HP loss={area.HealthLoss}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyPresetPlayer()
        {
            yield return null;
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            var input = GameObject.Find("Team Name")?.GetComponent<InputField>();
            bool ok = input != null;
            if (ok) input.text = "TF-CORE-01C";
            ok = ok && Press("Add Rifleman (3 max)") && Press("Add Medic (2 max)") &&
                Press("Leader 1") && Press("Formation Plan 1") && ChooseHealth() &&
                Press("Growth Plan Auto") && Press("Growth Plan Close") && Press("Start combat");
            yield return null;
            if (ok && command.AcceptsWorldInput)
            {
                var unit = selection.Units[0];
                var actor = unit.GetComponent<Combatant>();
                selection.SelectSingle(unit, false);
                ok = actor.Maximum == 325 && unit.Progression.AttributePoints == 0 &&
                    selection.Units[1].Progression.AttributePoints == 1 && Press("Unit Details Button") &&
                    Press("Growth Panel Button") && Press("Open Growth Plan") && !Press("Growth Plan AP 1");
                Debug.Log($"TFCORE01C: HP={actor.Maximum}; AP={unit.Progression.AttributePoints}; pass={ok}.");
            }
            else
            {
                ok = false;
                Debug.LogError("TFCORE01C: could not deploy through the formation plan.");
            }
            Application.Quit(ok ? 0 : 2);
        }

        private static bool ChooseHealth()
        {
            var control = GameObject.Find("Growth Plan AP 1")?.GetComponent<Button>();
            if (control == null) return false;
            var label = control.GetComponentInChildren<Text>();
            for (int i = 0; i < GrowthInvestment.AttributeCount && !label.text.EndsWith("—"); i++)
                control.onClick.Invoke();
            return label.text.EndsWith("—") && Press("Growth Plan AP 1");
        }

        private IEnumerator VerifyGrowthPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            selection.SelectSingle(unit, false);
            Press("Unit Details Button");
            Press("Growth Panel Button");
            bool ap = Press("Invest Health");
            Press("Growth SP Tab");
            bool sp = Press("Invest Q");
            bool ok = ap && sp && actor.Maximum == 325 &&
                unit.Progression.AttributeRank(GrowthAttribute.Health) == 1 &&
                unit.Progression.SkillRank(GrowthSkill.Q) == 1 &&
                unit.Progression.AttributePoints == 0 && unit.Progression.SkillPoints == 0 &&
                selection.Units[1].Progression.AttributePoints == 1 && selection.Units[1].Progression.SkillPoints == 1;
            Debug.Log($"TFCORE01B: HP={actor.Maximum}; Q rank={unit.Progression.SkillRank(GrowthSkill.Q)}; AP={unit.Progression.AttributePoints}; SP={unit.Progression.SkillPoints}; pass={ok}.");
            Application.Quit(ok ? 0 : 2);
        }

        private static bool Press(string name)
        {
            var control = GameObject.Find(name);
            if (control == null || !control.TryGetComponent<Button>(out var button) || !button.interactable)
                return false;
            button.onClick.Invoke();
            return true;
        }

        private IEnumerator VerifyCorePlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var unit = selection.Units[0];
            var actor = unit.GetComponent<Combatant>();
            var encounter = command.ActiveEncounter;
            var enemy = encounter.Spawn(layout.formationStart + Vector3.forward * 15);
            if (enemy == null)
            {
                Debug.LogError("TFCORE01A: no ground at the test defeat position.");
                Application.Quit(2);
                yield break;
            }

            enemy.Damage(int.MaxValue);
            selection.SelectSingle(unit, false);
            bool ok = actor.Maximum == 300 && actor.MaximumEnergy == 200 &&
                Mathf.Approximately(unit.Navigation.Agent.speed, 30) && unit.Progression.Experience == .425m &&
                unit.Progression.SkillPoints == 1 && unit.Progression.AttributePoints == 1;
            Debug.Log(FormattableString.Invariant($"TFCORE01A: HP={actor.Maximum}; MP={actor.MaximumEnergy}; walk={unit.Navigation.Agent.speed}m/s; XP={unit.Progression.Experience}; SP={unit.Progression.SkillPoints}; AP={unit.Progression.AttributePoints}; pass={ok}."));
            Application.Quit(ok ? 0 : 2);
        }

        private IEnumerator VerifyLayeredPlayer()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;
            var floors = command.FloorRules;
            if (floors == null)
            {
                Debug.LogError("MAP01C: layer preview is unavailable.");
                Application.Quit(2);
                yield break;
            }

            var unit = selection.Units[0];
            selection.SelectSingle(unit, false);
            Vector3 annex = layout.AnnexOrigin;
            float started = Time.time;
            for (int floor = 2; floor <= 3; floor++)
            {
                Vector3 destination = annex + Vector3.up * ((floor - 1) * layout.floorHeight);
                if (command.MoveSelected(destination).Status != MoveCommandStatus.Success)
                {
                    Debug.LogError($"MAP01C: no complete route to floor {floor}.");
                    Application.Quit(2);
                    yield break;
                }

                float deadline = Time.time + 25;
                while (Vector3.Distance(unit.transform.position, destination) > .65f && Time.time < deadline)
                    yield return null;
                if (Vector3.Distance(unit.transform.position, destination) > .65f || floors.FloorAt(unit.transform.position) != floor)
                {
                    Debug.LogError($"MAP01C: floor {floor} was not reached.");
                    Application.Quit(2);
                    yield break;
                }
                Debug.Log(FormattableString.Invariant($"MAP01C: reached floor {floor} at {Time.time - started:0.00}s."));
            }

            Vector3 marker = annex + new Vector3(-6, layout.floorHeight, 0);
            var placement = floors.RequestPlacement(marker);
            var duplicate = floors.RequestPlacement(marker);
            Debug.Log($"MAP01C: {Screen.width}x{Screen.height}; placement={placement}; duplicate={duplicate}.");
            Application.Quit(placement == MapPlacementResult.Placed && duplicate == MapPlacementResult.Occupied ? 0 : 2);
        }

        private IEnumerator Measure()
        {
            var command = GetComponent<UnitCommand>();
            var selection = GetComponent<UnitSelection>();
            while (!command.AcceptsWorldInput) yield return null;

            var unit = selection.Units[0];
            var agent = unit.Navigation.Agent;
            if (!agent.Warp(layout.timingStart))
            {
                Debug.LogError("MAP01A measurement start is not walkable.");
                Application.Quit(2);
                yield break;
            }

            selection.SelectSingle(unit, false);
            if (command.MoveSelected(layout.timingEnd).Status != MoveCommandStatus.Success)
            {
                Debug.LogError("MAP01A measurement route could not be issued.");
                Application.Quit(2);
                yield break;
            }

            var samples = new List<float>(4096);
            double launched = Time.realtimeSinceStartupAsDouble;
            float runStart = Time.time;
            Vector3? firstAtSpeed = null;
            float atSpeedStart = 0, atSpeedDistance = 0, atSpeedSeconds = 0;
            float arrivalSeconds = -1;
            int focusedFrames = 0;
            while (Time.realtimeSinceStartupAsDouble - launched < 25)
            {
                yield return null;
                samples.Add(Time.unscaledDeltaTime * 1000);
                if (Application.isFocused) focusedFrames++;
                if (agent.velocity.magnitude >= layout.WalkMetersPerSecond * .98f)
                {
                    if (firstAtSpeed == null)
                    {
                        firstAtSpeed = unit.transform.position;
                        atSpeedStart = Time.time;
                    }

                    atSpeedDistance = Vector3.Distance(firstAtSpeed.Value, unit.transform.position);
                    atSpeedSeconds = Time.time - atSpeedStart;
                }
                if (arrivalSeconds < 0 && Vector3.Distance(unit.transform.position, layout.timingEnd) <= .35f)
                    arrivalSeconds = Time.time - runStart;
            }

            samples.Sort();
            float speed = atSpeedSeconds > 0 ? atSpeedDistance / atSpeedSeconds : 0;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "MAP01A {0}x{1}; {2}; {3}; samples={4}; avg={5:F3} ms; p95={6:F3} ms; p99={7:F3} ms; " +
                "distance={8:F1} m; arrival={9:F3} s (incl. accel); cruise={10:F2} m/s; normalized300m={11:F3} s; " +
                "allies={12}; enemies=0; vSync={13}; mode={14}; targetFPS={15}; focusedFrames={16}",
                Screen.width, Screen.height, SystemInfo.processorType, SystemInfo.graphicsDeviceName, samples.Count, samples.Average(),
                Percentile(samples, .95f), Percentile(samples, .99f), Vector3.Distance(layout.timingStart, layout.timingEnd),
                arrivalSeconds, speed, speed > 0 ? 300 / speed : 0, selection.Units.Count, QualitySettings.vSyncCount,
                Screen.fullScreenMode, Application.targetFrameRate, focusedFrames));
            Application.Quit(arrivalSeconds < 0 ? 2 : 0);
        }

        private static float Percentile(List<float> sorted, float p) => sorted[Mathf.CeilToInt(p * sorted.Count) - 1];
    }
}
