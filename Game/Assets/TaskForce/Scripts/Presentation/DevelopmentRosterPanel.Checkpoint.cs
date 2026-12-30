namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private DevelopmentTrainingCheckpoint sessionCheckpoint;
        private const string FileIdField = "QA16 checkpoint file ID";
        private string checkpointFileId = "";
        internal bool TrainingCheckpointFieldFocused { get; private set; }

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
            return RestoreTrainingCheckpoint(sessionCheckpoint);
        }

        internal string ExportTrainingCheckpoint(DevelopmentTrainingStore store) =>
            command?.CaptureDevelopmentCheckpoint() is { } snapshot ? store?.Export(snapshot) : null;

        internal bool ImportTrainingCheckpoint(DevelopmentTrainingStore store, string id) =>
            RestoreTrainingCheckpoint(store?.Import(id));

        private bool RestoreTrainingCheckpoint(DevelopmentTrainingCheckpoint checkpoint)
        {
            if (checkpoint == null)
            {
                message = Local("읽을 수 있는 QA16 체크포인트가 없습니다.", "No readable QA16 checkpoint.");
                return false;
            }
            var restored = command?.RestoreDevelopmentCheckpoint(checkpoint);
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

            UnityEngine.GUILayout.Label(Local("QA16 파일 ID", "QA16 snapshot ID"));
            UnityEngine.GUI.SetNextControlName(FileIdField);
            checkpointFileId = UnityEngine.GUILayout.TextField(checkpointFileId, 32);
            TrainingCheckpointFieldFocused = UnityEngine.GUI.GetNameOfFocusedControl() == FileIdField;
            UnityEngine.GUI.enabled = Training;
            if (UnityEngine.GUILayout.Button(Local("새 QA16 파일 저장", "Save new QA16 file")))
            {
                string id = ExportTrainingCheckpoint(DevelopmentTrainingStore.OpenDevelopmentStore());
                if (id != null) checkpointFileId = id;
                message = id != null ? Local("새 QA16 파일을 저장했습니다.", "New QA16 file saved.") :
                    Local("QA16 파일을 저장하지 못했습니다.", "Could not save QA16 file.");
            }
            UnityEngine.GUI.enabled = checkpointFileId.Length == 32;
            if (UnityEngine.GUILayout.Button(Local("선택한 QA16 파일 재개", "Resume selected QA16 file")))
                ImportTrainingCheckpoint(DevelopmentTrainingStore.OpenDevelopmentStore(), checkpointFileId);
            UnityEngine.GUI.enabled = true;
        }
    }
}
