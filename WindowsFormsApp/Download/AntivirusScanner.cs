using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace WindowsFormsApp.Download
{
    /// <summary>
    /// Kết quả quét virus từ Windows Defender (MpCmdRun.exe)
    /// </summary>
    public sealed class AntivirusScanResult
    {
        public bool IsSafe { get; set; }
        public bool ThreatDetected { get; set; }
        public int ExitCode { get; set; }
        /// <summary>"safe" | "threat" | "error" | "not_available" | "scanning"</summary>
        public string Status { get; set; } = "error";
        public string Message { get; set; }
        public string RawOutput { get; set; }
        public DateTime ScannedAt { get; set; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Tích hợp hệ điều hành: Tự động gọi công cụ dòng lệnh của Windows Defender (MpCmdRun.exe)
    /// để quét mã độc tệp sau khi tải về và tính toán băm SHA-256 hoàn tất.
    /// Lệnh thực thi: "C:\Program Files\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File "duong_dan_file" -DisableRemediation
    /// </summary>
    public static class AntivirusScanner
    {
        private static string _cachedDefenderPath;
        private static bool _pathResolved;
        private static readonly object _pathLock = new object();

        /// <summary>
        /// Tìm đường dẫn thực thi của công cụ Windows Defender Command Line (MpCmdRun.exe).
        /// Hỗ trợ cả đường dẫn chuẩn Program Files và bản cập nhật Defender Platform trong ProgramData.
        /// </summary>
        public static string GetDefenderPath()
        {
            lock (_pathLock)
            {
                if (_pathResolved) return _cachedDefenderPath;

                // 1. Kiểm tra Program Files mặc định (theo yêu cầu đề tài)
                string defaultPath = @"C:\Program Files\Windows Defender\MpCmdRun.exe";
                if (File.Exists(defaultPath))
                {
                    _cachedDefenderPath = defaultPath;
                    _pathResolved = true;
                    return _cachedDefenderPath;
                }

                // 2. Thử thư mục Program Files chuẩn theo biến môi trường hệ thống
                try
                {
                    string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                    string pfPath = Path.Combine(progFiles, "Windows Defender", "MpCmdRun.exe");
                    if (File.Exists(pfPath))
                    {
                        _cachedDefenderPath = pfPath;
                        _pathResolved = true;
                        return _cachedDefenderPath;
                    }
                }
                catch { }

                // 3. Kiểm tra bản cập nhật Defender Platform trong ProgramData (Windows 10/11 mới nhất)
                try
                {
                    string platformDir = @"C:\ProgramData\Microsoft\Windows Defender\Platform";
                    if (Directory.Exists(platformDir))
                    {
                        var exePath = Directory.GetFiles(platformDir, "MpCmdRun.exe", SearchOption.AllDirectories)
                            .OrderByDescending(p => p)
                            .FirstOrDefault();

                        if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                        {
                            _cachedDefenderPath = exePath;
                            _pathResolved = true;
                            return _cachedDefenderPath;
                        }
                    }
                }
                catch { }

                _cachedDefenderPath = null;
                _pathResolved = true;
                return null;
            }
        }

        /// <summary>
        /// Kiểm tra Windows Defender CLI có sẵn trên máy tính không.
        /// </summary>
        public static bool IsAvailable() => !string.IsNullOrEmpty(GetDefenderPath());

        /// <summary>
        /// Kích hoạt tiến trình MpCmdRun.exe quét mã độc cho tệp chỉ định thông qua Process.Start.
        /// Chạy bất đồng bộ, không làm treo luồng giao diện WinForms và cập nhật kết quả qua Exit Code & Standard Output.
        /// </summary>
        /// <param name="filePath">Đường dẫn tuyệt đối đến tệp cần quét</param>
        /// <param name="ct">CancellationToken</param>
        /// <returns>Đối tượng AntivirusScanResult chứa trạng thái và mô tả kết quả</returns>
        public static async Task<AntivirusScanResult> ScanFileAsync(string filePath, CancellationToken ct = default)
        {
            var result = new AntivirusScanResult();

            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                result.Status = "error";
                result.Message = "Tệp không tồn tại hoặc đã bị di chuyển.";
                return result;
            }

            string exePath = GetDefenderPath();
            if (string.IsNullOrEmpty(exePath))
            {
                result.Status = "not_available";
                result.Message = "Windows Defender không khả dụng trên hệ thống.";
                result.IsSafe = false; // Không khẳng định an toàn khi chưa quét được
                return result;
            }

            // Tham số dòng lệnh chính thức: -Scan -ScanType 3 -File "duong_dan_file" -DisableRemediation
            // ScanType 3 = Custom file scan (quét tệp riêng lẻ)
            // DisableRemediation = bỏ qua file exclusions, quét archive, không tự xóa/cách ly tệp
            // và in danh sách mối đe dọa trực tiếp ra stdout (tránh Exit Code 0 do đã remediate).
            string safeFilePath = filePath.Replace("\"", "\\\"");
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = $"-Scan -ScanType 3 -File \"{safeFilePath}\" -DisableRemediation",
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            try
            {
                using (var process = new Process { StartInfo = psi })
                {
                    process.OutputDataReceived += (s, e) =>
                    {
                        if (e.Data != null) outputBuilder.AppendLine(e.Data);
                    };
                    process.ErrorDataReceived += (s, e) =>
                    {
                        if (e.Data != null) errorBuilder.AppendLine(e.Data);
                    };

                    bool started = process.Start();
                    if (!started)
                    {
                        result.Status = "error";
                        result.Message = "Không thể khởi động tiến trình Windows Defender.";
                        return result;
                    }

                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();

                    // Chờ an toàn tránh rò rỉ Task nền và tránh dispose Process khi luồng khác đang wait
                    bool exited = await Task.Run(() => process.WaitForExit(60000), ct).ConfigureAwait(false);
                    if (!exited)
                    {
                        try { if (!process.HasExited) process.Kill(); } catch { }
                        result.Status = "error";
                        result.Message = "Quá thời gian quét virus (Timeout 60s).";
                        return result;
                    }

                    process.WaitForExit();

                    int exitCode = process.ExitCode;
                    string fullOutput = (outputBuilder.ToString() + "\n" + errorBuilder.ToString()).Trim();
                    return InterpretScanOutput(exitCode, fullOutput);
                }
            }
            catch (OperationCanceledException)
            {
                result.Status = "error";
                result.Message = "Quá trình quét virus đã bị hủy.";
                return result;
            }
            catch (Exception ex)
            {
                result.Status = "error";
                result.Message = "Lỗi thực thi quét mã độc: " + ex.Message;
                return result;
            }
        }

        /// <summary>
        /// Phân tích chuẩn hóa mã thoát (Exit Code) và nội dung stdout/stderr của MpCmdRun.exe
        /// nhằm phân biệt chính xác 4 trạng thái: safe | threat | error | not_available.
        /// Tránh hai bẫy thực tế của MpCmdRun.exe:
        ///  1) Tệp bị khóa/bỏ qua vẫn trả ExitCode = 0 kèm thông báo "was skipped.".
        ///  2) Lỗi lệnh hệ thống ("CmdTool: Failed with hr = 0x...") vẫn trả ExitCode = 2.
        /// </summary>
        public static AntivirusScanResult InterpretScanOutput(int exitCode, string rawOutput)
        {
            string output = (rawOutput ?? string.Empty).Trim();
            var result = new AntivirusScanResult
            {
                ExitCode = exitCode,
                RawOutput = output,
                IsSafe = false,
                ThreatDetected = false,
                Status = "error",
                ScannedAt = DateTime.UtcNow
            };

            bool isDefenderUnavailable =
                ContainsIgnoreCase(output, "0x800106ba") ||
                ContainsIgnoreCase(output, "0x80070422") ||
                ContainsIgnoreCase(output, "0x8050800c") ||
                ContainsIgnoreCase(output, "0x80508023") ||
                ContainsIgnoreCase(output, "service is not running") ||
                ContainsIgnoreCase(output, "antivirus is disabled") ||
                ContainsIgnoreCase(output, "disabled by group policy") ||
                (ContainsIgnoreCase(output, "turn on") && ContainsIgnoreCase(output, "defender"));

            if (isDefenderUnavailable)
            {
                result.Status = "not_available";
                result.Message = "Windows Defender đang bị tắt hoặc dịch vụ không khả dụng trên hệ thống.";
                return result;
            }

            bool isCmdToolFailed = ContainsIgnoreCase(output, "CmdTool: Failed");
            if (isCmdToolFailed)
            {
                Match hrMatch = Regex.Match(output, @"hr\s*=\s*(0x[0-9a-fA-F]+)", RegexOptions.IgnoreCase);
                result.Status = "error";
                result.Message = hrMatch.Success
                    ? $"Quét thất bại (Exit Code: {exitCode}, hr = {hrMatch.Groups[1].Value})."
                    : $"Quét thất bại (Exit Code: {exitCode}).";
                return result;
            }

            bool wasSkipped = ContainsIgnoreCase(output, "was skipped");
            if (wasSkipped)
            {
                result.Status = "error";
                result.Message = "Quét thất bại: tệp đang bị khóa hoặc bị Windows Defender bỏ qua.";
                return result;
            }

            bool foundNoThreats = ContainsIgnoreCase(output, "found no threats");

            if (exitCode == 2)
            {
                if (foundNoThreats)
                {
                    result.Status = "safe";
                    result.IsSafe = true;
                    result.Message = "Không phát hiện mối đe dọa trong lần quét hiện tại (Windows Defender).";
                    return result;
                }

                bool hasThreatIndicator =
                    ContainsIgnoreCase(output, "LIST OF DETECTED THREATS") ||
                    ContainsIgnoreCase(output, "Threat") ||
                    (ContainsIgnoreCase(output, "found ") && ContainsIgnoreCase(output, "threat")) ||
                    ContainsIgnoreCase(output, "Scan finished");

                if (hasThreatIndicator)
                {
                    result.Status = "threat";
                    result.ThreatDetected = true;
                    result.IsSafe = false;
                    result.Message = "CẢNH BÁO: Phát hiện mối đe dọa mã độc trong lần quét hiện tại (Windows Defender)!";
                    return result;
                }

                result.Status = "error";
                result.Message = $"Quét thất bại (Exit Code: {exitCode}).";
                return result;
            }

            if (exitCode == 0)
            {
                if (foundNoThreats)
                {
                    result.Status = "safe";
                    result.IsSafe = true;
                    result.Message = "Không phát hiện mối đe dọa trong lần quét hiện tại (Windows Defender).";
                    return result;
                }

                result.Status = "error";
                result.Message = "Quét chưa xác nhận kết quả (không nhận được phản hồi 'found no threats' từ Windows Defender).";
                return result;
            }

            result.Status = "error";
            result.Message = $"Quét thất bại (Exit Code: {exitCode}).";
            return result;
        }

        private static bool ContainsIgnoreCase(string source, string value)
        {
            return !string.IsNullOrEmpty(source)
                && source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
