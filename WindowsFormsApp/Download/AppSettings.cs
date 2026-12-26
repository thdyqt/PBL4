using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace WindowsFormsApp.Download
{
    public class ProxySettings
    {
        public bool Enabled { get; set; } = false;
        public string Mode { get; set; } = "direct"; // "direct", "system", "manual"
        public string Type { get; set; } = "http";   // "http", "socks5"
        public string Host { get; set; } = "";
        public int Port { get; set; } = 8080;
        public bool AuthRequired { get; set; } = false;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public bool BypassLocal { get; set; } = true;
    }

    public class ScheduleSettings
    {
        public bool Enabled { get; set; } = false;
        public string StartTime { get; set; } = "01:00"; // Định dạng 24h: "HH:mm"
        public string ActionOnComplete { get; set; } = "none"; // "none", "sleep", "shutdown"
        public int CountdownSeconds { get; set; } = 60; // Số giây đếm ngược trước khi tắt/ngủ
        public string LastTriggeredKey { get; set; } = ""; // Lưu bền vững yyyy-MM-dd_HH:mm để không kích hoạt trùng khi restart
        public string MissedSchedulePolicy { get; set; } = "skip"; // "skip" (bỏ qua quá hạn) | "catchup" (chạy bù 1 lần trong ngày)
    }

    public class AppSettings
    {
        public int MaxConcurrentDownloads { get; set; } = 2; // 0 = Không giới hạn
        public long SpeedLimitKbps { get; set; } = 0;        // 0 = Không giới hạn (KB/s)
        public ProxySettings Proxy { get; set; } = new ProxySettings();
        public string DefaultSavePath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        public int DefaultThreads { get; set; } = 4;
        public bool DynamicThreadAllocation { get; set; } = false; // Tự động thay đổi số luồng trong lúc tải (mặc định tắt)
        public bool AutoStartNextInQueue { get; set; } = true;
        public bool ConfirmBeforeDelete { get; set; } = true;
        public string Theme { get; set; } = "light"; // "light", "dark", "system"
        public string Language { get; set; } = "vi"; // "vi", "en"
        public ScheduleSettings Schedule { get; set; } = new ScheduleSettings();
        public bool StartWithWindows { get; set; } = false;
        public bool MinimizeToTrayOnClose { get; set; } = true;
        public bool ShowToastOnCompletion { get; set; } = true;
        public bool PlaySoundOnCompletion { get; set; } = true; // Phát tiếng chuông Asterisk khi hoàn tất tải file/hàng đợi
        public bool AutoOpenFolderOnCompletion { get; set; } = false; // Tự động mở thư mục sau khi tải xong (mặc định tắt)
        public List<string> AllowedExtensionIds { get; set; } = new List<string>(); // Danh sách Extension ID được phép gọi IPC (rỗng = chỉ kiểm tra định dạng ID + token)
    }

    public class ProxyTestResult
    {
        public bool Success { get; set; }
        public long LatencyMs { get; set; }
        public string Message { get; set; }
    }

    public static class SettingsManager
    {
        private static readonly string SettingsFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        private static readonly object _syncLock = new object();
        private static AppSettings _current;

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static AppSettings Current
        {
            get
            {
                lock (_syncLock)
                {
                    if (_current == null) _current = Load();
                    return _current;
                }
            }
        }

        public static AppSettings Load()
        {
            lock (_syncLock)
            {
                try
                {
                    if (File.Exists(SettingsFilePath))
                    {
                        string json = File.ReadAllText(SettingsFilePath);
                        var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                        if (settings != null)
                        {
                            if (settings.Proxy == null) settings.Proxy = new ProxySettings();
                            if (settings.Schedule == null) settings.Schedule = new ScheduleSettings();
                            if (string.IsNullOrWhiteSpace(settings.Schedule.MissedSchedulePolicy))
                                settings.Schedule.MissedSchedulePolicy = "skip";
                            if (settings.Schedule.LastTriggeredKey == null)
                                settings.Schedule.LastTriggeredKey = "";
                            if (settings.AllowedExtensionIds == null) settings.AllowedExtensionIds = new List<string>();
                            if (string.IsNullOrWhiteSpace(settings.Language)) settings.Language = "vi";
                            if (string.IsNullOrWhiteSpace(settings.DefaultSavePath))
                            {
                                settings.DefaultSavePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
                            }
                            try
                            {
                                settings.StartWithWindows = ShellIntegrationHelper.IsRunOnStartupEnabled();
                            }
                            catch { }
                            _current = settings;
                            return _current;
                        }
                    }
                }
                catch { }

                _current = new AppSettings();
                try
                {
                    _current.StartWithWindows = ShellIntegrationHelper.IsRunOnStartupEnabled();
                }
                catch { }
                return _current;
            }
        }

        public static void Save(AppSettings settings)
        {
            if (settings == null) return;
            lock (_syncLock)
            {
                _current = settings;
                try
                {
                    string json = JsonSerializer.Serialize(settings, JsonOptions);
                    File.WriteAllText(SettingsFilePath, json);
                }
                catch { }
            }
        }
    }

    public static class ProxyTester
    {
        public static async Task<ProxyTestResult> TestConnectionAsync(ProxySettings proxy, string testUrl = "https://www.google.com")
        {
            if (proxy == null)
            {
                return new ProxyTestResult
                {
                    Success = false,
                    Message = "Thông số Proxy không hợp lệ."
                };
            }

            if (!DownloadManager.ValidateProxySettings(proxy, out string proxyErr))
            {
                return new ProxyTestResult
                {
                    Success = false,
                    LatencyMs = 0,
                    Message = proxyErr
                };
            }

            var sw = Stopwatch.StartNew();
            try
            {
                var handler = new HttpClientHandler
                {
                    AllowAutoRedirect = true,
                    MaxAutomaticRedirections = 3,
                    ServerCertificateCustomValidationCallback = (sender, cert, chain, sslPolicyErrors) => true
                };

                if (string.Equals(proxy.Mode, "system", StringComparison.OrdinalIgnoreCase))
                {
                    handler.UseProxy = true;
                    handler.Proxy = WebRequest.GetSystemWebProxy();
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(proxy.Host))
                    {
                        return new ProxyTestResult { Success = false, Message = "Vui lòng nhập địa chỉ máy chủ Proxy." };
                    }

                    string scheme = string.Equals(proxy.Type, "socks5", StringComparison.OrdinalIgnoreCase) ? "socks5" : "http";
                    string proxyUri = $"{scheme}://{proxy.Host.Trim()}:{proxy.Port}";
                    var webProxy = new WebProxy(new Uri(proxyUri), proxy.BypassLocal);

                    if (proxy.AuthRequired && !string.IsNullOrEmpty(proxy.Username))
                    {
                        webProxy.Credentials = new NetworkCredential(proxy.Username, proxy.Password ?? "");
                    }

                    handler.Proxy = webProxy;
                    handler.UseProxy = true;
                }

                using (var client = new HttpClient(handler))
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("DUTDownloadAccelerator-ProxyTest/1.0");

                    HttpResponseMessage resp = null;
                    try
                    {
                        var req = new HttpRequestMessage(HttpMethod.Head, testUrl);
                        resp = await client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                    }
                    catch
                    {
                        // Nếu thử HTTPS thất bại (thường do proxy công cộng không hỗ trợ cổng 443 CONNECT hoặc lỗi TLS), thử lại với HTTP
                        var fallbackReq = new HttpRequestMessage(HttpMethod.Head, "http://www.google.com");
                        resp = await client.SendAsync(fallbackReq, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                    }

                    using (resp)
                    {
                        sw.Stop();
                        return new ProxyTestResult
                        {
                            Success = true,
                            LatencyMs = sw.ElapsedMilliseconds,
                            Message = $"Kết nối Proxy thành công! Độ trễ phản hồi: {sw.ElapsedMilliseconds} ms."
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                string err = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return new ProxyTestResult
                {
                    Success = false,
                    LatencyMs = sw.ElapsedMilliseconds,
                    Message = "Không thể kết nối qua Proxy: " + err
                };
            }
        }
    }
}
