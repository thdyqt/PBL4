using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WindowsFormsApp.Download;

namespace WindowsFormsApp.IPC
{
    /// <summary>
    /// Bản chất Mạng & HĐH: Local Loopback HTTP Web Server chạy ngầm trên http://127.0.0.1:8989/
    /// Đóng vai trò cầu nối IPC (Inter-Process Communication) giữa trình duyệt Chrome/Edge Extension và ứng dụng.
    /// Nhận diện, bắt link tải và tự động kích hoạt cửa sổ tải của ứng dụng.
    /// </summary>
    public sealed class BrowserExtensionServer : IDisposable
    {
        private HttpListener _listener;
        private CancellationTokenSource _cts;
        private Task _listenTask;
        private bool _disposed;
        private readonly int _port;
        private readonly string _prefix;

        public const int Port = 8989;
        public static readonly string Prefix = $"http://127.0.0.1:{Port}/";
        public const string SharedAuthToken = "DUT-PBL4-IPC-9F8A7C3E2B1D";
        private const int MaxPayloadBytes = 64 * 1024;
        private const int MaxUrlLength = 8192;

        public BrowserExtensionServer() : this(Port) { }

        public BrowserExtensionServer(int port)
        {
            _port = port;
            _prefix = $"http://127.0.0.1:{port}/";
        }

        /// <summary>
        /// Danh sách Extension ID được phép gọi IPC. Nếu null, lấy từ SettingsManager.Current.AllowedExtensionIds.
        /// </summary>
        public IReadOnlyCollection<string> RegisteredExtensionIds { get; set; }

        /// <summary>
        /// Sự kiện phát ra khi extension bắt được một liên kết tải mới
        /// </summary>
        public event Action<CapturedLinkDto> LinkCaptured;

        public bool IsRunning => _listener != null && _listener.IsListening;

        /// <summary>
        /// Khởi động máy chủ IPC cục bộ
        /// </summary>
        public void Start()
        {
            if (IsRunning) return;

            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add(_prefix);
                _listener.Start();

                _cts = new CancellationTokenSource();
                _listenTask = Task.Run(() => ListenLoopAsync(_cts.Token));
                System.Diagnostics.Debug.WriteLine($"[BrowserExtensionServer] Started on {_prefix}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[BrowserExtensionServer] Start failed on {_prefix}: {ex.Message}");
            }
        }

        private async Task ListenLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested && _listener != null && _listener.IsListening)
            {
                try
                {
                    var context = await _listener.GetContextAsync().ConfigureAwait(false);
                    _ = ProcessRequestAsync(context);
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[BrowserExtensionServer] Loop error: {ex.Message}");
                }
            }
        }

        private async Task ProcessRequestAsync(HttpListenerContext context)
        {
            var req = context.Request;
            var res = context.Response;

            // [BẢO MẬT ORIGIN / CORS]: Phân tích URI chặt chẽ (chặn prefix-bypass) & đối chiếu Extension ID allowlist.
            // Lưu ý: CORS không phải là cơ chế xác thực danh tính; mọi endpoint nhạy cảm đều bắt buộc thêm X-DUT-Token.
            string origin = req.Headers["Origin"];
            if (!string.IsNullOrEmpty(origin))
            {
                if (IsOriginAllowed(origin))
                {
                    res.Headers.Add("Access-Control-Allow-Origin", origin);
                }
                else
                {
                    res.StatusCode = 403;
                    byte[] errBytes = Encoding.UTF8.GetBytes("{\"error\":\"Forbidden: Origin not allowed\"}");
                    await res.OutputStream.WriteAsync(errBytes, 0, errBytes.Length);
                    res.Close();
                    return;
                }
            }
            else
            {
                res.Headers.Add("Access-Control-Allow-Origin", "http://127.0.0.1");
            }
            res.Headers.Add("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            res.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization, X-Requested-With, X-DUT-Token");
            res.ContentType = "application/json; charset=utf-8";

            // Xử lý Preflight CORS request
            if (req.HttpMethod == "OPTIONS")
            {
                res.StatusCode = 200;
                res.Close();
                return;
            }

            try
            {
                string path = req.Url.AbsolutePath.ToLowerInvariant();

                // 1. Health check & Ping từ Extension
                if (path == "/ping" || path == "/" || path == "/status")
                {
                    var pingObj = new
                    {
                        status = "ok",
                        app = "DUT Download Accelerator",
                        version = "1.0",
                        timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    };
                    byte[] pingBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(pingObj));
                    res.StatusCode = 200;
                    await res.OutputStream.WriteAsync(pingBytes, 0, pingBytes.Length);
                    res.Close();
                    return;
                }

                // 2. Kích hoạt và phục hồi cửa sổ ứng dụng (Single-Instance restore)
                if (path == "/restore" || path == "/activate")
                {
                    if (!IsAuthorized(req))
                    {
                        res.StatusCode = 401;
                        byte[] unauthBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Unauthorized: Invalid or missing X-DUT-Token\"}");
                        await res.OutputStream.WriteAsync(unauthBytes, 0, unauthBytes.Length);
                        res.Close();
                        return;
                    }

                    LinkCaptured?.Invoke(new CapturedLinkDto { Url = "" });
                    byte[] restoreBytes = Encoding.UTF8.GetBytes("{\"success\":true,\"message\":\"Window restored\"}");
                    res.StatusCode = 200;
                    await res.OutputStream.WriteAsync(restoreBytes, 0, restoreBytes.Length);
                    res.Close();
                    return;
                }

                // 3. Bắt link tải: POST /capture
                if (path == "/capture" && req.HttpMethod == "POST")
                {
                    if (!IsAuthorized(req))
                    {
                        res.StatusCode = 401;
                        byte[] unauthBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Unauthorized: Invalid or missing X-DUT-Token\"}");
                        await res.OutputStream.WriteAsync(unauthBytes, 0, unauthBytes.Length);
                        res.Close();
                        return;
                    }

                    if (req.ContentLength64 > MaxPayloadBytes)
                    {
                        res.StatusCode = 413;
                        byte[] tooLargeBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Payload exceeds maximum allowed size (64 KB)\"}");
                        await res.OutputStream.WriteAsync(tooLargeBytes, 0, tooLargeBytes.Length);
                        res.Close();
                        return;
                    }

                    string jsonBody;
                    using (var ms = new MemoryStream())
                    {
                        var buffer = new byte[4096];
                        int totalRead = 0;
                        int bytesRead;
                        while ((bytesRead = await req.InputStream.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
                        {
                            totalRead += bytesRead;
                            if (totalRead > MaxPayloadBytes)
                            {
                                res.StatusCode = 413;
                                byte[] tooLargeBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Payload exceeds maximum allowed size (64 KB)\"}");
                                await res.OutputStream.WriteAsync(tooLargeBytes, 0, tooLargeBytes.Length);
                                res.Close();
                                return;
                            }
                            ms.Write(buffer, 0, bytesRead);
                        }
                        jsonBody = (req.ContentEncoding ?? Encoding.UTF8).GetString(ms.ToArray());
                    }

                    if (string.IsNullOrWhiteSpace(jsonBody))
                    {
                        res.StatusCode = 400;
                        byte[] errBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Empty payload\"}");
                        await res.OutputStream.WriteAsync(errBytes, 0, errBytes.Length);
                        res.Close();
                        return;
                    }

                    var dto = JsonSerializer.Deserialize<CapturedLinkDto>(jsonBody, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                    if (dto != null && !string.IsNullOrWhiteSpace(dto.Url))
                    {
                        string trimmedUrl = dto.Url.Trim();
                        bool hasControlChars = trimmedUrl.IndexOfAny(new[] { '\r', '\n', '\0' }) >= 0;
                        if (trimmedUrl.Length > MaxUrlLength ||
                            hasControlChars ||
                            !Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri parsedUri) ||
                            string.IsNullOrWhiteSpace(parsedUri.Host) ||
                            (!string.Equals(parsedUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                             !string.Equals(parsedUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                             !string.Equals(parsedUri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase)))
                        {
                            res.StatusCode = 400;
                            byte[] badUrlBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Invalid URL: only well-formed http, https, and ftp URLs are allowed\"}");
                            await res.OutputStream.WriteAsync(badUrlBytes, 0, badUrlBytes.Length);
                            res.Close();
                            return;
                        }

                        dto.Url = parsedUri.AbsoluteUri;

                        // Kích hoạt sự kiện thông báo cho Form1 và giao diện người dùng
                        LinkCaptured?.Invoke(dto);

                        var okObj = new
                        {
                            success = true,
                            message = "Link captured successfully",
                            fileName = dto.FileName,
                            url = dto.Url
                        };
                        byte[] okBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(okObj));
                        res.StatusCode = 200;
                        await res.OutputStream.WriteAsync(okBytes, 0, okBytes.Length);
                        res.Close();
                        return;
                    }
                }

                // 404 Not Found
                res.StatusCode = 404;
                byte[] notFoundBytes = Encoding.UTF8.GetBytes("{\"error\":\"Endpoint not found\"}");
                await res.OutputStream.WriteAsync(notFoundBytes, 0, notFoundBytes.Length);
                res.Close();
            }
            catch (Exception)
            {
                try
                {
                    // Không trả nguyên văn ngoại lệ/header/cookie/token ra phản hồi lỗi
                    res.StatusCode = 500;
                    byte[] errBytes = Encoding.UTF8.GetBytes("{\"success\":false,\"error\":\"Internal server error\"}");
                    await res.OutputStream.WriteAsync(errBytes, 0, errBytes.Length);
                    res.Close();
                }
                catch { }
            }
        }

        /// <summary>
        /// Kiểm tra chặt chẽ Origin theo cấu trúc URI (chặn bypass dạng http://localhost.evil.com hoặc http://localhost@evil.com)
        /// và đối chiếu danh sách Extension ID đã đăng ký nếu có cấu hình.
        /// </summary>
        public bool IsOriginAllowed(string origin)
        {
            if (string.IsNullOrWhiteSpace(origin)) return false;
            if (!Uri.TryCreate(origin.Trim(), UriKind.Absolute, out Uri uri)) return false;
            if (!string.IsNullOrEmpty(uri.UserInfo)) return false;

            string scheme = uri.Scheme.ToLowerInvariant();
            if (scheme == "http" || scheme == "https")
            {
                string host = uri.Host;
                return string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase);
            }

            if (scheme == "chrome-extension" || scheme == "edge-extension" || scheme == "moz-extension")
            {
                string extId = uri.Host;
                if (string.IsNullOrEmpty(extId)) return false;
                for (int i = 0; i < extId.Length; i++)
                {
                    char c = extId[i];
                    bool valid = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-';
                    if (!valid) return false;
                }

                IReadOnlyCollection<string> allowlist = RegisteredExtensionIds;
                if (allowlist == null)
                {
                    try { allowlist = SettingsManager.Current?.AllowedExtensionIds; } catch { }
                }

                if (allowlist != null && allowlist.Count > 0)
                {
                    return allowlist.Any(id => !string.IsNullOrWhiteSpace(id)
                        && string.Equals(id.Trim(), extId, StringComparison.OrdinalIgnoreCase));
                }
                return true;
            }

            return false;
        }

        private static bool IsAuthorized(HttpListenerRequest req)
        {
            string provided = req.Headers["X-DUT-Token"];
            return FixedTimeEquals(provided, SharedAuthToken);
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null) return false;
            byte[] ba = Encoding.UTF8.GetBytes(a);
            byte[] bb = Encoding.UTF8.GetBytes(b);
            int diff = ba.Length ^ bb.Length;
            int min = Math.Min(ba.Length, bb.Length);
            for (int i = 0; i < min; i++)
            {
                diff |= ba[i] ^ bb[i];
            }
            return diff == 0;
        }

        /// <summary>
        /// Dừng máy chủ IPC
        /// </summary>
        public void Stop()
        {
            try
            {
                _cts?.Cancel();
                _listener?.Stop();
                _listener?.Close();
            }
            catch { }
            finally
            {
                _listener = null;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            _cts?.Dispose();
        }
    }
}
