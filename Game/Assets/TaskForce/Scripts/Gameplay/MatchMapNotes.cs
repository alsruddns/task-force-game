using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum MapNoteColor { Amber, Cyan, Pink }
    internal enum MapNoteIcon { Plus, Exclamation, Hash }

    [Serializable]
    internal struct MatchMapNote
    {
        public string id, name;
        public Vector2 point;
        public MapNoteColor color;
        public MapNoteIcon icon;
    }

    internal sealed class MatchMapNotes
    {
        internal const int Capacity = 5, NameLimit = 24;
        private readonly List<MatchMapNote> entries = new();
        internal IReadOnlyList<MatchMapNote> Entries => entries;
        internal int Revision { get; private set; }

        internal MatchMapNote[] Capture() => entries.ToArray();

        internal void Restore(MatchMapNote[] saved)
        {
            entries.Clear();
            if (saved != null) entries.AddRange(saved);
            Revision++;
        }

        internal bool TrySave(MatchMapNote note, Rect bounds, out string id)
        {
            id = note.id;
            note.name = note.name?.Trim();
            if (!ValidNote(note, bounds)) return false;
            if (string.IsNullOrEmpty(id))
            {
                if (entries.Count >= Capacity) return false;
                note.id = id = Guid.NewGuid().ToString("N");
                entries.Add(note);
            }
            else
            {
                int index = IndexOf(id);
                if (index < 0) return false;
                entries[index] = note;
            }
            Revision++;
            return true;
        }

        internal bool Delete(string id)
        {
            int index = IndexOf(id);
            if (index < 0) return false;
            entries.RemoveAt(index);
            Revision++;
            return true;
        }

        private int IndexOf(string id) => entries.FindIndex(note => note.id == id);

        internal static bool Valid(MatchMapNote[] saved, Rect? bounds = null)
        {
            if (saved == null) return true;
            if (saved.Length > Capacity) return false;
            var ids = new HashSet<Guid>();
            foreach (var note in saved)
                if (!Guid.TryParseExact(note.id, "N", out var id) || id == Guid.Empty || !ids.Add(id) ||
                    !ValidNote(note, bounds)) return false;
            return true;
        }

        private static bool ValidNote(MatchMapNote note, Rect? bounds)
        {
            if (string.IsNullOrEmpty(note.name) || note.name.Length > NameLimit || note.name != note.name.Trim() ||
                !float.IsFinite(note.point.x) || !float.IsFinite(note.point.y) ||
                !Enum.IsDefined(typeof(MapNoteColor), note.color) || !Enum.IsDefined(typeof(MapNoteIcon), note.icon)) return false;
            if (bounds is Rect map && (note.point.x < map.xMin || note.point.x > map.xMax ||
                note.point.y < map.yMin || note.point.y > map.yMax)) return false;
            foreach (char character in note.name)
                if (char.IsControl(character)) return false;
            return true;
        }
    }

    public sealed partial class Encounter
    {
        internal MatchMapNotes MapNotes { get; } = new();
    }
}
