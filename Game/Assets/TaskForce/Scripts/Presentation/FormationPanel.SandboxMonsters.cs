using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private static readonly Map01MonsterDesign[] SandboxMonsterCatalog = Map01MonsterDesignCatalog.Definitions.ToArray();
        private bool sandboxMonsterMenuOpen;
        private int sandboxMonsterGrade = 1;
        private Map01MonsterDesign sandboxMonsterSelection;
        private Button sandboxMonsterOpen;
        private Text sandboxMonsterStatus;

        private void CreateSandboxMonsterControls(Transform bar)
        {
            sandboxMonsterOpen = SaveButton(bar, "Open Sandbox Creature Catalog", "SandboxMonsterCatalog", 170, 10, 119,
                OpenSandboxMonsterCatalog);
            var openCaption = sandboxMonsterOpen.GetComponentInChildren<Text>();
            openCaption.resizeTextForBestFit = true;
            openCaption.resizeTextMinSize = 11;
            openCaption.resizeTextMaxSize = openCaption.fontSize;
            sandboxMonsterStatus = Label(bar, "", 220, 39, 160, 32, 12);
            sandboxMonsterStatus.resizeTextForBestFit = true;
            sandboxMonsterStatus.resizeTextMinSize = 9;
            sandboxMonsterStatus.resizeTextMaxSize = 12;
            sandboxMonsterStatus.gameObject.name = "Sandbox Creature Status";
            command.SandboxMonsterPreviewChanged += RefreshSandboxMonsterControls;
            command.SandboxMonsterPreviewChanged += RefreshSandboxSupplies;
            RefreshSandboxMonsterControls();
        }

        private void RefreshSandboxMonsterControls()
        {
            if (sandboxMonsterStatus == null) return;
            SetCaption(sandboxMonsterOpen, "SandboxMonsterCatalog");
            var preview = command.SandboxMonsterPreview;
            if (command.SandboxMonsterPreviewAiming)
                sandboxMonsterStatus.text = UiText.Get(command.SandboxMonsterPreviewNotice);
            else if (preview != null && command.SandboxCreature.Present)
            {
                sandboxMonsterStatus.text = UiText.Get(command.SandboxCreature.moving ? "SandboxCreatureMoving" : "SandboxCreatureHeight",
                    UiText.Get("Monster." + command.SandboxMonsterPreviewId), preview.transform.position.y);
            }
            else if (preview != null)
            {
                var point = preview.transform.position;
                sandboxMonsterStatus.text = UiText.Get("SandboxMonsterPosition", UiText.Get("Monster." + command.SandboxMonsterPreviewId),
                    point.x, point.z, command.SandboxPlacementFloors.FloorAt(point));
            }
            else sandboxMonsterStatus.text = UiText.Get(command.SandboxMonsterPreviewNotice ?? "SandboxMonsterNone");
        }

        private void OpenSandboxMonsterCatalog()
        {
            if (!command.AcceptsSandboxInput) return;
            command.CancelSandboxMonsterPreview();
            sandboxMonsterMenuOpen = true;
            SelectSandboxMonsterGrade(sandboxMonsterGrade);
        }

        private void SelectSandboxMonsterGrade(int grade)
        {
            sandboxMonsterGrade = grade;
            if (sandboxMonsterSelection?.Grade != grade)
                sandboxMonsterSelection = Array.Find(SandboxMonsterCatalog, entry => entry.Grade == grade);
            DrawSandboxMonsterCatalog();
        }

        private void DrawSandboxMonsterCatalog()
        {
            StartSavePage("SandboxMonsterCatalog");
            Label(saveCard, UiText.Get("SandboxMonsterScope"), 24, 64, 630, 34, 15);
            for (int grade = 1; grade <= 4; grade++)
            {
                int choice = grade;
                var tab = ActionButton(saveCard, "Sandbox Creature LV" + grade, 24 + 73 * (grade - 1), 102, 65,
                    () => SelectSandboxMonsterGrade(choice));
                tab.GetComponentInChildren<Text>().text = "LV" + grade;
                tab.interactable = grade != sandboxMonsterGrade;
            }

            int row = 0;
            foreach (var entry in SandboxMonsterCatalog)
            {
                if (entry.Grade != sandboxMonsterGrade) continue;
                var button = SaveButton(saveCard, "Select Sandbox Creature " + entry.Id, "Monster." + entry.Id,
                    24, 140 + 34 * row++, 285, () =>
                    {
                        sandboxMonsterSelection = entry;
                        DrawSandboxMonsterCatalog();
                    });
                button.interactable = entry != sandboxMonsterSelection;
            }

            var selected = sandboxMonsterSelection;
            Label(saveCard, UiText.Get("Monster." + selected.Id), 330, 105, 322, 37, 19);
            Label(saveCard, selected.Id, 330, 144, 322, 30, 14);
            Label(saveCard, UiText.Get("SandboxMonsterForm",
                UiText.Get("SandboxMonster" + selected.Habitat),
                selected.SizeTypeId == null ? UiText.Get("SandboxMonsterPending") : UiText.Get("SandboxMonsterSize." + selected.SizeTypeId),
                selected.Stationary ? UiText.Get("SandboxMonsterStationary") : ""), 330, 180, 322, 44, 15);
            Label(saveCard, UiText.Get(selected.ProvisionalHealth ? "SandboxMonsterProvisionalHealth" : "SandboxMonsterHealth",
                selected.Health), 330, 230, 322, 30, 16);
            Label(saveCard, UiText.Get("SandboxMonsterMovement", selected.MovementStat.HasValue
                ? selected.MovementStat.Value.ToString("0.##") : UiText.Get("SandboxMonsterPending")), 330, 263, 322, 30, 16);
            if (selected.BodyLengthMeters is float length)
                Label(saveCard, UiText.Get("SandboxCreatureLength", length), 330, 289, 322, 21, 14);
            SaveButton(saveCard, "Place Sandbox Creature Preview", "SandboxMonsterPlace", 330, 313, 255, () =>
            {
                if (!command.AimSandboxMonsterPreview(selected.Id)) return;
                CloseSaveMenu();
            }).interactable = command.CanAimSandboxMonsterPreview;
            if (command.SandboxMonsterPreview != null)
            {
                SaveButton(saveCard, "Clear Sandbox Creature Preview", "SandboxMonsterRemove", 330, 356, 255, () =>
                {
                    command.ClearSandboxMonsterPreview();
                    DrawSandboxMonsterCatalog();
                });
                if (command.SandboxCreature.Present)
                    SaveButton(saveCard, "Move Sandbox Creature", "SandboxCreatureMove", 330, 393, 255, () =>
                    {
                        if (command.AimSandboxCreatureDestination()) CloseSaveMenu();
                    }).interactable = command.CanMoveSandboxCreature;
                else Label(saveCard, UiText.Get("SandboxMonsterLimit"), 330, 393, 322, 49, 15);
            }
            SaveButton(saveCard, "Close Sandbox Creature Catalog", "SaveBack", 24, 448, 156, CloseSaveMenu);
        }
    }
}
