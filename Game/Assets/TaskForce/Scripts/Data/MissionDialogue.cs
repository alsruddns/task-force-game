using System;
using System.Collections.Generic;

namespace TaskForce.Rts
{
    internal enum MissionDialogueEvent { Start, AllyCritical, ObjectiveComplete, RescueArrival, AllReturned, PartialReturn, Selected, GameMalfunction }

    internal static class MissionDialogue
    {
        internal const string Leader = "squad-leader";
        private static readonly Dictionary<(string Speaker, MissionDialogueEvent Event), string> Lines = new()
        {
            [(Leader, MissionDialogueEvent.Start)] = "DialogueStart",
            [(Leader, MissionDialogueEvent.AllyCritical)] = "DialogueAllyCritical",
            [(Leader, MissionDialogueEvent.ObjectiveComplete)] = "DialogueObjective",
            [(Leader, MissionDialogueEvent.RescueArrival)] = "DialogueRescue",
            [(Leader, MissionDialogueEvent.AllReturned)] = "DialogueAllReturned",
            [(Leader, MissionDialogueEvent.PartialReturn)] = "DialoguePartial",
            [(ClassSkills.Radio, MissionDialogueEvent.Selected)] = "DialogueRadioSelected",
            [(ClassSkills.Sniper, MissionDialogueEvent.Selected)] = "DialogueSniperSelected"
        };

        internal static string Line(string speaker, MissionDialogueEvent situation) =>
            situation == MissionDialogueEvent.GameMalfunction ? "DialogueGameMalfunction" :
                Lines.TryGetValue((speaker, situation), out var key) ? key : null;

        internal static string ResultLine(SurvivalMatchRecord match)
        {
            if (match?.members == null ||
                !Array.Exists(match.members, member => member.leader && member.state == EvacuationMemberState.Extracted))
                return null;
            return match.outcome switch
            {
                EvacuationOutcome.All when SurvivalMatchRecord.OnlyOriginalSquadExtracted(match.outcome, match.RescueMember?.state)
                    => "DialogueOriginalSquadReturned",
                EvacuationOutcome.All => Line(Leader, MissionDialogueEvent.AllReturned),
                EvacuationOutcome.Partial => Line(Leader, MissionDialogueEvent.PartialReturn),
                _ => null
            };
        }
    }

    internal sealed class MissionSubtitles
    {
        internal readonly struct Line
        {
            internal readonly string Key, Name, RoleId, RoleLabel;
            internal readonly bool Important;

            internal Line(string key, string name, string roleId, string roleLabel, bool important)
            {
                Key = key;
                Name = name;
                RoleId = roleId;
                RoleLabel = roleLabel;
                Important = important;
            }
        }
        private const double SelectionInterval = 2;
        internal const double CaptionSeconds = 4;
        private readonly Queue<Line> important = new();
        private readonly Dictionary<string, double> lastSelection = new(StringComparer.Ordinal);
        private Line? active;
        private string selectedId, lastShown;
        private double remaining, previousTime;
        private bool wasVisible;

        internal void AddImportant(string key, string name)
        {
            if (key == null || active?.Key == key || AlreadyQueued(key)) return;
            important.Enqueue(new Line(key, name, MissionDialogue.Leader, null, true));
        }

        internal void AddCharacterEvent(string key, string name, string roleId, string roleLabel) =>
            important.Enqueue(new Line(key, name, roleId, roleLabel, true));

        internal void ObserveSelection(string id, string role, string name, string roleLabel, double now, bool allow)
        {
            if (selectedId == id) return;
            selectedId = id;
            var key = MissionDialogue.Line(role, MissionDialogueEvent.Selected);
            if (!allow || id == null || key == null || key == lastShown || important.Count != 0 || active.HasValue ||
                (lastSelection.TryGetValue(id, out double previous) && now - previous < SelectionInterval)) return;
            lastSelection[id] = now;
            Show(new Line(key, name, role, roleLabel, false));
        }

        internal Line? Advance(double now, bool blocked, bool showOrdinary, bool showImportant)
        {
            if (wasVisible) remaining -= Math.Max(0, now - previousTime);
            previousTime = now;
            wasVisible = false;
            if (!showImportant) important.Clear();
            if (active is { } line && (remaining <= 0 || (line.Important ? !showImportant : !showOrdinary || blocked || important.Count != 0)))
                active = null;
            if (blocked) return null;
            if (!active.HasValue && important.TryDequeue(out var queued)) Show(queued);
            if (!active.HasValue) return null;
            lastShown = active.Value.Key;
            wasVisible = true;
            return active;
        }

        private bool AlreadyQueued(string key)
        {
            foreach (var line in important)
                if (line.Key == key) return true;
            return false;
        }

        private void Show(Line line)
        {
            active = line;
            remaining = CaptionSeconds;
        }
    }
}
