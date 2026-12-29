using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private SandboxPresetLibrary sandboxPresets;
        private SandboxPreset sandboxResetPreset;
        private bool sandboxPresetsOpen, sandboxPresetConfirmDelete;
        private int sandboxPresetIndex;
        private string sandboxPresetName = "";
        private SandboxPresetResult? sandboxPresetResult;

        private void OpenSandboxPresets()
        {
            if (!command.AcceptsSandboxInput) return;
            if (sandboxPresets == null)
            {
                if (TraitProfile.RegularProfileAllowed)
                    sandboxPresets = new SandboxPresetLibrary(PlayerPrefs.GetString(SandboxPresetLibrary.Key, ""), json =>
                    {
                        PlayerPrefs.SetString(SandboxPresetLibrary.Key, json);
                        PlayerPrefs.Save();
                    });
                else sandboxPresets = new SandboxPresetLibrary();
            }
            sandboxPresetsOpen = true;
            sandboxPresetConfirmDelete = false;
            sandboxPresetResult = null;
            DrawSandboxPresets();
        }

        private void DrawSandboxPresets()
        {
            StartSavePage("SandboxPresetTitle");
            Label(saveCard, UiText.Get(TraitProfile.RegularProfileAllowed ? "SandboxPresetScope" : "SandboxPresetTemporary"),
                24, 70, 630, 50, 16);
            int count = sandboxPresets.Entries.Count;
            sandboxPresetIndex = Mathf.Clamp(sandboxPresetIndex, 0, Mathf.Max(0, count - 1));
            bool selected = count > 0;
            string name = selected ? sandboxPresets.Entries[sandboxPresetIndex].name : UiText.Get("SandboxPresetNone");
            var selectedLabel = Label(saveCard, UiText.Get("SandboxPresetSelection", name,
                selected ? sandboxPresetIndex + 1 : 0, count), 138, 139, 400, 34, 17);
            selectedLabel.alignment = TextAnchor.MiddleCenter;
            selectedLabel.supportRichText = false;
            if (selected)
            {
                var weather = sandboxPresets.Entries[sandboxPresetIndex].settings.weather;
                var weatherLabel = Label(saveCard, UiText.Get("SandboxPresetWeather",
                    UiText.Get(weather == WeatherKind.Snow ? "SandboxWeatherBlizzard" : "SandboxWeatherClear")),
                    138, 175, 400, 24, 15);
                weatherLabel.alignment = TextAnchor.MiddleCenter;
            }
            SaveButton(saveCard, "Previous Sandbox Preset", "SavePrevious", 24, 139, 106, () => BrowseSandboxPresets(-1))
                .interactable = sandboxPresetIndex > 0;
            SaveButton(saveCard, "Next Sandbox Preset", "SaveNext", 548, 139, 106, () => BrowseSandboxPresets(1))
                .interactable = sandboxPresetIndex + 1 < count;

            var field = Element<Image>(saveCard, "Sandbox Preset Name", new Vector2(630, 36), new Vector2(24, -208));
            field.color = new Color(.14f, .21f, .23f);
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.textComponent = Label(field.transform, "", 10, 0, 610, 36, 17);
            input.textComponent.font = UiText.UserInputFont;
            input.textComponent.supportRichText = false;
            input.placeholder = Label(field.transform, UiText.Get("SandboxPresetName"), 10, 0, 610, 36, 16);
            input.characterLimit = SandboxPresetLibrary.NameLimit;
            input.SetTextWithoutNotify(sandboxPresetName);
            input.onValueChanged.AddListener(value => sandboxPresetName = value);

            SaveButton(saveCard, "Save Sandbox Preset", "SandboxPresetSave", 24, 258, 306, () => AddSandboxPreset(copy: false))
                .interactable = sandboxPresets.Available;
            SaveButton(saveCard, "Copy Sandbox Preset", "SandboxPresetCopy", 348, 258, 306, () => AddSandboxPreset(copy: true))
                .interactable = selected;
            SaveButton(saveCard, "Load Sandbox Preset", "SandboxPresetLoad", 24, 304, 306, LoadSandboxPreset)
                .interactable = selected;
            SaveButton(saveCard, "Delete Sandbox Preset", "SandboxPresetDelete", 348, 304, 306, ConfirmSandboxPresetDelete)
                .interactable = selected;
            if (sandboxPresetResult.HasValue || !sandboxPresets.Available)
            {
                var result = sandboxPresetResult ?? SandboxPresetResult.Unavailable;
                Label(saveCard, UiText.Get("SandboxPresetResult" + result), 24, 361, 630, 46, 15);
            }
            SaveButton(saveCard, "Close Sandbox Presets", "SaveBack", 24, 448, 156, CloseSaveMenu);
            SaveButton(saveCard, "Reset Sandbox Preset Baseline", "SandboxPresetDefault", 358, 448, 296, ResetSandboxPresetBaseline);
        }

        private void BrowseSandboxPresets(int direction)
        {
            sandboxPresetIndex += direction;
            sandboxPresetResult = null;
            DrawSandboxPresets();
        }

        private void AddSandboxPreset(bool copy)
        {
            var settings = copy ? sandboxPresets.Entries[sandboxPresetIndex].settings :
                command.CaptureSandboxPreset(sandboxCamera.CaptureMatchPose());
            sandboxPresetResult = sandboxPresets.Add(sandboxPresetName, settings);
            if (sandboxPresetResult == SandboxPresetResult.Saved)
            {
                sandboxPresetIndex = sandboxPresets.Entries.Count - 1;
                sandboxPresetName = "";
                if (copy) sandboxPresetResult = SandboxPresetResult.Copied;
            }
            DrawSandboxPresets();
        }

        private void LoadSandboxPreset()
        {
            var settings = sandboxPresets.Entries[sandboxPresetIndex].settings;
            if (!command.ApplySandboxPreset(settings))
            {
                sandboxPresetResult = SandboxPresetResult.Unavailable;
                DrawSandboxPresets();
                return;
            }
            sandboxResetPreset = settings;
            sandboxCamera.RestoreMatchPose(settings.camera);
            sandboxPresetResult = SandboxPresetResult.Loaded;
            DrawSandboxPresets();
        }

        private void ConfirmSandboxPresetDelete()
        {
            sandboxPresetConfirmDelete = true;
            Confirm("SandboxPresetConfirmDelete", () =>
            {
                sandboxPresetResult = sandboxPresets.Delete(sandboxPresetIndex);
                BackFromSandboxPresetDelete();
            }, BackFromSandboxPresetDelete);
        }

        private void BackFromSandboxPresetDelete()
        {
            sandboxPresetConfirmDelete = false;
            DrawSandboxPresets();
        }

        private void ResetSandboxPresetBaseline()
        {
            if (!command.ResetSandboxSession())
            {
                sandboxPresetResult = SandboxPresetResult.Unavailable;
                DrawSandboxPresets();
                return;
            }
            sandboxResetPreset = null;
            sandboxCamera.RestoreMatchPose(sandboxCameraInitial);
            CloseSaveMenu();
        }
    }
}
