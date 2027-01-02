using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private const int ShortcutsPerPage = 8;
        private static readonly ShortcutAction[] ShortcutRows = (ShortcutAction[])Enum.GetValues(typeof(ShortcutAction));
        private bool shortcutsOpen, pauseHome;
        private int shortcutPage, captureStartedFrame;
        private ShortcutAction? capturing;
        private string shortcutMessage;

        private void OpenShortcuts()
        {
            shortcutsOpen = true;
            shortcutPage = 0;
            capturing = null;
            shortcutMessage = null;
            DrawShortcuts();
        }

        private void CloseShortcuts()
        {
            shortcutsOpen = false;
            capturing = null;
            DrawDisplayOptions();
        }

        internal bool ResumeByShortcut()
        {
            if (!paused) return false;
            CloseSaveMenu();
            return true;
        }

        internal bool ReadShortcutCapture(Keyboard keyboard)
        {
            if (!shortcutsOpen || !capturing.HasValue) return false;
            if (keyboard == null || captureStartedFrame == Time.frameCount) return true;
            Key cancelKey = command.Display.Shortcuts[ShortcutAction.Cancel];
            if (capturing != ShortcutAction.Cancel && (keyboard.escapeKey.wasPressedThisFrame ||
                (cancelKey != Key.None && keyboard[cancelKey].wasPressedThisFrame)))
            {
                CancelShortcutCapture();
                return true;
            }
            foreach (var key in keyboard.allKeys)
            {
                if (!key.wasPressedThisFrame) continue;
                bool assigningCtrl = capturing == ShortcutAction.GroupAssignModifier &&
                    key.keyCode is Key.LeftCtrl or Key.RightCtrl;
                if ((keyboard.ctrlKey.isPressed && !assigningCtrl) || keyboard.altKey.isPressed ||
                    (keyboard.shiftKey.isPressed && key.keyCode is not (Key.LeftShift or Key.RightShift)))
                {
                    shortcutMessage = UiText.Get("ShortcutUnsupported");
                    DrawShortcuts();
                }
                else ApplyCapturedKey(key.keyCode);
                break;
            }
            return true;
        }

        private void ApplyCapturedKey(Key key)
        {
            if (!capturing.HasValue) return;
            var action = capturing.Value;
            var result = command.Display.Shortcuts.Bind(action, key, out var conflict);
            switch (result)
            {
                case ShortcutBindResult.Applied:
                    capturing = null;
                    shortcutMessage = UiText.Get("ShortcutChanged");
                    break;
                case ShortcutBindResult.Conflict:
                    shortcutMessage = UiText.Get("ShortcutConflict", ShortcutBindings.ActionLabel(conflict));
                    break;
                case ShortcutBindResult.Reserved:
                    shortcutMessage = UiText.Get("ShortcutReserved");
                    break;
                default:
                    shortcutMessage = UiText.Get("ShortcutUnsupported");
                    break;
            }
            DrawShortcuts();
        }

        private void CancelShortcutCapture()
        {
            capturing = null;
            shortcutMessage = null;
            DrawShortcuts();
        }

        private void DrawShortcuts()
        {
            StartSavePage("ShortcutsTitle");
            var bindings = command.Display.Shortcuts;
            int pages = (ShortcutRows.Length + ShortcutsPerPage - 1) / ShortcutsPerPage;
            SaveButton(saveCard, "Shortcut Previous", "SavePrevious", 24, 64, 138, () => ChangeShortcutPage(-1))
                .interactable = shortcutPage > 0 && !capturing.HasValue;
            SaveButton(saveCard, "Shortcut Next", "SaveNext", 510, 64, 138, () => ChangeShortcutPage(1))
                .interactable = shortcutPage + 1 < pages && !capturing.HasValue;
            Label(saveCard, UiText.Get("EncyclopediaPage", shortcutPage + 1, pages), 264, 64, 130, 30, 15)
                .alignment = TextAnchor.MiddleCenter;

            int first = shortcutPage * ShortcutsPerPage;
            for (int i = first; i < ShortcutRows.Length && i < first + ShortcutsPerPage; i++)
            {
                var action = ShortcutRows[i];
                var button = SaveButton(saveCard, "Bind " + action, "ShortcutsTitle", 24, 103 + (i - first) * 32, 624, () =>
                {
                    capturing = action;
                    captureStartedFrame = Time.frameCount;
                    shortcutMessage = null;
                    DrawShortcuts();
                });
                button.GetComponentInChildren<Text>().text = UiText.Get("ShortcutLabelKey", ShortcutBindings.ActionLabel(action), bindings.KeyLabel(action));
                button.interactable = !capturing.HasValue;
            }

            if (capturing is ShortcutAction capturingAction)
            {
                Key cancelKey = bindings[ShortcutAction.Cancel];
                string cancelLabel = cancelKey is Key.Escape or Key.None ? "Esc" :
                    bindings.KeyLabel(ShortcutAction.Cancel) + " / Esc";
                string prompt = capturingAction == ShortcutAction.Cancel
                    ? UiText.Get("ShortcutCancelBindingPrompt")
                    : UiText.Get("ShortcutPrompt", ShortcutBindings.ActionLabel(capturingAction), cancelLabel);
                Label(saveCard, shortcutMessage ?? prompt, 24, 364, 386, 42, 14).name = "Shortcut Feedback";
                SaveButton(saveCard, "Cancel Shortcut Capture", "InventoryCancel", 523, 370, 125, CancelShortcutCapture);
                if (ShortcutBindings.CanClear(capturingAction))
                    SaveButton(saveCard, "Clear Shortcut", "ShortcutClear", 416, 370, 101, () => ApplyCapturedKey(Key.None));
            }
            else
            {
                Label(saveCard, shortcutMessage ?? UiText.Get("ShortcutUsage"), 24, 366, 624, 31, 14).name = "Shortcut Feedback";
                SaveButton(saveCard, "Restore Default Shortcuts", "ShortcutDefaults", 24, 405, 179, () =>
                {
                    bindings.RestoreDefaults();
                    shortcutMessage = UiText.Get("ShortcutChanged");
                    DrawShortcuts();
                });
                SaveButton(saveCard, "Save Shortcut Preset", "ShortcutSavePreset", 216, 405, 180, () =>
                {
                    bindings.SavePreset();
                    shortcutMessage = UiText.Get("ShortcutPresetSaved");
                    DrawShortcuts();
                });
                SaveButton(saveCard, "Load Shortcut Preset", "ShortcutLoadPreset", 410, 405, 180, () =>
                {
                    bindings.LoadPreset();
                    shortcutMessage = UiText.Get("ShortcutChanged");
                    DrawShortcuts();
                }).interactable = bindings.HasPreset;
            }
            SaveButton(saveCard, "Back from Shortcuts", "SaveBack", 24, 448, 140, CloseShortcuts)
                .interactable = !capturing.HasValue;
        }

        private void ChangeShortcutPage(int step)
        {
            shortcutPage += step;
            shortcutMessage = null;
            DrawShortcuts();
        }
    }
}
