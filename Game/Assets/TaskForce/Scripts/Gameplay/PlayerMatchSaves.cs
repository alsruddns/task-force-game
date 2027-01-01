using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;

namespace TaskForce.Rts
{
    internal enum MatchSaveType { Manual, Wave, Recovery }

    internal sealed class PlayerMatchSaves
    {
        private readonly string abandoned;
        private readonly MatchCheckpointStore[] stores;
        private readonly bool regular;
        private readonly bool isolatedRoster;
        private int minutes;
        private (MatchSaveType Type, string Run, long SavedUtcTicks)? resumedBackup;
        private const string IntervalKey = "taskforce.survival.recovery-minutes";

        internal PlayerMatchSaves(string root, bool regular = false, bool isolatedRoster = false)
        {
            if (isolatedRoster && regular) throw new ArgumentException("Roster test saves require an isolated store.");
            this.regular = regular;
            this.isolatedRoster = isolatedRoster;
            abandoned = Path.Combine(root, "Abandoned");
            stores = new[]
            {
                new MatchCheckpointStore(Path.Combine(root, "Manual"), isolatedRoster, MatchSaveType.Manual),
                new MatchCheckpointStore(Path.Combine(root, "Wave"), isolatedRoster, MatchSaveType.Wave),
                new MatchCheckpointStore(Path.Combine(root, "Recovery"), isolatedRoster, MatchSaveType.Recovery)
            };
            minutes = regular ? PlayerPrefs.GetInt(IntervalKey, 3) : 3;
            if (minutes is not (1 or 3 or 5)) minutes = 3;
        }

        internal static PlayerMatchSaves ForPlayer() =>
            new(Path.Combine(Application.persistentDataPath, "MatchSlots", "Survival"), regular: true);

        internal event Action<Encounter, MatchSaveType> Saved;
        internal int RecoveryMinutes => minutes;

        internal void SetRecoveryMinutes(int value)
        {
            if (value is not (1 or 3 or 5) || value == minutes) return;
            minutes = value;
            if (!regular) return;
            PlayerPrefs.SetInt(IntervalKey, minutes);
            PlayerPrefs.Save();
        }

        internal static bool ValidName(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.Length <= 36 && !name.Any(char.IsControl);

        private static readonly ProfilerMarker SaveMarker = new("TaskForce.QA.MatchSave");

        internal CheckpointStatus Save(Encounter encounter, MatchSaveType type, string name)
        {
            using var measurement = Map01PerformanceMonitor.ProfilingCaptureActive ? SaveMarker.Auto() : default;
            if (encounter?.IsProductionSurvival != true || encounter.IsolatedRoleRoster != isolatedRoster ||
                !ValidName(name)) return CheckpointStatus.Unavailable;
            if (encounter.MatchEnded) return CheckpointStatus.Ended;
            if (encounter.HasUnrestorableInstallationOrder) return CheckpointStatus.Unsafe;
            var status = encounter.CaptureCheckpoint(out var saved, isolatedRoster);
            if (status != CheckpointStatus.Ok) return status;
            if (!saved.HasResumeState) return CheckpointStatus.Unsafe;
            if (IsAbandoned(saved.runId)) return CheckpointStatus.Ended;
            saved.kind = isolatedRoster ? MapMatchCheckpoint.IsolatedRosterKind : MapMatchCheckpoint.PlayerKind;
            saved.slotName = name;
            string slot = type == MatchSaveType.Manual ? Guid.NewGuid().ToString("N") : saved.runId;
            long? backupTicks = resumedBackup is { } backup && backup.Type == type && backup.Run == slot
                ? backup.SavedUtcTicks : null;
            var written = Store(type).Write(slot, saved, backupTicks);
            if (written == CheckpointStatus.Ok)
            {
                if (backupTicks.HasValue) resumedBackup = null;
                Saved?.Invoke(encounter, type);
            }
            return written;
        }

        internal void MarkBackupResumed(MatchSaveType type, string slot, MapMatchCheckpoint saved)
        {
            if (type != MatchSaveType.Manual && saved.CanResumeAs(isolatedRoster) && slot == saved.runId)
                resumedBackup = (type, slot, saved.savedUtcTicks);
        }

        internal CheckpointStatus Read(MatchSaveType type, string id, bool backup, TraitProfile profile,
            out MapMatchCheckpoint match)
        {
            match = null;
            if (isolatedRoster && profile is not { IsRegularProfile: false }) return CheckpointStatus.Unavailable;
            var status = Store(type).Read(id, out match, previous: backup);
            if (status != CheckpointStatus.Ok) return status;
            return IsClosed(match.runId, profile) ? CheckpointStatus.Ended : CheckpointStatus.Ok;
        }

        internal CheckpointStatus List(MatchSaveType type, out IReadOnlyList<CheckpointSlot> slots) =>
            Store(type).List(out slots);

        internal CheckpointStatus Delete(MatchSaveType type, string id) => Store(type).Delete(id);

        internal bool IsClosed(string run, TraitProfile profile) =>
            profile?.HasSettledRun(run) == true || IsAbandoned(run);

        internal CheckpointStatus Discard(string run)
        {
            var status = MarkClosed(run);
            if (status == CheckpointStatus.Ok) RemoveRecovery(run);
            return status;
        }

        internal CheckpointStatus MarkClosed(string run)
        {
            if (!Guid.TryParseExact(run, "N", out _)) return CheckpointStatus.InvalidSlot;
            try
            {
                Directory.CreateDirectory(abandoned);
                using var mark = new FileStream(Path.Combine(abandoned, run), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                mark.Flush(flushToDisk: true);
            }
            catch (IOException) { return CheckpointStatus.IoFailure; }
            catch (UnauthorizedAccessException) { return CheckpointStatus.IoFailure; }
            return CheckpointStatus.Ok;
        }

        internal void RemoveRecovery(string run) => Store(MatchSaveType.Recovery).Delete(run);
        private MatchCheckpointStore Store(MatchSaveType type) => stores[(int)type];
        private bool IsAbandoned(string run) =>
            Guid.TryParseExact(run, "N", out _) && File.Exists(Path.Combine(abandoned, run));
    }

    internal sealed class MatchAutosaves
    {
        private int savedWave;
        private int minutes;
        private double nextRecovery, retryAt;

        internal MatchAutosaves(double elapsed, int wave, int minutes)
        {
            savedWave = wave;
            ChangeInterval(elapsed, minutes);
        }

        private void ChangeInterval(double elapsed, int value)
        {
            minutes = value;
            double interval = minutes * 60;
            nextRecovery = (Math.Floor(elapsed / interval) + 1) * interval;
        }

        internal void Tick(double elapsed, int wave, int recoveryMinutes, Func<MatchSaveType, bool> save)
        {
            if (minutes != recoveryMinutes) ChangeInterval(elapsed, recoveryMinutes);
            if (elapsed < retryAt) return;
            if (wave > savedWave)
            {
                if (save(MatchSaveType.Wave)) savedWave = wave;
                else retryAt = elapsed + 1;
            }
            if (elapsed >= nextRecovery)
            {
                if (save(MatchSaveType.Recovery)) ChangeInterval(elapsed, minutes);
                else retryAt = elapsed + 1;
            }
        }
    }
}
