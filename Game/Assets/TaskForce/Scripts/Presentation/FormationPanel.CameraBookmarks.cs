using UnityEngine;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class FormationPanel
    {
        private bool cameraBookmarksOpen, confirmCameraBookmarkDelete;
        private int cameraBookmarkIndex;
        private string cameraBookmarkName;
        private CameraBookmarkResult? cameraBookmarkResult;

        private RtsCameraController BookmarkCamera => command.GetComponent<RtsInputController>()?.CameraController;
        private MatchCameraBookmarks Bookmarks => command.ActiveEncounter.CameraBookmarks;

        private void OpenCameraBookmarks()
        {
            cameraBookmarksOpen = true;
            cameraBookmarkIndex = -1;
            cameraBookmarkName = "";
            cameraBookmarkResult = null;
            DrawCameraBookmarks();
        }

        private void DrawCameraBookmarks()
        {
            if (confirmCameraBookmarkDelete)
            {
                Confirm("CameraBookmarkConfirmDelete", DeleteCameraBookmark, BackFromCameraBookmarkDelete);
                return;
            }

            StartSavePage("CameraBookmarks");
            var entries = Bookmarks.Entries;
            Label(saveCard, UiText.Get("CameraBookmarkCount", entries.Count, MatchCameraBookmarks.Capacity), 24, 62, 630, 25, 17);
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                var row = SaveButton(saveCard, $"Select Camera Bookmark {i + 1}", "CameraBookmarks", 24, 92 + i * 43, 630,
                    () => SelectCameraBookmark(index));
                var caption = row.GetComponentInChildren<Text>();
                caption.font = UiText.UserInputFont;
                caption.supportRichText = false;
                caption.text = $"{(i == cameraBookmarkIndex ? "> " : "")}{i + 1}. {entries[i].name}";
            }

            var field = Element<Image>(saveCard, "Camera Bookmark Name", new Vector2(630, 36), new Vector2(24, -311));
            field.color = new Color(.14f, .21f, .23f);
            var input = field.gameObject.AddComponent<InputField>();
            input.targetGraphic = field;
            input.textComponent = Label(field.transform, "", 10, 0, 610, 36, 17);
            input.textComponent.font = UiText.UserInputFont;
            input.textComponent.supportRichText = false;
            input.placeholder = Label(field.transform, UiText.Get("CameraBookmarkName"), 10, 0, 610, 36, 16);
            input.characterLimit = MatchCameraBookmarks.NameLimit;
            input.SetTextWithoutNotify(cameraBookmarkName);
            input.onValueChanged.AddListener(value => cameraBookmarkName = value);

            bool selected = cameraBookmarkIndex >= 0 && cameraBookmarkIndex < entries.Count;
            SaveButton(saveCard, "Add Camera Bookmark", "CameraBookmarkAdd", 24, 356, 149, AddCameraBookmark);
            SaveButton(saveCard, "Load Camera Bookmark", "CameraBookmarkGo", 184, 356, 149, GoToCameraBookmark).interactable = selected;
            SaveButton(saveCard, "Rename Camera Bookmark", "CameraBookmarkRename", 344, 356, 149,
                () => ShowCameraBookmarkResult(Bookmarks.Rename(cameraBookmarkIndex, cameraBookmarkName))).interactable = selected;
            SaveButton(saveCard, "Update Camera Bookmark", "CameraBookmarkUpdate", 504, 356, 149,
                () => ShowCameraBookmarkResult(Bookmarks.UpdatePose(cameraBookmarkIndex, BookmarkCamera.CaptureMatchPose()))).interactable = selected;
            if (cameraBookmarkResult.HasValue)
                Label(saveCard, UiText.Get("CameraBookmark" + cameraBookmarkResult), 24, 404, 630, 30, 15);
            SaveButton(saveCard, "Close Camera Bookmarks", "SaveBack", 24, 448, 156, DrawPause);
            SaveButton(saveCard, "Delete Camera Bookmark", "CameraBookmarkDelete", 498, 448, 156, () =>
            {
                confirmCameraBookmarkDelete = true;
                DrawCameraBookmarks();
            }).interactable = selected;
        }

        private void SelectCameraBookmark(int index)
        {
            cameraBookmarkIndex = index;
            cameraBookmarkName = Bookmarks.Entries[index].name;
            cameraBookmarkResult = null;
            DrawCameraBookmarks();
        }

        private void AddCameraBookmark()
        {
            var result = Bookmarks.Add(cameraBookmarkName, BookmarkCamera.CaptureMatchPose());
            if (result == CameraBookmarkResult.Added)
            {
                cameraBookmarkIndex = Bookmarks.Entries.Count - 1;
                cameraBookmarkName = "";
            }
            ShowCameraBookmarkResult(result);
        }

        private void ShowCameraBookmarkResult(CameraBookmarkResult result)
        {
            cameraBookmarkResult = result;
            DrawCameraBookmarks();
        }

        private void GoToCameraBookmark()
        {
            BookmarkCamera.RestoreMatchPose(Bookmarks.Entries[cameraBookmarkIndex].pose);
            CloseSaveMenu();
        }

        private void DeleteCameraBookmark()
        {
            cameraBookmarkResult = Bookmarks.Delete(cameraBookmarkIndex);
            cameraBookmarkIndex = -1;
            cameraBookmarkName = "";
            BackFromCameraBookmarkDelete();
        }

        private void BackFromCameraBookmarkDelete()
        {
            confirmCameraBookmarkDelete = false;
            DrawCameraBookmarks();
        }
    }
}
