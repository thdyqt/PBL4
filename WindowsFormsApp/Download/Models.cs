using System;
using System.Collections.Generic;
using System.IO;

namespace WindowsFormsApp.Download
{
    public enum DownloadState
    {
        Queued,
        Preparing,
        Downloading,
        Paused,
        Completed,
        Failed,
        Cancelled
    }

    /// <summary>
    /// Lỗi "chắc chắn" không thể khắc phục bằng cách thử lại (sai Range, file đổi, HTTP 4xx...).
    /// </summary>
    public class DownloadException : IOException
    {
        public DownloadException(string message) : base(message) { }
    }

    /// <summary>
    /// Ngoại lệ khi tệp nguồn trên máy chủ thay đổi phiên bản/kích thước hoặc phá vỡ hợp đồng Range giữa chừng
    /// (HTTP 200 thay vì 206, HTTP 416, lệch Content-Range Length, đổi ETag/Last-Modified).
    /// Tác vụ buộc phải hủy dữ liệu tải dở và xóa metadata để tránh ghép hai phiên bản tệp khác nhau.
    /// </summary>
    public sealed class SourceChangedException : DownloadException
    {
        public SourceChangedException(string message) : base(message) { }
    }

    /// <summary>
    /// Lỗi dung lượng ổ đĩa: ổ đích không đủ chỗ (kèm đề xuất đổi ổ khác) hoặc tất cả ổ đều gần đầy (huỷ tải).
    /// </summary>
    public class DiskSpaceException : DownloadException
    {
        public bool IsAllDrivesFull { get; }
        public string TargetDrive { get; }
        public string SuggestedDrive { get; }
        public long TargetFreeBytes { get; }
        public long SuggestedFreeBytes { get; }
        public long NeededBytes { get; }

        public DiskSpaceException(bool isAllDrivesFull, string message, string targetDrive, string suggestedDrive, long targetFreeBytes, long suggestedFreeBytes, long neededBytes)
            : base(message)
        {
            IsAllDrivesFull = isAllDrivesFull;
            TargetDrive = targetDrive;
            SuggestedDrive = suggestedDrive;
            TargetFreeBytes = targetFreeBytes;
            SuggestedFreeBytes = suggestedFreeBytes;
            NeededBytes = neededBytes;
        }
    }

    /// <summary>Dữ liệu tiến độ gửi lên giao diện (JSON, camelCase).</summary>
    public sealed class ProgressDto
    {
        public string TaskId { get; set; }
        public string State { get; set; }
        public string FileName { get; set; }
        public string TargetPath { get; set; }
        public long TotalBytes { get; set; }      // <= 0 nếu server không cho biết kích thước
        public long Downloaded { get; set; }
        public double Speed { get; set; }         // byte/giây
        public long EtaSeconds { get; set; }      // -1 nếu chưa tính được
        public double ElapsedSeconds { get; set; } // Tổng số giây thực tế tải (loại trừ thời gian tạm dừng)
        public int Threads { get; set; }
        public bool SupportsRanges { get; set; }
        public string Error { get; set; }
        public string FileHash { get; set; }      // SHA-256 hex (64 ký tự) sau khi hoàn thành
        public string AvgSpeed { get; set; }       // Tốc độ trung bình (chuỗi hiển thị)
        public string CompletedAt { get; set; }    // Thời điểm hoàn thành theo giờ VN
        public string VirusScanStatus { get; set; } // safe | threat | error | scanning | not_available
        public string VirusScanResult { get; set; } // Mô tả kết quả quét từ Windows Defender
        public List<SegmentDto> Segments { get; set; }

        /// <summary>
        /// JSON đầy đủ của List&lt;SegmentMeta&gt; (Index, Start, End, Downloaded, Finished).
        /// Dùng để lưu vào SQLite — đủ thông tin để resume sau crash.
        /// Không gửi lên giao diện (chỉ dùng nội bộ C#).
        /// </summary>
        public string SegmentsMetaJson { get; set; }
    }

    public sealed class SegmentDto
    {
        public long Downloaded { get; set; }
        public long Length { get; set; }
    }

    /// <summary>Dữ liệu đo đạc hiệu năng thời gian thực gửi lên giao diện vẽ biểu đồ (Chart.js)</summary>
    public sealed class PerformanceMetricsDto
    {
        public double TotalSpeed { get; set; }           // byte/giây (tổng băng thông tải về)
        public int ActiveThreads { get; set; }           // tổng số luồng mạng đang mở
        public int ActiveJobs { get; set; }              // số tác vụ đang ở trạng thái Downloading
        public long TotalDownloaded { get; set; }        // tổng số byte đã tải trong phiên
        public double CpuPercent { get; set; }           // mức sử dụng CPU của tiến trình (%)
        public long RamUsedBytes { get; set; }           // RAM WorkingSet của app (byte)
        public long TotalRamBytes { get; set; }          // Tổng RAM vật lý hệ thống (byte)
        public int ProcessorCount { get; set; }          // Số nhân luồng logic CPU
        public long Timestamp { get; set; }              // Unix timestamp (ms)
    }
}
