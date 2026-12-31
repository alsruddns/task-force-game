using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TaskForce.Rts
{
    public sealed partial class UnitCommand
    {
        private (DevelopmentRosterMember Owner, int Grade, bool Sustained, bool SignalPractice, string ManaProfile)? bioMarkerAim;
        internal bool DevelopmentBioMarkerAiming => bioMarkerAim?.Owner != null && bioMarkerAim.Value.Owner == DevelopmentSkillMember;
        internal IReadOnlyList<DevelopmentBioMarker> DevelopmentBioMarkers =>
            trainingRoster?.BioExercises.Markers ?? Array.Empty<DevelopmentBioMarker>();
        internal int DevelopmentBioSelectedCount => trainingRoster?.BioExercises.SelectedCount ?? 0;
        internal bool CanEditDevelopmentMarkers => DevelopmentSkillMember?.Member.RoleId is
            "bio-enhanced-operative" or "infiltration-specialist" or "advanced-weapons-specialist" or "pyro-specialist";

        internal bool BeginDevelopmentBioMarker(int grade, bool sustained = false)
        {
            if (Time.timeScale <= 0 || !CanEditDevelopmentMarkers || grade is < 1 or > 4) return false;
            ClearDevelopmentPointAim();
            bioMarkerAim = (DevelopmentSkillMember, grade, sustained, false, null);
            return true;
        }

        internal bool BeginDevelopmentSignalPracticeMarker()
        {
            var member = DevelopmentSkillMember;
            if (DevelopmentTrainingPaused || member?.Design?.Signal == null) return false;
            ClearDevelopmentPointAim();
            bioMarkerAim = (member, 1, false, true, null);
            return true;
        }

        internal bool ConfirmDevelopmentBioMarker(Vector3 point)
        {
            if (Time.timeScale <= 0 || !DevelopmentBioMarkerAiming ||
                DevelopmentSupplyFloors?.TryResolveAreaFloor(point, out _) != true ||
                !trainingRoster.BioExercises.Register(point, bioMarkerAim.Value.Grade, bioMarkerAim.Value.Sustained,
                    bioMarkerAim.Value.SignalPractice, bioMarkerAim.Value.ManaProfile)) return false;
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

        internal SkillResult UseDevelopmentOverchargeExercise()
        {
            var member = DevelopmentSkillMember;
            if (Time.timeScale <= 0 || member?.Member.RoleId != "advanced-weapons-specialist") return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.E);
            if (status.Block != SkillResult.None) return status.Block;
            var marker = trainingRoster.BioExercises.SingleSelectedMarker;
            if (marker == null) return SkillResult.NoBenefit;
            if (!member.CommitOvercharge()) return SkillResult.Blocked;
            marker.Apply(member.SkillPreview(GrowthSkill.E).Value.AreaHealthLoss);
            return SkillResult.Applied;
        }

        internal SkillResult UseDevelopmentPyroExercise()
        {
            var member = DevelopmentSkillMember;
            if (Time.timeScale <= 0 || member?.Member.RoleId != "pyro-specialist") return SkillResult.Blocked;
            var status = member.ReadSkill(GrowthSkill.R);
            if (status.Block != SkillResult.None) return status.Block;
            var data = member.SkillPreview(GrowthSkill.R).Value;
            var unit = selection.Selected[0].transform;
            var markers = trainingRoster.BioExercises.InFan(unit.position, unit.forward, data.Range).ToArray();
            if (markers.Length == 0) return SkillResult.NoBenefit;
            if (!member.CommitPyroExercise()) return SkillResult.Blocked;
            foreach (var marker in markers) marker.ApplyPyro(member, data);
            return SkillResult.Applied;
        }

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
