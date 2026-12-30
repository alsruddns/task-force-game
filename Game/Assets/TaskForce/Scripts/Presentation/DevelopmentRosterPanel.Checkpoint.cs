namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private DevelopmentTrainingCheckpoint sessionCheckpoint;

        internal bool SaveSessionCheckpoint()
        {
            var snapshot = command?.CaptureDevelopmentCheckpoint();
            if (snapshot == null) return false;
            sessionCheckpoint = snapshot;
            message = Local("이 세션에 체크포인트를 저장했습니다.", "Checkpoint stored for this session.");
            return true;
        }

        internal bool LoadSessionCheckpoint()
        {
            if (sessionCheckpoint == null) return false;
            var restored = command?.RestoreDevelopmentCheckpoint(sessionCheckpoint);
            if (restored == null)
            {
                message = Local("체크포인트를 복원할 수 없습니다.", "The checkpoint could not be restored.");
                return false;
            }
            roster = restored;
            investmentOwner = null;
            ResetTrainingExperienceInput();
            message = Local("체크포인트를 복원했습니다.", "Checkpoint restored.");
            return true;
        }

        private void DrawSessionCheckpointButtons()
        {
            UnityEngine.GUI.enabled = Training;
            if (UnityEngine.GUILayout.Button(Local("세션 체크포인트 저장", "Store session checkpoint"))) SaveSessionCheckpoint();
            UnityEngine.GUI.enabled = sessionCheckpoint != null;
            if (UnityEngine.GUILayout.Button(Local("세션 체크포인트 복원", "Restore session checkpoint"))) LoadSessionCheckpoint();
            UnityEngine.GUI.enabled = true;
        }
    }
}
