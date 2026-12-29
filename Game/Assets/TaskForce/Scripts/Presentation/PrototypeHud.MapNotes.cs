using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TaskForce.Rts
{
    public sealed partial class PrototypeHud
    {
        private static readonly string[] MapNoteSymbols = { "+", "!", "#" };
        private static readonly Color[] MapNoteColors =
        {
            new(1f, .79f, .34f), new(.42f, .95f, 1f), new(1f, .62f, .84f)
        };

        private readonly Text[] mapNoteMarks = new Text[MatchMapNotes.Capacity];
        private readonly Button[] mapNoteRows = new Button[MatchMapNotes.Capacity];
        private (Text Text, string Key)[] mapNoteLabels;
        private RectTransform mapNotesPanel, mapNotesInputShield;
        private InputField mapNoteName;
        private Text openMapNotesLabel, mapNoteStatus, mapNoteColorLabel, mapNoteIconLabel;
        private Button saveMapNote, deleteMapNote;
        private MatchMapNote mapNoteDraft;
        private bool mapNotePicking, mapNoteHasPoint, mapNoteKorean;
        private int renderedMapNotesRevision = -1;
        private bool renderedMapNotesVisible;
        private string mapNoteFeedback;

        internal bool MapNotesOpen => mapNotesPanel != null && mapNotesPanel.gameObject.activeSelf;

        private void CreateMapNotes(Transform canvas)
        {
            CreateHudButton(disasterMap, "Open Map Notes", 142, out openMapNotesLabel, -110, 102)
                .onClick.AddListener(OpenMapNotes);
            for (int i = 0; i < mapNoteMarks.Length; i++)
            {
                var mark = CreateLabel("Minimap note " + (i + 1), disasterMap, 0, 0, 18);
                mark.rectTransform.pivot = Vector2.one * .5f;
                mark.alignment = TextAnchor.MiddleCenter;
                mark.fontSize = 16;
                mark.raycastTarget = false;
                mark.gameObject.SetActive(false);
                mapNoteMarks[i] = mark;
            }

            mapNotesInputShield = CreateBarPart("Map Notes Input Shield", canvas, new Color(0f, 0f, 0f, .08f));
            SetMapRect(mapNotesInputShield, Vector2.zero, Vector2.one);
            mapNotesInputShield.GetComponent<Image>().raycastTarget = true;
            var trigger = mapNotesInputShield.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (data is PointerEventData pointer)
                    HandleMinimapClick(pointer.position, pointer.pressEventCamera, pointer.button, Application.isFocused);
            });
            trigger.triggers.Add(click);
            mapNotesInputShield.gameObject.SetActive(false);

            mapNotesPanel = CreatePanel("Map Notes", canvas, new Vector2(.5f, .5f), Vector2.zero, new Vector2(368, 352));
            var title = CreateLabel("Map Notes Title", mapNotesPanel, 12, 8, 344);
            for (int i = 0; i < mapNoteRows.Length; i++)
            {
                int slot = i;
                var row = CreateHudButton(mapNotesPanel, "Map Note Row " + (i + 1), 34 + i * 30, out var caption, 12, 344);
                caption.font = UiText.UserInputFont;
                caption.supportRichText = false;
                row.onClick.AddListener(() =>
                {
                    var entries = command.ActiveEncounter.MapNotes.Entries;
                    if (slot < entries.Count) ShowMapNoteDraft(entries[slot], hasPoint: true);
                });
                mapNoteRows[i] = row;
            }

            var field = CreateBarPart("Map Note Name", mapNotesPanel, new Color(.14f, .21f, .23f));
            PositionTop(field, 12, 189, 344, 30);
            field.GetComponent<Image>().raycastTarget = true;
            mapNoteName = field.gameObject.AddComponent<InputField>();
            mapNoteName.targetGraphic = field.GetComponent<Image>();
            mapNoteName.characterLimit = MatchMapNotes.NameLimit;
            mapNoteName.textComponent = CreateLabel("Map Note Text", field, 8, 4, 326);
            mapNoteName.textComponent.font = UiText.UserInputFont;
            mapNoteName.textComponent.supportRichText = false;
            var placeholder = CreateLabel("Map Note Placeholder", field, 8, 4, 326);
            mapNoteName.placeholder = placeholder;

            CreateHudButton(mapNotesPanel, "Pick Map Note Point", 224, out var pick, 12, 118)
                .onClick.AddListener(() =>
                {
                    mapNotePicking = true;
                    mapNoteFeedback = null;
                    RefreshMapNoteControls();
                });
            CreateHudButton(mapNotesPanel, "Cycle Map Note Color", 224, out mapNoteColorLabel, 134, 106).onClick.AddListener(() =>
            {
                mapNoteDraft.color = (MapNoteColor)(((int)mapNoteDraft.color + 1) % MapNoteColors.Length);
                RefreshMapNoteControls();
            });
            CreateHudButton(mapNotesPanel, "Cycle Map Note Icon", 224, out mapNoteIconLabel, 244, 112).onClick.AddListener(() =>
            {
                mapNoteDraft.icon = (MapNoteIcon)(((int)mapNoteDraft.icon + 1) % MapNoteSymbols.Length);
                RefreshMapNoteControls();
            });

            mapNoteStatus = CreateLabel("Map Note Status", mapNotesPanel, 12, 260, 344);
            PositionTop(mapNoteStatus.rectTransform, 12, 260, 344, 48);
            mapNoteStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            CreateHudButton(mapNotesPanel, "New Map Note", 312, out var fresh, 12, 80)
                .onClick.AddListener(() => ShowMapNoteDraft(default, hasPoint: false));
            saveMapNote = CreateHudButton(mapNotesPanel, "Save Map Note", 312, out var save, 96, 80);
            saveMapNote.onClick.AddListener(() =>
            {
                mapNoteDraft.name = mapNoteName.text;
                if (mapNoteHasPoint && command.ActiveEncounter.MapNotes.TrySave(mapNoteDraft, command.MinimapLayout.Bounds, out var id))
                {
                    mapNoteDraft.id = id;
                    mapNoteName.SetTextWithoutNotify(mapNoteDraft.name.Trim());
                    mapNoteFeedback = "MapNoteSaved";
                }
                else mapNoteFeedback = "MapNoteInvalid";
                RefreshMapNoteControls();
                RefreshMapNoteMarks();
            });
            deleteMapNote = CreateHudButton(mapNotesPanel, "Delete Map Note", 312, out var delete, 180, 80);
            deleteMapNote.onClick.AddListener(() =>
            {
                if (command.ActiveEncounter.MapNotes.Delete(mapNoteDraft.id)) ShowMapNoteDraft(default, hasPoint: false);
                RefreshMapNoteMarks();
            });
            CreateHudButton(mapNotesPanel, "Close Map Notes", 312, out var close, 264, 92)
                .onClick.AddListener(() => CloseMapNotes());
            mapNoteLabels = new[] { (title, "MapNotes"), (placeholder, "MapNoteName"), (pick, "MapNotePoint"),
                (fresh, "MapNoteNew"), (save, "MapNoteSave"), (delete, "MapNoteDelete"), (close, "SaveBack") };
            mapNotesPanel.gameObject.SetActive(false);
            openMapNotesLabel.text = UiText.Get("MapNotes");
        }

        private void OpenMapNotes()
        {
            if (!command.AcceptsWorldInput || LiveGrowthPlanOpen ||
                command.GetComponent<FormationPanel>()?.BlocksWorldInput == true) return;
            mapNotesInputShield.gameObject.SetActive(true);
            mapNotesInputShield.SetAsLastSibling();
            mapNotesPanel.gameObject.SetActive(true);
            mapNotesPanel.SetAsLastSibling();
            ShowMapNoteDraft(default, hasPoint: false);
        }

        internal bool CloseMapNotes()
        {
            if (!MapNotesOpen) return false;
            if (EventSystem.current?.currentSelectedGameObject?.transform.IsChildOf(mapNotesPanel) == true)
                EventSystem.current.SetSelectedGameObject(null);
            mapNotesPanel.gameObject.SetActive(false);
            mapNotesInputShield.gameObject.SetActive(false);
            mapNotePicking = false;
            command.GetComponent<FormationPanel>()?.SuppressWorldInputForFrame();
            return true;
        }

        private void ShowMapNoteDraft(MatchMapNote note, bool hasPoint)
        {
            mapNoteDraft = note;
            mapNoteHasPoint = hasPoint;
            mapNotePicking = false;
            mapNoteFeedback = null;
            mapNoteName.SetTextWithoutNotify(note.name ?? "");
            RefreshMapNoteControls();
        }

        private bool TryPickMapNotePoint(Vector2 screen, Camera eventCamera)
        {
            if (!mapNotePicking || !TryMinimapClickPoint(screen, eventCamera, out var world)) return false;
            mapNoteDraft.point = world;
            mapNoteHasPoint = true;
            mapNotePicking = false;
            RefreshMapNoteControls();
            return true;
        }

        private void RefreshMapNoteControls()
        {
            mapNoteName.textComponent.font = UiText.UserInputFont;
            foreach (var label in mapNoteLabels) label.Text.text = UiText.Get(label.Key);
            var entries = command.ActiveEncounter.MapNotes.Entries;
            for (int i = 0; i < mapNoteRows.Length; i++)
            {
                var row = mapNoteRows[i];
                row.gameObject.SetActive(i < entries.Count);
                if (i >= entries.Count) continue;
                var note = entries[i];
                var caption = row.GetComponentInChildren<Text>();
                caption.font = UiText.UserInputFont;
                caption.text = $"{(note.id == mapNoteDraft.id ? "> " : "")}{MapNoteSymbols[(int)note.icon]}  {note.name}";
                caption.color = MapNoteColors[(int)note.color];
            }
            bool editing = !string.IsNullOrEmpty(mapNoteDraft.id);
            deleteMapNote.interactable = editing;
            saveMapNote.interactable = mapNoteHasPoint && !mapNotePicking && (editing || entries.Count < MatchMapNotes.Capacity);
            mapNoteColorLabel.text = UiText.Get("MapNoteColor" + mapNoteDraft.color);
            mapNoteColorLabel.color = MapNoteColors[(int)mapNoteDraft.color];
            mapNoteIconLabel.text = UiText.Get("MapNoteIcon" + mapNoteDraft.icon);
            mapNoteStatus.text = UiText.Get(mapNoteFeedback ?? (mapNotePicking ? "MapNotePicking" :
                !editing && entries.Count == MatchMapNotes.Capacity ? "MapNoteFull" :
                mapNoteHasPoint ? "MapNoteReady" : "MapNoteNoPoint"));
        }

        private void RefreshMapNoteMarks()
        {
            if (openMapNotesLabel == null) return;
            if (mapNoteKorean != UiText.IsKorean)
            {
                mapNoteKorean = UiText.IsKorean;
                openMapNotesLabel.text = UiText.Get("MapNotes");
                if (MapNotesOpen) RefreshMapNoteControls();
            }
            var notes = command.ActiveEncounter.MapNotes;
            bool visible = command.Display.Shows(HudDisplay.MapNotes);
            if (renderedMapNotesRevision == notes.Revision && renderedMapNotesVisible == visible) return;
            renderedMapNotesRevision = notes.Revision;
            renderedMapNotesVisible = visible;
            for (int i = 0; i < mapNoteMarks.Length; i++)
            {
                var mark = mapNoteMarks[i];
                mark.gameObject.SetActive(visible && i < notes.Entries.Count);
                if (!mark.gameObject.activeSelf) continue;
                var note = notes.Entries[i];
                mark.text = MapNoteSymbols[(int)note.icon];
                mark.color = MapNoteColors[(int)note.color];
                SetMapMarker(mark.rectTransform, MapCoordinates(command.MinimapLayout.Bounds, note.point), new Vector2(18, 20));
            }
        }
    }
}
