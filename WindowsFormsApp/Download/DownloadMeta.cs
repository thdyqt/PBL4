using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WindowsFormsApp.Download
{
    /// <summary>Mốc kiểm chứng dữ liệu đã flush xuống đĩa bằng SHA-256 (trọn khối 2 MiB liên tục từ offset 0).</summary>
    public sealed class SegmentCheckpoint
    {
        public long Downloaded { get; set; }
        public int SampleLength { get; set; }
        public string Sha256 { get; set; }
    }

    /// <summary>Báo cáo kiểm tra và tua lùi checkpoint trước khi Resume.</summary>
    public sealed class ResumeVerificationReport
    {
        public bool WasCleanShutdown { get; set; }
        public long TotalClaimedBytes { get; set; }
        public long TotalVerifiedBytes { get; set; }
        public long TotalRewoundBytes { get; set; }
        public int RewoundSegments { get; set; }
        public int HashMismatchSegments { get; set; }
    }

    /// <summary>Metadata lưu cạnh file đang tải (file.ext.dlmeta) để Resume sau khi tắt app.</summary>
    public sealed class DownloadMeta
    {
        public string Url { get; set; }
        public string RemoteUrl { get; set; }
        public long TotalBytes { get; set; }
        public string ETag { get; set; }
        public DateTimeOffset? LastModified { get; set; }
        public int Threads { get; set; }
        public bool CleanShutdown { get; set; }
        public long SavedAtUtcTicks { get; set; }
        public string MetaHash { get; set; }
        public List<SegmentMeta> Segments { get; set; }
    }

    public sealed class SegmentMeta
    {
        public int Index { get; set; }
        public long Start { get; set; }
        public long End { get; set; }
        public long Downloaded { get; set; }
        public long FlushedDownloaded { get; set; }
        public bool Finished { get; set; }
        public List<SegmentCheckpoint> Checkpoints { get; set; }
    }

    public static class MetaStore
    {
        public const string Extension = ".dlmeta";

        public static string PathFor(string targetPath)
        {
            return targetPath + Extension;
        }

        public static string ComputeMetaHash(DownloadMeta meta)
        {
            if (meta == null) return null;
            string savedHash = meta.MetaHash;
            try
            {
                meta.MetaHash = null;
                string canonical = JsonSerializer.Serialize(meta);
                using (var sha = SHA256.Create())
                {
                    return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(canonical)))
                        .Replace("-", "").ToLowerInvariant();
                }
            }
            finally
            {
                meta.MetaHash = savedHash;
            }
        }

        public static bool ValidateStructure(DownloadMeta meta, bool verifyHash = true)
        {
            if (meta == null || meta.TotalBytes <= 0 || meta.Segments == null || meta.Segments.Count == 0)
                return false;

            foreach (var s in meta.Segments)
            {
                if (s == null || s.Start < 0 || s.End < s.Start)
                    return false;
                long len = s.End - s.Start + 1;
                if (s.Downloaded < 0 || s.Downloaded > len || s.FlushedDownloaded < 0 || s.FlushedDownloaded > len)
                    return false;
            }

            var sorted = meta.Segments.OrderBy(s => s.Start).ToList();
            if (sorted[0].Start != 0) return false;
            for (int i = 0; i < sorted.Count - 1; i++)
            {
                if (sorted[i].End + 1 != sorted[i + 1].Start)
                    return false;
            }
            if (sorted[sorted.Count - 1].End != meta.TotalBytes - 1) return false;

            if (verifyHash && !string.IsNullOrEmpty(meta.MetaHash))
            {
                string computed = ComputeMetaHash(meta);
                if (!string.Equals(computed, meta.MetaHash, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }

        public static DownloadMeta Load(string targetPath)
        {
            return LoadWithDiagnostics(targetPath, out _, out _);
        }

        /// <summary>
        /// Đọc cả .dlmeta và .dlmeta.tmp, kiểm tra cấu trúc + MetaHash, chọn phiên bản mới nhất hợp lệ và dọn tệp tạm thừa/hỏng.
        /// </summary>
        public static DownloadMeta LoadWithDiagnostics(string targetPath, out string sourceUsed, out bool tmpCleaned)
        {
            string path = PathFor(targetPath);
            string tmp = path + ".tmp";
            bool tmpExists = File.Exists(tmp);
            tmpCleaned = false;

            DownloadMeta mainMeta = TryLoadValid(path);
            DownloadMeta tmpMeta = TryLoadValid(tmp);

            if (mainMeta != null && tmpMeta != null)
            {
                long mainBytes = mainMeta.Segments.Sum(s => Math.Max(s.FlushedDownloaded, s.Downloaded));
                long tmpBytes = tmpMeta.Segments.Sum(s => Math.Max(s.FlushedDownloaded, s.Downloaded));
                bool tmpIsNewer = tmpMeta.SavedAtUtcTicks > mainMeta.SavedAtUtcTicks
                    || (tmpMeta.SavedAtUtcTicks == mainMeta.SavedAtUtcTicks && tmpBytes > mainBytes);

                if (tmpIsNewer)
                {
                    PromoteTmp(tmp, path);
                    tmpCleaned = true;
                    sourceUsed = "dlmeta.tmp (newer)";
                    return tmpMeta;
                }

                TryDelete(tmp);
                tmpCleaned = true;
                sourceUsed = "dlmeta";
                return mainMeta;
            }

            if (mainMeta != null)
            {
                if (tmpExists)
                {
                    TryDelete(tmp);
                    tmpCleaned = true;
                }
                sourceUsed = "dlmeta";
                return mainMeta;
            }

            if (tmpMeta != null)
            {
                PromoteTmp(tmp, path);
                tmpCleaned = true;
                sourceUsed = "dlmeta.tmp (recovered)";
                return tmpMeta;
            }

            sourceUsed = "corrupt_or_missing";
            return null;
        }

        private static void PromoteTmp(string tmp, string path)
        {
            try
            {
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch { }
        }

        private static void TryDelete(string filePath)
        {
            try { if (File.Exists(filePath)) File.Delete(filePath); } catch { }
        }

        private static DownloadMeta CloneMeta(DownloadMeta src)
        {
            if (src == null) return null;
            return JsonSerializer.Deserialize<DownloadMeta>(JsonSerializer.Serialize(src));
        }

        private static DownloadMeta TryLoadValid(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return null;
                DownloadMeta meta = JsonSerializer.Deserialize<DownloadMeta>(File.ReadAllText(filePath, Encoding.UTF8));
                return ValidateStructure(meta, verifyHash: true) ? meta : null;
            }
            catch
            {
                return null; // file hỏng -> coi như không có
            }
        }

        /// <summary>
        /// Đối chiếu hai nguồn metadata (.dlmeta và SQLite segments_json) với dữ liệu thực tế trên đĩa.
        /// Chọn nguồn có lượng byte ĐÃ XÁC MINH trên đĩa lớn nhất (ưu tiên .dlmeta nếu ngang nhau).
        /// </summary>
        public static DownloadMeta ReconcileWithSqlite(
            string targetPath,
            DownloadMeta fileMeta,
            string sqliteSegmentsJson,
            string url,
            RemoteFileInfo info,
            int threads,
            out string chosenSource,
            out ResumeVerificationReport chosenReport)
        {
            DownloadMeta fileCandidate = null;
            ResumeVerificationReport fileReport = null;
            if (fileMeta != null && ValidateStructure(fileMeta, verifyHash: true))
            {
                fileCandidate = CloneMeta(fileMeta);
                fileReport = VerifyAndRewindForResume(targetPath, fileCandidate);
            }

            DownloadMeta sqliteCandidate = null;
            ResumeVerificationReport sqliteReport = null;
            if (!string.IsNullOrWhiteSpace(sqliteSegmentsJson) && info != null && info.Length > 0)
            {
                try
                {
                    var segs = JsonSerializer.Deserialize<List<SegmentMeta>>(sqliteSegmentsJson);
                    var tmpMeta = new DownloadMeta
                    {
                        Url = url,
                        RemoteUrl = info.Url,
                        TotalBytes = info.Length,
                        ETag = info.ETag,
                        LastModified = info.LastModified,
                        Threads = threads,
                        CleanShutdown = false,
                        Segments = segs
                    };
                    if (ValidateStructure(tmpMeta, verifyHash: false))
                    {
                        sqliteCandidate = tmpMeta;
                        sqliteReport = VerifyAndRewindForResume(targetPath, sqliteCandidate);
                    }
                }
                catch { }
            }

            if (fileCandidate != null && sqliteCandidate != null)
            {
                if (sqliteReport.TotalVerifiedBytes > fileReport.TotalVerifiedBytes)
                {
                    chosenSource = "sqlite";
                    chosenReport = sqliteReport;
                    try { Save(targetPath, sqliteCandidate); } catch { }
                    return sqliteCandidate;
                }
                chosenSource = "dlmeta";
                chosenReport = fileReport;
                return fileCandidate;
            }

            if (fileCandidate != null)
            {
                chosenSource = "dlmeta";
                chosenReport = fileReport;
                return fileCandidate;
            }

            if (sqliteCandidate != null)
            {
                chosenSource = "sqlite";
                chosenReport = sqliteReport;
                try { Save(targetPath, sqliteCandidate); } catch { }
                return sqliteCandidate;
            }

            chosenSource = "none";
            chosenReport = null;
            return null;
        }

        /// <summary>
        /// Xác minh lại dữ liệu thực tế trên đĩa trước khi Resume bằng mốc FlushedDownloaded và SHA-256 checkpoint.
        /// Nếu metadata đi trước dữ liệu hoặc vùng đuôi bị hỏng (ví dụ sau crash/mất điện), tự động tua lùi về mốc an toàn gần nhất.
        /// </summary>
        public static ResumeVerificationReport VerifyAndRewindForResume(string targetPath, DownloadMeta meta)
        {
            var report = new ResumeVerificationReport
            {
                WasCleanShutdown = meta != null && meta.CleanShutdown
            };
            if (meta == null || meta.Segments == null || !File.Exists(targetPath))
                return report;

            using (var fs = new FileStream(targetPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long fileLen = fs.Length;
                foreach (var seg in meta.Segments)
                {
                    if (seg == null) continue;
                    long segLen = seg.End - seg.Start + 1;
                    long claimed = Math.Max(0, Math.Min(seg.Downloaded, segLen));
                    report.TotalClaimedBytes += claimed;

                    if (claimed <= 0)
                    {
                        seg.Downloaded = 0;
                        seg.FlushedDownloaded = 0;
                        seg.Finished = false;
                        continue;
                    }

                    long safeUpper = seg.FlushedDownloaded > 0
                        ? Math.Min(claimed, seg.FlushedDownloaded)
                        : (meta.CleanShutdown ? claimed : 0);

                    long verified = 0;
                    bool hadMismatch = false;

                    if (seg.Checkpoints != null && seg.Checkpoints.Count > 0)
                    {
                        var validAsc = seg.Checkpoints
                            .Where(cp => cp != null
                                      && cp.Downloaded > 0
                                      && cp.Downloaded <= safeUpper
                                      && cp.SampleLength > 0
                                      && cp.SampleLength <= cp.Downloaded
                                      && !string.IsNullOrEmpty(cp.Sha256))
                            .OrderBy(cp => cp.Downloaded)
                            .ToList();

                        bool isFullCoverageFromZero = validAsc.Count > 0
                            && (validAsc[0].Downloaded - validAsc[0].SampleLength == 0);

                        var readBuf = new byte[65536];

                        if (isFullCoverageFromZero)
                        {
                            // Nhánh chính: duyệt XUÔI toàn bộ các khối liên tục từ offset 0 để phát hiện lỗi 1 byte ở đầu, giữa và cuối tệp
                            long expectedStart = 0;
                            foreach (var cp in validAsc)
                            {
                                long blockStart = cp.Downloaded - cp.SampleLength;
                                if (blockStart != expectedStart)
                                    break; // Khe hở phủ checkpoint

                                long absStart = seg.Start + blockStart;
                                long absEnd = seg.Start + cp.Downloaded;
                                if (absStart < 0 || absEnd > fileLen)
                                {
                                    hadMismatch = true;
                                    break;
                                }

                                string actualHash = ComputeRangeSha256(fs, absStart, cp.SampleLength, readBuf);
                                if (actualHash == null || !string.Equals(actualHash, cp.Sha256, StringComparison.OrdinalIgnoreCase))
                                {
                                    hadMismatch = true;
                                    break; // Dừng ngay tại khối hỏng đầu tiên -> giữ toàn bộ khối hợp lệ trước đó
                                }

                                verified = cp.Downloaded;
                                expectedStart = cp.Downloaded;
                            }
                        }
                        else
                        {
                            // Nhánh tương thích ngược: tệp .dlmeta cũ chỉ lưu mẫu 64 KiB đuôi
                            var candidates = validAsc.OrderByDescending(cp => cp.Downloaded).ToList();
                            foreach (var cp in candidates)
                            {
                                long sampleEnd = seg.Start + cp.Downloaded;
                                long sampleStart = sampleEnd - cp.SampleLength;
                                if (sampleStart < 0 || sampleEnd > fileLen)
                                {
                                    hadMismatch = true;
                                    continue;
                                }

                                string actualHash = ComputeRangeSha256(fs, sampleStart, cp.SampleLength, readBuf);
                                if (actualHash == null)
                                {
                                    hadMismatch = true;
                                    continue;
                                }

                                if (string.Equals(actualHash, cp.Sha256, StringComparison.OrdinalIgnoreCase))
                                {
                                    verified = cp.Downloaded;
                                    break;
                                }
                                hadMismatch = true;
                            }
                        }
                    }
                    else
                    {
                        if (meta.CleanShutdown && safeUpper > 0 && seg.Start + safeUpper <= fileLen)
                            verified = safeUpper;
                        else
                            verified = 0;
                    }

                    verified = Math.Max(0, Math.Min(verified, segLen));

                    if (hadMismatch)
                        report.HashMismatchSegments++;

                    if (verified < claimed)
                    {
                        seg.Downloaded = verified;
                        seg.FlushedDownloaded = verified;
                        seg.Finished = false;
                        if (seg.Checkpoints != null)
                        {
                            seg.Checkpoints = seg.Checkpoints
                                .Where(cp => cp != null && cp.Downloaded <= verified)
                                .ToList();
                        }
                        report.RewoundSegments++;
                        report.TotalRewoundBytes += (claimed - verified);
                    }
                    else if (seg.FlushedDownloaded < verified)
                    {
                        seg.FlushedDownloaded = verified;
                    }

                    report.TotalVerifiedBytes += seg.Downloaded;
                }
            }

            return report;
        }

        private static string ComputeRangeSha256(FileStream fs, long startOffset, int length, byte[] buffer)
        {
            fs.Seek(startOffset, SeekOrigin.Begin);
            int remaining = length;
            using (var sha = SHA256.Create())
            {
                while (remaining > 0)
                {
                    int toRead = Math.Min(buffer.Length, remaining);
                    int n = fs.Read(buffer, 0, toRead);
                    if (n <= 0) return null;
                    sha.TransformBlock(buffer, 0, n, null, 0);
                    remaining -= n;
                }
                sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        /// <summary>Ghi nguyên tử: gán timestamp + SHA-256 MetaHash, ghi ra file tạm kèm Flush(true)/WriteThrough rồi thay thế.</summary>
        public static void Save(string targetPath, DownloadMeta meta)
        {
            string path = PathFor(targetPath);
            string tmp = path + ".tmp";
            meta.SavedAtUtcTicks = DateTime.UtcNow.Ticks;
            meta.MetaHash = ComputeMetaHash(meta);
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
