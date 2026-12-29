using System;
using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool sandboxOpen;
        private float sandboxSeconds;
        private Button formationSandbox;

        private void OpenSandbox()
        {
            if (command.ActiveEncounter != null || command.SandboxTimeline?.Valid != true) return;
            sandboxSeconds = 0;
            sandboxOpen = true;
            DrawSandbox();
        }

        private void DrawSandbox()
        {
            var timeline = command.SandboxTimeline;
            StartSavePage("SandboxMode");
            Label(saveCard, UiText.Get("SandboxScope"), 24, 74, 630, 48, 16);
            var clock = Label(saveCard, "", 24, 137, 630, 31, 20);
            var phase = Label(saveCard, "", 24, 232, 630, 42, 17);
            phase.gameObject.name = "Sandbox Timeline Phase";

            var track = Element<Image>(saveCard, "Sandbox Preview Time", new Vector2(620, 32), new Vector2(24, -180));
            track.color = new Color(.14f, .21f, .23f);
            var area = new GameObject("Handle Area", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(track.transform, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(12, 0);
            area.offsetMax = new Vector2(-12, 0);
            var handle = Element<Image>(area, "Time Handle", new Vector2(22, 32), Vector2.zero);
            handle.rectTransform.anchorMax = new Vector2(0, 1);
            handle.rectTransform.anchorMin = new Vector2(0, 0);
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.color = new Color(.48f, .77f, .79f);

            var slider = track.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.minValue = 0;
            slider.maxValue = timeline.closeSeconds;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(sandboxSeconds);
            slider.onValueChanged.AddListener(ShowTime);
            ShowTime(slider.value);

            AddMilestone("Sandbox Reveal", "SandboxReveal", 24, timeline.revealSeconds);
            AddMilestone("Sandbox Arrival", "SandboxArrival", 238, timeline.arrivalSeconds);
            AddMilestone("Sandbox Deadline", "SandboxDeadline", 452, timeline.closeSeconds);
            SaveButton(saveCard, "Reset Sandbox Time", "SandboxReset", 24, 448, 186, () => slider.value = 0);
            SaveButton(saveCard, "Close Sandbox Mode", "SaveBack", 511, 448, 143, CloseSaveMenu);

            void AddMilestone(string name, string key, float x, float seconds)
            {
                var button = SaveButton(saveCard, name, key, x, 301, 202, () => slider.value = seconds);
                button.GetComponentInChildren<Text>().text = UiText.Get(key, UiText.MinutesSeconds((int)seconds));
            }

            void ShowTime(float seconds)
            {
                sandboxSeconds = seconds;
                var preview = new MapEvacuation(timeline, null, null);
                preview.Advance(seconds);
                string statusKey = preview.DeadlineReached ? "SandboxClosed" : preview.Phase switch
                {
                    EvacuationPhase.Hidden => "SandboxHidden",
                    EvacuationPhase.Incoming => "SandboxIncoming",
                    _ => "SandboxBoarding"
                };
                clock.text = UiText.Get("SandboxClock", UiText.MinutesSeconds((int)preview.Elapsed));
                phase.text = UiText.Get(statusKey, UiText.MinutesSeconds((int)Math.Ceiling(preview.SecondsLeft)));
            }
        }
    }
}
