namespace TaskForce.Rts
{
    public sealed partial class Encounter
    {
        internal MissionSubtitles Subtitles { get; } = new();
        private bool rescueAnnouncementHandled;

        private void AnnounceMission(MissionDialogueEvent situation)
        {
            if (Evacuation == null || MatchEnded || squadLeader?.CanUseSkill != true) return;
            Subtitles.AddImportant(MissionDialogue.Line(MissionDialogue.Leader, situation), squadLeader.InstallationOwner.name);
        }

        internal void AnnounceAllyCritical(Combatant ally)
        {
            if (!ally.Enemy && ally != squadLeader) AnnounceMission(MissionDialogueEvent.AllyCritical);
        }

        internal void AnnounceGameMalfunction(SquadUnit member)
        {
            if (member == null || MatchEnded) return;
            var identity = member.DeploymentMember;
            Subtitles.AddCharacterEvent(MissionDialogue.Line(identity?.RoleId, MissionDialogueEvent.GameMalfunction),
                member.name, identity?.RoleId, identity?.RoleLabel);
        }

        private void AnnounceRescueArrival()
        {
            if (rescueAnnouncementHandled || Evacuation?.CanBoard != true) return;
            rescueAnnouncementHandled = true;
            AnnounceMission(MissionDialogueEvent.RescueArrival);
        }
    }
}
