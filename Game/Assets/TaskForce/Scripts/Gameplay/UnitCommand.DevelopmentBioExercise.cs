using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (DevelopmentRosterMember Owner, int Grade)? bioMarkerAim;
        internal bool DevelopmentBioMarkerAiming => bioMarkerAim?.Owner != null && bioMarkerAim.Value.Owner == DevelopmentSkillMember;
        internal IReadOnlyList<DevelopmentBioMarker> DevelopmentBioMarkers =>
            trainingRoster?.BioExercises.Markers ?? Array.Empty<DevelopmentBioMarker>();
        internal int DevelopmentBioSelectedCount => trainingRoster?.BioExercises.SelectedCount ?? 0;
        internal bool CanEditDevelopmentMarkers => DevelopmentSkillMember?.Member.RoleId is
            "bio-enhanced-operative" or "infiltration-specialist" or "advanced-weapons-specialist";

        internal bool BeginDevelopmentBioMarker(int grade)
        {
            if (Time.timeScale <= 0 || !CanEditDevelopmentMarkers || grade is < 1 or > 4) return false;
            ClearDevelopmentPointAim();
            bioMarkerAim = (DevelopmentSkillMember, grade);
            return true;
        }

        internal bool ConfirmDevelopmentBioMarker(Vector3 point)
        {
            if (Time.timeScale <= 0 || !DevelopmentBioMarkerAiming ||
                DevelopmentSupplyFloors?.TryResolveAreaFloor(point, out _) != true ||
                !trainingRoster.BioExercises.Register(point, bioMarkerAim.Value.Grade)) return false;
            bioMarkerAim = null;
            return true;
        }

        internal bool CancelDevelopmentBioMarker()
        {
            if (!DevelopmentBioMarkerAiming) return false;
            bioMarkerAim = null;
            return true;
        }

        internal bool DevelopmentBioMarkerSelected(Guid id) => trainingRoster?.BioExercises.IsSelected(id) == true;

        internal bool SelectDevelopmentBioMarker(Guid id, bool enabled) =>
            Time.timeScale > 0 && CanEditDevelopmentMarkers &&
            trainingRoster?.BioExercises.Select(id, enabled) == true;

        internal SkillResult UseDevelopmentBioExercise()
        {
            var member = DevelopmentSkillMember;
            if (Time.timeScale <= 0 || member?.Member.RoleId != "bio-enhanced-operative") return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.R);
            if (status.Block != SkillResult.None) return status.Block;
            var data = member.SkillPreview(GrowthSkill.R).Value;
            var markers = trainingRoster.BioExercises.Eligible(selection.Selected[0].transform.position, data);
            if (markers.Length == 0) return SkillResult.NoBenefit;
            if (!member.CommitBioExercise()) return SkillResult.Blocked;
            foreach (var marker in markers) marker.Apply(data.AreaHealthLoss);
            return SkillResult.Applied;
        }
    }
}
