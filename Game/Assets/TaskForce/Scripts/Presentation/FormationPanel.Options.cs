using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private static readonly (HudDisplay Layer, string Key)[] DisplayRows =
        {
            (HudDisplay.Roster, "DisplayRoster"), (HudDisplay.Names, "DisplayNames"),
            (HudDisplay.Health, "DisplayHealth"), (HudDisplay.Levels, "DisplayLevels"),
            (HudDisplay.Identity, "DisplayIdentity"), (HudDisplay.Injuries, "DisplayInjuries"),
            (HudDisplay.Placement, "DisplayPlacement"), (HudDisplay.CameraHelp, "DisplayCameraHelp"),
            (HudDisplay.Radio, "DisplayRadio"), (HudDisplay.WaveRadio, "DisplayWaveRadio"),
            (HudDisplay.Dialogue, "DisplayDialogue"), (HudDisplay.ImportantDialogue, "DisplayImportantDialogue"),
            (HudDisplay.Contrast, "DisplayContrast")
        };

        private static readonly (HudDisplay Layer, string Key)[] MinimapRows =
        {
            (HudDisplay.Minimap, "DisplayMinimap"), (HudDisplay.MapSquad, "DisplayMapSquad"),
            (HudDisplay.MapNotes, "DisplayMapNotes"), (HudDisplay.MapObjectives, "DisplayMapObjectives"),
            (HudDisplay.MapWeather, "DisplayMapWeather")
        };

        private DisplayCanvasScale formationScaling, menuScaling;
        private bool optionsOpen, emphasisOptionsOpen, minimapFiltersOpen;
        private GameResolution pendingResolution;
        private GameWindow pendingWindow;

        private void OpenDisplayOptions()
        {
            optionsOpen = true;
            pendingResolution = command.Display.Resolution;
            pendingWindow = command.Display.Window;
            DrawDisplayOptions();
        }

        private void CloseDisplayOptions()
        {
            optionsOpen = false;
            if (paused) DrawPause();
            else CloseSaveMenu();
        }

        private void DrawDisplayOptions()
        {
            StartSavePage("DisplayOptions");
            var display = command.Display;
            for (int index = 0; index < DisplayRows.Length; index++)
                AddDisplayToggle(DisplayRows[index], 24 + index % 2 * 321, 65 + index / 2 * 29, 309);
            for (int index = 0; index < MinimapRows.Length; index++)
                AddDisplayToggle(MinimapRows[index], 24 + index % 3 * 211, 268 + index / 3 * 29, 208);

            var colorVision = SaveButton(saveCard, "Display Color Vision", "DisplayColorVision", 345, 239, 309, () =>
            {
                display.SetColorVision(display.ColorVision == ColorVisionMode.Tritan ? ColorVisionMode.Off : display.ColorVision + 1);
                DrawDisplayOptions();
            });
            ((RectTransform)colorVision.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 27);
            var colorCaption = colorVision.GetComponentInChildren<Text>();
            colorCaption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 27);
            colorCaption.text = UiText.Get("DisplayToggle", UiText.Get("DisplayColorVision"),
                UiText.Get("DisplayColorVision" + display.ColorVision));

            var emphasis = SaveButton(saveCard, "Open Selection Emphasis", "DisplayEmphasisTitle", 446, 297, 208, () =>
            {
                emphasisOptionsOpen = true;
                DrawSelectionEmphasis();
            });
            ((RectTransform)emphasis.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 27);

            SaveButton(saveCard, "Smaller UI", "DisplaySmaller", 24, 331, 123, () =>
            {
                display.ChangeScale(-10);
                RefreshDisplayScale();
                DrawDisplayOptions();
            }).interactable = display.Scale > 80;
            Label(saveCard, UiText.Get("DisplayScale", display.Scale), 154, 331, 139, 30, 15).alignment = TextAnchor.MiddleCenter;
            SaveButton(saveCard, "Larger UI", "DisplayLarger", 298, 331, 120, () =>
            {
                display.ChangeScale(10);
                RefreshDisplayScale();
                DrawDisplayOptions();
            }).interactable = display.Scale < 120;
            var language = SaveButton(saveCard, "Display Language", "SwitchLanguage", 430, 331, 224,
                () => UiText.ToggleLanguage(persist: (TraitProfile.RegularProfileAllowed || UnitCommand.PackagedMap01RosterTest) &&
                    !Application.isBatchMode));
            language.interactable = UiText.KoreanAvailable;
            language.GetComponentInChildren<Text>().text = UiText.LanguageButtonLabel;

            var resolution = SaveButton(saveCard, "Game Resolution", "DisplayResolution", 24, 374, 230, () =>
            {
                pendingResolution = pendingResolution == GameResolution.QHD ? GameResolution.Current : pendingResolution + 1;
                DrawDisplayOptions();
            });
            var size = GameDisplayOptions.Size(pendingResolution);
            resolution.GetComponentInChildren<Text>().text = UiText.Get("DisplayResolution",
                size == Vector2Int.zero ? UiText.Get("DisplayCurrent") : $"{size.x} × {size.y}");
            var window = SaveButton(saveCard, "Game Window Mode", "DisplayWindow", 266, 374, 204, () =>
            {
                pendingWindow = pendingWindow == GameWindow.Borderless ? GameWindow.Current : pendingWindow + 1;
                DrawDisplayOptions();
            });
            window.GetComponentInChildren<Text>().text = UiText.Get("DisplayWindow", UiText.Get("Display" + pendingWindow));
            SaveButton(saveCard, "Apply Game Display", "DisplayApply", 484, 374, 170, () =>
            {
                display.SetWindow(pendingResolution, pendingWindow);
                DrawDisplayOptions();
            }).interactable = pendingResolution != display.Resolution || pendingWindow != display.Window;
            Label(saveCard, UiText.Get("DisplayScaleFit"), 24, 410, 394, 36, 14);
            SaveButton(saveCard, "Open Minimap Filters", "DisplayMinimapFilters", 430, 410, 224, () =>
            {
                minimapFiltersOpen = true;
                DrawMinimapFilters();
            });
            SaveButton(saveCard, "Back from Display Options", "SaveBack", 24, 448, 143, CloseDisplayOptions);
            SaveButton(saveCard, "Open Graphics Options", "GraphicsOptions", 177, 448, 145, OpenGraphicsOptions);
            SaveButton(saveCard, "Open Keyboard Shortcuts", "ShortcutsTitle", 332, 448, 164, OpenShortcuts);
            SaveButton(saveCard, "Open Context Help Options", "HelpTitle", 506, 448, 148, () =>
            {
                helpOptionsOpen = true;
                DrawContextHelpOptions();
            });
        }

        private void DrawMinimapFilters()
        {
            StartSavePage("DisplayMinimapFilters");
            AddDisplayToggle((HudDisplay.MapSupplies, "DisplayMapSupplies"), 24, 65, 309, DrawMinimapFilters);
            AddDisplayToggle((HudDisplay.MapFacilities, "DisplayMapFacilities"), 24, 94, 309, DrawMinimapFilters);
            AddDisplayToggle((HudDisplay.MapSurveyAreas, "DisplayMapSurveyAreas"), 24, 123, 309, DrawMinimapFilters);
            SaveButton(saveCard, "Back from Minimap Filters", "SaveBack", 24, 448, 143, CloseMinimapFilters);
        }

        private void CloseMinimapFilters()
        {
            minimapFiltersOpen = false;
            DrawDisplayOptions();
        }

        private void AddDisplayToggle((HudDisplay Layer, string Key) row, float x, float y, float width,
            System.Action redraw = null)
        {
            var display = command.Display;
            var button = SaveButton(saveCard, "Display " + row.Layer, row.Key, x, y, width, () =>
            {
                display.Toggle(row.Layer);
                (redraw ?? DrawDisplayOptions)();
            });
            ((RectTransform)button.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 27);
            var caption = button.GetComponentInChildren<Text>();
            caption.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 27);
            caption.text = UiText.Get("DisplayToggle",
                UiText.Get(row.Key), UiText.Get(display.Shows(row.Layer) ? "DisplayOn" : "DisplayOff"));
        }

        private void DrawSelectionEmphasis()
        {
            StartSavePage("DisplayEmphasisTitle");
            var display = command.Display;
            Label(saveCard, UiText.Get("DisplayEmphasisDescription"), 24, 68, 630, 56, 16);
            var state = display.Emphasis;
            var preset = SaveButton(saveCard, "Toggle Selection Emphasis", "DisplayEmphasisTitle", 24, 139, 370, () =>
            {
                display.SetSelectionEmphasis(state == SelectionEmphasis.None ? SelectionEmphasis.All : SelectionEmphasis.None);
                DrawSelectionEmphasis();
            });
            preset.GetComponentInChildren<Text>().text = UiText.Get("DisplayToggle", UiText.Get("DisplayEmphasisTitle"),
                UiText.Get(state == SelectionEmphasis.All ? "DisplayOn" : state == SelectionEmphasis.None ? "DisplayOff" : "DisplayEmphasisCustom"));

            AddOption(SelectionEmphasis.Ring, 197);
            AddOption(SelectionEmphasis.Status, 246);
            AddOption(SelectionEmphasis.Minimap, 295);
            SaveButton(saveCard, "Back from Selection Emphasis", "SaveBack", 24, 448, 190, CloseSelectionEmphasis);

            void AddOption(SelectionEmphasis part, int top)
            {
                string caption = "DisplayEmphasis" + part;
                var button = SaveButton(saveCard, "Selection Emphasis " + part, caption, 24, top, 370, () =>
                {
                    display.SetSelectionEmphasis(display.Emphasis ^ part);
                    DrawSelectionEmphasis();
                });
                button.GetComponentInChildren<Text>().text = UiText.Get("DisplayToggle", UiText.Get(caption),
                    UiText.Get((state & part) != 0 ? "DisplayOn" : "DisplayOff"));
            }
        }

        private void CloseSelectionEmphasis()
        {
            emphasisOptionsOpen = false;
            DrawDisplayOptions();
        }

        private void RefreshDisplayScale()
        {
            formationScaling?.Refresh(command.Display.Scale);
            menuScaling?.Refresh(command.Display.Scale);
        }
    }
}
