using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Xml;

namespace TaskForce.Rts
{
    internal enum DevelopmentCheckpointFileStatus { Ready, Unsupported, Invalid }

    internal readonly struct DevelopmentCheckpointFile
    {
        internal readonly string Id, Team;
        internal readonly DateTime ModifiedUtc;
        internal readonly int Members;
        internal readonly double Elapsed;
        internal readonly DevelopmentCheckpointFileStatus Status;

        internal DevelopmentCheckpointFile(string id, DateTime modifiedUtc,
            DevelopmentCheckpointFileStatus status, DevelopmentTrainingCheckpoint snapshot)
        {
            Id = id;
            ModifiedUtc = modifiedUtc;
            Status = status;
            Team = snapshot?.TeamName;
            Members = snapshot?.Members?.Length ?? 0;
            Elapsed = snapshot?.Environment?.Weather.elapsed ?? 0;
        }
    }

    internal sealed class DevelopmentTrainingStore
    {
        private const int MaxBytes = 16 * 1024 * 1024, DigestLength = 32;
        private const string Extension = ".qa16";
        private readonly string directory;

        internal DevelopmentTrainingStore(string directory) => this.directory = directory;

        internal static DevelopmentTrainingStore OpenDevelopmentStore(bool expandedRoster = false)
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(root) ? null :
                new DevelopmentTrainingStore(Path.Combine(root, expandedRoster ? "TaskForce-QA21-Source" : "TaskForce-QA16",
                    "TrainingSnapshots"));
        }

        private static DataContractSerializer Serializer() => new(typeof(DevelopmentTrainingCheckpoint),
            new DataContractSerializerSettings { MaxItemsInObjectGraph = 200000 });

        internal static byte[] Encode(DevelopmentTrainingCheckpoint snapshot)
        {
            if (snapshot?.Kind != DevelopmentTrainingCheckpoint.Format) return null;
            try
            {
                using var stream = new MemoryStream();
                stream.Position = DigestLength;
                Serializer().WriteObject(stream, snapshot);
                if (stream.Length > MaxBytes) return null;
                var bytes = stream.ToArray();
                using var sha = SHA256.Create();
                sha.ComputeHash(bytes, DigestLength, bytes.Length - DigestLength).CopyTo(bytes, 0);
                return bytes;
            }
            catch (SerializationException) { return null; }
            catch (InvalidDataContractException) { return null; }
        }

        internal static DevelopmentTrainingCheckpoint Decode(byte[] bytes) => Decode(bytes, out _);

        private static DevelopmentTrainingCheckpoint Decode(byte[] bytes, out DevelopmentCheckpointFileStatus status)
        {
            status = DevelopmentCheckpointFileStatus.Invalid;
            if (bytes == null || bytes.Length <= DigestLength || bytes.Length > MaxBytes) return null;
            using var sha = SHA256.Create();
            if (!sha.ComputeHash(bytes, DigestLength, bytes.Length - DigestLength)
                .SequenceEqual(bytes.Take(DigestLength))) return null;

            try
            {
                using var reader = OpenPayload(bytes);
                var snapshot = (DevelopmentTrainingCheckpoint)Serializer().ReadObject(reader);
                if (reader.MoveToContent() != XmlNodeType.None || string.IsNullOrEmpty(snapshot?.Kind)) return null;
                if (snapshot.Kind != DevelopmentTrainingCheckpoint.Format)
                {
                    if (snapshot.Kind.StartsWith("qa16-training:", StringComparison.Ordinal))
                        status = DevelopmentCheckpointFileStatus.Unsupported;
                    return null;
                }
                status = DevelopmentCheckpointFileStatus.Ready;
                return snapshot;
            }
            catch (SerializationException)
            {
                if (HasDifferentVersion(bytes)) status = DevelopmentCheckpointFileStatus.Unsupported;
                return null;
            }
            catch (InvalidDataContractException) { return null; }
            catch (XmlException) { return null; }
        }

        private static XmlDictionaryReader OpenPayload(byte[] bytes) =>
            XmlDictionaryReader.CreateTextReader(bytes, DigestLength, bytes.Length - DigestLength,
                new XmlDictionaryReaderQuotas { MaxDepth = 64, MaxStringContentLength = 1 << 20, MaxArrayLength = 200000 });

        private static bool HasDifferentVersion(byte[] bytes)
        {
            try
            {
                using var reader = OpenPayload(bytes);
                if (!Serializer().IsStartObject(reader)) return false;
                string contract = reader.NamespaceURI;
                reader.ReadStartElement();
                while (reader.MoveToContent() == XmlNodeType.Element && reader.Depth == 1)
                {
                    if (reader.IsStartElement("Kind", contract))
                    {
                        string kind = reader.ReadElementContentAsString();
                        return kind.StartsWith("qa16-training:", StringComparison.Ordinal) &&
                            kind != DevelopmentTrainingCheckpoint.Format;
                    }
                    reader.Skip();
                }
            }
            catch (XmlException) { }
            return false;
        }

        internal string Export(DevelopmentTrainingCheckpoint snapshot)
        {
            var bytes = Encode(snapshot);
            if (bytes == null) return null;

            string id = Guid.NewGuid().ToString("N");
            string pending = Path.Combine(directory, id + ".pending");
            bool created = false;
            try
            {
                Directory.CreateDirectory(directory);
                using (var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(flushToDisk: true);
                }
                File.Move(pending, Path.Combine(directory, id + Extension));
                created = false;
                return id;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            finally
            {
                if (created)
                {
                    try { File.Delete(pending); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }

        private static bool IsFileId(string id) =>
            Guid.TryParseExact(id, "N", out var key) && key != Guid.Empty && key.ToString("N") == id;

        internal DevelopmentTrainingCheckpoint Import(string id)
        {
            if (!IsFileId(id)) return null;
            try
            {
                return (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0
                    ? Read(Path.Combine(directory, id + Extension), out _) : null;
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        internal DevelopmentCheckpointFile[] List(Func<DevelopmentTrainingCheckpoint, bool> canResume)
        {
            try
            {
                var root = new DirectoryInfo(directory);
                if (!root.Exists || (root.Attributes & FileAttributes.ReparsePoint) != 0)
                    return Array.Empty<DevelopmentCheckpointFile>();
                return root.EnumerateFiles("*" + Extension, SearchOption.TopDirectoryOnly)
                    .Where(file => file.Extension == Extension && IsFileId(Path.GetFileNameWithoutExtension(file.Name)) &&
                        (file.Attributes & FileAttributes.ReparsePoint) == 0)
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .ThenBy(file => file.Name, StringComparer.Ordinal)
                    .Select(file =>
                    {
                        var snapshot = Read(file.FullName, out var status);
                        if (snapshot != null && !canResume(snapshot))
                        {
                            status = DevelopmentCheckpointFileStatus.Invalid;
                            snapshot = null;
                        }
                        return new DevelopmentCheckpointFile(Path.GetFileNameWithoutExtension(file.Name),
                            file.LastWriteTimeUtc, status, snapshot);
                    }).ToArray();
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static DevelopmentTrainingCheckpoint Read(string path, out DevelopmentCheckpointFileStatus status)
        {
            status = DevelopmentCheckpointFileStatus.Invalid;
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
                using var stream = File.OpenRead(path);
                if (stream.Length <= DigestLength || stream.Length > MaxBytes) return null;
                using var reader = new BinaryReader(stream);
                return Decode(reader.ReadBytes((int)stream.Length), out status);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }
    }
}
