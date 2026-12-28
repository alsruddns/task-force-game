using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private Button autoFirstAid, autoInfectionCare, autoSelfAid, medicalReserve;

        private void CreateAutoMedicalControls()
        {
            if (!command.HasMapSettlement) return;
            autoFirstAid = AutoMedicalButton("Auto first aid", 8, AutoMedicalSkill.FirstAid);
            autoInfectionCare = AutoMedicalButton("Auto infection care", 129, AutoMedicalSkill.InfectionCare);
            autoSelfAid = AutoMedicalButton("Auto self aid", 250, AutoMedicalSkill.SelfAid);
            medicalReserve = CreateHudButton(detailsPanel, "Auto medicine reserve", 49, out _, 371, 116);
            medicalReserve.onClick.AddListener(() =>
            {
                if (!command.TryGetInvestmentTarget(inspectedUnit, out _) || Time.timeScale <= 0) return;
                var reserve = inspectedUnit.AutoMedicalReserve;
                inspectedUnit.AutoMedicalReserve = reserve == MedicalReserve.ThreeQuarters ? MedicalReserve.Unset : reserve + 1;
                RefreshAutoMedicalControls();
                EventSystem.current?.SetSelectedGameObject(null);
            });
        }

        private Button AutoMedicalButton(string name, int left, AutoMedicalSkill skill)
        {
            var button = CreateHudButton(detailsPanel, name, 49, out var caption, left, 116);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 10;
            caption.resizeTextMaxSize = 14;
            button.onClick.AddListener(() =>
            {
                if (!command.TryGetInvestmentTarget(inspectedUnit, out _) || Time.timeScale <= 0) return;
                inspectedUnit.AutoMedicalSkills ^= skill;
                RefreshAutoMedicalControls();
                EventSystem.current?.SetSelectedGameObject(null);
            });
            return button;
        }

        private bool RefreshAutoMedicalControls()
        {
            if (autoFirstAid == null) return false;
            var unit = inspectedUnit;
            var actor = unit != null ? unit.GetComponent<Combatant>() : null;
            bool medic = actor?.ClassRole == ClassSkills.Medic;
            var selfAid = actor == null ? null : SkillCatalog.Resolve(actor.ClassRole, GrowthSkill.Q, true);
            bool canSelfAid = selfAid != null && selfAid == SkillCatalog.SelfAid;
            SetAutoMedicalCaption(autoFirstAid, medic, unit, AutoMedicalSkill.FirstAid, "AutoMedicalFirstAid");
            SetAutoMedicalCaption(autoInfectionCare, medic, unit, AutoMedicalSkill.InfectionCare, "AutoMedicalInfection");
            SetAutoMedicalCaption(autoSelfAid, canSelfAid, unit, AutoMedicalSkill.SelfAid, "AutoMedicalSelfAid");
            medicalReserve.gameObject.SetActive(medic || canSelfAid);
            if (medic || canSelfAid)
            {
                int percent = AutoMedicineRules.ReservePercent(unit.AutoMedicalReserve);
                medicalReserve.GetComponentInChildren<Text>().text = percent < 0
                    ? UiText.Get("AutoMedicalReserveUnset") : UiText.Get("AutoMedicalReserve", percent);
            }
            return medic || canSelfAid;
        }

        private static void SetAutoMedicalCaption(Button button, bool visible, SquadUnit unit,
            AutoMedicalSkill flag, string label)
        {
            button.gameObject.SetActive(visible);
            if (visible)
                button.GetComponentInChildren<Text>().text = UiText.Get(label,
                    UiText.Get((unit.AutoMedicalSkills & flag) != 0 ? "AutoMedicalOn" : "AutoMedicalOff"));
        }
    }
}
