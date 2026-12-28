using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool graphicsOptionsOpen;
        private static readonly GraphicsPreset[] GraphicsPresets =
            { GraphicsPreset.Low, GraphicsPreset.Normal, GraphicsPreset.High, GraphicsPreset.Ultra };
        private static readonly GameShadows[] ShadowChoices =
            { GameShadows.Off, GameShadows.Low, GameShadows.Normal, GameShadows.High, GameShadows.Ultra };
        private static readonly GameFrameLimit[] FrameLimits =
            { GameFrameLimit.Fps30, GameFrameLimit.Fps60, GameFrameLimit.Fps120, GameFrameLimit.Unlimited };

        private void OpenGraphicsOptions()
        {
            graphicsOptionsOpen = true;
            DrawGraphicsOptions();
        }

        private void CloseGraphicsOptions()
        {
            graphicsOptionsOpen = false;
            DrawDisplayOptions();
        }

        private void DrawGraphicsOptions()
        {
            StartSavePage("GraphicsOptions");
            var display = command.Display;
            var graphics = display.Graphics;
            if (GameGraphicsRuntime.UsesUniversalPipeline)
            {
                Label(saveCard, UiText.Get("GraphicsPreset", UiText.Get("GraphicsTier" + graphics.preset)),
                    24, 70, 620, 25, 17);
                for (int i = 0; i < GraphicsPresets.Length; i++)
                {
                    var selection = GraphicsPresets[i];
                    var next = graphics;
                    next.SelectPreset(selection);
                    SaveButton(saveCard, "Graphics Preset " + selection, "GraphicsTier" + selection,
                        24 + 160 * i, 101, 150, () => ApplyGraphicsChoice(next))
                        .interactable = !next.Equals(graphics);
                }
                Label(saveCard, UiText.Get("GraphicsShadows"), 24, 152, 620, 25, 17);
                for (int i = 0; i < ShadowChoices.Length; i++)
                {
                    var selection = ShadowChoices[i];
                    var next = graphics;
                    next.shadows = selection;
                    SaveButton(saveCard, "Graphics Shadows " + selection, "GraphicsTier" + selection,
                        24 + 127 * i, 183, 120, () => ApplyGraphicsChoice(next))
                        .interactable = graphics.shadows != selection;
                }
                Label(saveCard, UiText.Get("GraphicsRenderState", graphics.RenderScale * 100, graphics.ShadowDistance),
                    24, 220, 630, 28, 14);
            }

            Label(saveCard, UiText.Get("GraphicsFrameLimit"), 24, 263, 620, 25, 17);
            for (int i = 0; i < FrameLimits.Length; i++)
            {
                var selection = FrameLimits[i];
                var next = graphics;
                next.frameLimit = selection;
                SaveButton(saveCard, "Graphics Frame Limit " + selection, "Graphics" + selection,
                    24 + 160 * i, 294, 150, () => ApplyGraphicsChoice(next))
                    .interactable = !graphics.vSync && graphics.frameLimit != selection;
            }

            var sync = SaveButton(saveCard, "Graphics VSync", "GraphicsVSync", 24, 341, 230, () =>
            {
                graphics.vSync = !graphics.vSync;
                ApplyGraphicsChoice(graphics);
            });
            sync.GetComponentInChildren<Text>().text = UiText.Get("DisplayToggle", UiText.Get("GraphicsVSync"),
                UiText.Get(graphics.vSync ? "DisplayOn" : "DisplayOff"));
            Label(saveCard, UiText.Get("GraphicsVSyncNote", UiText.Get("Graphics" + graphics.frameLimit)),
                24, 379, 630, 46, 14);
            SaveButton(saveCard, "Back from Graphics Options", "SaveBack", 24, 448, 182, CloseGraphicsOptions);
            SaveButton(saveCard, "Open Camera Options", "CameraSceneTitle", 220, 448, 194, OpenCameraOptions);
            SaveButton(saveCard, "Reset Graphics Options", "GraphicsReset", 428, 448, 226,
                () => ApplyGraphicsChoice(default)).interactable = !graphics.Equals(default(GameGraphicsOptions));
        }

        private void ApplyGraphicsChoice(GameGraphicsOptions options)
        {
            command.Display.SetGraphics(options);
            DrawGraphicsOptions();
        }
    }
}
