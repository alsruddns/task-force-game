namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool helpOptionsOpen;

        private void DrawContextHelpOptions()
        {
            StartSavePage("HelpTitle");
            var display = command.Display;
            Label(saveCard, UiText.Get("HelpOptionsDescription"), 24, 68, 630, 58, 16);
            SaveButton(saveCard, "Toggle Context Help", display.Shows(HudDisplay.ContextHelp) ? "HelpOn" : "HelpOff",
                24, 145, 278, () =>
                {
                    display.Toggle(HudDisplay.ContextHelp);
                    DrawContextHelpOptions();
                });
            SaveButton(saveCard, "Reset Context Help", "HelpReset", 24, 192, 278, () =>
            {
                display.ResetHelp();
                DrawContextHelpOptions();
            }).interactable = display.SeenHelp != HelpTopic.None;
            SaveButton(saveCard, "Back from Context Help Options", "SaveBack", 24, 448, 182, CloseContextHelpOptions);
        }

        private void CloseContextHelpOptions()
        {
            helpOptionsOpen = false;
            DrawDisplayOptions();
        }
    }
}
