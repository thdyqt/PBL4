using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace WindowsFormsApp.Download
{
    /// <summary>Metadata lưu cạnh file đang tải (file.ext.dlmeta) để Resume sau khi tắt app.</summary>
    public sealed class DownloadMeta
    {
        public string Url { get; set; }
        public string RemoteUrl { get; set; }
        public long TotalBytes { get; set; }
        public string ETag { get; set; }
        public DateTimeOffset? LastModified { get; set; }
        public int Threads { get; set; }
        public List<SegmentMeta> Segments { get; set; }
    }

    public sealed class SegmentMeta
    {
        public int Index { get; set; }
        public long Start { get; set; }
        public long End { get; set; }
        public long Downloaded { get; set; }
        public bool Finished { get; set; }
    }

    public static class MetaStore
    {
        public const string Extension = ".dlmeta";

        public static string PathFor(string targetPath)
        {
            return targetPath + Extension;
        }

        public static DownloadMeta Load(string targetPath)
        {
            string path = PathFor(targetPath);
            DownloadMeta meta = TryLoadValid(path);
            if (meta != null) return meta;

            // Dự phòng: nếu .dlmeta thiếu hoặc hỏng thì thử phục hồi từ .dlmeta.tmp
            return TryLoadValid(path + ".tmp");
        }

        private static DownloadMeta TryLoadValid(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return null;
                DownloadMeta meta = JsonSerializer.Deserialize<DownloadMeta>(File.ReadAllText(filePath, Encoding.UTF8));
                if (meta != null &&
                    meta.TotalBytes > 0 &&
                    meta.Segments != null &&
                    meta.Segments.Count > 0 &&
                    meta.Segments.All(s => s != null &&
                                           s.Start >= 0 &&
                                           s.End >= s.Start &&
                                           s.Downloaded >= 0 &&
                                           s.Downloaded <= (s.End - s.Start + 1)))
                {
                    return meta;
                }
                return null;
            }
            catch
            {
                return null; // file hỏng -> coi như không có
            }
        }

        /// <summary>Ghi nguyên tử: ghi ra file tạm kèm Flush(true)/WriteThrough rồi thay thế, tránh meta bị cắt dở khi app crash.</summary>
        public static void Save(string targetPath, DownloadMeta meta)
        {
            string path = PathFor(targetPath);
            string tmp = path + ".tmp";
            byte[] jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(meta));
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                fs.Write(jsonBytes, 0, jsonBytes.Length);
                fs.Flush(true);
            }
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public static void Delete(string targetPath)
        {
            try
            {
                string path = PathFor(targetPath);
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(path + ".tmp")) File.Delete(path + ".tmp");
            }
            catch { }
        }
    }
}
