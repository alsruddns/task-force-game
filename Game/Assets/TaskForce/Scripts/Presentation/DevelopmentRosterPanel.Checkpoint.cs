namespace TaskForce.Rts
{
    internal sealed partial class DevelopmentRosterPanel
    {
        private DevelopmentTrainingCheckpoint sessionCheckpoint;
        private const string FileIdField = "QA16 checkpoint file ID";
        private string checkpointFileId = "";
        private DevelopmentCheckpointFile[] checkpointFiles;
        private bool showCheckpointFiles;
        private UnityEngine.Vector2 checkpointScroll;

        internal DevelopmentCheckpointFile[] RefreshTrainingCheckpointFiles(DevelopmentTrainingStore store) =>
            checkpointFiles = store?.List(command.CanResumeDevelopmentCheckpoint);

        internal bool SelectTrainingCheckpointFile(string id)
        {
            if (checkpointFiles == null) return false;
            foreach (var file in checkpointFiles)
            {
                if (file.Id != id || file.Status != DevelopmentCheckpointFileStatus.Ready) continue;
                checkpointFileId = id;
                return true;
            }
            return false;
        }

        internal bool ResumeSelectedTrainingCheckpoint(DevelopmentTrainingStore store) =>
            ImportTrainingCheckpoint(store, checkpointFileId);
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
                ResumeSelectedTrainingCheckpoint(DevelopmentTrainingStore.OpenDevelopmentStore());
            UnityEngine.GUI.enabled = true;
            if (!Training) DrawTrainingCheckpointFiles();
        }

        private void DrawTrainingCheckpointFiles()
        {
            if (UnityEngine.GUILayout.Button(showCheckpointFiles
                ? Local("QA16 파일 목록 닫기", "Close QA16 file list")
                : Local("QA16 파일 목록 열기", "Open QA16 file list")))
            {
                showCheckpointFiles = !showCheckpointFiles;
                if (showCheckpointFiles) RefreshTrainingCheckpointFiles(DevelopmentTrainingStore.OpenDevelopmentStore());
            }
            if (!showCheckpointFiles) return;
            if (UnityEngine.GUILayout.Button(Local("파일 목록 새로고침", "Refresh file list")))
                RefreshTrainingCheckpointFiles(DevelopmentTrainingStore.OpenDevelopmentStore());
            if (checkpointFiles == null)
            {
                UnityEngine.GUILayout.Label(Local("QA16 파일 목록을 읽을 수 없습니다.", "Could not read the QA16 file list."));
                return;
            }
            if (checkpointFiles.Length == 0)
            {
                UnityEngine.GUILayout.Label(Local("표시할 QA16 파일이 없습니다.", "No QA16 files to display."));
                return;
            }

            checkpointScroll = UnityEngine.GUILayout.BeginScrollView(checkpointScroll, UnityEngine.GUILayout.Height(140));
            foreach (var file in checkpointFiles)
            {
                string name = checkpointFileId == file.Id ? "✓ " + file.Id : file.Id;
                string metadata = $"{name} · {file.ModifiedUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
                if (file.Status == DevelopmentCheckpointFileStatus.Ready)
                {
                    double minutes = System.Math.Floor(file.Elapsed / 60);
                    double seconds = System.Math.Floor(file.Elapsed % 60);
                    string row = metadata + "\n" + Local($"{file.Team} · {file.Members}명 · 진행 {minutes:0}:{seconds:00}",
                        $"{file.Team} · {file.Members} members · elapsed {minutes:0}:{seconds:00}");
                    if (UnityEngine.GUILayout.Button(row)) SelectTrainingCheckpointFile(file.Id);
                }
                else
                {
                    string status = file.Status == DevelopmentCheckpointFileStatus.Unsupported
                        ? Local("미지원 버전", "Unsupported version")
                        : Local("손상 또는 유효하지 않은 상태", "Damaged or invalid state");
                    UnityEngine.GUILayout.Label(metadata + " · " + status);
                }
            }
            UnityEngine.GUILayout.EndScrollView();
        }
    }
}
