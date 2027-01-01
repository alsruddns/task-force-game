using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private static string InstallationName(InstalledStructure site) =>
            site.Item?.Definition is { } item ? UiText.ItemName(item) :
                UiText.Get(site.Kind == InstallationKind.ReconRadar ? "Qa21TrainingSignal" : ClassSkills.EngineerBarricade.LabelKey);

        private void DrawTrainingSupply(DevelopmentRosterMember member)
        {
            var schedule = roster.SupplySchedule;
            double elapsed = roster.Environment.Elapsed;
            int tier = schedule.TierPolicy.MaximumTierAt(elapsed);
            int remaining = (int)System.Math.Ceiling(schedule.NextSeconds - elapsed);
            GUILayout.Label($"{Local("훈련 정기 보급", "Training supply rotation")} · LV{tier} · " +
                $"{Local("다음", "Next")} {UiText.MinutesSeconds(remaining)}");
            GUILayout.Label(Local("고정 지점에 허용 품목만 생성합니다.", "Only permitted items drop at fixed sites."));
            if (command.DevelopmentGearRequestChoosing)
            {
                GUILayout.Label(Local("선택한 분류의 Map01 추첨 규칙을 사용합니다. 도감 기록은 장착할 수 없습니다.",
                    "Map01 draws within the chosen category. Catalog records cannot be equipped."));
                if (GUILayout.Button(ArmorRequestLabel))
                    command.SelectDevelopmentGearRequestGroup(DevelopmentGearGroup.Armor);
                if (GUILayout.Button(PartRequestLabel))
                    command.SelectDevelopmentGearRequestGroup(DevelopmentGearGroup.Parts);
                if (GUILayout.Button(CatalogRequestLabel))
                    command.SelectDevelopmentGearRequestGroup(DevelopmentGearGroup.CatalogRecords);
                if (GUILayout.Button(Local("장비 선택 취소", "Cancel gear selection"))) command.CancelDevelopmentSupply();
            }
            else if (command.DevelopmentSupplyAiming)
            {
                if (command.DevelopmentGearRequestGroup == DevelopmentGearGroup.Armor)
                    GUILayout.Label(ArmorRequestLabel);
                else if (command.DevelopmentGearRequestGroup == DevelopmentGearGroup.Parts)
                    GUILayout.Label(PartRequestLabel);
                else if (command.DevelopmentGearRequestGroup == DevelopmentGearGroup.CatalogRecords)
                    GUILayout.Label(CatalogRequestLabel);
                if (command.DevelopmentGearRollUnavailable)
                    GUILayout.Label(Local("추첨 품목은 현재 훈련 보급 대상에서 제외됩니다. 보급 비용은 소비되지 않았습니다.",
                        "The drawn item is outside the training delivery pool. No supply cost was spent."));
                GUILayout.Label(Local("맵 좌클릭 위치 지정 · 우클릭 또는 Esc 취소", "Left click a map location · right click or Esc to cancel"));
                if (GUILayout.Button(Local("지정 취소", "Cancel location"))) command.CancelDevelopmentSupply();
            }
            else if (member.PendingRadioSlot is { } radioSlot)
            {
                string label = UiText.Get(DevelopmentRosterMember.RadioSkill(radioSlot).LabelKey);
                GUILayout.Label($"{label} · {member.RadioPreparationRemaining:0.0}s");
                if (GUILayout.Button(Local("지원 준비 취소", "Cancel support preparation")))
                {
                    if (radioSlot == GrowthSkill.W) command.CancelDevelopmentSupport();
                    else command.CancelDevelopmentSupply();
                }
            }
            else if (member.Logistics?.SupplyPending == true)
            {
                if (member.Logistics.PendingGearId is string gearId) GUILayout.Label(GearRequestName(gearId));
                GUILayout.Label($"{Local("보급 도착", "Supplies arrive in")} {member.Logistics.SupplyRemaining(member.Clock):0.0}s");
                if (GUILayout.Button(Local("보급 취소", "Cancel delivery"))) command.CancelDevelopmentSupply();
            }
            if (command.DevelopmentSupplies.Count > 0 || command.DevelopmentFixedSupplies.Count > 0 ||
                command.DevelopmentScheduledSupplies.Count > 0 || command.DevelopmentDroppedGear.Count > 0)
            {
                GUILayout.Label(Local("같은 층에서 보급품 가까이 이동해 획득하세요.",
                    "Move near the supplies on the same floor to collect them."));
                GUI.enabled = command.DevelopmentSkillMember != null;
                if (GUILayout.Button(Local("근처 보급품 획득", "Take nearby supplies"))) command.TakeDevelopmentSupply();
                GUI.enabled = true;
            }
            DrawDevelopmentObjectRemoval();
            if (command.DevelopmentPickupResult is SupplyActionResult result)
            {
                GUILayout.Label(result switch
                {
                    SupplyActionResult.Collected => Local("획득 완료", "Collected"),
                    SupplyActionResult.InventoryFull => Local("인벤토리 공간 부족", "Inventory full"),
                    _ => Local("같은 층의 가까운 보급품과 대원 한 명이 필요합니다.", "Select one squad member near supplies on the same floor.")
                });
            }
        }

        private string CatalogRequestLabel => Local("장비 도감 소유 기록 추첨", "Equipment catalog ownership draw");
        private string PartRequestLabel => Local("파츠 보급 추첨", "Loose part supply draw");
        private string ArmorRequestLabel => Local("방어구 보급 추첨", "Armor supply draw");

        private void DrawDevelopmentObjectRemoval()
        {
            if (InvestmentOpen || command.DevelopmentTrainingPaused) return;
            if (command.DevelopmentRemovalPending)
            {
                GUILayout.Label(Local("선택한 훈련 오브젝트를 제거할까요?", "Remove the selected training object?"));
                if (GUILayout.Button(Local("제거 확인", "Confirm removal")))
                    message = command.ConfirmDevelopmentRemoval()
                        ? Local("훈련 오브젝트 제거 완료", "Training object removed")
                        : Local("선택한 오브젝트의 상태가 바뀌었습니다.", "The selected object is no longer available.");
                if (GUILayout.Button(Local("제거 취소", "Cancel removal"))) command.CancelDevelopmentRemoval();
                return;
            }
            foreach (var crate in command.DevelopmentRemovableGroundSupplies())
                if (GUILayout.Button(Local($"제거 선택 · {UiText.ItemName(crate.MarkerItem.Definition)} ×{crate.ItemCount}",
                    $"Select removal · {UiText.ItemName(crate.MarkerItem.Definition)} ×{crate.ItemCount}")))
                    command.ChooseDevelopmentGroundRemoval(crate.EntityId);
            foreach (var locker in command.DevelopmentRemovableLockers())
                if (GUILayout.Button(Local($"보관함 제거 선택 · {locker.Health:0} HP", $"Select locker removal · {locker.Health:0} HP")))
                    command.ChooseDevelopmentLockerRemoval(locker.EntityId);
        }

        private System.Guid selectedFieldLocker;

        private InstalledStructure DrawDevelopmentInstallations(bool eligible)
        {
            if (command.DevelopmentInstallationAiming || command.DevelopmentInstallationProgress.HasValue)
            {
                GUI.enabled = eligible;
                if (command.DevelopmentInstallationAiming)
                    GUILayout.Label(command.DevelopmentSignalAiming
                        ? UiText.Get("Qa21TrainingSignalPlacement", command.DevelopmentSkillMember.Design.Signal.reach)
                        : command.DevelopmentInventoryLightAiming
                        ? Local("지도에서 공유 시야 위치를 선택하세요.", "Choose a shared-vision position on the map.")
                        : Local("지도에서 1m 이내 설치 지점을 선택하세요.", "Choose a map point within 1 m."));
                else
                {
                    var (recovering, remaining) = command.DevelopmentInstallationProgress.Value;
                    if (command.DevelopmentInstallationRepairing) GUILayout.Label(UiText.Get("InstallationRepairing"));
                    else GUILayout.Label($"{UiText.Get(recovering ? "InstallationRecovering" : "InventoryInstalling")} {remaining:0.0}s");
                }
                if (GUILayout.Button(Local("설치 작업 취소", "Cancel installation work"))) command.CancelDevelopmentInstallation();
                GUI.enabled = true;
            }

            InstalledStructure storage = null;
            InstalledStructure signalToRemove = null;
            // A recovery command only starts work, so it cannot mutate the list during this draw.
            foreach (var site in command.DevelopmentInstallations)
            {
                if (!eligible || site.Kind == InstallationKind.TrainingTankSupport || !command.CanInteractDevelopmentInstallation(site)) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{InstallationName(site)} · HP {site.Health:0}/{site.MaximumHealth:0}");
                if (command.DevelopmentSkillMember?.Member.RoleId == ClassSkills.Engineer)
                {
                    if (command.CanBeginDevelopmentRepair(site) &&
                        GUILayout.Button(Local("시설 수리", "Repair facility"))) command.BeginDevelopmentRepair(site);
                    if (site.Kind != InstallationKind.Campfire && site.Health > site.MaximumHealth * .5 &&
                        GUILayout.Button(Local("수리 연습 상태 설정", "Set repair practice state")))
                        command.PrepareDevelopmentRepairFixture(site);
                }
                if (site.Storage != null)
                {
                    if (GUILayout.Button(Local("보관함 열기", "Open locker"))) selectedFieldLocker = site.EntityId;
                    if (site.EntityId == selectedFieldLocker) storage = site;
                }
                if (site.Kind != InstallationKind.Light &&
                    GUILayout.Button(Local("범위 표시", "Show range")))
                    command.InspectDevelopmentInstallationRange(site);
                if (site.Kind == InstallationKind.Light)
                {
                    GUILayout.Label($"MP {site.Energy:0.#}/{site.MaximumEnergy:0}");
                    GUI.enabled = site.CanToggleLight;
                    if (GUILayout.Button(site.LightOn ? Local("조명 끄기", "Turn light off") : Local("조명 켜기", "Turn light on")))
                        command.ToggleDevelopmentInstallationLight(site);
                }
                if (site.Kind == InstallationKind.Generator)
                {
                    GUILayout.Label($"MP {site.Energy:0.#}/{site.MaximumEnergy:0}");
                    if (GUILayout.Button(command.DevelopmentIsChargingAt(site) ? Local("회복 중지", "Stop recovery") : Local("MP 회복", "Recover MP")))
                        command.ToggleDevelopmentInstallationCharging(site);
                }
                if (site.Timed)
                    GUILayout.Label($"{CheckpointNumber.Remaining(site.ExpiresAt, roster.Clock):0}s");
                if (site.Kind == InstallationKind.ReconRadar && site.Owner.DeploymentMember == command.DevelopmentSkillMember.Member &&
                    GUILayout.Button(UiText.Get("Qa21RemoveTrainingSignal"))) signalToRemove = site;
                GUI.enabled = site.Recoverable && !UnitCommand.IsDevelopmentSkillBarricade(site) &&
                    site.HasSupportRecoverySpace(command.DevelopmentSkillMember.Inventory);
                if (!site.Recoverable && !site.Timed && site.Item != null && site.Storage?.StorageEmpty != false)
                    GUILayout.Label(UiText.Get("InstallationMinimumRecovery", site.RetrievalPolicy.minimumHealthFraction * 100));
                if (GUILayout.Button(Local("회수", "Recover"))) command.BeginDevelopmentInstallationRecovery(site);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            if (signalToRemove != null) command.RemoveDevelopmentTrainingSignal(signalToRemove);
            return storage;
        }

        private static string GearRequestName(string id) =>
            InventoryCatalog.FindPickup(id) is ItemDefinition item ? UiText.ItemName(item) : UiText.Get("InventoryOther");

        private readonly SupplyMarkerCounts supplyMarkerCounts = new();

        internal sealed class SupplyMarkerCounts
        {
            private readonly Dictionary<Vector3, int> indexByPosition = new();
            private readonly List<(Vector3 Position, int Count)> rows = new();

            internal IReadOnlyList<(Vector3 Position, int Count)> Rows => rows;

            internal void RefreshVisible(UnitCommand command)
            {
                Refresh(command.DevelopmentSupplies, command.DevelopmentFixedSupplies,
                    command.DevelopmentScheduledSupplies, command.DevelopmentDroppedGear);
                rows.RemoveAll(row => !command.DevelopmentSupplySurfaceDisplayed(row.Position) ||
                    !command.CanExploreDevelopmentMapPoint(row.Position));
            }

            internal void Refresh(IReadOnlyList<SupplyCrate> support, IReadOnlyList<SupplyCrate> fixedSupplies,
                IReadOnlyList<SupplyCrate> scheduled, IReadOnlyList<SupplyCrate> dropped)
            {
                indexByPosition.Clear();
                rows.Clear();
                Add(support);
                Add(fixedSupplies);
                Add(scheduled);
                Add(dropped);
            }

            private void Add(IReadOnlyList<SupplyCrate> crates)
            {
                for (int i = 0; i < crates.Count; i++)
                {
                    var crate = crates[i];
                    if (crate.IsEmpty) continue;
                    var position = crate.Position;
                    if (indexByPosition.TryGetValue(position, out int index))
                        rows[index] = (position, rows[index].Count + crate.ItemCount);
                    else
                    {
                        indexByPosition.Add(position, rows.Count);
                        rows.Add((position, crate.ItemCount));
                    }
                }
            }
        }

        private void DrawSupplyWorld()
        {
            var camera = Camera.main;
            if (camera == null) return;
            if (command.DevelopmentReveals is { } reveals)
            {
                foreach (var area in reveals)
                {
                    var screen = camera.WorldToScreenPoint(area.Center);
                    if (screen.z >= camera.nearClipPlane && !ContainsPointer(screen))
                        GUI.Box(new Rect(screen.x - 60, Screen.height - screen.y - 26, 120, 26),
                            $"{Local("공유 시야", "Shared reveal")} {area.Radius:0}m");
                }
            }
            foreach (var site in command.DevelopmentInstallations)
            {
                var screen = camera.WorldToScreenPoint(site.transform.position + Vector3.up);
                if (screen.z >= camera.nearClipPlane && !ContainsPointer(screen))
                    GUI.Box(new Rect(screen.x - 80, Screen.height - screen.y - 25, 160, 25),
                        InstallationName(site));
            }
            supplyMarkerCounts.RefreshVisible(command);
            var rows = supplyMarkerCounts.Rows;
            for (int i = 0; i < rows.Count; i++)
            {
                var (world, count) = rows[i];
                var position = camera.WorldToScreenPoint(world);
                if (position.z < camera.nearClipPlane || ContainsPointer(position)) continue;
                GUI.Box(new Rect(position.x - 50, Screen.height - position.y - 25, 100, 25),
                    $"{Local("보급품", "Supplies")} ×{count}");
            }
        }
    }
}
