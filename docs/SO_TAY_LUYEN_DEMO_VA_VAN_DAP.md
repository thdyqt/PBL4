# SỔ TAY LUYỆN DEMO, THỰC HÀNH KIỂM THỬ VÀ VẤN ĐÁP — DUT DOWNLOAD ACCELERATOR (PBL4)

> **Dự án:** DUT Download Accelerator — Ứng dụng tăng tốc tải về đa luồng trên Windows  
> **Công nghệ thực tế:** C# / .NET Framework 4.8 (Windows Forms) + Microsoft Edge WebView2 + SQLite (`Microsoft.Data.Sqlite`) + Chrome/Edge Extension (Manifest V3)  
> **Cách dùng sổ tay:** Đọc xong từng chương chức năng → **mở app thực hành test ngay** → **tập nói kịch bản demo 1–2 phút** → **tự trả lời câu hỏi xoáy ngay bên dưới** mà không cần lật qua lật lại cuối tài liệu.

---

## MỤC LỤC NHANH

- [PHẦN 0: CHUẨN BỊ MÔI TRƯỜNG & BẢN ĐỒ TỔNG QUAN](#phần-0-chuẩn-bị-môi-trường--bản-đồ-tổng-quan)
- [Chức năng 1: Khởi chạy ứng dụng, Single-Instance Mutex, WebView2, SQLite WAL & System Tray](#chức-năng-1-khởi-chạy-ứng-dụng-single-instance-mutex-webview2-sqlite-wal--system-tray)
- [Chức năng 2: Thăm dò siêu dữ liệu (`HEAD` / Fallback `GET Range: bytes=0-0`) & Xác thực `ValidateRangeResponse()`](#chức-năng-2-thăm-dò-siêu-dữ-liệu-head--fallback-get-range-bytes0-0--xác-thực-validaterangeresponse)
- [Chức năng 3: Tải HTTP/HTTPS đa luồng song song & Work Stealing chống ghi chồng lấn](#chức-năng-3-tải-httphttps-đa-luồng-song-song--work-stealing-chống-ghi-chồng-lấn)
- [Chức năng 4: Ghi tệp trực tiếp theo vị trí byte (`SetLength` + `Seek`), Kiểm tra dung lượng đĩa (`ERROR_DISK_FULL`) & `VerifyIntegrity()` 5 lớp](#chức-năng-4-ghi-tệp-trực-tiếp-theo-vị-trí-byte-setlength--seek-kiểm-tra-dung-lượng-đĩa-error_disk_full--verifyintegrity-5-lớp)
- [Chức năng 5: Tạm dừng / Tiếp tục (Pause / Resume) & Phục hồi sau crash/mất điện (Checkpoint 2 MiB)](#chức-năng-5-tạm-dừng--tiếp-tục-pause--resume--phục-hồi-sau-crashmất-điện-checkpoint-2-mib)
- [Chức năng 6: Quản lý hàng đợi FIFO & Giới hạn tốc độ toàn cục Token Bucket / Virtual Clock](#chức-năng-6-quản-lý-hàng-đợi-fifo--giới-hạn-tốc-độ-toàn-cục-token-bucket--virtual-clock)
- [Chức năng 7: Cấu hình Proxy (System / HTTP / HTTPS `CONNECT`) & Chuyển hướng an toàn `SafeRedirectHandler`](#chức-năng-7-cấu-hình-proxy-system--http--https-connect--chuyển-hướng-an-toàn-saferedirecthandler)
- [Chức năng 8: Tải tệp qua giao thức FTP đơn luồng Passive Mode + Resume `REST` + Fallback 502/504/550](#chức-năng-8-tải-tệp-qua-giao-thức-ftp-đơn-luồng-passive-mode--resume-rest--fallback-502504550)
- [Chức năng 9: Bắt liên kết tự động từ Chrome/Edge qua IPC `127.0.0.1:8989` & Bảo mật kênh IPC](#chức-năng-9-bắt-liên-kết-tự-động-từ-chromeedge-qua-ipc-1270018989--bảo-mật-kênh-ipc)
- [Chức năng 10: Tải hàng loạt theo mẫu URL (`[01-20]`, `[a-z]`, `.txt`/`.csv`)](#chức-năng-10-tải-hàng-loạt-theo-mẫu-url-01-20-a-z-txtcsv)
- [Chức năng 11: Lập lịch tải tự động (`LastTriggeredKey`, `MissedSchedulePolicy`) & Quản lý nguồn điện Win32](#chức-năng-11-lập-lich-tải-tự-động-lasttriggeredkey-missedschedulepolicy--quản-lý-nguồn-điện-win32)
- [Chức năng 12: Kiểm tra mã băm SHA-256/MD5, Quét mã độc Windows Defender, Giám sát CPU/RAM, Theme & Đa ngôn ngữ](#chức-năng-12-kiểm-tra-mã-băm-sha-256md5-quét-mã-độc-windows-defender-giám-sát-cpuram-theme--đa-ngôn-ngữ)

---

## PHẦN 0: CHUẨN BỊ MÔI TRƯỜNG & BẢN ĐỒ TỔNG QUAN

### 0.1 Yêu cầu môi trường & Build/Run nhanh
- **Hệ điều hành:** Windows 10 (22H2+) hoặc Windows 11 (64-bit).
- **Runtime:** `.NET Framework 4.8`, **Microsoft Edge WebView2 Runtime** (cài sẵn trên Windows 11), trình duyệt **Chrome** hoặc **Microsoft Edge**.
- **Công cụ build:** Visual Studio 2022 (workload *.NET desktop development*) **hoặc** .NET SDK CLI (`dotnet build`).

**Build & chạy bằng PowerShell (tại `C:\PBL4`):**
```powershell
dotnet build WindowsFormsApp\WindowsFormsApp.csproj --nologo -v minimal
.\WindowsFormsApp\bin\Debug\WindowsFormsApp.exe
```
> **Lưu ý:** Có thể mở `WindowsFormsApp\WindowsFormsApp.slnx` (hoặc `WindowsFormsApp.csproj`) trong Visual Studio rồi bấm **F5**. Các tệp runtime sinh ra ngay cạnh file `.exe` trong `WindowsFormsApp\bin\Debug\`: `downloads.db` (SQLite), `downloads.db-wal`, `settings.json`. Log đo kiểm tải về được lưu tại `%LOCALAPPDATA%\DUTDownloadAccelerator\logs\download_metrics.csv`.

**Cài đặt `BrowserExtension` lên Chrome / Edge (làm 1 lần):**
1. Mở trình duyệt → vào `chrome://extensions` (Chrome) hoặc `edge://extensions` (Edge).
2. Bật công tắc **Developer mode** (Chế độ dành cho nhà phát triển).
3. Bấm **Load unpacked** (Tải tiện ích đã giải nén) → chọn thư mục `C:\PBL4\BrowserExtension`.
4. Ghim biểu tượng **DUT Download Accelerator Integration** lên thanh công cụ → mở popup → bấm kiểm tra kết nối (sẽ hiện **"Đã kết nối App"** khi `WindowsFormsApp.exe` đang mở).

### 0.2 Bộ 6 nguyên tắc thuật ngữ bắt buộc (tránh bị hội đồng bắt bẻ)

| Chủ đề | TUYỆT ĐỐI KHÔNG NÓI | PHẢI NÓI ĐÚNG NHƯ SAU |
| :--- | :--- | :--- |
| **Ghi đĩa đa luồng** | "Zero-Copy", "giảm 50% hao mòn vật lý SSD" | **Ghi tệp trực tiếp theo vị trí byte (`Direct Segmented File Writing`)** qua `FileStream.Seek` + `SetLength` + `bufferSize = 1` + `Flush(true)`. Dữ liệu vẫn đi qua 4 tầng bộ đệm (NIC/Kernel Socket → User-space `80 KB` → OS Page Cache → Ổ đĩa); chỉ giảm 50% lượng đọc/ghi **logic** tầng tiến trình vì bỏ pha đọc–ghép tệp tạm. |
| **FTP** | "Tải FTP đa luồng qua Proxy" | `FtpJob` chạy **đơn luồng** (Passive Mode, `SIZE`, `REST`/`RETR`, tự fallback `offset = 0` khi gặp `502`/`504`/`550`). Chưa hỗ trợ FTP đa luồng và chưa áp Proxy cho FTP. |
| **Proxy** | "Hỗ trợ SOCKS5" | Hỗ trợ **System Proxy**, **HTTP Proxy** (Basic Auth `407`) và **HTTPS `CONNECT`**. **Không hỗ trợ SOCKS5** trên .NET Framework 4.8. |
| **Extension (MV3)** | "Extension lấy Cookie mọi web" | Chỉ xin đúng **4 quyền** (`downloads`, `storage`, `contextMenus`, `notifications`), `host_permissions` chỉ `127.0.0.1:8989/*` và `localhost:8989/*`. **Không xin `cookies`**, **không dùng `<all_urls>`**, **không thu thập Cookie**. |
| **Scheduler** | "Tự bật máy từ Sleep lúc 1h sáng" | Chỉ chạy khi **ứng dụng đang mở** (lưu bền vững `LastTriggeredKey`, chính sách `skip`/`catchup`). **Không tự đánh thức máy từ chế độ Sleep**. |
| **Windows Defender** | "Tệp an toàn 100%" | Hiển thị nhãn **"Không phát hiện mối đe dọa trong lần quét hiện tại"** (`InterpretScanOutput()`), không khẳng định an toàn tuyệt đối. |

### 0.3 Sơ đồ kiến trúc 5 tầng tổng thể

```mermaid
flowchart TB
    subgraph EXT["Trình duyệt bên ngoài (Chrome / Edge)"]
        BE["BrowserExtension Manifest V3: background.js, popup.js"]
    end

    subgraph L1["Tầng 1: Trình diễn (WebView2 - HTML5 / CSS3 / JS)"]
        UI["index.html, script.js, download.js, ui.js, chart-monitor.js, i18n.js"]
    end

    subgraph L2["Tầng 2: Giao tiếp liên tiến trình (IPC & Messaging)"]
        HTTP["BrowserExtensionServer (HttpListener 127.0.0.1:8989)"]
        WV["WebView2 Bridge (postMessage / PostWebMessageAsString)"]
        MH["MessageHandler (Router JSON & Telemetry 500ms)"]
    end

    subgraph L3["Tầng 3: Điều phối nghiệp vụ (Business Logic)"]
        DM["DownloadManager (Hàng đợi FIFO, Proxy, Disk Check)"]
        SCH["DownloadScheduler (Lập lịch, Đếm ngược 60s)"]
        LIM["SpeedLimiter (Virtual Clock toàn cục)"]
        CFG["SettingsManager & UrlPatternExpander"]
    end

    subgraph L4["Tầng 4: Động cơ truyền tải (Network Transfer Engine)"]
        RP["RemoteProbe (HEAD / GET Range 0-0)"]
        DJ["DownloadJob + SegmentPlanner + Segment (Work Stealing)"]
        FP["FtpProbe + FtpJob (FTP Passive đơn luồng, REST fallback)"]
        SRH["SafeRedirectHandler (Chặn rò rỉ header khác origin)"]
    end

    subgraph L5["Tầng 5: Lưu trữ & Hệ điều hành Windows"]
        FS["FileStream (Direct Seek Write, bufferSize=1, Flush true)"]
        META["MetaStore (.dlmeta / .dlmeta.tmp, WriteThrough, File.Replace)"]
        DB["DatabaseHelper (downloads.db - Microsoft.Data.Sqlite WAL)"]
        OS["AntivirusScanner, ChecksumHelper, PowerManagementHelper, ShellIntegrationHelper"]
    end

    BE -->|"GET /ping, POST /capture"| HTTP
    HTTP -->|"LinkCaptured -> SW_MAXIMIZE"| WV
    UI <-->|"JSON"| WV
    WV <--> MH
    MH --> DM
    MH --> SCH
    MH --> CFG
    DM --> LIM
    DM --> RP
    DM --> DJ
    DM --> FP
    DJ --> SRH
    DJ --> FS
    FP --> FS
    DJ --> META
    FP --> META
    MH --> DB
    DJ --> OS
    DM --> OS
    SCH --> OS
```

### 0.4 Bản đồ thư mục dự án

```text
C:\PBL4\
├── BrowserExtension\                  # Tiện ích Chrome/Edge (Manifest V3)
│   ├── manifest.json                  # Khai báo 4 quyền tối thiểu & host_permissions localhost
│   ├── background.js                  # Service Worker: onDeterminingFilename, contextMenus, /ping, /capture
│   ├── popup.html / popup.css / popup.js  # Giao diện bật/tắt bắt link, AutoStart, đuôi tệp, nút Ping
│   └── icons\                         # Icon 16, 48, 128
├── docs\
│   ├── test-case.txt                  # 2 URL mẫu kiểm thử thực tế
│   └── SO_TAY_LUYEN_DEMO_VA_VAN_DAP.md
└── WindowsFormsApp\                   # Ứng dụng Desktop C# (.NET Framework 4.8)
    ├── Program.cs                     # Entry point, Single-Instance Mutex, DefaultConnectionLimit = 64
    ├── Form1.cs                       # WinForms host, WebView2, TrayIcon, Win32 SW_MAXIMIZE
    ├── DatabaseHelper.cs              # SQLite (Microsoft.Data.Sqlite, WAL, synchronous=NORMAL)
    ├── IPC\
    │   ├── BrowserExtensionServer.cs  # HttpListener 127.0.0.1:8989, X-DUT-Token, IsOriginAllowed
    │   ├── CapturedLinkDto.cs         # DTO JSON từ Extension
    │   └── MessageHandler.cs          # Định tuyến mọi action WebView2, Telemetry CPU/RAM 500ms
    ├── Download\
    │   ├── Models.cs                  # DownloadState, ProgressDto, SourceChangedException, DiskSpaceException
    │   ├── RemoteProbe.cs             # Thăm dò HEAD / GET Range 0-0, Strong ETag, HasNonIdentityEncoding
    │   ├── Segment.cs                 # Segment (BeginWrite/CommitWrite/CancelWrite/TrySplit) & SegmentPlanner
    │   ├── DownloadJob.cs             # Lõi HTTP đa luồng, Work Stealing, FlushAndCheckpoint 2 MiB, VerifyIntegrity
    │   ├── DownloadMeta.cs            # MetaStore (.dlmeta, MetaHash, File.Replace, ReconcileWithSqlite)
    │   ├── DownloadManager.cs         # Queue FIFO, SafeRedirectHandler, ValidateProxySettings, CheckDiskSpace
    │   ├── SpeedLimiter.cs            # Virtual Clock / Token Bucket dùng chung toàn ứng dụng
    │   ├── FtpProbe.cs / FtpJob.cs    # FTP Passive đơn luồng, REST resume, fallback 502/504/550
    │   ├── UrlPatternExpander.cs      # Mở rộng mẫu [01-20], [a-z], [en,vi], .txt/.csv
    │   ├── DownloadScheduler.cs       # LastTriggeredKey, MissedSchedulePolicy (skip/catchup), countdown 60s
    │   ├── PowerManagementHelper.cs   # Win32 SetThreadExecutionState, SetSuspendState, shutdown.exe
    │   ├── ShellIntegrationHelper.cs  # Registry HKCU\Run + cờ /background
    │   ├── ChecksumHelper.cs          # SHA-256 / MD5 (buffer 1 MB)
    │   ├── AntivirusScanner.cs        # MpCmdRun.exe -DisableRemediation & InterpretScanOutput()
    │   └── AppSettings.cs             # settings.json, SettingsManager, ProxyTester
    └── public\                        # Giao diện Web nhúng trong WebView2
        ├── html\index.html
        ├── css\style.css
        └── js\ (script.js, download.js, ui.js, components.js, chart-monitor.js, chart.min.js, i18n.js)
```

### 0.5 Bảng hằng số cốt lõi cần thuộc lòng

| Hằng số / Tham số | Giá trị | Định nghĩa tại | Ý nghĩa nhanh |
| :--- | :---: | :--- | :--- |
| `MaxThreads` | `16` | `Segment.cs` (`SegmentPlanner`) | Trần số luồng tối đa người dùng chọn được |
| `DefaultThreads` | `4` | `AppSettings.cs` | Số luồng mặc định |
| `MinSegmentSize` | `256 KiB` (`262,144 B`) | `Segment.cs` (`SegmentPlanner`) | Ngưỡng tối thiểu mỗi đoạn lúc chia ban đầu |
| `MinSplitSize` | `512 KiB` (`524,288 B`) | `Segment.cs` (`SegmentPlanner`) | Ngưỡng tối thiểu phần còn lại mới cho Work Stealing cắt đôi |
| `MaxDynamicSegments` | `64` | `Segment.cs` (`SegmentPlanner`) | Trần tổng số phân đoạn sau khi cắt động |
| `BufferSize` | `80 KiB` (`81,920 B`) | `DownloadJob.cs` & `FtpJob.cs` | Bộ đệm đọc socket mạng ở User Space |
| `FlushCheckpointIntervalBytes` | `2 MiB` (`2,097,152 B`) | `DownloadJob.cs` | Chu kỳ `Flush(true)` + băm SHA-256 trọn khối |
| `HashReadBufferBytes` | `64 KiB` (`65,536 B`) | `DownloadJob.cs` | Buffer đọc lại tệp khi băm khối checkpoint 2 MiB |
| `DefaultConnectionLimit` | `64` | `Program.cs` | Nâng trần kết nối/host của .NET từ `2` lên `64` |
| `MaxConnectionsPerServer` | `64` | `DownloadManager.cs` | Trần kết nối/host của `HttpClientHandler` |
| `MaxConcurrentDownloads` | `2` | `AppSettings.cs` / `DownloadManager.cs` | Số tác vụ chạy đồng thời mặc định (`0` = không giới hạn) |
| `MaxRetries` | `5` | `DownloadJob.cs` & `FtpJob.cs` | Số lần retry lỗi tạm thời (`1s, 2s, 4s, 8s, 15s`) |
| `StallTimeoutMs` / `HeaderTimeoutMs` | `30,000 ms` (30 s) | `DownloadJob.cs` | Quá giờ chờ header hoặc treo không có byte |
| `OnTick` / `SaveMeta` | `400 ms` / `5 tick (~2 s)` | `DownloadManager.cs` | Nhịp đẩy tiến độ lên UI và lưu `.dlmeta` |
| `_metricsTimer` | `500 ms` | `MessageHandler.cs` | Nhịp đo CPU/RAM/Throughput vẽ biểu đồ Chart.js |
| `Port` (IPC) | `8989` (`127.0.0.1:8989`) | `BrowserExtensionServer.cs` | Cổng HTTP nội bộ giao tiếp Extension & Single-Instance |
| `MaxPayloadBytes` / `MaxUrlLength` | `64 KiB` / `8,192` | `BrowserExtensionServer.cs` | Chống payload JSON quá lớn và URL độc hại |

### 0.6 Hai URL mẫu sẵn có trong `docs/test-case.txt`
- **URL nhanh (dùng cho demo khởi động, bắt link, quét Defender, Checksum):**
  ```text
  https://dl.google.com/tag/s/appguid%3D%7B8A69D345-D564-463C-AFF1-A69D9E530F96%7D%26iid%3D%7B73A3D641-5A7C-A0D3-155E-B80B14A3182A%7D%26lang%3Dvi%26browser%3D4%26usagestats%3D1%26appname%3DGoogle%2520Chrome%26needsadmin%3Dprefers%26ap%3D-arch_x64-statsdef_1%26installdataindex%3Dempty/update2/installers/ChromeSetup.exe
  ```
- **URL lớn ~134,06 MB (dùng cho demo đa luồng, Work Stealing, Pause/Resume, Crash `.dlmeta`, SpeedLimiter, Disk Full):**
  ```text
  https://archive.org/download/tekken-5-intro-namco-sony-playstation-2-pal-version/Starblade%20Tekken%205%20PlayStation%202%20PAL%2060%20Gameplay%20%28Full%20Game%20Longplay%29.ia.mp4
  ```

---

## CHỨC NĂNG 1: Khởi chạy ứng dụng, Single-Instance Mutex, WebView2, SQLite WAL & System Tray

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Nếu người dùng bấm đúp vào biểu tượng ứng dụng 2 lần liên tiếp, hai tiến trình chạy song song sẽ giành cổng `8989`, ghi đè chung tệp `downloads.db` và gây hỏng dữ liệu. Ngoài ra, ứng dụng cần giao diện hiện đại nhưng vẫn giữ được sức mạnh Win32 ở khay hệ thống (System Tray) và khôi phục lịch sử ngay khi bật lại.
- **Ví dụ đời thực:**
  - **Single-Instance `Mutex`:** Giống **chiếc chìa khóa duy nhất treo ở cổng**. Người thứ nhất lấy chìa khóa vào mở cửa hàng; người thứ hai tới thấy móc khóa trống liền gọi điện báo người trong quán "có khách mới tới" rồi ra về.
  - **Process vs Thread & `WebView2`:** Khung WinForms là "bảo vệ cổng", nhân Chromium WebView2 là "khu trưng bày riêng" (tách tiến trình nên trang web có nặng cũng không làm treo khung cửa sổ chính).
  - **SQLite `WAL` (`Write-Ahead Logging`):** Giống **sổ nháp ghi nối tiếp** ở cuối quyển — ghi nhanh và người đọc không bị chặn khi có người ghi.

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng chạy `WindowsFormsApp.exe` → `Program.Main()` nâng `ServicePointManager.DefaultConnectionLimit = 64`, bật `TLS 1.2` và xin tạo named `Mutex` toàn cục.
2. **Nếu `createdNew == false`:** Gọi `NotifyRunningInstance(targetUrl)` bắn HTTP `GET /restore` (hoặc `POST /capture` nếu truyền URL dòng lệnh) kèm header `X-DUT-Token` tới `127.0.0.1:8989`, sau đó thoát tiến trình thứ hai.
3. **Nếu `createdNew == true`:** Khởi tạo `Form1` → `InitializeTrayIcon()` (tạo `NotifyIcon` + menu chuột phải) → `new MessageHandler(this)` → `DatabaseHelper.Initialize()` (tạo bảng `download_history`, bật `PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;`, tự bổ sung cột mới bằng `EnsureColumn()`).
4. `Form1_Load()` khởi chạy song song `InitializeWebView()` (mở `public/html/index.html`) và `InitializeBrowserExtensionServer()` (lắng nghe `127.0.0.1:8989`). Nếu khởi chạy kèm cờ `/background` (do Registry `HKCU\Run` gắn vào), `OnShown()` tự ẩn ngay xuống Tray.
5. Khi `WebView2` phát `NavigationCompleted` → `MessageHandler.SendHistoryOnStartup()` đọc `DatabaseHelper.GetAll()`, tự đổi các tác vụ đang dở từ phiên cũ (`downloading`, `preparing`, `queued`) sang **`paused`** rồi đẩy `HISTORY_DATA` xuống `download.js` để render lại danh sách.
6. Khi nhấn dấu `[X]` (nếu bật `MinimizeToTrayOnClose`), `OnFormClosing()` đặt `e.Cancel = true` và ẩn xuống Tray để tải tiếp; chỉ khi chọn **Thoát ứng dụng** trong menu Tray (`_allowActualExit = true`) thì app mới dừng server IPC, gọi `_messageHandler.Shutdown()` (lưu `.dlmeta` sạch) và thoát.

```mermaid
sequenceDiagram
    participant U as Người dùng / Windows
    participant P2 as Tiến trình thứ 2
    participant P1 as Program.Main (Bản 1)
    participant F1 as Form1 & TrayIcon
    participant DB as DatabaseHelper (SQLite)
    participant WV as WebView2 (index.html)

    U->>P1: Chạy WindowsFormsApp.exe
    P1->>P1: DefaultConnectionLimit = 64, TLS 1.2, Mutex (createdNew = true)
    P1->>F1: new Form1(startInBackground, targetUrl)
    F1->>DB: Initialize() -> WAL + synchronous=NORMAL
    F1->>WV: EnsureCoreWebView2Async() -> Navigate(index.html)
    F1->>F1: Start BrowserExtensionServer (127.0.0.1:8989)
    WV-->>F1: NavigationCompleted
    F1->>DB: SendHistoryOnStartup() -> Reset task dang do ve paused
    DB-->>WV: PostWebMessageAsString (HISTORY_DATA)
    U->>P2: Mở app lần 2 (kèm URL nếu có)
    P2->>P2: Mutex đã tồn tại (createdNew = false)
    P2->>P1: GET /restore hoặc POST /capture (kèm X-DUT-Token)
    P1->>F1: BringToFrontAndRestore(maximize: true)
    P2-->>U: Tự thoát ngay
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Program.cs` — `Main`, `FindUrlInArgs`, `NotifyRunningInstance`
- `WindowsFormsApp/Form1.cs` — `InitializeTrayIcon`, `InitializeWebView`, `CoreWebView2_NavigationCompleted`, `OnShown`, `BringToFrontAndRestore`, `OnFormClosing`, `SendToWeb`
- `WindowsFormsApp/DatabaseHelper.cs` — `Initialize`, `EnsureColumn`, `GetAll`, `UpdateProgress`
- `WindowsFormsApp/Download/ShellIntegrationHelper.cs` — `IsRunOnStartupEnabled`, `SetRunOnStartup`, `HasBackgroundArg`
- `WindowsFormsApp/IPC/MessageHandler.cs` — `MessageHandler` constructor, `SendHistoryOnStartup`, `Shutdown`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Program.cs`):**
```csharp
private const string MutexName = @"Global\DUTDownloadAccelerator_SingleInstance_Mutex";

ServicePointManager.DefaultConnectionLimit = 64;        // Nâng trần mặc định 2 -> 64 kết nối/host
ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; // Hỗ trợ HTTPS hiện đại

bool createdNew;
using (var mutex = new Mutex(true, MutexName, out createdNew))
{
    if (!createdNew)
    {
        // Đã có bản 1 giữ Mutex -> đánh thức bản 1 qua IPC 8989 rồi thoát
        NotifyRunningInstance(targetUrl);
        return;
    }

    bool startInBackground = WindowsFormsApp.Download.ShellIntegrationHelper.HasBackgroundArg(args) ||
                             WindowsFormsApp.Download.ShellIntegrationHelper.HasBackgroundArg(Environment.GetCommandLineArgs());
    Application.Run(new Form1(startInBackground, targetUrl));
}
```

**Trích đoạn code cốt lõi (`WindowsFormsApp/DatabaseHelper.cs`):**
```csharp
SQLitePCL.Batteries_V2.Init();                  // Khởi tạo driver native e_sqlite3 cho Microsoft.Data.Sqlite
lock (_dbLock)
using (var conn = Open())
{
    Execute(conn, "PRAGMA journal_mode=WAL;");      // Đọc không chặn ghi, ghi nhanh hơn journal cũ
    Execute(conn, "PRAGMA synchronous=NORMAL;");    // Cân bằng tốc độ và an toàn khi app crash
    Execute(conn, "CREATE TABLE IF NOT EXISTS download_history (...)");
    EnsureColumn(conn, "download_history", "virus_scan_status", "TEXT");
    EnsureColumn(conn, "download_history", "virus_scan_result", "TEXT");
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Khởi chạy & Single-Instance + System Tray):**
  - *Chuẩn bị:* Ứng dụng đã build tại `WindowsFormsApp\bin\Debug\WindowsFormsApp.exe`.
  - *Bước thao tác:* (1) Mở `WindowsFormsApp.exe` lần 1 → chờ giao diện hiện lên → thu nhỏ/bấm nút `[X]`. (2) Mở tiếp `WindowsFormsApp.exe` lần 2 (hoặc chạy kèm URL trong PowerShell).
  - *Bằng chứng thành công:* Icon nằm ở khay hệ thống (góc phải taskbar); ở lần mở 2, **chỉ có đúng 1 tiến trình `WindowsFormsApp.exe`** trong Task Manager và cửa sổ cũ lập tức bật phóng to lên trước mặt.
- **Test Case 2 (Edge Case — Khởi động cùng Windows với cờ `/background`):**
  - *Bước thao tác:* Mở **Cài đặt** → bật **Khởi động cùng Windows** → Lưu → chạy lệnh `reg query` bên dưới → chạy thử `WindowsFormsApp.exe /background` (sau khi đã thoát hẳn app từ menu Tray).
  - *Bằng chứng:* Registry có giá trị `"...\WindowsFormsApp.exe" /background`; khi mở lại với `/background`, app ẩn thẳng xuống khay hệ thống và hiện BalloonTip `"Ứng dụng đã khởi động ngầm trong khay hệ thống."`.
- **Test Case 3 (Edge Case — Khôi phục lịch sử khi mở lại app):**
  - *Bước thao tác:* Tải 1 tệp dở dang hoặc đã xong → chuột phải Tray Icon chọn **Thoát ứng dụng** → mở lại app.
  - *Bằng chứng:* Danh sách lịch sử hiện lại nguyên vẹn từ `downloads.db`; tác vụ chưa xong chuyển đúng về nhãn **Đã tạm dừng**.

**Lệnh CLI kiểm chứng trực tiếp:**
```powershell
# Kiểm tra chỉ có 1 tiến trình đang chạy
Get-Process WindowsFormsApp | Select-Object Id, ProcessName, WorkingSet64

# Kiểm tra khóa Registry khởi động cùng Windows (không cần Admin)
reg query "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v DUTDownloadAccelerator

# Kiểm tra tệp CSDL SQLite và WAL
Get-ChildItem .\WindowsFormsApp\bin\Debug\downloads.db*

# Kiểm tra truyền URL dòng lệnh sang tiến trình đang chạy
.\WindowsFormsApp\bin\Debug\WindowsFormsApp.exe "https://archive.org/download/tekken-5-intro-namco-sony-playstation-2-pal-version/Starblade%20Tekken%205%20PlayStation%202%20PAL%2060%20Gameplay%20%28Full%20Game%20Longplay%29.ia.mp4"
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, đầu tiên em xin demo cơ chế khởi chạy, Single-Instance Mutex và tích hợp khay hệ thống. Em mở ứng dụng lần thứ nhất; khi bấm dấu X, ứng dụng không thoát hẳn mà thu nhỏ xuống System Tray để tiếp tục tải ngầm. Bây giờ em cố tình mở thêm file `.exe` lần thứ hai — thầy có thể thấy không có cửa sổ thứ hai nào được sinh ra, mà tiến trình cũ tự bật lên nhờ `Mutex` toàn cục trong `Program.cs` kết hợp gọi `/restore` nội bộ. Dưới nền, toàn bộ lịch sử tải được lưu bằng `Microsoft.Data.Sqlite` ở chế độ `WAL` tại `DatabaseHelper.cs`, còn giao diện dùng nhân Chromium WebView2 tách tiến trình nên rất nhẹ."*
- **Mẹo chống lỗi khi demo:** Kiểm tra trước rằng không có bản `WindowsFormsApp.exe` cũ nào bị kẹt dưới khay hệ thống trước khi bắt đầu quay/demo. Khi muốn thoát hẳn để demo mở lại, nhớ **chuột phải Tray Icon → Thoát ứng dụng**.

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao em dùng WebView2 thay vì WinForms thuần?**  
   - *Trả lời:* WebView2 tách tiến trình render giao diện (Chromium), hỗ trợ HTML5/CSS3 hiện đại (Dark/Light, i18n, Chart.js mượt) trong khi phần lõi mạng, đa luồng và Win32 API vẫn viết hoàn toàn bằng C# bản địa. Giao tiếp qua cầu bất đồng bộ `postMessage` / `PostWebMessageAsString`.  
   - *Dẫn chứng:* `WindowsFormsApp/Form1.cs` (`InitializeWebView`, `SendToWeb`, `CoreWebView2_WebMessageReceived`).
2. **Tại sao phải bật `SQLite WAL` + `synchronous = NORMAL`, và đánh đổi là gì?**  
   - *Trả lời:* `WAL` cho phép đọc không chặn ghi và ghi tiến độ nhanh hơn journal cũ. `synchronous = NORMAL` không `fsync` sau mọi giao dịch nên giảm tải I/O, chịu được crash ứng dụng (`Process.Kill`), nhưng **đánh đổi** là khi mất điện đột ngột có thể mất vài giao dịch gần nhất trong WAL. Nhóm bù lại bằng `.dlmeta` ghi `WriteThrough` + `Flush(true)` kèm checkpoint băm SHA-256 trọn khối `2 MiB`.  
   - *Dẫn chứng:* `WindowsFormsApp/DatabaseHelper.cs` (`Initialize`, dòng `PRAGMA journal_mode=WAL` / `synchronous=NORMAL`).
3. **Làm sao tránh lỗi cross-thread khi luồng nền cập nhật giao diện WebView2?**  
   - *Trả lời:* `CoreWebView2.PostWebMessageAsString` chỉ được gọi từ UI Thread. Trong `Form1.SendToWeb()` (và `BringToFrontAndRestore()`, `UpdateTrayLanguage()`), nhóm luôn kiểm tra `if (InvokeRequired) BeginInvoke(...)` để đẩy việc về đúng UI Thread.  
   - *Dẫn chứng:* `WindowsFormsApp/Form1.cs` (`SendToWeb`).

---

## CHỨC NĂNG 2: Thăm dò siêu dữ liệu (`HEAD` / Fallback `GET Range: bytes=0-0`) & Xác thực `ValidateRangeResponse()`

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Không thể mù quáng chia 8 luồng cho mọi đường link: có máy chủ không hỗ trợ tải từng phần, có máy chủ chặn yêu cầu `HEAD` (trả `403`/`405`), có máy chủ nén `gzip` làm lệch vị trí byte, hoặc đổi tệp mới ngay giữa lúc đang tải.
- **Ví dụ đời thực:** Giống việc **gọi điện hỏi kho hàng trước khi thuê xe**: *"Kiện hàng nặng bao nhiêu? Có cho bốc từng phần không? Mã tem phiên bản là gì?"*. Nếu kho không nghe máy (`HEAD` thất bại), ta đặt thử **đúng 1 gram hàng đầu tiên (`GET Range: bytes=0-0`)** để thử phản ứng. Mỗi lần xe chở hàng về (`HTTP 206`), ta kiểm tra lại tem niêm phong để chắc chắn không trộn hàng cũ với hàng mới.

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng dán URL, chọn số luồng, bấm **Tải về** → `script.js` gọi `addDownloadTask()` → gửi JSON `START_DOWNLOAD` qua WebView2.
2. `MessageHandler.HandleStartDownloadAsync()` lưu bản ghi `preparing` vào `downloads.db` → gọi `DownloadManager.StartAsync()` → `ExecuteStartHttpAsync()`.
3. `RemoteProbe.InspectAsync()` gửi **`HEAD`** (chỉ đọc header bằng `HttpCompletionOption.ResponseHeadersRead`, ngắt ngay khi `using(resp)` đóng).
4. Nếu `HEAD` lỗi, thiếu `Length`, hoặc không có `Accept-Ranges: bytes` → fallback gửi **`GET`** kèm header **`Range: bytes=0-0`**. Nếu trả `206` kèm `Content-Range: bytes 0-0/TỔNG` (đơn vị `bytes`) và **không có nén `gzip`/`br`/`deflate`** → xác nhận `SupportsRanges = true`.
5. `RemoteProbe` chỉ giữ **Strong `ETag`** (loại bỏ Weak `ETag` có tiền tố `W/`), đọc `Last-Modified`, tên tệp từ `Content-Disposition` (fallback từ URL) và phân giải DNS ghi nhận `ServerIp`/`ResolvedIps` phục vụ chẩn đoán CDN.
6. Khi `DownloadJob` gửi request tải từng phân đoạn, `ApplyIfRange()` đính kèm `If-Range` (ưu tiên Strong `ETag`, nếu không có dùng `Last-Modified`).
7. Mỗi phản hồi đi qua `ValidateRangeResponse()` kiểm tra 6 lớp (mã `200`/`416`/`206`, `Content-Encoding`, `Content-Range` khớp `[start, end]`, `Content-Range.Length == TotalBytes`, `Content-Length == expectedLen`, và đối chiếu `ETag`/`Last-Modified` chống máy chủ bỏ qua `If-Range`). Sai phiên bản → ném `SourceChangedException` → `ResetInconsistentState()` xóa sạch tệp dở & `.dlmeta`.

```mermaid
flowchart TD
    A["URL tải từ UI (START_DOWNLOAD)"] --> B["RemoteProbe.InspectAsync: Gửi HEAD"]
    B -->|"Length > 0 và SupportsRanges"| F["FinishAsync: Lấy tên tệp + DNS IP"]
    B -->|"Lỗi 403/405 hoặc thiếu Range/Length"| C["Fallback: GET Range bytes=0-0"]
    C --> D{"HTTP 206, bytes 0-0/TỔNG, không nén gzip/br?"}
    D -->|"Đúng"| E["SupportsRanges = true, Length = cr.Length"]
    D -->|"Sai (HTTP 200 hoặc có nén)"| G["SupportsRanges = false (tải 1 luồng)"]
    E --> F
    G --> F
    F --> H["DownloadJob gửi Range + If-Range"]
    H --> I{"ValidateRangeResponse()"}
    I -->|"200 / 416 / lệch TotalBytes / ETag / Last-Modified"| J["SourceChangedException -> Xóa tệp dở và .dlmeta"]
    I -->|"206 hợp lệ, đúng encoding, đúng biên"| K["Ghi dữ liệu vào đúng offset tệp đích"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/RemoteProbe.cs` — `RemoteFileInfo`, `InspectAsync`, `ProbeAsync`, `HasNonIdentityEncoding`, `FinishAsync`
- `WindowsFormsApp/Download/DownloadJob.cs` — `ApplyIfRange`, `ValidateRangeResponse`, `ResetInconsistentState`
- `WindowsFormsApp/Download/Models.cs` — `DownloadException`, `SourceChangedException`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/RemoteProbe.cs`):**
```csharp
bool hasEncodedBody = HasNonIdentityEncoding(resp);
ContentRangeHeaderValue cr = resp.Content.Headers.ContentRange;
if (code == 206
    && cr != null
    && string.Equals(cr.Unit, "bytes", StringComparison.OrdinalIgnoreCase)
    && cr.From == 0 && cr.To == 0
    && cr.Length.HasValue && cr.Length.Value > 0
    && !hasEncodedBody)
{
    info.Length = cr.Length.Value;
    info.SupportsRanges = true;
}
// Chỉ giữ Strong ETag (RFC 7233 cấm Weak ETag W/"..." cho If-Range)
EntityTagHeaderValue etag = resp.Headers.ETag;
if (etag != null && !etag.IsWeak) info.ETag = etag.Tag;
```

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/DownloadJob.cs` — `ValidateRangeResponse`):**
```csharp
int code = (int)resp.StatusCode;
if (code == 200)
    throw new SourceChangedException("Máy chủ trả về toàn bộ tệp (HTTP 200) thay vì một phân đoạn...");
if (code == 416)
    throw new SourceChangedException("Phạm vi byte yêu cầu vượt quá giới hạn tệp trên máy chủ (HTTP 416...");
if (RemoteProbe.HasNonIdentityEncoding(resp))
    throw new DownloadException("Máy chủ trả về Content-Encoding không phải identity...");
if (cr.Length.HasValue && cr.Length.Value != TotalBytes)
    throw new SourceChangedException("Tổng kích thước tệp trên máy chủ đã thay đổi...");
if (!string.IsNullOrEmpty(ETag) && resp.Headers.ETag != null && !resp.Headers.ETag.IsWeak
    && !string.Equals(resp.Headers.ETag.Tag, ETag, StringComparison.Ordinal))
    throw new SourceChangedException("Mã định danh phiên bản (ETag) của tệp nguồn đã thay đổi...");
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Server hỗ trợ Range):**
  - *Đầu vào:* URL Archive.org (~134 MB) trong `docs/test-case.txt`, chọn `4` luồng.
  - *Bước thao tác:* Dán URL → bấm **Tải về** → quan sát dưới thẻ tải.
  - *Bằng chứng:* Hiện đúng **4 thanh tiến độ luồng con** chạy song song, trạng thái ghi `"Đang tải — 4 luồng"`.
- **Test Case 2 (Fallback `GET Range: bytes=0-0` & xác thực header bằng CLI):**
  - *Bước thao tác:* Chạy lệnh `curl.exe` bên dưới để xem header `HEAD` và `GET Range: bytes=0-0` thật của máy chủ Archive.org và Google.
  - *Bằng chứng:* Thấy rõ `HTTP/1.1 206 Partial Content`, `Content-Range: bytes 0-0/...` và `ETag` (không có `Content-Encoding: gzip`).
- **Test Case 3 (Edge Case — Server không hỗ trợ Range / trả 404):**
  - *Đầu vào:* Thử dán một URL trang HTML động (ví dụ `https://example.com`) hoặc URL lỗi `https://example.com/khong-ton-tai-404.zip`.
  - *Bằng chứng:* Với URL không hỗ trợ Range, thẻ tải tự lùi về **1 luồng** kèm chữ `"1 luồng (server không hỗ trợ Range)"`. Với URL 404, báo lỗi ngay **`HTTP 404 (Not Found)`** và không retry vô ích 5 lần.

**Lệnh CLI kiểm chứng trực tiếp:**
```powershell
# Kiểm tra HEAD trên link mẫu (xem Accept-Ranges, Content-Length, ETag)
curl.exe -sSLI "https://archive.org/download/tekken-5-intro-namco-sony-playstation-2-pal-version/Starblade%20Tekken%205%20PlayStation%202%20PAL%2060%20Gameplay%20%28Full%20Game%20Longplay%29.ia.mp4"

# Kiểm tra GET Range: bytes=0-0 (chính là fallback của RemoteProbe)
curl.exe -sSL -D - -o NUL -H "Range: bytes=0-0" "https://archive.org/download/tekken-5-intro-namco-sony-playstation-2-pal-version/Starblade%20Tekken%205%20PlayStation%202%20PAL%2060%20Gameplay%20%28Full%20Game%20Longplay%29.ia.mp4"
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, trước khi chia luồng, chương trình luôn gọi `RemoteProbe.InspectAsync()` để gửi `HEAD` thăm dò. Thực tế nhiều CDN chặn `HEAD` hoặc không gửi `Accept-Ranges`, nên em thiết kế fallback gửi `GET Range: bytes=0-0` và kiểm tra mã `206` kèm `Content-Range` và không nén `gzip`. Ở bước tải thật, `ValidateRangeResponse()` trong `DownloadJob.cs` luôn gửi kèm `If-Range` dùng Strong ETag và kiểm tra lại cả `ETag`, `Last-Modified`, `Content-Range.Length` trên từng phản hồi — kể cả máy chủ lờ đi `If-Range` mà đổi tệp giữa chừng thì `SourceChangedException` sẽ hủy và xóa sạch tệp dở để không ghép trộn 2 phiên bản."*
- **Mẹo chống lỗi khi demo:** Nên mở sẵn 1 cửa sổ PowerShell với lệnh `curl.exe -sSL -D - -o NUL -H "Range: bytes=0-0"` để chứng minh trực quan header trả về song song với lúc app chạy.

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao phải gửi `Accept-Encoding: identity` và chặn `gzip`/`br` khi tải đa luồng?**  
   - *Trả lời:* Nếu máy chủ nén dữ liệu truyền đi, vị trí byte trên dòng nén không còn tương ứng 1:1 với byte trong tệp gốc. Cắt theo `Range: bytes=start-end` rồi ghi thẳng theo offset sẽ làm hỏng toàn bộ cấu trúc tệp.  
   - *Dẫn chứng:* `DownloadManager.cs` (`CreateHttpClient`: `AcceptEncoding.Add("identity")`, `AutomaticDecompression = None`) và `RemoteProbe.cs` (`HasNonIdentityEncoding`).
2. **Tại sao phải loại bỏ Weak ETag (`W/"..."`) khi gắn header `If-Range`?**  
   - *Trả lời:* Strong ETag đảm bảo hai phản hồi giống hệt từng byte, còn Weak ETag chỉ tương đương ngữ nghĩa (có thể khác byte). Theo RFC 7233, dùng Weak ETag cho Range có nguy cơ ghép trộn dữ liệu lệch byte.  
   - *Dẫn chứng:* `RemoteProbe.cs` (`if (etag != null && !etag.IsWeak)`) và `DownloadJob.cs` (`ApplyIfRange`).
3. **Nếu máy chủ đổi tệp giữa lúc đang tải 8 luồng nhưng lại lờ đi `If-Range` (cứ trả 206), app xử lý thế nào?**  
   - *Trả lời:* `ValidateRangeResponse()` vẫn so sánh `cr.Length` với `TotalBytes`, Strong `ETag` và `Last-Modified`. Khi lệch sẽ ném `SourceChangedException`, `RunAsync()` gọi `ResetInconsistentState()` xóa tệp dở + `.dlmeta` và không lưu metadata sai phiên bản.  
   - *Dẫn chứng:* `DownloadJob.cs` (`ValidateRangeResponse`, `ResetInconsistentState`, `RunAsync`).

---

## CHỨC NĂNG 3: Tải HTTP/HTTPS đa luồng song song & Work Stealing chống ghi chồng lấn

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Nếu chia tệp 100 MB thành 4 mảnh cố định 25 MB, lỡ kết nối #1 chậm gấp 5 lần 3 kết nối kia thì 3 luồng kia xong sớm rồi ngồi không nhìn luồng #1 chạy. Thuật toán **Work Stealing (chia đôi phân đoạn động)** giải quyết triệt để tình trạng này.
- **Ví dụ đời thực:** 4 bạn cùng sơn một bức tường dài 16 mét. Bạn #2 sơn xong đoạn của mình trước, liền chạy sang **đo phần chưa sơn dài nhất** của bạn #1 (giả sử còn 8 mét chưa sơn, **chừa riêng 0,5 mét bạn #1 đang quét cọ dở** gọi là `_inFlight`) rồi nhận 4 mét cuối để sơn phụ.
- **Khi nào đa luồng thực sự tăng tốc?** Khi máy chủ **giới hạn tốc độ theo từng kết nối** (ví dụ mỗi kết nối chỉ 2 MiB/s) thì mở 2–16 luồng tăng tốc gần tuyến tính (`1,96×` → `8,08×`). Ngược lại, nếu 1 kết nối đã bão hòa băng thông mạng nhà bạn (như thực nghiệm trên `nodejs.org`/Cloudflare: 1 luồng đạt `19,71 MB/s`, ngang `curl.exe` `19,73 MB/s`), mở thêm luồng **không tăng tốc thêm** (`0,95×` – `0,75×`).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. `SegmentPlanner.Split(info.Length, threads)` chia `[0, L - 1]` thành `min(requestedThreads, MaxThreads=16, max(1, L/256 KiB))` đoạn kín; phần dư `L % N` cộng `+1` byte cho các đoạn đầu.
2. `DownloadJob.RunMultiSegmentAsync()` gọi `EnsureTargetFile()` rồi khởi tạo `workerCount` vòng lặp `RunWorkerLoopAsync()`.
3. Mỗi worker khóa `_segmentsLock`: ưu tiên nhận đoạn chưa ai tải (`!s.Finished && !_activeSegments.Contains(s)`). Nếu hết đoạn rảnh, đang bật `DynamicThreads`, `Segments.Count < 64` và đoạn dài nhất còn `>= 512 KiB` → gọi `longest.TrySplit(newIndex, MinSplitSize, out newSeg)`.
4. **Cơ chế chống ghi chồng lấn 3 lớp (trái tim của Work Stealing):**
   - Trước khi ghi đĩa, Worker A gọi `seg.BeginWrite(n)` đặt chỗ **`_inFlight`**. `TrySplit()` luôn tính **`safeNext = Start + _downloaded + _inFlight`**, không bao giờ cắt vào vùng đang ghi dở.
   - Sau `net.ReadAsync()`, Worker A đọc lại biên **`maxAllowed = seg.End - seg.NextByte + 1`** và kẹp cứng `n` (tránh ghi quá biên nếu `_end` vừa bị thu nhỏ).
   - Khi `seg.NextByte > seg.End`, vòng `PumpAsync` thoát ngay, `using(resp)` đóng sớm stream HTTP 206 cũ; `DownloadSegmentOnceAsync` đánh dấu `seg.Finished = true`.
5. Lỗi tạm thời được `DownloadSegmentWithRetryAsync()` thử lại tối đa **`5` lần** (`1s, 2s, 4s, 8s, 15s`), nối tiếp tại `seg.NextByte` (reset bộ đếm nếu có tiến triển byte).
6. Mỗi `400 ms`, `DownloadManager.OnTick()` đẩy `DOWNLOAD_PROGRESS` lên `download.js` cập nhật từng thanh `.segment-bar` (và gắn chữ **`[Chia nhỏ động]`** khi số segment vượt mức ban đầu).

```mermaid
sequenceDiagram
    participant WA as Worker A (Seg 0)
    participant S0 as Segment 0 (_lock)
    participant WB as Worker B (Vừa rảnh)
    participant FS as FileStream (TargetPath)

    WA->>S0: BeginWrite(81920)
    S0->>S0: Đặt chỗ _inFlight = 81920
    WA->>FS: WriteAsync(buffer, 0, 81920)
    WB->>S0: TrySplit(newIndex, 512 KiB, out newSeg)
    Note over S0: safeNext = Start + _downloaded + _inFlight
    Note over S0: splitPoint = safeNext + (End - safeNext + 1)/2
    Note over S0: _end = splitPoint - 1 (tránh _inFlight)
    S0-->>WB: Trả về newSeg [splitPoint, oldEnd]
    WA->>S0: CommitWrite(81920) -> _downloaded += 81920, _inFlight = 0
    WA->>WA: Kiểm tra seg.NextByte > seg.End -> break, đóng sớm HTTP 206 cũ
    WB->>FS: Mở FileStream riêng, Seek(splitPoint), tải [splitPoint, oldEnd]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/Segment.cs` — `Segment` (`BeginWrite`, `CommitWrite`, `CancelWrite`, `TrySplit`, `Remaining`), `SegmentPlanner` (`Split`, `MaxThreads`, `MinSegmentSize`, `MinSplitSize`, `MaxDynamicSegments`)
- `WindowsFormsApp/Download/DownloadJob.cs` — `RunMultiSegmentAsync`, `RunWorkerLoopAsync`, `DownloadSegmentWithRetryAsync`, `DownloadSegmentOnceAsync`, `PumpAsync`
- `WindowsFormsApp/public/js/download.js` — `ensureExtras`, `applyProgress` (render động số `.segment-bar`)

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/Segment.cs`):**
```csharp
public int BeginWrite(int requestedBytes)
{
    lock (_lock)
    {
        long avail = _end - (Start + Interlocked.Read(ref _downloaded)) + 1;
        if (avail <= 0 || requestedBytes <= 0) { _inFlight = 0; return 0; }
        int allowed = (int)Math.Min(requestedBytes, avail);
        _inFlight = allowed;                           // Đánh dấu vùng byte đang ghi dở xuống đĩa
        return allowed;
    }
}

public bool TrySplit(int newIndex, long minSplitSize, out Segment newSegment)
{
    lock (_lock)
    {
        if (Finished) { newSegment = null; return false; }
        long safeNext = Start + Interlocked.Read(ref _downloaded) + _inFlight; // Tuyệt đối bỏ qua _inFlight
        long remaining = _end - safeNext + 1;
        if (remaining < minSplitSize || remaining < 2) { newSegment = null; return false; }

        long splitPoint = safeNext + (remaining / 2);
        long oldEnd = _end;
        _end = splitPoint - 1;                                    // Nửa đầu giữ lại cho Worker A
        newSegment = new Segment(newIndex, splitPoint, oldEnd);   // Nửa sau giao cho Worker B
        return true;
    }
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Tải 4 luồng vs 8 luồng):**
  - *Chuẩn bị:* URL Archive.org (~134 MB). Vào **Cài đặt** đảm bảo **Giới hạn tốc độ = 0** (không giới hạn).
  - *Bước thao tác:* Tải với `4` luồng (đợi xong hoặc xem tốc độ), rồi tải lại với `8` luồng.
  - *Bằng chứng:* Thanh tiến độ hiển thị đúng `4` (hoặc `8`) thanh segment con chạy độc lập, tổng % tiến mượt; khi xong, tất cả segment xanh lá (`#10b981`) và hiện thời gian + tốc độ TB.
- **Test Case 2 (Work Stealing / Chia nhỏ động):**
  - *Chuẩn bị:* Vào **Cài đặt** → bật công tắc **Tự động thay đổi số luồng trong lúc tải (`DynamicThreadAllocation`)** → Lưu.
  - *Bước thao tác:* Tải URL Archive.org (`134 MB`) với `4` luồng.
  - *Bằng chứng:* Khi 1 luồng hoàn thành sớm, số thanh `.segment-bar` tự tăng lên `5, 6, ...` và dòng trạng thái hiện nhãn **`[Chia nhỏ động]`**. Sau khi xong, tệp phát video bình thường, khớp SHA-256.
- **Test Case 3 (Edge Case — Tệp rất nhỏ < 512 KB):**
  - *Bước thao tác:* Tải 1 tệp ảnh/script khoảng 100 KB dù chọn `16` luồng.
  - *Bằng chứng:* Do `MinSegmentSize = 256 KiB`, `SegmentPlanner.Split()` tự giới hạn về **`1` luồng**, không lãng phí mở 16 socket TCP cho vài chục KB.

**Lệnh CLI kiểm chứng thông số sau khi tải xong:**
```powershell
# Xem log đo kiểm thật (IP máy chủ, HTTP version, số segment thực tế, tốc độ, SHA-256)
Get-Content "$env:LOCALAPPDATA\DUTDownloadAccelerator\logs\download_metrics.csv" -Tail 5
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, đây là lõi tải đa luồng và Work Stealing. Khi em bật chia nhỏ động trong Cài đặt và tải tệp 134 MB bằng 4 luồng, thầy nhìn các thanh xanh bên dưới: mỗi thanh là một dải byte riêng. Khi có một luồng xong sớm, thay vì ngồi chờ nó sẽ tự cắt đôi phần còn lại dài nhất của luồng chậm và hiện chữ `[Chia nhỏ động]`. Để chống hai luồng ghi đè nhau, em đặt biến `_inFlight` trong `BeginWrite()` trước khi ghi đĩa, nên `TrySplit()` luôn tính từ `safeNext = Start + _downloaded + _inFlight`, đồng thời sau `net.ReadAsync()` luôn kẹp lại `maxAllowed` và đóng sớm kết nối HTTP 206 cũ."*
- **Mẹo chống lỗi khi demo:** Mặc định `DynamicThreadAllocation` là **`false`** — nhớ vào Cài đặt bật lên trước khi demo Work Stealing, nếu không sẽ chỉ thấy cố định 4 thanh segment!

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Nếu Worker A đang giữ response HTTP 206 đến byte 999, đã tải đến 400 và đang ghi dở tới 480, mà Worker B cắt đoạn ở 700 thì có ghi đè không?**  
   - *Trả lời:* Không. Vì có 3 lớp bảo vệ: (1) `_inFlight` bảo đảm `safeNext = 480` nên `splitPoint` luôn `>= 480`; (2) `PumpAsync` kẹp `maxAllowed = seg.End - seg.NextByte + 1` ngay sau mỗi lần `ReadAsync`; (3) khi `seg.NextByte > seg.End`, vòng lặp thoát và `using(resp)` đóng sớm stream HTTP 206 cũ.  
   - *Dẫn chứng:* `Segment.cs` (`BeginWrite`, `CommitWrite`, `TrySplit`) và `DownloadJob.cs` (`PumpAsync`).
2. **Tại sao phải tách hai ngưỡng `MinSegmentSize = 256 KB` và `MinSplitSize = 512 KB`?**  
   - *Trả lời:* `MinSegmentSize` (256 KiB) giới hạn số đoạn lúc **khởi tạo ban đầu**. `MinSplitSize` (512 KiB) áp cho **lúc cắt đôi động** — đảm bảo sau khi cắt đôi, mỗi nửa vẫn đạt tối thiểu ~256 KiB, tránh vi phân mảnh làm chi phí bắt tay TCP/TLS lớn hơn thời gian tải dữ liệu.  
   - *Dẫn chứng:* `Segment.cs` (`SegmentPlanner`).
3. **Có phải cứ mở 16 luồng là lúc nào cũng nhanh gấp 7–8 lần trình duyệt không?**  
   - *Trả lời:* Không. Tải đa luồng chỉ tăng tốc rõ khi máy chủ bóp băng thông theo từng kết nối (như thực nghiệm cục bộ `2 MiB/s/kết nối`: 16 luồng đạt `8,08×`). Nếu 1 kết nối đã bão hòa đường truyền (như `nodejs.org`: 1 luồng `19,71 MB/s`, ngang `curl.exe` `19,73 MB/s`), tăng thêm luồng không giúp nhanh hơn mà còn tăng chi phí tài nguyên.  
   - *Dẫn chứng:* `Program.cs` (`DefaultConnectionLimit = 64`) và log `download_metrics.csv`.

---

## CHỨC NĂNG 4: Ghi tệp trực tiếp theo vị trí byte (`SetLength` + `Seek`), Kiểm tra dung lượng đĩa (`ERROR_DISK_FULL`) & `VerifyIntegrity()` 5 lớp

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Nhiều trình tải đơn giản tải 8 tệp tạm (`.part0`..`.part7`) rồi cuối cùng mới đọc lại toàn bộ để ghép thành 1 tệp lớn — tốn gấp **2 lần dung lượng trống** và tốn thêm **2 lần lượng ghi logic**. Dự án này thay bằng **Ghi tệp trực tiếp theo vị trí byte (`Direct Segmented File Writing`)**.
- **Ví dụ đời thực (3 khái niệm kích thước trên NTFS):** Hãy tưởng tượng **một cuốn sổ 100 trang** bạn đặt trước:
  - **`EOF` (Logical File Size):** Con số ghi trên bìa "100 trang" (File Explorer hiển thị con số này).
  - **`Allocated Size`:** Số cụm đĩa (cluster) NTFS thực sự cấp cho tệp. Trên ổ nén NTFS (`compact /c`) hoặc tệp sparse, con số này có thể **nhỏ hơn `EOF`**.
  - **`VDL` (Valid Data Length):** Trang xa nhất bạn đã **thực sự viết chữ lên**.
- **Nhớ kỹ ranh giới thuật ngữ:** Cơ chế `FileStream.Seek` + `SetLength` + `WriteAsync` **KHÔNG phải Zero-Copy**. Dữ liệu vẫn đi qua **4 tầng bộ đệm**: (1) NIC/Kernel Socket Buffer → (2) User-space `byte[81920]` → (3) Windows OS Page Cache → (4) Ổ đĩa vật lý. Nó chỉ **bỏ pha đọc–ghép tệp tạm**, nên giảm 50% lượng đọc/ghi **logic** tầng tiến trình (chứ không khẳng định giảm 50% hao mòn vật lý SSD).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Trong `DownloadManager.ExecuteStartHttpAsync()`, với tác vụ tải mới (`resume == null && info.Length > 0`), gọi `CheckDiskSpace(folder, info.Length)` đọc `DriveInfo.AvailableFreeSpace`.
2. Nếu ổ đích không đủ dung lượng: quét mọi ổ `Fixed`/`Removable` sẵn sàng.
   - Có ổ khác đủ chứa → ném `DiskSpaceException(isAllDrivesFull: false, suggestedDrive: bestName, ...)`.
   - Mọi ổ đều thiếu → ném `DiskSpaceException(isAllDrivesFull: true, ...)`.
   - `MessageHandler` cập nhật `downloads.db` rồi gửi `DISK_SPACE_WARNING` (hiện popup đề xuất đổi ổ lưu) và `DOWNLOAD_ERROR`.
3. Khi bắt đầu tải đa luồng, `DownloadJob.EnsureTargetFile()` gọi `fs.SetLength(TotalBytes)` (chỉ đổi kích thước logic `EOF`, không bảo đảm chống phân mảnh 100%).
4. Mỗi worker mở `FileStream` với `FileShare.ReadWrite` và **`bufferSize = 1`** (tránh giữ đệm ẩn trong .NET), gọi `fs.Seek(start, SeekOrigin.Begin)` và ghi thẳng vào đúng dải byte của mình.
5. Nếu ghi đĩa hoặc `Flush(true)` gặp lỗi hết ổ cứng thật (ví dụ trên ổ NTFS nén `compact /c` nơi `SetLength` vẫn qua nhưng ghi thật đầy): `IsFatal()` bắt mã Win32 **`112` (`ERROR_DISK_FULL`)** hoặc **`39` (`ERROR_HANDLE_DISK_FULL`)** để dừng ngay (không retry 5 lần) và `Describe()` xuất thông báo rõ ràng.
6. Khi mọi worker xong, `VerifyIntegrity()` chạy **5 lớp kiểm tra**: (1) mọi segment `Finished` & `Downloaded >= Length`, (2) `sorted[0].Start == 0`, (3) `sorted[i].End + 1 == sorted[i+1].Start` (không khe hở/chồng lấn), (4) `sorted.Last().End == TotalBytes - 1` và tổng `Length == TotalBytes`, (5) `FileInfo.Length == TotalBytes`.

```mermaid
flowchart TD
    A["Tạo tác vụ mới (resume == null)"] --> B["DownloadManager.CheckDiskSpace(folder, Length)"]
    B -->|"Ổ đích không đủ"| C{"Có ổ khác đủ chỗ?"}
    C -->|"Có"| D["DiskSpaceException: Gợi ý đổi ổ -> Popup UI"]
    C -->|"Không"| E["DiskSpaceException: Hủy tải toàn hệ thống"]
    B -->|"Đủ chỗ"| F["EnsureTargetFile(): fs.SetLength(TotalBytes) (đổi EOF)"]
    F --> G["Mỗi worker mở FileStream (FileShare.ReadWrite, bufferSize=1)"]
    G --> H["fs.Seek(start) -> WriteAsync (qua 4 tầng bộ đệm) -> Flush(true)"]
    H -->|"IOException Win32 112 / 39"| I["IsFatal() = true -> Dừng ngay, báo ERROR_DISK_FULL"]
    H -->|"Tải xong mọi worker"| J["VerifyIntegrity() kiểm tra 5 lớp"]
    J --> K["ComputeSha256() -> Xóa .dlmeta -> Quét Defender"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/DownloadManager.cs` — `CheckDiskSpace`, `ExecuteStartHttpAsync`
- `WindowsFormsApp/Download/Models.cs` — `DiskSpaceException`
- `WindowsFormsApp/Download/DownloadJob.cs` — `EnsureTargetFile`, `DownloadSegmentOnceAsync`, `VerifyIntegrity`, `IsFatal`, `IsDiskFull`, `Describe`
- `WindowsFormsApp/IPC/MessageHandler.cs` — `catch (DiskSpaceException)` phát `DISK_SPACE_WARNING`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/DownloadJob.cs`):**
```csharp
private void EnsureTargetFile()
{
    using (var fs = new FileStream(TargetPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite))
    {
        if (fs.Length != TotalBytes) fs.SetLength(TotalBytes); // Chỉ đặt kích thước logic (EOF)
    }
}

// Trong DownloadSegmentOnceAsync:
using (var fs = new FileStream(TargetPath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite, 1, true))
{
    fs.Seek(start, SeekOrigin.Begin);
    bool flushed = false;
    try
    {
        long got = await PumpAsync(resp, fs, seg, ct).ConfigureAwait(false);
        FlushAndCheckpoint(fs, seg);
        flushed = true;
    }
    finally
    {
        if (!flushed) { try { FlushAndCheckpoint(fs, seg); } catch { } }
    }
}

// Phân loại lỗi hết dung lượng đĩa (Win32 error 112 / 39) là lỗi fatal, không retry:
private static bool IsFatal(Exception ex)
{
    if (ex is DownloadException || ex is UnauthorizedAccessException) return true;
    var io = ex as IOException;
    if (io != null)
    {
        int win32 = io.HResult & 0xFFFF;
        if (win32 == 112 || win32 == 39) return true; // ERROR_DISK_FULL / ERROR_HANDLE_DISK_FULL
    }
    return false;
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Quan sát tệp đích khi đang tải):**
  - *Bước thao tác:* Tải URL Archive.org (`134,06 MB`) → mới tải được ~10% nhấn **Pause** → mở thư mục lưu trong File Explorer.
  - *Bằng chứng:* Tệp `.mp4` đã có ngay kích thước logic **134 MB** (chứ không có 4 file `.part0..3`), nằm cạnh duy nhất 1 tệp `.dlmeta` nhỏ vài trăm byte – vài KB.
- **Test Case 2 (Edge Case — Kiểm tra cảnh báo hết dung lượng ổ đĩa trước khi tải):**
  - *Chuẩn bị:* Dùng 1 USB nhỏ hoặc tạo **ổ ảo VHD `Z:` dung lượng 100 MB** bằng `diskmgmt.msc` (Disk Management → Action → Create VHD).
  - *Bước thao tác:* Đổi nơi lưu sang `Z:\` → tải URL Archive.org (`134,06 MB`).
  - *Bằng chứng:* App bật modal **"Ổ đĩa đích không đủ dung lượng!"**, hiển thị dung lượng trống ổ `Z:` và đề xuất chuyển sang ổ `C:` (hoặc ổ trống lớn nhất).
- **Test Case 3 (Edge Case — `SetLength()` qua nhưng ghi thật lỗi `ERROR_DISK_FULL`):**
  - *Chuẩn bị:* Trên ổ ảo NTFS `Z:` 100 MB, bật nén NTFS bằng `compact /c Z:\` và chép thêm 1 tệp khoảng 50 MB để `SetLength(134 MB)` có thể vượt qua nhờ nén metadata nhưng ghi dữ liệu ngẫu nhiên/video thực sẽ đầy đĩa. *(Chạy với nơi lưu là `Z:\` đã lưu trước, hoặc vượt qua `CheckDiskSpace` khi ổ đủ 134 MB rồi đổ thêm file lấp đầy trong lúc đang tải.)*
  - *Bằng chứng:* Khi hết dung lượng vật lý, tác vụ dừng ngay (không retry 5 lần) và báo rõ: `"Không đủ dung lượng trống trên ổ đĩa để ghi tệp tin (ERROR_DISK_FULL)..."`.

**Lệnh CLI kiểm chứng kích thước logic vs thực tế và phân mảnh NTFS:**
```powershell
# Kiểm tra File Size (EOF) vs Disk Allocation thực tế trên NTFS
fsutil file queryValidData "C:\duong\dan\den\file.mp4"
fsutil file queryFileNameById C: ...

# Tạo/bật nén trên ổ thử nghiệm Z: (cần PowerShell Admin nếu tạo VHD/compact)
compact /c Z:\
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, thay vì tải 4 tệp tạm rồi ghép lại — tốn gấp đôi dung lượng trống và thêm một lượt đọc–ghi logic — em áp dụng **ghi tệp trực tiếp theo vị trí byte (`Direct Segmented File Writing`)**. Khi bắt đầu tải tệp 134 MB, `EnsureTargetFile()` gọi `SetLength()` đặt kích thước logic, sau đó mỗi worker mở `FileStream` với `FileShare.ReadWrite`, `bufferSize = 1` và `Seek()` đến đúng offset của mình. Em xin lưu ý rõ: đây không phải Zero-Copy vì dữ liệu vẫn đi qua 4 tầng bộ đệm gồm socket, mảng `80 KB` ở user space, OS Page Cache rồi mới xuống ổ đĩa. Trước khi tải app còn gọi `CheckDiskSpace()` đề xuất đổi ổ nếu thiếu chỗ, và nếu đang tải gặp `ERROR_DISK_FULL` (mã Win32 112/39) thì dừng ngay không retry vô ích."*
- **Mẹo chống lỗi khi demo:** Nhớ tắt ổ ảo thử nghiệm `Z:` hoặc đổi thư mục lưu về `Downloads` sau khi test hết đĩa, kẻo demo chức năng sau lại quên!

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Ghi đĩa kiểu này có phải là Zero-Copy không?**  
   - *Trả lời:* Không. Zero-Copy thực thụ (như `TransmitFile`/`sendfile`) loại bỏ việc chép dữ liệu qua bộ đệm User Space. Ở đây `HttpClient` + `FileStream.WriteAsync` vẫn chép qua mảng `byte[81920]` ở User Space để đo tốc độ, áp `SpeedLimiter` và kiểm soát cắt đoạn Work Stealing. Tên đúng là **Direct Segmented File Writing**.  
   - *Dẫn chứng:* `DownloadJob.cs` (`PumpAsync`, `DownloadSegmentOnceAsync`).
2. **`FileStream.SetLength()` có bảo đảm cấp phát vùng cluster liên tục, chống phân mảnh 100% không?**  
   - *Trả lời:* Không. `SetLength()` chỉ thay đổi kích thước logic (`EOF`). Trên NTFS, dữ liệu vẫn có thể nằm ở nhiều extent rời rạc, và trên phân vùng bật nén NTFS, `SetLength()` có thể thành công dù không đủ chỗ vật lý — đó là lý do em vẫn bắt mã `112`/`39` trong `IsFatal()`.  
   - *Dẫn chứng:* `DownloadJob.cs` (`EnsureTargetFile`, `IsFatal`, `IsDiskFull`).
3. **Tại sao phải truyền `bufferSize = 1` vào `FileStream` và mở `FileShare.ReadWrite`?**  
   - *Trả lời:* `FileShare.ReadWrite` cho phép nhiều worker mở handle ghi song song và `FlushAndCheckpoint()` mở handle đọc SHA-256 cùng lúc. `bufferSize = 1` giúp bỏ đệm ẩn ở tầng .NET, để ngay sau `WriteAsync()` dữ liệu đã sang OS Page Cache, tránh lệch tiến độ nếu app bị crash.  
   - *Dẫn chứng:* `DownloadJob.cs` (`DownloadSegmentOnceAsync`).

---

## CHỨC NĂNG 5: Tạm dừng / Tiếp tục (Pause / Resume) & Phục hồi sau crash/mất điện (Checkpoint 2 MiB)

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Nếu tải 10 GB được 7 GB mà bị `Task Manager → End Task` hoặc cúp điện đột ngột, **dữ liệu mới ghi xong chưa chắc đã xuống tới chip nhớ SSD** (có thể vẫn còn nằm ở RAM OS Page Cache). Nếu chỉ tin vào con số `Downloaded` trong file trạng thái mà tải tiếp, tệp cuối sẽ hỏng mà không biết lỗi nằm ở đầu, giữa hay cuối!
- **Ví dụ đời thực:** Hãy tưởng tượng **đóng dấu xác nhận cho từng chương sách (mỗi chương = 2 MiB)** sau khi mực đã khô hẳn (`Flush(true)`). Mỗi chương có một **dấu vân tay SHA-256 riêng**. Lúc mở lại sau sự cố, ta **kiểm tra xuôi từ chương 1**: chương nào nguyên vẹn thì giữ lại; hễ gặp chương đầu tiên bị rách dù chỉ **1 chữ** (1 byte), ta xé bỏ từ chương đó trở đi để tải lại mà không mất công làm lại các chương tốt trước đó!
- **Ghi nguyên tử `.dlmeta`:** Giống việc **viết bản hợp đồng mới ra giấy nháp (`.dlmeta.tmp`)**, ép mực khô (`WriteThrough` + `Flush(true)`), rồi tráo chỗ nhanh bằng `File.Replace` để không bao giờ bị cụt file JSON giữa chừng.

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. **Trong khi tải:** Cứ đủ **`2 MiB`** (`FlushCheckpointIntervalBytes`), `PumpAsync()` gọi `FlushAndCheckpoint(dfs, seg)`: ép `fs.Flush(true)` (`FlushFileBuffers`), đọc lại trọn khối 2 MiB bằng buffer `64 KiB` tính SHA-256 và lưu danh sách **liên tục từ offset 0** (không cắt trần 16 checkpoint như bản cũ).
2. **Lưu `.dlmeta`:** `DownloadManager.OnTick()` gọi `SaveMetaSafe(cleanShutdown: false)` mỗi `~2 giây`; chỉ khi người dùng nhấn **Pause** hoặc thoát app chuẩn (`Shutdown()`) mới đặt `cleanShutdown: true`. `MetaStore.Save()` tính `SavedAtUtcTicks` + `MetaHash` (SHA-256 toàn JSON), ghi ra `.dlmeta.tmp` với `FileOptions.WriteThrough` + `fs.Flush(true)`, rồi gọi `File.Replace(tmp, path, null)`.
3. **Khi nhấn Resume / mở lại app (`DownloadManager.ResolveTarget`):**
   - `MetaStore.LoadWithDiagnostics()` đọc **cả `.dlmeta` lẫn `.dlmeta.tmp`**, xác thực cấu trúc và `MetaHash`; chọn bản hợp lệ mới hơn, tự dọn hoặc promote tệp `.tmp`.
   - `MetaStore.ReconcileWithSqlite()` gọi `VerifyAndRewindForResume()` trên cả ứng viên `.dlmeta` và SQLite `segments_json`, chọn nguồn có **`TotalVerifiedBytes` lớn nhất đã xác minh được trên đĩa** (ưu tiên `.dlmeta` nếu bằng nhau).
   - `VerifyAndRewindForResume()` **duyệt xuôi từ offset `0`** qua mọi khối 2 MiB: gặp khối đầu tiên lệch SHA-256 (hoặc khi `CleanShutdown == false` có phần chưa flush), dừng ngay để **giữ nguyên các khối hợp lệ phía trước** và tua `Downloaded` về đầu khối lỗi. *(Vẫn giữ nhánh tương thích ngược cho `.dlmeta` cũ chỉ lưu 64 KiB đuôi.)*

```mermaid
flowchart TD
    A["Tải mỗi 2 MiB trong PumpAsync"] --> B["FlushAndCheckpoint: fs.Flush(true) + SHA-256 trọn khối 2 MiB"]
    B --> C["SaveMetaSafe(cleanShutdown): SavedAtUtcTicks + MetaHash"]
    C --> D["MetaStore.Save: WriteThrough + Flush(true) -> .dlmeta.tmp -> File.Replace"]

    E["Resume / Mở lại app -> ResolveTarget()"] --> F["LoadWithDiagnostics: Đọc .dlmeta & .dlmeta.tmp, kiểm MetaHash"]
    F --> G["ReconcileWithSqlite: So sánh ứng viên .dlmeta vs SQLite"]
    G --> H["VerifyAndRewindForResume: Duyệt XUÔI từ offset 0"]
    H --> I{"Mọi khối 2 MiB khớp SHA-256?"}
    I -->|"Khớp hết"| J["Giữ toàn bộ byte hợp lệ, tải tiếp từ NextByte"]
    I -->|"Sai ở khối k"| K["Dừng tại k: GIỮ khối 0..k-1, tua Downloaded về đầu khối k"]
    K --> L["Chọn nguồn có TotalVerifiedBytes lớn hơn để Resume"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/DownloadJob.cs` — `FlushCheckpointIntervalBytes`, `HashReadBufferBytes`, `FlushAndCheckpoint`, `SaveMetaSafe`, `Shutdown`
- `WindowsFormsApp/Download/Segment.cs` — `RecordFlushCheckpoint`, `GetContiguousCheckpointEnd`, `SetContiguousCheckpoints`
- `WindowsFormsApp/Download/DownloadMeta.cs` — `SegmentCheckpoint`, `ResumeVerificationReport`, `MetaStore` (`ComputeMetaHash`, `ValidateStructure`, `LoadWithDiagnostics`, `ReconcileWithSqlite`, `VerifyAndRewindForResume`, `Save`, `Delete`)
- `WindowsFormsApp/Download/DownloadManager.cs` — `ResolveTarget`, `MetaMatches`
- `WindowsFormsApp/DatabaseHelper.cs` — `GetById`, `UpdateProgress`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/DownloadMeta.cs` — `Save` & `VerifyAndRewindForResume`):**
```csharp
// Ghi nguyên tử .dlmeta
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
```
```csharp
// Duyệt XUÔI từ byte 0 qua từng khối 2 MiB liên tục:
if (isFullCoverageFromZero)
{
    long expectedStart = 0;
    foreach (var cp in validAsc)
    {
        long blockStart = cp.Downloaded - cp.SampleLength;
        if (blockStart != expectedStart) break;
        string actualHash = ComputeRangeSha256(fs, seg.Start + blockStart, cp.SampleLength, readBuf);
        if (actualHash == null || !string.Equals(actualHash, cp.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            hadMismatch = true;
            break; // Giữ mọi khối hợp lệ phía trước, chỉ tua lại từ khối hỏng đầu tiên
        }
        verified = cp.Downloaded;
        expectedStart = cp.Downloaded;
    }
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Pause & Resume chuẩn):**
  - *Đầu vào:* URL Archive.org (`134,06 MB`).
  - *Bước thao tác:* Tải đến ~25% → nhấn **Pause** → mở tệp `.dlmeta` bằng Notepad xem cấu trúc JSON (`CleanShutdown: true`, `MetaHash`, mảng `Checkpoints` mỗi khối `2097152` byte) → nhấn **Resume** cho đến khi hoàn thành.
  - *Bằng chứng:* Sau khi Resume tiếp tục từ đúng % cũ (không về 0%); khi xong, tệp `.dlmeta` tự bị xóa sạch và video mở xem bình thường.
- **Test Case 2 (Edge Case — Cưỡng bức tắt tiến trình `taskkill /F`):**
  - *Bước thao tác:* Tải URL Archive.org (~134 MB) đến ~30% → mở PowerShell gõ `taskkill /F /IM WindowsFormsApp.exe` → mở lại app → kiểm tra trạng thái **Đã tạm dừng** → nhấn **Resume**.
  - *Bằng chứng:* Trong `.dlmeta` trước khi mở lại có `CleanShutdown: false`; app tự xác minh checkpoint 2 MiB, tua lùi phần chưa flush (nếu có) và tải tiếp trọn vẹn tới 100%, khớp SHA-256.
- **Test Case 3 (Edge Case — Phá hỏng `.dlmeta` hoặc lật 1 byte ở giữa tệp):**
  - *Bước thao tác:* Khi đang Pause ở ~30%, đổi tên sao lưu `.dlmeta`, rồi sửa 1 ký tự trong `.dlmeta` (làm hỏng `MetaHash`) → nhấn **Resume**.
  - *Bằng chứng:* `LoadWithDiagnostics()` từ chối `.dlmeta` hỏng, `ReconcileWithSqlite()` tự **cứu hộ bằng `segments_json` trong `downloads.db`**, xác minh lại các khối 2 MiB trên đĩa rồi tải tiếp bình thường!

**Lệnh CLI kiểm chứng trực tiếp:**
```powershell
# Tắt cưỡng bức tiến trình để test crash recovery
taskkill /F /IM WindowsFormsApp.exe

# Xem nội dung tệp .dlmeta (tìm MetaHash, CleanShutdown, SampleLength: 2097152)
Get-Content "C:\duong\dan\file.mp4.dlmeta" | Out-String | Select-Object -First 1

# Đối chiếu mã băm tệp sau khi Resume xong
certutil -hashfile "C:\duong\dan\file.mp4" SHA256
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, để chống mất hoặc hỏng dữ liệu khi tắt app đột ngột hoặc mất điện, em kết hợp 2 lớp bảo vệ. Thứ nhất, tệp `.dlmeta` lưu bằng `FileOptions.WriteThrough` + `Flush(true)` ra `.tmp` kèm mã `MetaHash` rồi mới `File.Replace()`, và được đối chiếu với SQLite qua `ReconcileWithSqlite()`. Thứ hai, cứ mỗi **2 MiB**, `FlushAndCheckpoint()` ép `Flush(true)` rồi băm **SHA-256 trọn khối 2 MiB** — chứ không chỉ băm 64 KiB đuôi. Khi Resume, `VerifyAndRewindForResume()` duyệt xuôi từ byte 0: dù có sửa 1 byte ở đầu, giữa hay cuối tệp cũng đều phát hiện được, đồng thời giữ lại nguyên vẹn mọi khối hợp lệ phía trước. Em xin thử `taskkill /F` ngay lúc đang tải 30% rồi mở lại Resume tiếp cho thầy xem."*
- **Mẹo chống lỗi khi demo:** Chọn tệp 134 MB để có đủ thời gian `taskkill /F` ở khoảng 20–40%; tránh bấm `Pause` trước khi `taskkill` vì lúc đó `CleanShutdown` sẽ là `true`.

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao phải nâng cấp checkpoint từ 64 KiB đuôi lên trọn khối 2 MiB?**  
   - *Trả lời:* Băm 64 KiB đuôi không thể phát hiện lỗi lật 1 byte nằm ở đầu hoặc giữa phân đoạn. Băm trọn khối `2 MiB` (bỏ giới hạn 16 checkpoint) kết hợp duyệt xuôi từ offset `0` phát hiện được lỗi ở **đầu, giữa lẫn cuối**, nhưng vẫn bảo toàn toàn bộ các khối hợp lệ đứng trước khối lỗi.  
   - *Dẫn chứng:* `DownloadJob.cs` (`FlushCheckpointIntervalBytes`, `FlushAndCheckpoint`) và `DownloadMeta.cs` (`VerifyAndRewindForResume`).
2. **Nếu tệp `.dlmeta` bị hỏng hoặc lệch tiến độ so với SQLite thì hệ thống chọn nguồn nào?**  
   - *Trả lời:* `LoadWithDiagnostics()` loại bỏ bản hỏng (`ValidateStructure` + `MetaHash`). Sau đó `ReconcileWithSqlite()` chạy `VerifyAndRewindForResume()` trên cả `.dlmeta` lẫn SQLite `segments_json`, chọn nguồn có **`TotalVerifiedBytes` thực tế trên đĩa lớn nhất** (ưu tiên `.dlmeta` khi ngang nhau).  
   - *Dẫn chứng:* `DownloadMeta.cs` (`LoadWithDiagnostics`, `ReconcileWithSqlite`).
3. **`File.Replace()` có bảo đảm 100% không bao giờ mất dữ liệu khi mất điện không?**  
   - *Trả lời:* `File.Replace()` đảm bảo **thay thế nguyên tử (atomic replacement)** ở tầng hệ thống tệp để tránh file cụt dở, nhưng không tự chứng minh tuyệt đối mọi bộ nhớ đệm phần cứng của SSD đã ghi xong. Do đó nhóm phải kết hợp `WriteThrough` + `Flush(true)` + `CleanShutdown` + xác minh SHA-256 trọn khối trước khi Resume.  
   - *Dẫn chứng:* `DownloadMeta.cs` (`Save`).

---

## CHỨC NĂNG 6: Quản lý hàng đợi FIFO & Giới hạn tốc độ toàn cục Token Bucket / Virtual Clock

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:**
  - Nếu người dùng thêm 50 link cùng lúc mà app mở cả 50 kết nối thăm dò và tải song song, mạng sẽ nghẽn cứng và máy chủ dễ chặn IP.
  - Nếu không có bộ điều tiết tốc độ chung, tải file lớn sẽ chiếm hết băng thông làm cả nhà không xem video hay học trực tuyến được.
- **Ví dụ đời thực:**
  - **Hàng đợi FIFO (`_pendingQueue`):** Giống **trạm rửa xe chỉ có 2 buồng**. Xe thứ 3 đến 50 xếp hàng ngoài sân **tắt máy chờ** (không mở socket thăm dò từ xa!). Xe nào xong ra thì xe đứng đầu hàng (`index 0`) vào thay. Xe ưu tiên đặc biệt có thẻ VIP (**`ForceStart`** — nút tia chớp) được vào thẳng.
  - **Token Bucket / Virtual Clock (`SpeedLimiter`):** Giống **một đồng hồ phát vé chung** cho tất cả xe tải trong công ty. Xe nào muốn đi qua chở `n` byte thì phải tính thời gian chờ `cost = n / BytesPerSecond` trên đồng hồ ảo `_nextAvailableTicks`, rồi gọi `Task.Delay(delayMs)` (ngủ bất đồng bộ, không chiếm chết thread).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. **Hàng đợi FIFO:** Khi gọi `DownloadManager.StartAsync()`, dưới `lock (_queueLock)`, nếu `!forceStart && _maxConcurrentDownloads > 0 && (ActiveDownloadingCount + ActivePreparingCount) >= _maxConcurrentDownloads` → đưa `PendingDownloadItem` vào cuối `_pendingQueue` và phát trạng thái `queued` (**chưa mở bất kỳ socket nào!**).
2. Khi một tác vụ chuyển sang `Completed`, `Failed`, `Cancelled` hoặc `Paused`, `OnJobChanged()` gọi `CheckAndProcessQueue()`. Hàm này lấy lần lượt tác vụ đầu tiên ở `_queue` (ưu tiên job đã khởi tạo đang chờ Resume) rồi đến `_pendingQueue[0]` (FIFO) cho tới khi chạm trần `_maxConcurrentDownloads`.
3. Người dùng bấm nút tia chớp (**`ForceStart`**) → JS gửi `FORCE_START_DOWNLOAD` → `DownloadManager.ForceStart()` rút tác vụ ra khỏi `_pendingQueue` và chạy ngay lập tức bất kể trần hàng đợi.
4. **Giới hạn tốc độ:** Người dùng chỉnh giới hạn trên Header (`SET_SPEED_LIMIT`) hoặc Cài đặt (`SAVE_SETTINGS`) → `MessageHandler` cập nhật `_manager.SpeedLimitBytesPerSecond = kbps * 1024L`. Mọi `DownloadJob` và `FtpJob` dùng **chung duy nhất 1 đối tượng `_limiter`**, gọi `await _limiter.WaitAsync(n, ct)` ngay trước `dest.WriteAsync()`.

```mermaid
flowchart TD
    A["START_DOWNLOAD (taskId)"] --> B{"activeTotal >= MaxConcurrentDownloads và !forceStart?"}
    B -->|"Có (Hàng đợi đầy)"| C["Thêm vào cuối _pendingQueue (CHƯA mở socket)"]
    C --> D["Gửi state = queued lên UI"]
    B -->|"Không (Còn slot)"| E["Tăng _activePreparingCount -> Probe & Tải"]
    E --> F["PumpAsync gọi _limiter.WaitAsync(n, ct) (Virtual Clock chung)"]
    F --> G["Ghi đĩa -> Cập nhật tiến độ mỗi 400ms"]
    G --> H{"Hoàn tất / Lỗi / Hủy / Pause?"}
    H -->|"Có"| I["CheckAndProcessQueue(): Lấy _queue[0] rồi _pendingQueue[0] (FIFO)"]
    I --> E
    D -->|"Bấm ForceStart (tia chớp)"| J["Rút khỏi _pendingQueue -> Chạy ngay"]
    J --> E
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/DownloadManager.cs` — `PendingDownloadItem`, `StartAsync`, `ForceStart`, `Pause`, `Resume`, `CheckAndProcessQueue`, `SpeedLimitBytesPerSecond`
- `WindowsFormsApp/Download/SpeedLimiter.cs` — `BytesPerSecond`, `WaitAsync`
- `WindowsFormsApp/IPC/MessageHandler.cs` — case `SET_SPEED_LIMIT`, `FORCE_START_DOWNLOAD`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/SpeedLimiter.cs`):**
```csharp
lock (_lock)
{
    if (_bytesPerSecond <= 0) return;

    long now = Stopwatch.GetTimestamp();
    long maxBurstTicks = (long)(Stopwatch.Frequency * 0.5);     // Cho phép burst ngắn tối đa 500 ms
    if (_nextAvailableTicks < now - maxBurstTicks)
        _nextAvailableTicks = now;

    long costTicks = (long)((double)bytes / _bytesPerSecond * Stopwatch.Frequency);
    long scheduledTicks = _nextAvailableTicks;
    _nextAvailableTicks = Math.Max(now, scheduledTicks) + costTicks; // Xếp lịch nối tiếp cho MỌI luồng

    long diffTicks = scheduledTicks - now;
    if (diffTicks > 0)
        delayMs = (int)Math.Ceiling((double)diffTicks / Stopwatch.Frequency * 1000.0);
}
if (delayMs > 0)
    await Task.Delay(delayMs, ct).ConfigureAwait(false);        // Không giữ lock khi ngủ!
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Hàng đợi FIFO `MaxConcurrentDownloads = 2`):**
  - *Bước thao tác:* Vào **Cài đặt** đặt **Số tác vụ tải đồng thời tối đa = 2**. Thêm liên tiếp 5 tác vụ tải.
  - *Bằng chứng:* Đúng 2 tác vụ đầu ở trạng thái **Đang tải**, 3 tác vụ sau ở trạng thái **Chờ tải (Trong hàng đợi)**; khi tác vụ #1 xong hoặc bị Hủy, tác vụ #3 (đứng đầu hàng) tự chạy ngay.
- **Test Case 2 (Happy Path — Giới hạn băng thông toàn cục):**
  - *Bước thao tác:* Bấm nút tốc độ trên Header (hoặc Cài đặt) đặt **`2048 KB/s` (`2 MiB/s`)**. Tải đồng thời 2 tác vụ (mỗi tác vụ 4 luồng).
  - *Bằng chứng:* **Tổng** tốc độ của cả 2 tác vụ (xem trên tab **Giám sát tốc độ**) ổn định quanh mức **~2 MB/s**, không bị nhân đôi thành 4 MB/s hay nhân 8 thành 16 MB/s.
- **Test Case 3 (Edge Case — Nút `ForceStart` & Đổi giới hạn động):**
  - *Bước thao tác:* Khi tác vụ #5 đang `queued`, bấm biểu tượng **tia chớp** (Force Start) trên thẻ đó. Sau đó đổi `MaxConcurrentDownloads` từ `2` lên `4` rồi hạ về `1`.
  - *Bằng chứng:* Tác vụ #5 lập tức chen ngang tải ngay; khi hạ giới hạn về `1`, các tác vụ đang tải **không bị ngắt ngang**, chỉ chặn các tác vụ mới trong hàng đợi.

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, để tránh quá tải socket khi người dùng thêm hàng chục link, `DownloadManager` đặt một `_pendingQueue` trước cả bước `RemoteProbe`. Với giới hạn mặc định 2 tác vụ đồng thời, tác vụ thứ 3 trở đi chỉ xếp hàng chờ theo đúng thứ tự FIFO mà chưa mở kết nối mạng; nếu cần ưu tiên, người dùng bấm nút tia chớp `ForceStart`. Về giới hạn băng thông, tất cả luồng của mọi tác vụ đều dùng chung duy nhất một đối tượng `SpeedLimiter` chạy theo thuật toán Virtual Clock dùng `Stopwatch.GetTimestamp()`. Thầy có thể thấy khi em giới hạn 2 MB/s và tải 2 tệp song song, tổng đường biểu đồ Chart.js vẫn bám sát đúng ngưỡng 2 MB/s."*
- **Mẹo chống lỗi khi demo:** Nhớ đặt lại giới hạn tốc độ về **`0` (Không giới hạn)** ngay sau khi demo xong chức năng 6, kẻo sang demo chức năng khác tải chậm bất ngờ!

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao `SpeedLimiter` lại gọi `await Task.Delay(delayMs, ct)` ở ngoài khối `lock (_lock)`?**  
   - *Trả lời:* Nếu giữ `lock` khi `await`, C# không cho phép và nếu dùng `Thread.Sleep` trong lock sẽ khóa cứng toàn bộ các luồng tải khác. Ta chỉ khóa cực ngắn để "đặt chỗ" trên đồng hồ ảo `_nextAvailableTicks`, rồi ra ngoài lock mới `await Task.Delay` bất đồng bộ.  
   - *Dẫn chứng:* `SpeedLimiter.cs` (`WaitAsync`).
2. **Tại sao ở mức giới hạn cao (`10 MiB/s`) với chỉ `1 luồng đơn`, tốc độ thực đo lại thấp hơn 10 MiB/s (khoảng 7,6 MiB/s)?**  
   - *Trả lời:* Vì bộ đệm đọc là `80 KiB` (ở `10 MiB/s` mỗi buffer tương ứng ~`7,8 ms`), nhỏ hơn chu kỳ nhịp bộ định thời hệ thống Windows mặc định (~`15,6 ms`) mà `Task.Delay` dựa vào. Khi chỉ có 1 luồng, mỗi lần ngủ bị làm tròn lên 1 tick nên trần thực tế giảm còn ~`7,6 MiB/s`; với 4–16 luồng chạy xen kẽ, tổng tốc độ đạt sát `9,65–10,00 MiB/s`.  
   - *Dẫn chứng:* `SpeedLimiter.cs` (`delayMs = Math.Ceiling(...)`) và `DownloadJob.cs` (`BufferSize = 81920`).
3. **Đưa tác vụ vào `_pendingQueue` thay vì tạo sẵn `DownloadJob` ngay có lợi ích gì?**  
   - *Trả lời:* Tránh gửi đồng loạt hàng chục/trăm request `HEAD`/`GET` thăm dò khi người dùng thêm lô lớn (Batch Download), giảm áp lực socket và tránh bị máy chủ đích giới hạn tần suất (HTTP 429).  
   - *Dẫn chứng:* `DownloadManager.cs` (`StartAsync`, `PendingDownloadItem`).

---

## CHỨC NĂNG 7: Cấu hình Proxy (System / HTTP / HTTPS `CONNECT`) & Chuyển hướng an toàn `SafeRedirectHandler`

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Nhiều mạng trường học/công ty bắt buộc đi qua máy chủ trung gian (Proxy), đôi khi yêu cầu đăng nhập (`HTTP 407`). Đồng thời, khi tải link rút gọn hay CDN chuyển hướng (`301/302/...`) sang tên miền khác, nếu `HttpClient` tự động mang theo `Cookie`/`Authorization`/`Referer` sang máy chủ lạ sẽ gây rò rỉ thông tin nhạy cảm.
- **Ví dụ đời thực:**
  - **HTTP Proxy:** Giống **bảo vệ đi mua hàng hộ** — bạn đọc địa chỉ đầy đủ (`GET http://dich.com/file`), bảo vệ tự đi lấy về.
  - **HTTPS qua `CONNECT`:** Bạn muốn gửi thư niêm phong kín (TLS), nên bảo vệ chỉ **mở sẵn một đường ống riêng (`CONNECT dich.com:443`)** nối thẳng hai đầu mà không đọc được bên trong.
  - **`SafeRedirectHandler`:** Giống **lễ tân kiểm tra lại giấy tờ khi bạn bị chuyển sang văn phòng khác**: nếu chuyển sang tòa nhà khác (khác origin) thì **thu lại thẻ ra vào (`Cookie`/`Authorization`)** trước khi bạn đi.
- **Phạm vi trung thực:** Ứng dụng hỗ trợ **System Proxy**, **HTTP Proxy** (kèm Basic Auth `407`) và **HTTPS `CONNECT`**. **Không hỗ trợ SOCKS5** trên nền tảng .NET Framework 4.8 (vì `System.Net.WebProxy` / `ServicePointManager` không hỗ trợ lược đồ `socks5://`).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng mở **Cài đặt → Proxy**, chọn chế độ (`Direct` / `System Proxy` / `Manual HTTP Proxy` kèm tùy chọn xác thực `Username`/`Password`).
2. Giao diện (`index.html`, `script.js`) chỉ hiển thị `HTTP / HTTPS (CONNECT)` (đã gỡ `<option value="socks5">`). Nếu người dùng từng có cấu hình `socks5` cũ trong `settings.json`, UI tự chuyển về `http` và hiện thông báo cảnh báo.
3. Khi bấm **Kiểm tra Proxy**, JS gửi `TEST_PROXY` → `MessageHandler.HandleTestProxyAsync()` → `ProxyTester.TestConnectionAsync()` gọi `DownloadManager.ValidateProxySettings()` trước khi gửi `HEAD` (tự fallback sang HTTP nếu proxy công cộng không hỗ trợ TLS/CONNECT).
4. Khi bấm **Lưu cài đặt**, `MessageHandler.HandleSaveSettings()` cũng kiểm tra `ValidateProxySettings()`; nếu hợp lệ thì gọi `_manager.ApplySettings(settings)` → `UpdateProxy()` tạo lại `HttpClient` mới với `AllowAutoRedirect = false`, `UseCookies = false`, `AutomaticDecompression = None`, và bọc trong `new SafeRedirectHandler(handler, 8)`.
5. Trong quá trình tải, mỗi khi máy chủ trả `301/302/303/307/308`: `SafeRedirectHandler.SendAsync()` kiểm tra trần `8` lần redirect, chỉ cho phép lược đồ `http`/`https`, **xóa `Cookie`, `Authorization`, `Proxy-Authorization` khi khác origin** (`scheme`/`host`/`port`), và **xóa `Referer` khi hạ cấp `HTTPS → HTTP`**.

```mermaid
flowchart TD
    A["Cấu hình Proxy trên UI (SAVE_SETTINGS / TEST_PROXY)"] --> B{"DownloadManager.ValidateProxySettings()"}
    B -->|"Type == socks5"| C["Từ chối rõ ràng (SOCKS5 chưa hỗ trợ trên .NET 4.8)"]
    B -->|"Hợp lệ (Direct / System / HTTP)"| D["CreateHttpClient(): AllowAutoRedirect=false, UseCookies=false"]
    D --> E["Bọc HttpClientHandler trong SafeRedirectHandler(maxRedirects = 8)"]
    E --> F["Gửi request HTTP/HTTPS"]
    F --> G{"Phản hồi 301/302/303/307/308?"}
    G -->|"Không"| H["Trả response cho RemoteProbe / DownloadJob"]
    G -->|"Có"| I{"redirectCount < 8 và scheme là http/https?"}
    I -->|"Không"| J["Ném DownloadException (Chặn redirect nguy hiểm)"]
    I -->|"Có"| K{"sameOrigin (scheme, host, port)?"}
    K -->|"Khác origin"| L["Cắt bỏ Cookie, Authorization, Proxy-Authorization"]
    K -->|"Cùng origin"| M["Giữ header cần thiết"]
    L --> N{"Hạ cấp HTTPS -> HTTP?"}
    M --> N
    N -->|"Có"| O["Cắt bỏ thêm Referer"]
    N -->|"Không"| F
    O --> F
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/DownloadManager.cs` — `SafeRedirectHandler` (`SendAsync`, `IsRedirectStatus`), `ValidateProxySettings`, `CreateHttpClient`, `UpdateProxy`
- `WindowsFormsApp/Download/AppSettings.cs` — `ProxySettings`, `ProxyTester.TestConnectionAsync`
- `WindowsFormsApp/IPC/MessageHandler.cs` — `HandleSaveSettings`, `HandleTestProxyAsync`
- `WindowsFormsApp/public/html/index.html` & `WindowsFormsApp/public/js/script.js` — gỡ SOCKS5, hiển thị chú thích phạm vi

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/DownloadManager.cs`):**
```csharp
public static bool ValidateProxySettings(ProxySettings proxy, out string errorMessage)
{
    errorMessage = null;
    if (proxy == null || !proxy.Enabled) return true;
    if (string.Equals(proxy.Mode, "direct", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(proxy.Mode, "system", StringComparison.OrdinalIgnoreCase))
        return true;

    if (string.Equals(proxy.Type, "socks5", StringComparison.OrdinalIgnoreCase))
    {
        errorMessage = "Giao thức SOCKS5 chưa được hỗ trợ trên nền tảng .NET Framework 4.8. Vui lòng sử dụng HTTP Proxy (hỗ trợ cả HTTPS qua CONNECT) hoặc Proxy hệ thống Windows.";
        return false;
    }
    return true;
}
```
```csharp
// Trong SafeRedirectHandler.SendAsync():
bool sameOrigin = string.Equals(currentUri.Scheme, nextUri.Scheme, StringComparison.OrdinalIgnoreCase)
    && string.Equals(currentUri.Host, nextUri.Host, StringComparison.OrdinalIgnoreCase)
    && currentUri.Port == nextUri.Port;

bool isHttpsToHttpDowngrade = string.Equals(currentUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
    && string.Equals(nextUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase);

if (!sameOrigin && (string.Equals(key, "Cookie", StringComparison.OrdinalIgnoreCase)
    || string.Equals(key, "Authorization", StringComparison.OrdinalIgnoreCase)
    || string.Equals(key, "Proxy-Authorization", StringComparison.OrdinalIgnoreCase)))
    continue;

if (isHttpsToHttpDowngrade && string.Equals(key, "Referer", StringComparison.OrdinalIgnoreCase))
    continue;
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Kiểm tra kết nối System Proxy / HTTP Proxy):**
  - *Bước thao tác:* Mở **Cài đặt → Proxy** → chọn **System Proxy** → bấm **Kiểm tra kết nối**.
  - *Bằng chứng:* Hiển thị thông báo thành công kèm độ trễ phản hồi tính bằng `ms` (`"Kết nối Proxy thành công! Độ trễ phản hồi: ... ms."`).
- **Test Case 2 (Edge Case — Proxy cổng đóng / sai địa chỉ):**
  - *Bước thao tác:* Bật **Manual HTTP Proxy**, nhập `127.0.0.1`, cổng `59472` (không có server nào nghe) → bấm **Kiểm tra** hoặc thử tải 1 link.
  - *Bằng chứng:* App báo lỗi rõ ràng `"Không thể kết nối qua Proxy..."` / `"Lỗi kết nối máy chủ Proxy (127.0.0.1:59472)..."`, không bị treo hay crash.
- **Test Case 3 (Edge Case — Nạp cấu hình `socks5` cũ trong `settings.json`):**
  - *Bước thao tác:* Tắt app → mở `WindowsFormsApp\bin\Debug\settings.json` sửa `"Type": "socks5"`, `"Enabled": true`, `"Mode": "manual"` → mở lại app → mở **Cài đặt → Proxy**.
  - *Bằng chứng:* Giao diện tự cảnh báo không hỗ trợ SOCKS5 và tự chuyển về HTTP; nếu gọi `ValidateProxySettings()` ở backend cũng trả `false` kèm thông báo hướng dẫn tiếng Việt.

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, ứng dụng hỗ trợ Proxy hệ thống Windows và HTTP Proxy (bao gồm xác thực Basic Auth `407` và đường hầm TLS `CONNECT` cho HTTPS). Về mặt phạm vi, trên .NET Framework 4.8 lớp `WebProxy` không hỗ trợ lược đồ `socks5://`, nên nhóm em chủ động gỡ SOCKS5 khỏi giao diện và chặn tường minh ở `DownloadManager.ValidateProxySettings()`. Điểm quan trọng về bảo mật là em tắt `AllowAutoRedirect` và `UseCookies` dùng chung, thay bằng `SafeRedirectHandler` tự xử lý redirect: nếu bị chuyển hướng sang origin khác thì cắt sạch `Cookie`, `Authorization`, `Proxy-Authorization`, và nếu hạ cấp `HTTPS → HTTP` thì cắt thêm `Referer`."*
- **Mẹo chống lỗi khi demo:** Nhớ tắt Manual Proxy (đưa về `direct` hoặc `system`) sau khi demo xong cổng `59472`, tránh ảnh hưởng các phần demo sau!

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao phải tắt `AllowAutoRedirect` và `UseCookies` trong `HttpClientHandler`?**  
   - *Trả lời:* Để không dùng chung kho Cookie giữa các tác vụ tải khác nhau và để tự kiểm soát từng bước chuyển hướng qua `SafeRedirectHandler`, ngăn chuyển tiếp header xác thực sang tên miền thứ ba hoặc chuyển hướng sang lược đồ nguy hiểm (`file://`, `javascript:`).  
   - *Dẫn chứng:* `DownloadManager.cs` (`CreateHttpClient`, `SafeRedirectHandler.SendAsync`).
2. **Tại sao ứng dụng không hỗ trợ SOCKS5 Proxy?**  
   - *Trả lời:* Trên nền tảng `.NET Framework 4.8`, `ServicePointManager` và `System.Net.WebProxy` chỉ hỗ trợ `http://` và `https://`, ném lỗi khi truyền URI `socks5://`. Muốn hỗ trợ SOCKS5 cần chuyển sang `.NET 6+` (`SocketsHttpHandler`) hoặc viết lớp tunnel SOCKS5 riêng theo RFC 1928.  
   - *Dẫn chứng:* `DownloadManager.cs` (`ValidateProxySettings`).

---

## CHỨC NĂNG 8: Tải tệp qua giao thức FTP đơn luồng Passive Mode + Resume `REST` + Fallback 502/504/550

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Bên cạnh HTTP/HTTPS, nhiều kho lưu trữ nội bộ/tài liệu cũ vẫn chia sẻ tệp qua giao thức **`ftp://`**. Ứng dụng cần tải được FTP qua tường lửa gia đình (NAT), tạm dừng/tiếp tục được khi server hỗ trợ `REST`, và **không bị kẹt chết** nếu server FTP cũ không hỗ trợ `REST`.
- **Ví dụ đời thực:** Giao thức FTP Passive Mode (`PASV`) giống việc **bạn (client) chủ động gọi cả số tổng đài điều khiển lẫn số nhận hàng dữ liệu** (thay vì bắt kho hàng gọi ngược vào máy bạn và bị tường lửa chặn). Còn lệnh **`REST <offset>`** giống việc dặn nhân viên kho *"bỏ qua 65.536 byte đầu vì tôi đã nhận rồi, gửi tiếp từ chỗ đó"*; nếu kho lắc đầu không hiểu (`502`/`504`/`550`), ta đành nói *"vậy gửi lại trọn tệp từ đầu giúp tôi"*.
- **Phạm vi trung thực:** `FtpJob` luôn chạy **đơn luồng** (`Threads = 1`), **chưa hỗ trợ FTP đa luồng** và **chưa áp cấu hình Proxy** vào `FtpWebRequest`.

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Khi `DownloadManager.StartAsync()` nhận URL có `uri.Scheme == Uri.UriSchemeFtp`, nó rẽ nhánh gọi `StartFtpAsync()`.
2. `FtpProbe.InspectAsync()` tạo `FtpWebRequest` với `UsePassive = true`, `UseBinary = true`, gửi lệnh `SIZE` (`WebRequestMethods.Ftp.GetFileSize`) để lấy `ContentLength` (nếu server không hỗ trợ thì tiếp tục với `size = -1`).
3. `DownloadManager.StartFtpAsync()` kiểm tra nếu đã có tệp + `.dlmeta` khớp `Url` và `TotalBytes` thì lấy `resumeOffset = meta.Segments[0].Downloaded`; nếu tải mới thì gọi `CheckDiskSpace()`.
4. `FtpJob.DownloadOnceAsync()` gán `req.ContentOffset = offset` (khi `offset > 0`, .NET tự gửi `REST <offset>` trước `RETR`). Dùng `Task.Factory.FromAsync(req.BeginGetResponse, req.EndGetResponse, null)` để bắt **trực tiếp `WebException`** (không bị bọc trong `AggregateException`).
5. **Nhánh fallback tự động:** Nếu `offset > 0` và `IsRestUnsupported(wex)` phát hiện mã `502` (`CommandNotImplemented`), `504`, `550` (`ActionNotTakenFileUnavailable`) hoặc thông điệp chứa `"REST"` → đặt `RestFallbackTriggered = true`, reset `_downloaded = 0`, xóa `.dlmeta`, rồi **gọi lại `DownloadOnceAsync(ct, allowRestFallback: false)` tải lại từ byte `0`**.
6. Khi tải xong: tính `ChecksumHelper.ComputeSha256()`, xóa `.dlmeta`, rồi gọi `AntivirusScanner.ScanFileAsync()`.

```mermaid
flowchart TD
    A["URL bắt đầu bằng ftp://"] --> B["DownloadManager.StartFtpAsync()"]
    B --> C["FtpProbe.InspectAsync(): PASV + GetFileSize (SIZE)"]
    C --> D["Tạo FtpJob (đơn luồng, resumeOffset từ .dlmeta nếu có)"]
    D --> E["DownloadOnceAsync(offset): FtpWebRequest + ContentOffset = offset"]
    E -->|"Thành công"| F["PumpAsync (buffer 80 KB + SpeedLimiter) -> FileStream bufferSize=1"]
    E -->|"WebException 502 / 504 / 550 (REST lỗi) và offset > 0"| G["RestFallbackTriggered = true, _downloaded = 0, xóa .dlmeta"]
    G --> H["Tải lại từ offset = 0 (allowRestFallback = false)"]
    H --> F
    F --> I["Hoàn tất -> SHA-256 -> Xóa .dlmeta -> Quét Defender"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/FtpProbe.cs` — `InspectAsync`, `Inspect`
- `WindowsFormsApp/Download/FtpJob.cs` — `Start`, `Pause`, `CancelAsync`, `DownloadWithRetryAsync`, `DownloadOnceAsync`, `IsRestUnsupported`, `SaveFtpResumeMeta`, `RestFallbackTriggered`
- `WindowsFormsApp/Download/DownloadManager.cs` — `StartFtpAsync`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/FtpJob.cs`):**
```csharp
catch (WebException wex) when (offset > 0 && allowRestFallback && IsRestUnsupported(wex))
{
    needRestartFromZero = true;
}
finally { resp?.Close(); }

if (needRestartFromZero)
{
    RestFallbackTriggered = true;
    Interlocked.Exchange(ref _downloaded, 0);
    lock (_metaLock) { MetaStore.Delete(TargetPath); }
    await DownloadOnceAsync(ct, allowRestFallback: false).ConfigureAwait(false);
}
```
```csharp
private static bool IsRestUnsupported(WebException wex)
{
    if (wex.Response is FtpWebResponse ftpResp)
    {
        var code = ftpResp.StatusCode;
        if (code == FtpStatusCode.CommandNotImplemented || (int)code == 504 ||
            code == FtpStatusCode.ActionNotTakenFileUnavailable)
            return true;
        // ... kiểm tra thêm chuỗi mô tả 502 / 504 / REST
    }
    // ...
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Tải FTP Passive Mode đơn luồng):**
  - *Chuẩn bị:* Dùng máy chủ FTP công khai cho phép ẩn danh (hoặc dựng mini FTP server nội bộ bằng Python `pyftpdlib` trên `127.0.0.1:2121`).
  - *Bước thao tác:* Dán `ftp://127.0.0.1:2121/sample.bin` → bấm **Tải về**.
  - *Bằng chứng:* Trạng thái tải chạy **1 luồng**, tải xong tính SHA-256 và quét Windows Defender bình thường (`Snapshot().Threads == 1`).
- **Test Case 2 (Edge Case — Pause & Resume FTP bằng `REST`):**
  - *Bước thao tác:* Tải tệp vài chục MB qua FTP → nhấn **Pause** giữa chừng (sinh tệp `.dlmeta` lưu 1 segment giả) → nhấn **Resume**.
  - *Bằng chứng:* Trên log server FTP hiện lệnh `REST <offset>` đúng vị trí tạm dừng, tải tiếp đến xong, tệp khớp SHA-256.
- **Test Case 3 (Edge Case — Server FTP từ chối `REST` bằng mã `502`):**
  - *Bước thao tác:* Cấu hình FTP server test trả `502 Command not implemented` cho lệnh `REST` khi Resume.
  - *Bằng chứng:* `FtpJob` không kẹt retry 5 lần; lập tức đặt `RestFallbackTriggered = true`, xóa `.dlmeta`, tải lại từ `offset = 0` và hoàn thành đúng SHA-256.

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, với giao thức FTP, `DownloadManager` rẽ sang `FtpProbe` và `FtpJob` dùng `FtpWebRequest` ở chế độ Passive Mode để xuyên qua NAT. Em xin nói rõ phạm vi: FTP trong đồ án chạy **đơn luồng** (chưa chia nhiều kết nối và chưa gắn Proxy vào `FtpWebRequest`), vẫn dùng chung `SpeedLimiter` toàn cục và hỗ trợ Resume qua lệnh `REST`. Nếu gặp máy chủ FTP cũ trả mã `502`, `504` hoặc `550` không hiểu lệnh `REST`, nhánh `IsRestUnsupported()` sẽ tự động xóa metadata cũ và fallback tải lại từ byte 0."*

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao phải sửa từ `.ContinueWith(t => t.Result)` sang `await Task.Factory.FromAsync(...)` trong `FtpJob.cs`?**  
   - *Trả lời:* Khi dùng `.ContinueWith(t => t.Result)`, mọi `WebException` bị bọc bên trong `AggregateException`, làm khối `catch (WebException wex)` không bắt được nên fallback `REST 502` không kích hoạt. `await Task.Factory.FromAsync(...)` giải bọc ngoại lệ chuẩn xác để bắt thẳng `WebException`.  
   - *Dẫn chứng:* `FtpJob.cs` (`DownloadOnceAsync`).
2. **Tại sao không tải FTP đa luồng giống HTTP?**  
   - *Trả lời:* Giao thức FTP truyền thống (`FtpWebRequest`) không có cơ chế `Range: bytes=start-end` chuẩn hóa không trạng thái như HTTP/1.1, mỗi kênh dữ liệu cần một phiên `PASV`/`PORT` riêng và nhiều máy chủ FTP giới hạn kết nối/user. Do đó đồ án giới hạn FTP ở mức đơn luồng Passive Mode kèm Resume `REST`.  
   - *Dẫn chứng:* `FtpJob.cs` (`Snapshot`: `Threads = 1, SupportsRanges = false`).

---

## CHỨC NĂNG 9: Bắt liên kết tự động từ Chrome/Edge qua IPC `127.0.0.1:8989` & Bảo mật kênh IPC

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Trình duyệt Chrome/Edge chạy trong môi trường cách ly (**Sandbox**), nên tiện ích mở rộng không thể chạm thẳng vào RAM ứng dụng Desktop. Ngược lại, nếu mở một cổng HTTP nội bộ không có khóa bảo vệ, bất kỳ trang web xấu nào cũng có thể gửi lệnh giả (CSRF/SSRF) vào máy bạn!
- **Ví dụ đời thực:** Hãy hình dung `BrowserExtension` là **anh bảo vệ gác ngoài cổng trình duyệt**. Khi bạn bấm tải một file `.zip`, Chrome tìm xong link cuối cùng (sau mọi redirect), anh bảo vệ liền **chặn đơn lại, gọi `GET /ping` xem "bưu cục" DUT App có mở cửa không**:
  - **Nếu App đang mở:** hủy lượt tải mặc định của Chrome, gửi bưu kiện JSON kèm **thẻ từ bí mật `X-DUT-Token`** tới `http://127.0.0.1:8989/capture`.
  - **Nếu App đang tắt:** không hủy lượt tải, **trả lại ngay cho Chrome tự tải bình thường** để không làm phiền bạn.
- **Nguyên tắc đặc quyền tối thiểu (Manifest V3):** Trong `BrowserExtension/manifest.json`, Extension chỉ xin đúng **4 quyền**: `downloads`, `storage`, `contextMenus`, `notifications` và `host_permissions` chỉ là `http://127.0.0.1:8989/*`, `http://localhost:8989/*`. **Không xin `cookies`, không dùng `<all_urls>`, không thu thập Cookie.**

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng bấm tải file trên Chrome/Edge → Chrome kích hoạt sự kiện **`chrome.downloads.onDeterminingFilename`** (thời điểm đã theo hết redirect và có `finalUrl`, tên file, MIME, dung lượng).
2. `handleDownloadCapture()` (`background.js`) bỏ qua URL nội bộ (`blob:`, `data:`, `chrome://`, `edge://`, `about:`), đối chiếu đuôi tệp hoặc MIME với danh sách trong `chrome.storage.sync`.
3. Gọi **`pingServer()`** (`GET /ping`, timeout **600 ms**, cache 1,5 giây, kèm `X-DUT-Token`).
   - **Nếu App đang đóng:** gọi `suggest({ filename: item.filename })` để trình duyệt tự tải bình thường!
   - **Nếu App đang mở:** gọi `chrome.downloads.cancel(item.id)`, `suggest()`, `chrome.downloads.erase()`, rồi `POST /capture` gửi JSON (`url`, `fileName`, `referrer`, `totalBytes`, `mime`, `autoStart`, `userAgent`) kèm header `X-DUT-Token`.
4. `BrowserExtensionServer.ProcessRequestAsync()` kiểm tra tuần tự 4 lớp bảo mật: (1) **`IsOriginAllowed(origin)`** parse URI chặt chẽ + đối chiếu `AllowedExtensionIds`, (2) **`IsAuthorized(req)`** so sánh `X-DUT-Token` bằng **`FixedTimeEquals`**, (3) **`MaxPayloadBytes = 64 KiB`** (vượt → `413`), (4) kiểm tra URL hợp lệ (`http`/`https`/`ftp`, dài `<= 8,192`, không `\r\n\0`, sai → `400`).
5. Hợp lệ → phát sự kiện `LinkCaptured` → `Form1.OnBrowserLinkCaptured()` gọi **`BringToFrontAndRestore(maximize: true)`** (`SW_MAXIMIZE = 3`, đưa cửa sổ phóng to lên tiền cảnh) và gửi `BROWSER_LINK_CAPTURED` sang `download.js`.
6. `download.js` (`handleBrowserLinkCaptured`) đóng các modal đang mở, chuyển về tab Trang chủ, tự điền `#url`, `#custom-file-name`, thư mục lưu mặc định, tạo hiệu ứng phát sáng `browser-captured-glow`, hiện Toast, và nếu bật `autoStart` trong popup Extension thì tự bấm tải sau `600 ms`.

```mermaid
sequenceDiagram
    participant U as Người dùng (Chrome/Edge)
    participant EX as Extension (background.js)
    participant IPC as BrowserExtensionServer (8989)
    participant F1 as Form1 (Win32)
    participant UI as download.js (WebView2)

    U->>EX: Bấm tải file (.zip/.mp4/.exe...) -> onDeterminingFilename
    EX->>IPC: GET /ping (timeout 600ms)
    alt Desktop App ĐANG TẮT
        IPC--xEX: Timeout / Connection Refused
        EX->>U: Không hủy! Gọi suggest() để Chrome tự tải bình thường
    else Desktop App ĐANG MỞ
        IPC-->>EX: 200 OK {"status":"ok"}
        EX->>U: chrome.downloads.cancel() + erase()
        EX->>IPC: POST /capture (X-DUT-Token, JSON <= 64 KB)
        IPC->>IPC: IsOriginAllowed -> FixedTimeEquals(Token) -> Check Size & URL
        IPC-->>EX: 200 OK {"success":true}
        IPC->>F1: LinkCaptured(dto)
        F1->>F1: ShowWindow(SW_MAXIMIZE) + SetForegroundWindow()
        F1->>UI: PostWebMessageAsString (BROWSER_LINK_CAPTURED)
        UI->>UI: Đóng modal, điền URL & tên tệp, phát sáng form (tự tải nếu autoStart)
    end
```

#### C. Bản đồ File & Code cốt lõi
- `BrowserExtension/manifest.json` — khai báo 4 quyền tối thiểu & `host_permissions`
- `BrowserExtension/background.js` — `handleDownloadCapture`, `pingServer`, `sendToApp`, `contextMenus.onClicked`
- `BrowserExtension/popup.js` / `popup.html` — bật/tắt bắt link, `autoStart`, quản lý đuôi mở rộng, nút kiểm tra kết nối
- `WindowsFormsApp/IPC/BrowserExtensionServer.cs` — `ProcessRequestAsync`, `IsOriginAllowed`, `IsAuthorized`, `FixedTimeEquals`, `SharedAuthToken`, `MaxPayloadBytes`
- `WindowsFormsApp/IPC/CapturedLinkDto.cs` & `WindowsFormsApp/Form1.cs` (`OnBrowserLinkCaptured`, `BringToFrontAndRestore`)
- `WindowsFormsApp/public/js/download.js` (`handleBrowserLinkCaptured`)

**Trích đoạn code cốt lõi (`WindowsFormsApp/IPC/BrowserExtensionServer.cs`):**
```csharp
public bool IsOriginAllowed(string origin)
{
    if (string.IsNullOrWhiteSpace(origin)) return false;
    if (!Uri.TryCreate(origin.Trim(), UriKind.Absolute, out Uri uri)) return false;
    if (!string.IsNullOrEmpty(uri.UserInfo)) return false; // Chặn bypass http://localhost@evil.com

    string scheme = uri.Scheme.ToLowerInvariant();
    if (scheme == "http" || scheme == "https")
        return string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase);

    if (scheme == "chrome-extension" || scheme == "edge-extension" || scheme == "moz-extension")
    {
        // Chỉ chấp nhận ký tự [a-zA-Z0-9-] và đối chiếu AllowedExtensionIds nếu có cấu hình
        // ...
    }
    return false;
}

private static bool FixedTimeEquals(string a, string b)
{
    if (a == null || b == null) return false;
    byte[] ba = Encoding.UTF8.GetBytes(a), bb = Encoding.UTF8.GetBytes(b);
    int diff = ba.Length ^ bb.Length;
    for (int i = 0; i < Math.Min(ba.Length, bb.Length); i++) diff |= ba[i] ^ bb[i];
    return diff == 0;
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Tự động bắt link khi App đang mở):**
  - *Chuẩn bị:* Cài `BrowserExtension` trên Chrome/Edge; mở `WindowsFormsApp.exe` rồi thu nhỏ xuống Tray.
  - *Bước thao tác:* Dán URL `ChromeSetup.exe` (trong `docs/test-case.txt`) lên thanh địa chỉ trình duyệt và nhấn Enter.
  - *Bằng chứng:* Chrome hủy tải mặc định → cửa sổ **DUT Download Accelerator tự bật lên phóng to toàn màn hình (`SW_MAXIMIZE`)**, tự điền đúng URL & tên `ChromeSetup.exe`, viền form phát sáng!
- **Test Case 2 (Edge Case — App đang tắt khi trình duyệt tải file):**
  - *Bước thao tác:* Chuột phải Tray Icon chọn **Thoát ứng dụng** → bấm tải lại `ChromeSetup.exe` trên trình duyệt.
  - *Bằng chứng:* Sau tối đa 600 ms timeout `/ping`, **Chrome tự tải file bình thường**, không bị hủy mất link!
- **Test Case 3 (Bảo mật IPC — Gọi trái phép cổng `8989` bằng PowerShell):**
  - *Bước thao tác:* Chạy 4 lệnh `Invoke-WebRequest` bên dưới khi App đang mở.
  - *Bằng chứng:* Không token → **`401 Unauthorized`**; Origin giả mạo `http://localhost.evil.com` → **`403 Forbidden`**; URL `javascript:alert(1)` → **`400 Bad Request`**; Payload > 64 KB → **`413 Payload Too Large`**.

**Lệnh CLI kiểm chứng bảo mật IPC trực tiếp:**
```powershell
# 1. Không token -> mong đợi 401
try { Invoke-WebRequest -Method POST -Uri "http://127.0.0.1:8989/capture" -ContentType "application/json" -Body '{"url":"https://example.com/a.zip"}' } catch { $_.Exception.Response.StatusCode.value__ }

# 2. Giả mạo prefix Origin -> mong đợi 403
try { Invoke-WebRequest -Method POST -Uri "http://127.0.0.1:8989/capture" -Headers @{"Origin"="http://localhost.evil.com";"X-DUT-Token"="DUT-PBL4-IPC-9F8A7C3E2B1D"} -ContentType "application/json" -Body '{"url":"https://example.com/a.zip"}' } catch { $_.Exception.Response.StatusCode.value__ }

# 3. URL độc hại javascript: -> mong đợi 400
try { Invoke-WebRequest -Method POST -Uri "http://127.0.0.1:8989/capture" -Headers @{"X-DUT-Token"="DUT-PBL4-IPC-9F8A7C3E2B1D"} -ContentType "application/json" -Body '{"url":"javascript:alert(1)"}' } catch { $_.Exception.Response.StatusCode.value__ }

# 4. Payload 70 KB (> 64 KB) -> mong đợi 413
$big = '{"url":"https://example.com/a.zip","pad":"' + ('x' * 71680) + '"}'
try { Invoke-WebRequest -Method POST -Uri "http://127.0.0.1:8989/capture" -Headers @{"X-DUT-Token"="DUT-PBL4-IPC-9F8A7C3E2B1D"} -ContentType "application/json" -Body $big } catch { $_.Exception.Response.StatusCode.value__ }
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, đây là tiện ích Chrome/Edge Manifest V3. Em mở `manifest.json` để thầy xem: tiện ích tuân thủ đặc quyền tối thiểu, chỉ xin đúng 4 quyền `downloads`, `storage`, `contextMenus`, `notifications` — hoàn toàn không xin quyền `cookies` và không dùng `<all_urls>`. Khi em bấm tải file trên trình duyệt, `background.js` bắt sự kiện `onDeterminingFilename`, ping cổng `127.0.0.1:8989`; nếu app đang mở thì hủy lượt tải Chrome, gửi JSON kèm `X-DUT-Token` và `Form1` tự phóng to toàn màn hình (`SW_MAXIMIZE`). Nếu app đang tắt, Extension tự nhường lại cho trình duyệt tải bình thường. Em xin chạy nhanh 2 lệnh PowerShell để chứng minh request không token bị chặn `401` và Origin giả `localhost.evil.com` bị chặn `403`."*

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao kiểm tra CORS (`Origin`) là chưa đủ để bảo vệ cổng `127.0.0.1:8989`?**  
   - *Trả lời:* CORS chỉ được trình duyệt tuân thủ; bất kỳ tiến trình cục bộ nào (`curl`, Python, mã độc) đều giả mạo được header `Origin`. Do đó app kết hợp parse URI chặt (`IsOriginAllowed`), `AllowedExtensionIds`, header xác thực `X-DUT-Token` (so sánh `FixedTimeEquals`), trần `64 KiB` và lọc URL.  
   - *Dẫn chứng:* `BrowserExtensionServer.cs` (`ProcessRequestAsync`, `IsOriginAllowed`, `IsAuthorized`, `FixedTimeEquals`).
2. **Mô hình token tĩnh hiện tại có giới hạn gì? Tiến trình cùng/khác tài khoản Windows có đọc được không?**  
   - *Trả lời:* `SharedAuthToken` **không nằm trong `settings.json`**, nhưng được biên dịch cố định trong `BrowserExtensionServer.cs` và nằm dạng text trong `background.js`. Vì vậy nó chặn tốt website lạ (CSRF/SSRF) và tiến trình không biết token, nhưng **không chống được mã độc chạy dưới cùng tài khoản Windows** đọc thẳng tệp `background.js`. Hướng nâng cấp là dùng **Chrome Native Messaging + Windows Named Pipe có ACL theo SID người dùng** và xoay vòng token theo phiên.  
   - *Dẫn chứng:* `BrowserExtensionServer.cs` (`SharedAuthToken`), `BrowserExtension/background.js` (`IPC_AUTH_TOKEN`), `AppSettings.cs`.
3. **Tại sao lại chọn sự kiện `chrome.downloads.onDeterminingFilename` thay vì `onCreated`?**  
   - *Trả lời:* Tại `onCreated`, nhiều liên kết động (CDN, Google Drive, OneDrive) chưa hoàn tất chuyển hướng nên chưa có `finalUrl` hay tên tệp từ `Content-Disposition`. `onDeterminingFilename` là thời điểm Chrome đã giải quyết xong toàn bộ redirect và header.  
   - *Dẫn chứng:* `BrowserExtension/background.js` (`chrome.downloads.onDeterminingFilename.addListener`).

---

## CHỨC NĂNG 10: Tải hàng loạt theo mẫu URL (`[01-20]`, `[a-z]`, `.txt`/`.csv`)

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Khi cần tải cả bộ 20 tập tài liệu `bai_01.pdf` đến `bai_20.pdf` hoặc danh sách hàng chục link lưu trong `.txt`/`.csv`, người dùng không thể ngồi dán từng link một.
- **Ví dụ đời thực:** Giống **viết một công thức nhân bản hóa đơn** `vol_[1-2]/chuong_[01-03].pdf` — máy tự sinh ra đúng tích Descartes `2 × 3 = 6` đường link sạch sẽ và xếp gọn vào hàng đợi FIFO (kết hợp cơ chế `_pendingQueue` để không làm nghẽn mạng).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng nhập URL chứa quy luật trực tiếp ở ô chính (hoặc mở hộp thoại **Tải nhiều link (Batch)** → nhập danh sách / bấm **Nhập từ file** để gửi `IMPORT_BATCH_FILE`).
2. Với nút nhập file, `MessageHandler.HandleImportBatchFile()` mở `OpenFileDialog` (`*.txt;*.csv`), đọc nội dung và gọi `UrlPatternExpander.ExtractUrlsFromContent()` (bỏ dòng chú thích `#` và `//`, lọc trùng không phân biệt hoa thường, tự mở rộng cả các dòng chứa quy luật).
3. Khi bấm bắt đầu tải, JS gửi `START_BATCH_DOWNLOAD` (hoặc `START_DOWNLOAD` có mẫu) xuống `MessageHandler.HandleStartDownloadAsync()`.
4. `UrlPatternExpander.HasPattern()` kiểm tra regex có chứa `[số-số:bước]`, `[chữ-chữ:bước]` hoặc `[a,b,c]` (phân biệt an toàn với IPv6 `http://[::1]/`).
5. `UrlPatternExpander.Expand()` gọi đệ quy `ExpandRecursive()` để nhân tích Descartes giữa nhiều ngoặc vuông lồng nhau, giới hạn tối đa **`500` URL/mẫu** (`1,000` URL khi nạp từ file) để bảo vệ RAM và hàng đợi.
6. Mỗi URL sinh ra được tạo 1 `taskId` riêng (và mở rộng tên tùy chỉnh qua `ExpandCustomName()` nếu có), rồi đưa tuần tự vào `DownloadManager.StartAsync()` — đi qua `_pendingQueue` nên cực kỳ an toàn cho socket!

```mermaid
flowchart TD
    A["Người dùng nhập mẫu URL hoặc chọn file .txt/.csv"] --> B{"Nguồn nhập"}
    B -->|"File .txt/.csv"| C["IMPORT_BATCH_FILE -> ExtractUrlsFromContent (max 1000)"]
    B -->|"Form / Batch Modal"| D["START_DOWNLOAD / START_BATCH_DOWNLOAD"]
    C --> E["Hiển thị danh sách URL trên Batch Modal"]
    E --> D
    D --> F{"UrlPatternExpander.HasPattern(url)?"}
    F -->|"Có (loại trừ IPv6 ::)"| G["ExpandRecursive() tích Descartes (max 500/mẫu)"]
    F -->|"Không"| H["Giữ nguyên 1 URL"]
    G --> I["Mở rộng tên tùy chỉnh ExpandCustomName()"]
    H --> I
    I --> J["Đưa từng task vào DownloadManager.StartAsync() (_pendingQueue FIFO)"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/UrlPatternExpander.cs` — `HasPattern`, `Expand`, `ExpandRecursive`, `ExpandCustomName`, `ExtractUrlsFromContent`
- `WindowsFormsApp/IPC/MessageHandler.cs` — `HandleImportBatchFile`, `HandleStartBatchDownload`, `HandleStartDownloadAsync`
- `WindowsFormsApp/public/js/script.js` — `START_BATCH_DOWNLOAD`, badge `url-pattern-detector`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/UrlPatternExpander.cs`):**
```csharp
public static bool HasPattern(string input)
{
    if (string.IsNullOrWhiteSpace(input)) return false;
    foreach (Match m in BracketRegex.Matches(input))
    {
        string inner = m.Groups[1].Value.Trim();
        if (NumRangeRegex.IsMatch(inner)) return true;          // [01-20], [1-50:5], [20-01]
        if (LetterRangeRegex.IsMatch(inner)) return true;       // [a-z], [A-Z], [a-e:2]
        if (inner.Contains(",") && !inner.Contains("::")) return true; // [en,vi,fr] (tránh IPv6)
    }
    return false;
}
```
```csharp
// Đệ quy thay thế ngoặc vuông đầu tiên -> sinh tích Descartes cho nhiều mẫu lồng nhau:
string nextStr = current.Substring(0, match.Index) + rep + current.Substring(match.Index + match.Length);
var subResults = ExpandRecursive(nextStr, maxCount);
results.AddRange(subResults);
if (results.Count > maxCount) break;
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Dải số có đệm `0` & bước nhảy):**
  - *Đầu vào:* Mở **Tải nhiều link (Batch)** → gõ `https://example.com/file_[01-05].zip` (hoặc tích Descartes `https://example.com/vol_[1-2]/bai_[01-03].pdf`).
  - *Bằng chứng:* Badge nhận diện quy luật bật lên; khi bấm tải, đúng **`5` tác vụ** (hoặc `2 × 3 = 6`) được tạo riêng với tên `file_01.zip` → `file_05.zip` và xếp gọn vào hàng đợi FIFO (`_pendingQueue`).
- **Test Case 2 (Happy Path — Nạp danh sách từ `.txt` / `.csv`):**
  - *Chuẩn bị:* Tạo tệp `urls.txt` gồm 1 dòng chú thích `# danh sach demo`, 1 dòng chứa `ChromeSetup.exe` và 1 dòng `https://example.com/part_[a,b,c].zip`.
  - *Bước thao tác:* Trong Batch Modal bấm **Nhập từ file** → chọn `urls.txt`.
  - *Bằng chứng:* Dòng `#` bị bỏ qua, 1 dòng mẫu tự nở thành 3 URL (`part_a.zip`, `part_b.zip`, `part_c.zip`), tổng cộng **4 URL duy nhất**.
- **Test Case 3 (Edge Case — Không nhầm địa chỉ IPv6 và chặn vượt trần 500):**
  - *Bước thao tác:* Thử dán `http://[::1]/test.zip` (chỉ có 1 URL, không bị hiểu nhầm là pattern) và thử `https://example.com/f_[1-999].zip` (bị chặn bởi `maxCount = 500`).
  - *Bằng chứng:* Không treo bộ nhớ, không tạo quá giới hạn `500` URL/mẫu.

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, đây là chức năng tải hàng loạt theo quy luật `UrlPatternExpander`. Em hỗ trợ cả 3 cú pháp: dải số có đệm 0 kèm bước nhảy (`[01-20:2]`), dải chữ cái (`[a-z]`), danh sách phẩy (`[en,vi]`) và lồng nhiều mẫu tạo tích Descartes, đồng thời nạp được tệp `.txt`/`.csv`. Nhờ có `_pendingQueue` ở `DownloadManager`, dù sinh ra 50 hay 100 tác vụ thì ứng dụng cũng chỉ mở tối đa `MaxConcurrentDownloads` kết nối cùng lúc nên không bị nghẽn mạng. Em đặt trần an toàn `500` URL/mẫu và có lọc tránh nhầm ký tự `[::1]` của IPv6."*

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Làm sao tránh nhập URL chứa địa chỉ IPv6 `[::1]` bị hiểu nhầm là mẫu tải hàng loạt?**  
   - *Trả lời:* `HasPattern()` chỉ trả `true` khi nội dung trong `[...]` khớp regex dải số, dải 1 chữ cái hoặc chứa dấu phẩy `,` đồng thời **không chứa `::`**.  
   - *Dẫn chứng:* `UrlPatternExpander.cs` (`HasPattern`).
2. **Khi mẫu sinh ra 200 tác vụ cùng lúc, ứng dụng có gửi 200 request `HEAD` đồng thời làm sập mạng không?**  
   - *Trả lời:* Không. `DownloadManager.StartAsync()` đưa các tác vụ vượt `MaxConcurrentDownloads` vào `_pendingQueue` mà **chưa gọi `RemoteProbe.InspectAsync()`** cho tới khi có slot trống.  
   - *Dẫn chứng:* `DownloadManager.cs` (`StartAsync`, `PendingDownloadItem`).

---

## CHỨC NĂNG 11: Lập lịch tải tự động (`LastTriggeredKey`, `MissedSchedulePolicy`) & Quản lý nguồn điện Win32

#### A. Hiểu bản chất (Dành cho người mới)
- **Vấn đề giải quyết:** Người dùng thường muốn gom file lớn tải vào ban đêm rồi tự **Ngủ (Sleep)** hoặc **Tắt máy (Shutdown)** sau khi tải xong, đồng thời **ngăn Windows tự ngủ giữa chừng** khi máy đang tải dở.
- **Ví dụ đời thực:**
  - **`SetThreadExecutionState` (chống Sleep):** Giống đặt một tờ giấy trên bàn *"Đang có việc quan trọng, đừng tắt đèn!"* (`ES_CONTINUOUS | ES_SYSTEM_REQUIRED`). Xong việc thì cất tờ giấy đi (`ES_CONTINUOUS`) để Windows ngủ bình thường.
  - **`LastTriggeredKey` & `MissedSchedulePolicy`:** Giống **đánh dấu tích trên tờ lịch treo tường** (`2026-12-26_01:00`) để lỡ có đi ra ngoài quay lại trong đúng phút 01:00 cũng **không đánh thức lần hai**. Nếu bạn mở máy **trễ** giờ hẹn, có 2 lựa chọn: **`skip` (mặc định — bỏ qua lịch đã lỡ)** hoặc **`catchup` (chạy bù đúng 1 lần trong ngày)**.
- **Ranh giới bắt buộc nhớ:** `DownloadScheduler` dùng `System.Threading.Timer`, **chỉ hoạt động khi ứng dụng đang mở** — **không tự đánh thức máy tính từ chế độ Sleep**.

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. Người dùng vào **Cài đặt → Lập lịch**, bật hẹn giờ (`StartTime` `HH:mm`), chọn `MissedSchedulePolicy` (`skip`/`catchup`), chọn hành động sau khi tải xong (`none` / `sleep` / `shutdown`) → JS gửi `SAVE_SCHEDULE`.
2. `MessageHandler.HandleSaveSchedule()` cập nhật `settings.json` (nếu đổi `StartTime` thì reset `LastTriggeredKey = ""`, giữ nguyên nếu giờ không đổi) và gọi `_scheduler.UpdateSettings()`.
3. Mỗi `1 giây`, `DownloadScheduler.CheckNow()` đối chiếu `_clock()` với `StartTime`:
   - Kích hoạt nếu `(isExactMinute || (isPastToday && allowCatchUp)) && _lastTriggerKey != todayKey`.
   - **Ghi ngay `LastTriggeredKey` xuống `settings.json`** trước khi gọi `SchedulerTriggered` → `StartAllQueuedOrPausedDownloads()` để chống lặp nếu app restart ngay trong cùng phút!
4. Trong suốt lúc còn tác vụ tải (`active > 0`), `DownloadManager.CheckAndProcessQueue()` gọi `PowerManagementHelper.PreventSleep()` (`SetThreadExecutionState(ES_CONTINUOUS | ES_SYSTEM_REQUIRED)`). Khi hết sạch tác vụ tải và hàng đợi trống, gọi `AllowSleep()` (`ES_CONTINUOUS`) và phát sự kiện `AllDownloadsCompleted`.
5. Nếu `ActionOnComplete` là `sleep` hoặc `shutdown`, `DownloadScheduler.StartCountdown()` đếm ngược `60 giây` (nếu `shutdown`, gọi luôn `shutdown.exe /s /t 60`), gửi `POWER_ACTION_COUNTDOWN` mỗi giây lên modal đếm ngược trên UI. Người dùng có thể bấm **Hủy (`CANCEL_POWER_ACTION` → `shutdown.exe /a`)** hoặc **Thực hiện ngay (`EXECUTE_POWER_ACTION_NOW`)**.

```mermaid
stateDiagram-v2
    [*] --> Idle: Khởi động DownloadScheduler
    Idle --> Triggered: isExactMinute hoặc (isPastToday và catchup) và chưa khớp LastTriggeredKey
    Triggered --> Idle: Ghi bền vững LastTriggeredKey + StartAllQueuedOrPausedDownloads()
    Idle --> PreventingSleep: DownloadManager active > 0 (ES_SYSTEM_REQUIRED)
    PreventingSleep --> CountingDown: AllDownloadsCompleted và action != none (AllowSleep trước)
    CountingDown --> Idle: Người dùng bấm Hủy (shutdown /a)
    CountingDown --> ExecuteAction: Hết 60s hoặc bấm Thực hiện ngay
    ExecuteAction --> [*]: shutdown.exe /s /t 1 hoặc SleepSystem()
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/DownloadScheduler.cs` — `UpdateSettings`, `CheckNow`, `StartCountdown`, `CancelCountdown`, `ExecuteNow`, `OnCountdownStep`
- `WindowsFormsApp/Download/PowerManagementHelper.cs` — `SetThreadExecutionState`, `SetSuspendState`, `PreventSleep`, `AllowSleep`, `ScheduleShutdown`, `CancelShutdown`, `SleepSystem`
- `WindowsFormsApp/Download/AppSettings.cs` — `ScheduleSettings` (`LastTriggeredKey`, `MissedSchedulePolicy`)
- `WindowsFormsApp/IPC/MessageHandler.cs` — `HandleSaveSchedule`, `OnSchedulerTriggered`, `OnAllDownloadsCompleted`, `StartAllQueuedOrPausedDownloads`

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/DownloadScheduler.cs` & `PowerManagementHelper.cs`):**
```csharp
string todayKey = $"{now:yyyy-MM-dd}_{formattedHm}";
bool isExactMinute = (now.Hour == schedTs.Hours && now.Minute == schedTs.Minutes);
bool isPastToday = (now.TimeOfDay > schedTs && !isExactMinute);
bool allowCatchUp = string.Equals(cfg.MissedSchedulePolicy, "catchup", StringComparison.OrdinalIgnoreCase);

if ((isExactMinute || (isPastToday && allowCatchUp)) && _lastTriggerKey != todayKey)
{
    _lastTriggerKey = todayKey;
    cfg.LastTriggeredKey = todayKey;   // Lưu bền vững vào settings.json ngay trước khi gọi event
    shouldTrigger = true;
}
```
```csharp
// Trong PowerManagementHelper.cs:
SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS | EXECUTION_STATE.ES_SYSTEM_REQUIRED); // Chống Sleep
// ... khi tải xong:
SetThreadExecutionState(EXECUTION_STATE.ES_CONTINUOUS);                                       // Trả về bình thường
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Chống Sleep khi đang tải & Hẹn giờ đúng phút):**
  - *Bước thao tác:* (1) Bắt đầu tải URL Archive.org (`134 MB`), mở PowerShell Admin chạy `powercfg /requests`. (2) Vào **Cài đặt → Lập lịch**, đặt giờ hẹn là **`+1 phút`** so với đồng hồ máy, có 1 tác vụ đang `Paused` → Lưu → đợi đúng phút.
  - *Bằng chứng:* `powercfg /requests` hiển thị tiến trình `WindowsFormsApp.exe` dưới mục `SYSTEM`; khi đúng phút hẹn, tác vụ tự bắt đầu tải và trong `settings.json` xuất hiện `"LastTriggeredKey": "YYYY-MM-DD_HH:mm"`.
- **Test Case 2 (Edge Case — Restart app trong cùng phút hẹn):**
  - *Bước thao tác:* Ngay sau khi lịch vừa kích hoạt (vẫn còn trong phút đó), thoát app hẳn rồi mở lại.
  - *Bằng chứng:* Do đã đọc `LastTriggeredKey` từ `settings.json`, lịch **không bị kích hoạt lặp lần 2**.
- **Test Case 3 (An toàn — Đếm ngược Shutdown 60s & Hủy ngay):**
  - *Bước thao tác:* Chọn hành động sau khi xong là **Tắt máy (`shutdown`)** với 1 tệp nhỏ → tải xong hiện modal đếm ngược `60..59..` → bấm **HỦY TẮT MÁY NGAY (CANCEL)** (hoặc phím `Esc`).
  - *Bằng chứng:* `DownloadScheduler.CancelCountdown()` gọi `shutdown.exe /a` hủy ngay lệnh tắt máy của Windows và hiện thông báo đã hủy. *(Phòng hờ luôn nhớ lệnh `shutdown /a` trong PowerShell!)*

**Lệnh CLI kiểm chứng trực tiếp:**
```powershell
# Kiểm tra Windows đang chặn Sleep bởi app (cần Run as Administrator)
powercfg /requests

# Kiểm tra LastTriggeredKey đã lưu bền vững trong settings.json
Get-Content .\WindowsFormsApp\bin\Debug\settings.json

# Hủy khẩn cấp nếu lỡ kích hoạt đếm ngược shutdown khi luyện demo
shutdown /a
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, phần quản lý nguồn điện và lập lịch gồm hai cơ chế Win32 và điều phối chính. Khi còn tác vụ đang tải, `PowerManagementHelper.PreventSleep()` gọi `SetThreadExecutionState` với cờ `ES_CONTINUOUS | ES_SYSTEM_REQUIRED` để Windows không tự Sleep — thầy có thể xác nhận ngay bằng lệnh `powercfg /requests`. Với bộ lập lịch `DownloadScheduler`, em lưu bền vững `LastTriggeredKey` xuống `settings.json` ngay khi kích hoạt nên dù khởi động lại app trong cùng phút cũng không bị chạy trùng, đồng thời hỗ trợ rõ 2 chính sách quá hạn là `skip` (mặc định) và `catchup`. Em xin lưu ý phạm vi: bộ lập lịch chỉ chạy khi ứng dụng đang mở, chưa dùng `SetWaitableTimer` / Task Scheduler để tự đánh thức máy từ chế độ Sleep."*

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Nếu máy tính đang Sleep vào đúng giờ hẹn thì ứng dụng có tự bật máy lên tải không?**  
   - *Trả lời:* Không. `System.Threading.Timer` bị đóng băng cùng OS khi máy Sleep. Sau khi người dùng đánh thức máy lại, hành vi phụ thuộc `MissedSchedulePolicy`: **`skip`** (mặc định — bỏ qua lịch đã lỡ) hoặc **`catchup`** (chạy bù đúng 1 lần trong ngày). Muốn tự bật máy phải đăng ký Windows Task Scheduler với quyền wake timer hoặc Win32 `SetWaitableTimer`.  
   - *Dẫn chứng:* `DownloadScheduler.cs` (`CheckNow`).
2. **Làm sao tránh lỗi lịch chạy lặp hai lần khi người dùng tắt rồi mở lại app đúng trong phút hẹn?**  
   - *Trả lời:* Ngay khi khớp phút hẹn, `CheckNow()` gán `todayKey = yyyy-MM-dd_HH:mm` và gọi `PersistToSettingsManager(triggerKey)` ghi bền vững xuống `settings.json` trước khi chạy. Khi khởi động lại, constructor nạp lại `_lastTriggerKey` từ đĩa và chặn kích hoạt trùng; nếu người dùng chủ động đổi `StartTime` thì mới reset khóa này.  
   - *Dẫn chứng:* `DownloadScheduler.cs` (`DownloadScheduler`, `UpdateSettings`, `CheckNow`) và `MessageHandler.cs` (`HandleSaveSettings`, `HandleSaveSchedule`).

---

## CHỨC NĂNG 12: Kiểm tra mã băm SHA-256/MD5, Quét mã độc Windows Defender, Giám sát CPU/RAM, Theme & Đa ngôn ngữ

#### A. Hiểu bản chất (Dành cho người mới)
- **Kiểm tra mã băm (`ChecksumHelper`):** Giống **so dấu vân tay số** của tệp vừa tải với mã tham chiếu từ trang chủ phần mềm. Khớp SHA-256/MD5 chứng minh tệp khớp với mã băm tham chiếu (không khẳng định tuyệt đối an toàn khỏi mã độc nếu mã tham chiếu cũng từ nguồn bị giả mạo). Đọc theo luồng `1 MB` nên băm tệp 10 GB cũng không tràn RAM.
- **Quét mã độc Windows Defender (`AntivirusScanner`):** Tự động gọi công cụ dòng lệnh chính thức **`MpCmdRun.exe`** của Windows với cờ **`-DisableRemediation`** (để nó không âm thầm xóa tệp trước khi báo kết quả và in danh sách mối đe dọa thẳng ra stdout). Điểm tinh tế nhất là **`InterpretScanOutput()`** không tin mù quáng vào `ExitCode` (vì thực tế `MpCmdRun.exe` có **2 bẫy**: tệp bị khóa vẫn trả `ExitCode = 0` kèm `"was skipped."`, còn lỗi hệ thống vẫn trả `ExitCode = 2` kèm `"CmdTool: Failed with hr = 0x..."`). Nhãn sạch luôn ghi thận trọng: **"Không phát hiện mối đe dọa trong lần quét hiện tại"**.
- **Giám sát CPU/RAM (`chart-monitor.js`), Theme & `i18n.js`:** Cứ mỗi `500 ms`, C# đọc thời gian CPU thật của tiến trình (`Process.GetCurrentProcess().TotalProcessorTime`), `WorkingSet64` và tổng RAM vật lý qua Win32 `GlobalMemoryStatusEx` (**không dùng `PerformanceCounter`**) rồi đẩy xuống vẽ 3 biểu đồ Chart.js. Theme hỗ trợ Sáng/Tối/Hệ thống qua thuộc tính `data-theme`, còn đa ngôn ngữ VI/EN đồng bộ cả UI WebView2 lẫn menu chuột phải System Tray (`Form1.UpdateTrayLanguage`).

#### B. Luồng hoạt động nghiệp vụ (Step-by-step + Sơ đồ)
1. **Ngay khi `DownloadJob` (hoặc `FtpJob`) hoàn tất tải:** tính `ChecksumHelper.ComputeSha256(TargetPath)` trong `Task.Run()` → cập nhật trạng thái `Completed`, xóa `.dlmeta`, phát âm thanh **`SystemSounds.Asterisk`** (nếu bật `PlaySoundOnCompletion`) và hiện Windows Toast/BalloonTip (bấm vào mở tệp ngay).
2. **Tự động quét Defender:** Gọi `AntivirusScanner.ScanFileAsync(TargetPath)` → tìm `MpCmdRun.exe` (ưu tiên `C:\Program Files\Windows Defender\`, sau đó bản mới nhất trong `C:\ProgramData\Microsoft\Windows Defender\Platform`) → chạy ẩn `-Scan -ScanType 3 -File "..." -DisableRemediation` (timeout 60s) → `InterpretScanOutput()` trả 1 trong 4 trạng thái: **`safe`**, **`threat`**, **`error`**, **`not_available`** → cập nhật DB & gửi `VIRUS_SCAN_RESULT` (hoặc `DOWNLOAD_PROGRESS`) lên UI.
3. **Bảo vệ khi người dùng bấm "Mở file":** `MessageHandler.HandleOpenFile()` kiểm tra DB; nếu `VirusScanStatus == "threat"` thì bật hộp thoại cảnh báo đỏ bắt xác nhận Yes/No trước khi chạy `Process.Start()`.
4. **Kiểm tra Checksum thủ công:** Bấm nút **Mã băm** trên thẻ tệp → nhập mã kỳ vọng (tự nhận dạng 32 ký tự = MD5, 64 ký tự = SHA-256) → `VERIFY_HASH` → `HandleVerifyHashAsync()` → trả `HASH_RESULT`.
5. **Telemetry 500 ms:** `_metricsTimer` gọi `SendPerformanceMetrics()` mỗi `500 ms` → `chart-monitor.js` vẽ 3 biểu đồ (Speed, CPU %, RAM MB) với cửa sổ 30s / 60s / 2 phút.

```mermaid
flowchart TD
    A["Tải xong -> VerifyIntegrity() OK"] --> B["ChecksumHelper.ComputeSha256() (buffer 1 MB)"]
    B --> C["State = Completed, xóa .dlmeta, phát Asterisk, hiện BalloonTip"]
    C --> D["AntivirusScanner.ScanFileAsync(): MpCmdRun.exe -Scan -ScanType 3 -DisableRemediation"]
    D --> E["InterpretScanOutput(exitCode, stdout + stderr)"]
    E -->|"0x800106ba / 0x80070422 / disabled"| F["not_available (Defender không khả dụng)"]
    E -->|"CmdTool: Failed / was skipped / mã lạ"| G["error (Quét thất bại)"]
    E -->|"ExitCode 2 + LIST OF DETECTED THREATS"| H["threat (Cảnh báo đỏ + hỏi xác nhận khi mở file)"]
    E -->|"ExitCode 0/2 + found no threats"| I["safe (Không phát hiện mối đe dọa trong lần quét hiện tại)"]
```

#### C. Bản đồ File & Code cốt lõi
- `WindowsFormsApp/Download/ChecksumHelper.cs` — `ComputeSha256`, `ComputeMd5`, `Verify` (`BufferSize = 1 << 20`)
- `WindowsFormsApp/Download/AntivirusScanner.cs` — `GetDefenderPath`, `ScanFileAsync`, `InterpretScanOutput`
- `WindowsFormsApp/IPC/MessageHandler.cs` — `HandleVerifyHashAsync`, `HandleScanFileVirusAsync`, `HandleOpenFile`, `SendPerformanceMetrics`, `CalculateCpuUsage`, `GlobalMemoryStatusEx`, `PlayCompletionSound`
- `WindowsFormsApp/public/js/chart-monitor.js`, `ui.js`, `i18n.js`, `script.js` (`data-theme`), `Form1.cs` (`UpdateTrayLanguage`, `ShowDownloadCompletedToast`)

**Trích đoạn code cốt lõi (`WindowsFormsApp/Download/AntivirusScanner.cs` — xử lý 2 bẫy `MpCmdRun.exe`):**
```csharp
// Bẫy 2: "CmdTool: Failed with hr = 0x..." vẫn trả ExitCode = 2!
if (ContainsIgnoreCase(output, "CmdTool: Failed"))
{
    Match hrMatch = Regex.Match(output, @"hr\s*=\s*(0x[0-9a-fA-F]+)", RegexOptions.IgnoreCase);
    result.Status = "error";
    result.Message = hrMatch.Success
        ? $"Quét thất bại (Exit Code: {exitCode}, hr = {hrMatch.Groups[1].Value})."
        : $"Quét thất bại (Exit Code: {exitCode}).";
    return result;
}

// Bẫy 1: Tệp bị khóa/bỏ qua vẫn trả ExitCode = 0 kèm "was skipped."!
if (ContainsIgnoreCase(output, "was skipped"))
{
    result.Status = "error";
    result.Message = "Quét thất bại: tệp đang bị khóa hoặc bị Windows Defender bỏ qua.";
    return result;
}
```

#### D. BÀI TẬP LUYỆN TEST & DEMO CHỨC NĂNG NÀY
- **Test Case 1 (Happy Path — Checksum + Defender + Âm thanh + Toast):**
  - *Đầu vào:* URL `ChromeSetup.exe` (nhanh, gọn).
  - *Bước thao tác:* Tải xong → nghe tiếng chuông `Asterisk` + thấy Toast góc phải → đợi huy hiệu chuyển sang **"Không phát hiện mối đe dọa"** → bấm nút **Mã băm** → copy mã SHA-256 → đối chiếu với `certutil` bên dưới.
  - *Bằng chứng:* Hai chuỗi SHA-256 **64 ký tự hex trùng khớp từng ký tự**; sửa 1 ký tự trong ô mã băm kỳ vọng rồi bấm kiểm tra lại → báo KHÔNG khớp!
- **Test Case 2 (Happy Path — Biểu đồ CPU/RAM, Theme Dark/Light & Song ngữ VI/EN):**
  - *Bước thao tác:* Mở tab **Giám sát tốc độ** trong lúc tải tệp 134 MB → xem 3 biểu đồ chạy trực tiếp mỗi `500 ms` và đổi khung `30s/60s/2p`. Vào **Cài đặt** đổi sang **Dark Mode** và **English**, sau đó chuột phải icon Tray.
  - *Bằng chứng:* Toàn bộ giao diện (kể cả huy hiệu Defender `"No threats detected"` và menu Tray `"Open DUT Download Accelerator"`) chuyển mượt sang tiếng Anh và chế độ tối.
- **Test Case 3 (Giới hạn kiểm chứng EICAR):**
  - *Ghi chú khi demo:* Không dùng mã độc thật để demo. Trình bày thẳng rằng kịch bản phát hiện mối đe dọa (`ExitCode = 2` + `LIST OF DETECTED THREATS` → `threat`) được xác minh qua kiểm thử bộ phân tích `InterpretScanOutput()`, vì Real-time Protection trên máy cá nhân có thể tự cách ly tệp thử EICAR trước khi app kịp gọi `MpCmdRun.exe -DisableRemediation`.

**Lệnh CLI kiểm chứng trực tiếp:**
```powershell
# Đối chiếu mã băm SHA-256 và MD5 độc lập bằng Windows certutil
certutil -hashfile "C:\duong\dan\ChromeSetup.exe" SHA256
certutil -hashfile "C:\duong\dan\ChromeSetup.exe" MD5

# Chạy trực tiếp MpCmdRun.exe y hệt lệnh AntivirusScanner gọi để xem stdout & ExitCode thật
& "C:\Program Files\Windows Defender\MpCmdRun.exe" -Scan -ScanType 3 -File "C:\duong\dan\ChromeSetup.exe" -DisableRemediation
echo "ExitCode = $LASTEXITCODE"
```

#### E. Kịch bản trình bày trước giảng viên (Demo Script 1–2 phút)
> *"Thưa thầy, ngay khi tải xong `ChromeSetup.exe`, ứng dụng tự băm SHA-256 bằng luồng buffer 1 MB để không tốn RAM, phát tiếng chuông `SystemSounds.Asterisk` và gọi `MpCmdRun.exe` với cờ `-DisableRemediation` để quét virus. Em đặc biệt lưu ý hai bẫy thực tế của Windows Defender trong hàm `InterpretScanOutput()`: tệp bị khóa vẫn trả `ExitCode = 0` kèm `was skipped.`, còn lỗi lệnh hệ thống vẫn trả `ExitCode = 2` kèm `CmdTool: Failed`, nên em phân tích kết hợp cả `ExitCode` lẫn `stdout` và chỉ ghi `'Không phát hiện mối đe dọa trong lần quét hiện tại'` chứ không khẳng định an toàn tuyệt đối. Ở tab Giám sát tốc độ, em đọc trực tiếp `TotalProcessorTime`, `WorkingSet64` và Win32 `GlobalMemoryStatusEx` mỗi `500 ms` đẩy lên Chart.js."*

#### F. Câu hỏi vấn đáp riêng cho chức năng này
1. **Tại sao phải thêm cờ `-DisableRemediation` khi gọi `MpCmdRun.exe`?**  
   - *Trả lời:* Cờ này ngăn Defender tự động xóa/cách ly tệp âm thầm (đôi khi làm lệnh trả `ExitCode = 0`), ép nó in rõ danh sách mối đe dọa ra `stdout` để ứng dụng chủ động gắn cảnh báo đỏ và hỏi người dùng trước khi mở tệp.  
   - *Dẫn chứng:* `AntivirusScanner.cs` (`ScanFileAsync`).
2. **Tại sao giao diện WebView2 lại KHÔNG ghi "UI luôn đạt 60 FPS trong mọi trường hợp"?**  
   - *Trả lời:* Theo đo kiểm thực tế bằng `requestAnimationFrame` trên nhân Chromium Edge 159: ở trạng thái nghỉ (Idle) giao diện đạt **`143,61 FPS`** (7,00 ms/khung), thao tác thêm/Pause/Resume chỉ tốn **`1,10–3,30 ms`** JS; nhưng khi stress test **50 và 100 thẻ tải cập nhật đồng loạt mỗi 400 ms** (chưa áp dụng ảo hóa danh sách DOM), FPS giảm xuống **`55,33`** (50 tác vụ) và **`29,79 FPS`** (100 tác vụ). Báo cáo ghi nhận trung thực đây là giới hạn có thể tối ưu bằng Virtual Scrolling.  
   - *Dẫn chứng:* `WindowsFormsApp/public/js/download.js` (`applyProgress`).
3. **Khớp mã băm SHA-256 có đảm bảo 100% tệp không chứa mã độc không?**  
   - *Trả lời:* Không. Khớp SHA-256 chỉ chứng minh tệp tải về **giống hệt với mã băm tham chiếu** (không bị lỗi truyền tải hay chỉnh sửa trên đường truyền). Nếu nguồn tham chiếu bị giả mạo hoặc bản thân phần mềm gốc có mã độc thì mã băm vẫn khớp — vì thế ứng dụng kết hợp cả Checksum lẫn quét Windows Defender.  
   - *Dẫn chứng:* `ChecksumHelper.cs` (`Verify`) và `AntivirusScanner.cs` (`InterpretScanOutput`).

---

> **CHECKLIST CHỐT TRƯỚC GIỜ BẢO VỆ (2 PHÚT):**
> 1. Build sạch `dotnet build WindowsFormsApp\WindowsFormsApp.csproj` (0 Error).
> 2. Mở sẵn `WindowsFormsApp.exe`, kiểm tra `BrowserExtension` popup hiện **"Đã kết nối App"**.
> 3. Đặt lại trong Cài đặt: `SpeedLimit = 0`, `Proxy = direct/system`, `MaxConcurrentDownloads = 2`, thư mục lưu trỏ về ổ rộng (ví dụ `Downloads`).
> 4. Mở sẵn 1 cửa sổ PowerShell (để sẵn lệnh `curl.exe`, `taskkill`, `certutil`, `Invoke-WebRequest`, `powercfg /requests`, `shutdown /a`).
> 5. Thuộc lòng **6 nguyên tắc thuật ngữ ở Mục 0.2** — tuyệt đối không lỡ miệng nói *"Zero-Copy"*, *"SOCKS5"*, *"Extension đọc Cookie"*, *"tự bật máy từ Sleep"* hay *"Tệp an toàn 100%"*!
