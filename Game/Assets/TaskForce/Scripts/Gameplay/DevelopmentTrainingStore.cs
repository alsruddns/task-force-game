using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Xml;

namespace TaskForce.Rts
{
    internal sealed class DevelopmentTrainingStore
    {
        private const int MaxBytes = 16 * 1024 * 1024, DigestLength = 32;
        private const string Extension = ".qa16";
        private readonly string directory;

        internal DevelopmentTrainingStore(string directory) => this.directory = directory;

        internal static DevelopmentTrainingStore OpenDevelopmentStore()
        {
            string root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(root) ? null :
                new DevelopmentTrainingStore(Path.Combine(root, "TaskForce-QA16", "TrainingSnapshots"));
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

        internal static DevelopmentTrainingCheckpoint Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length <= DigestLength || bytes.Length > MaxBytes) return null;
            using var sha = SHA256.Create();
            if (!sha.ComputeHash(bytes, DigestLength, bytes.Length - DigestLength)
                .SequenceEqual(bytes.Take(DigestLength))) return null;

            try
            {
                using var reader = XmlDictionaryReader.CreateTextReader(bytes, DigestLength, bytes.Length - DigestLength,
                    new XmlDictionaryReaderQuotas
                    {
                        MaxDepth = 64, MaxStringContentLength = 1 << 20, MaxArrayLength = 200000
                    });
                var snapshot = (DevelopmentTrainingCheckpoint)Serializer().ReadObject(reader);
                return snapshot?.Kind == DevelopmentTrainingCheckpoint.Format && reader.MoveToContent() == XmlNodeType.None
                    ? snapshot : null;
            }
            catch (SerializationException) { return null; }
            catch (InvalidDataContractException) { return null; }
            catch (XmlException) { return null; }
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

        internal DevelopmentTrainingCheckpoint Import(string id)
        {
            if (!Guid.TryParseExact(id, "N", out var key) || key.ToString("N") != id) return null;
            try
            {
                using var stream = File.OpenRead(Path.Combine(directory, id + Extension));
                if (stream.Length <= DigestLength || stream.Length > MaxBytes) return null;
                using var reader = new BinaryReader(stream);
                return Decode(reader.ReadBytes((int)stream.Length));
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }
    }
}
