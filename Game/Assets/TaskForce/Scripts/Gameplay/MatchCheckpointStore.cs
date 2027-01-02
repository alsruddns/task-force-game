using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace TaskForce.Rts
{
    internal readonly struct CheckpointSlot
    {
        internal readonly string Id;
        internal readonly CheckpointStatus Status;
        internal readonly string Map;
        internal readonly WeatherDifficulty Difficulty;
        internal readonly double Elapsed;
        internal readonly int Surviving;
        internal readonly long SavedUtcTicks;
        internal readonly bool CanResume;
        internal readonly string RunId, Name;

        internal CheckpointSlot(string id, CheckpointStatus status, MapMatchCheckpoint checkpoint, bool isolatedRoster = false)
        {
            Id = id;
            Status = status;
            Map = checkpoint?.mapId;
            Difficulty = checkpoint?.difficulty ?? default;
            Elapsed = checkpoint?.elapsed ?? 0;
            Surviving = checkpoint?.surviving ?? 0;
            SavedUtcTicks = checkpoint?.savedUtcTicks ?? 0;
            CanResume = status == CheckpointStatus.Ok && checkpoint?.CanResumeAs(isolatedRoster) == true;
            RunId = checkpoint?.runId;
            Name = checkpoint?.slotName;
        }
    }

    internal sealed class MatchCheckpointStore
    {
        private const int EnvelopeVersion = 1, MaxBytes = 24 * 1024 * 1024;
        private const string Extension = ".checkpoint";
        private static readonly UTF8Encoding EncodingUtf8 = new(false, true);
        private readonly string directory;
        private readonly bool isolatedRoster;
        private readonly MatchSaveType? playerSlotType;

        [Serializable]
        private sealed class Envelope
        {
            public int version;
            public string payload, digest;
        }

        internal MatchCheckpointStore(string directory, bool isolatedRoster = false, MatchSaveType? playerSlotType = null)
        {
            this.directory = Path.GetFullPath(directory);
            this.isolatedRoster = isolatedRoster;
            this.playerSlotType = playerSlotType;
        }
        internal static MatchCheckpointStore DevelopmentSlots() =>
            new(Path.Combine(Application.persistentDataPath, "MatchSlots", "Development"));

        internal CheckpointStatus Write(string id, MapMatchCheckpoint checkpoint, long? resumedBackupTicks = null)
        {
            if (!TryPath(id, out string target)) return CheckpointStatus.InvalidSlot;
            CheckpointStatus state = ValidateSlot(id, checkpoint, CheckpointStatus.Unavailable);
            if (state != CheckpointStatus.Ok) return state;

            string payload = JsonUtility.ToJson(checkpoint);
            string encoded = JsonUtility.ToJson(new Envelope
            {
                version = EnvelopeVersion, payload = payload, digest = Digest(payload)
            });
            if (EncodingUtf8.GetByteCount(encoded) > MaxBytes) return CheckpointStatus.IoFailure;
            string pending = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                using var slotLock = new FileStream(target + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                var previous = ReadFile(id, target, out _);
                bool repair = previous == CheckpointStatus.Corrupt && resumedBackupTicks.HasValue &&
                    ReadFile(id, target + ".bak", out var backup) == CheckpointStatus.Ok &&
                    backup.runId == checkpoint.runId && backup.kind == checkpoint.kind && backup.savedUtcTicks == resumedBackupTicks;
                if (!repair && previous is not (CheckpointStatus.Ok or CheckpointStatus.Missing)) return previous;
                using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = EncodingUtf8.GetBytes(encoded);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }
                // A damaged primary must never replace the backup that the player resumed.
                if (repair) File.Replace(pending, target, null);
                else if (previous == CheckpointStatus.Ok) File.Replace(pending, target, target + ".bak");
                else File.Move(pending, target);
                return CheckpointStatus.Ok;
            }
            catch (IOException) { return CheckpointStatus.IoFailure; }
            catch (UnauthorizedAccessException) { return CheckpointStatus.IoFailure; }
            finally
            {
                try { File.Delete(pending); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        internal CheckpointStatus Read(string id, out MapMatchCheckpoint checkpoint, bool previous = false)
        {
            checkpoint = null;
            if (!TryPath(id, out string path)) return CheckpointStatus.InvalidSlot;
            return ReadFile(id, previous ? path + ".bak" : path, out checkpoint);
        }

        internal CheckpointStatus Delete(string id)
        {
            if (!TryPath(id, out var path)) return CheckpointStatus.InvalidSlot;
            try
            {
                if (!Directory.Exists(directory)) return CheckpointStatus.Ok;
                using var slotLock = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                File.Delete(path);
                File.Delete(path + ".bak");
                return CheckpointStatus.Ok;
            }
            catch (IOException) { return CheckpointStatus.IoFailure; }
            catch (UnauthorizedAccessException) { return CheckpointStatus.IoFailure; }
        }

        internal static bool CanOfferBackup(CheckpointStatus status) =>
            status is CheckpointStatus.Corrupt or CheckpointStatus.Missing or CheckpointStatus.Incompatible;

        internal CheckpointStatus List(out IReadOnlyList<CheckpointSlot> slots)
        {
            slots = Array.Empty<CheckpointSlot>();
            try
            {
                if (!Directory.Exists(directory)) return CheckpointStatus.Ok;
                var found = new List<(CheckpointSlot Slot, long DisplayedTicks)>();
                var ids = Directory.EnumerateFiles(directory, "*" + Extension + "*", SearchOption.TopDirectoryOnly)
                    .Select(Path.GetFileName)
                    .Select(name => name.EndsWith(Extension, StringComparison.Ordinal) ? name[..^Extension.Length] :
                        name.EndsWith(Extension + ".bak", StringComparison.Ordinal) ? name[..^(Extension.Length + 4)] : null)
                    .Where(id => id != null).Distinct(StringComparer.Ordinal);
                foreach (string id in ids)
                {
                    if (!TryPath(id, out var path)) continue;
                    var status = ReadFile(id, path, out var checkpoint);
                    var slot = new CheckpointSlot(id, status, checkpoint, isolatedRoster);
                    long displayedTicks = slot.SavedUtcTicks;
                    if (playerSlotType.HasValue && CanOfferBackup(status) &&
                        ReadFile(id, path + ".bak", out var backup) == CheckpointStatus.Ok)
                        displayedTicks = backup.savedUtcTicks;
                    found.Add((slot, displayedTicks));
                }
                slots = found.OrderByDescending(entry => entry.DisplayedTicks)
                    .ThenBy(entry => entry.Slot.Id, StringComparer.Ordinal).Select(entry => entry.Slot).ToArray();
                return CheckpointStatus.Ok;
            }
            catch (IOException) { return CheckpointStatus.IoFailure; }
            catch (UnauthorizedAccessException) { return CheckpointStatus.IoFailure; }
        }

        private bool TryPath(string id, out string path)
        {
            path = null;
            if (!Guid.TryParseExact(id, "N", out var slot) || slot.ToString("N") != id) return false;
            path = Path.Combine(directory, id + Extension);
            return true;
        }

        private CheckpointStatus ValidateSlot(string id, MapMatchCheckpoint checkpoint, CheckpointStatus missingPayload)
        {
            if (checkpoint == null) return missingPayload;
            var status = checkpoint.Validate(isolatedRoster);
            if (status != CheckpointStatus.Ok || !playerSlotType.HasValue) return status;
            if (!checkpoint.CanResumeAs(isolatedRoster)) return CheckpointStatus.Incompatible;
            // Manual saves have their own IDs; automatic slots use the owning run's ID.
            return playerSlotType == MatchSaveType.Manual || id == checkpoint.runId
                ? CheckpointStatus.Ok : CheckpointStatus.Corrupt;
        }

        private CheckpointStatus ReadFile(string id, string path, out MapMatchCheckpoint checkpoint)
        {
            checkpoint = null;
            try
            {
                using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                if (stream.Length <= 0 || stream.Length > MaxBytes) return CheckpointStatus.Corrupt;
                using var reader = new StreamReader(stream, EncodingUtf8, detectEncodingFromByteOrderMarks: false);
                var wrapper = JsonUtility.FromJson<Envelope>(reader.ReadToEnd());
                if (wrapper == null || wrapper.version <= 0) return CheckpointStatus.Corrupt;
                if (wrapper.version != EnvelopeVersion) return CheckpointStatus.Incompatible;
                if (string.IsNullOrEmpty(wrapper.payload) || wrapper.digest != Digest(wrapper.payload)) return CheckpointStatus.Corrupt;

                var decoded = MapMatchCheckpoint.DecodePayload(wrapper.payload);
                var status = ValidateSlot(id, decoded, CheckpointStatus.Corrupt);
                if (status == CheckpointStatus.Ok) checkpoint = decoded;
                return status;
            }
            catch (FileNotFoundException) { return CheckpointStatus.Missing; }
            catch (DirectoryNotFoundException) { return CheckpointStatus.Missing; }
            catch (ArgumentException) { return CheckpointStatus.Corrupt; }
            catch (IOException) { return CheckpointStatus.IoFailure; }
            catch (UnauthorizedAccessException) { return CheckpointStatus.IoFailure; }
        }

        private static string Digest(string payload)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(EncodingUtf8.GetBytes(payload)));
        }
    }
}
