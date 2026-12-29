using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        internal SquadUnit SandboxMember { get; private set; }
        internal bool AcceptsSandboxInput => SandboxMember != null && Time.timeScale > 0 &&
            Time.frameCount > sandboxEnteredFrame;
        private int sandboxEnteredFrame;
        private readonly List<SquadUnit> sandboxHiddenUnits = new();
        private readonly List<SquadUnit> sandboxPriorSelection = new();

        internal bool EnterSandboxSession()
        {
            if (!HasMapSettlement || encounterStarted || restoreAttempted || SandboxMember != null) return false;
            if (selection.Units.Count == 0 || !selection.Units[0].Navigation.IsReady) return false;

            var template = selection.Units[0];
            if (template.GetComponent<Combatant>() != null || template.Inventory != null) return false;
            var preview = template.CreateDeploymentSlot("map01-sandbox-avatar", template.transform.position);
            if (!preview.Navigation.IsReady)
            {
                preview.gameObject.SetActive(false);
                Destroy(preview.gameObject);
                return false;
            }

            sandboxPriorSelection.AddRange(selection.Selected);
            foreach (var unit in selection.Units)
            {
                if (!unit.gameObject.activeSelf) continue;
                sandboxHiddenUnits.Add(unit);
                unit.gameObject.SetActive(false);
            }
            selection.Register(preview);
            selection.SelectSingle(preview, false);
            SandboxMember = preview;
            sandboxEnteredFrame = Time.frameCount;
            return true;
        }

        internal void ExitSandboxSession()
        {
            if (SandboxMember == null) return;
            var preview = SandboxMember;
            SandboxMember = null;
            selection.Unregister(preview);
            preview.gameObject.SetActive(false);
            Destroy(preview.gameObject);
            foreach (var unit in sandboxHiddenUnits) unit.gameObject.SetActive(true);
            sandboxHiddenUnits.Clear();
            foreach (var unit in sandboxPriorSelection) selection.SelectSingle(unit, true);
            sandboxPriorSelection.Clear();
        }
    }
}
