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
1. Khi bạn mở ứng dụng, việc đầu tiên nó làm là tự nới rộng giới hạn kết nối mạng mặc định lên tối đa 64 kết nối đồng thời tới cùng một máy chủ, bật chuẩn bảo mật kết nối hiện đại, rồi kiểm tra xem trên máy đã có một phiên bản nào khác đang chạy sẵn hay chưa.
2. **Nếu phát hiện ứng dụng đã mở sẵn rồi:** Bản mới mở sẽ không tạo thêm cửa sổ thứ hai. Nó gửi một tín hiệu nội bộ kèm mã xác thực bảo vệ (và kèm đường dẫn tải nếu bạn mở bằng tham số dòng lệnh) sang bản đang chạy để kéo cửa sổ cũ bật lên trước mặt bạn, rồi bản thứ hai tự đóng lại ngay.
3. **Nếu đây là bản đầu tiên đang chạy:** Ứng dụng dựng cửa sổ chính, gắn biểu tượng thu nhỏ ở khay hệ thống kèm thực đơn chuột phải, rồi mở cơ sở dữ liệu lịch sử cục bộ. Nếu cơ sở dữ liệu chưa có hoặc thiếu cột mới từ phiên bản cũ, ứng dụng tự tạo và tự nâng cấp tại chỗ, đồng thời bật chế độ ghi nhật ký song song để đọc lịch sử không làm vướng lúc đang ghi tiến độ.
4. Tiếp theo, ứng dụng làm hai việc cùng lúc: nạp giao diện web hiện đại bên trong khung cửa sổ chính và mở một cổng tiếp nhận nội bộ riêng trên chính máy tính để chờ tiện ích trình duyệt gửi liên kết sang. Nếu bạn bật chế độ tự khởi động cùng Windows ở nền, cửa sổ sẽ tự ẩn ngay xuống khay hệ thống và hiện thông báo nhỏ góc màn hình thay vì bật lên che mất màn hình làm việc.
5. Ngay khi giao diện tải xong, ứng dụng đọc lại toàn bộ lịch sử đã lưu từ lần trước để đưa lên màn hình. Riêng những tác vụ trước đó còn đang dở dang (đang tải, đang chuẩn bị hoặc đang chờ hàng đợi) đều được tự động đổi sang trạng thái **Đã tạm dừng** để bạn chủ động nhấn tiếp tục khi sẵn sàng.
6. Lúc bạn bấm dấu **X** trên góc cửa sổ (khi bật tùy chọn thu nhỏ xuống khay hệ thống), ứng dụng không tắt hẳn mà chỉ ẩn xuống khay để các lượt tải tiếp tục chạy ngầm. Chỉ khi bạn nhấp chuột phải vào biểu tượng ở khay hệ thống và chọn **Thoát ứng dụng**, nó mới ngừng cổng tiếp nhận nội bộ, dừng gọn các luồng tải, lưu sạch trạng thái xuống đĩa rồi thoát hoàn toàn.

```mermaid
sequenceDiagram
    participant U as Người dùng / Windows
    participant P2 as Lần mở thứ hai
    participant P1 as Ứng dụng chính (lần mở đầu)
    participant DB as Kho lịch sử cục bộ
    participant UI as Giao diện trên màn hình

    U->>P1: Mở ứng dụng
    P1->>P1: Nới giới hạn kết nối mạng và đánh dấu đã có bản đang chạy
    P1->>DB: Mở hoặc tạo kho lịch sử (tự nâng cấp nếu bản cũ)
    P1->>UI: Nạp giao diện và mở cổng tiếp nhận nội bộ
    UI-->>P1: Báo giao diện đã sẵn sàng
    P1->>DB: Đọc lịch sử, chuyển tác vụ dở dang sang Đã tạm dừng
    DB-->>UI: Hiển thị lại toàn bộ danh sách cũ
    U->>P2: Mở ứng dụng thêm lần nữa (có thể kèm đường link)
    P2->>P2: Nhận ra đã có bản đang chạy sẵn
    P2->>P1: Gửi tín hiệu đánh thức bản cũ (kèm link nếu có)
    P1->>UI: Đưa cửa sổ cũ bật lên trước mặt
    P2-->>U: Tự đóng ngay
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
> *"Thưa thầy, đầu tiên em xin demo cơ chế khởi chạy, đảm bảo chỉ chạy một phiên bản duy nhất và tích hợp khay hệ thống. Em mở ứng dụng lần thứ nhất; khi em bấm dấu X ở góc cửa sổ, ứng dụng không tắt hẳn mà thu nhỏ xuống khay hệ thống để các lượt tải tiếp tục chạy ngầm. Bây giờ em cố tình mở thêm ứng dụng lần thứ hai — thầy có thể thấy không hề có cửa sổ mới nào được tạo ra, mà cửa sổ cũ tự bật lên trước mặt nhờ cơ chế khóa độc bản toàn hệ thống kết hợp gửi tín hiệu đánh thức qua cổng nội bộ. Bên dưới, toàn bộ lịch sử tải được lưu trong cơ sở dữ liệu SQLite cục bộ ở chế độ ghi nhật ký song song nên đọc lịch sử rất nhanh và không chặn lúc đang ghi tiến độ, còn giao diện chạy trong khung trình duyệt nhúng tách riêng tiến trình nên cửa sổ chính luôn mượt mà."*
- **Mẹo chống lỗi khi demo:** Kiểm tra trước rằng không có bản ứng dụng cũ nào đang chạy ẩn dưới khay hệ thống. Khi muốn tắt hẳn để demo mở lại từ đầu, nhớ **chuột phải vào biểu tượng khay hệ thống rồi chọn Thoát ứng dụng**.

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
1. Bạn dán đường dẫn, chọn số luồng mong muốn rồi bấm nút **Tải về**. Giao diện lập tức tạo một thẻ tải mới ở trạng thái đang chuẩn bị và chuyển yêu cầu sang bộ phận xử lý phía sau.
2. Ứng dụng ghi ngay tác vụ vào cơ sở dữ liệu lịch sử để dù có sự cố vẫn nhớ được bạn đã thêm tệp gì, rồi bắt đầu thăm dò máy chủ đích (nếu hàng đợi chưa đầy).
3. Trước tiên, ứng dụng gửi một yêu cầu hỏi thông tin chỉ lấy phần tiêu đề chứ không tải nội dung tệp, nhằm xem dung lượng tệp, máy chủ có cho phép cắt nhỏ để tải nhiều phần hay không, và nhận diện tên tệp gốc.
4. Nếu máy chủ từ chối cách hỏi này, không báo dung lượng, hoặc không nói rõ có hỗ trợ tải từng phần, ứng dụng tự chuyển sang cách dự phòng: xin thử đúng một byte đầu tiên. Nếu máy chủ trả về đúng một byte đó kèm tổng dung lượng gốc và **không nén nội dung trên đường truyền**, ứng dụng mới xác nhận được phép tải đa luồng; nếu không, ứng dụng tự động lùi về tải một luồng bình thường.
5. Cùng lúc, ứng dụng ghi nhận mã nhận diện phiên bản mạnh của tệp (chỉ chấp nhận mã chắc chắn khớp từng byte, bỏ qua mã nhận diện yếu), thời điểm chỉnh sửa gần nhất, tên tệp gợi ý từ máy chủ và địa chỉ máy chủ để tiện theo dõi.
6. Khi bắt đầu tải từng mảnh dữ liệu thật, ứng dụng luôn gửi kèm điều kiện bảo vệ phiên bản: nhờ máy chủ chỉ gửi mảnh dữ liệu nếu tệp vẫn đúng phiên bản ban đầu, còn nếu tệp đã thay đổi thì gửi lại cả tệp từ đầu để ứng dụng nhận ra ngay.
7. Mỗi khi nhận phản hồi cho từng mảnh, ứng dụng kiểm tra lại sáu lớp an toàn: đúng là mảnh dữ liệu chứ không phải cả tệp hay báo vượt biên, không bị nén trên đường truyền, phạm vi bắt đầu và kết thúc khớp hoàn toàn với phần đã xin, tổng kích thước tệp không đổi, độ dài dữ liệu khớp đúng phần đã yêu cầu, và mã phiên bản cùng thời điểm sửa đổi không bị thay đổi. Nếu phát hiện tệp trên máy chủ đã đổi phiên bản giữa chừng (kể cả khi máy chủ phớt lờ điều kiện kiểm tra), ứng dụng lập tức hủy toàn bộ tác vụ, xóa tệp tải dở cùng tệp tiến độ để tuyệt đối không ghép trộn hai phiên bản khác nhau.

```mermaid
flowchart TD
    A["Người dùng bấm Tải về"] --> B["Hỏi thông tin tiêu đề từ máy chủ"]
    B -->|"Có dung lượng và cho cắt phần"| F["Chốt tên tệp và thông tin máy chủ"]
    B -->|"Bị từ chối hoặc thiếu thông tin"| C["Dự phòng: xin thử đúng 1 byte đầu tiên"]
    C --> D{"Trả đúng 1 byte đầu, biết tổng kích thước, không nén?"}
    D -->|"Đúng"| E["Cho phép tải đa luồng"]
    D -->|"Không"| G["Chuyển về tải một luồng"]
    E --> F
    G --> F
    F --> H["Xin từng mảnh kèm điều kiện giữ nguyên phiên bản"]
    H --> I{"Kiểm tra 6 lớp phản hồi từ máy chủ"}
    I -->|"Phát hiện tệp đã đổi phiên bản hoặc sai biên"| J["Hủy tác vụ, xóa tệp dở và tệp tiến độ"]
    I -->|"Hợp lệ, khớp đúng phiên bản và vị trí"| K["Cho phép ghi dữ liệu vào đúng chỗ trong tệp"]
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
> *"Thưa thầy, trước khi quyết định chia luồng cho bất kỳ đường link nào, ứng dụng luôn hỏi thăm máy chủ để biết dung lượng tệp và xem máy chủ có cho tải từng phần hay không. Thực tế nhiều máy chủ chặn yêu cầu hỏi tiêu đề hoặc không báo rõ khả năng cắt mảnh, nên em có bước dự phòng xin thử đúng một byte đầu tiên; nếu máy chủ trả đúng một byte kèm tổng kích thước và không nén nội dung trên đường truyền thì mới bật tải đa luồng, còn không sẽ tự lùi về một luồng. Trong lúc tải thật, mỗi mảnh đều gửi kèm điều kiện giữ nguyên phiên bản mạnh và được kiểm tra lại cả mã phiên bản, thời điểm chỉnh sửa lẫn tổng dung lượng — nên kể cả khi máy chủ phớt lờ điều kiện và đổi tệp giữa chừng, ứng dụng vẫn phát hiện ngay rồi hủy sạch dữ liệu dở để không ghép trộn hai phiên bản khác nhau."*
- **Mẹo chống lỗi khi demo:** Nên mở sẵn một cửa sổ dòng lệnh để thử xin đúng một byte đầu tiên từ đường link mẫu, cho giảng viên nhìn trực tiếp thông tin máy chủ trả về song song lúc ứng dụng đang chạy.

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
1. Dựa vào tổng dung lượng tệp và số luồng bạn chọn (tối đa 16 luồng), ứng dụng chia toàn bộ tệp thành các phân đoạn liền nhau không hở, không chồng. Nếu tệp quá nhỏ (dưới ngưỡng 256 KB cho mỗi phần), ứng dụng tự giảm số phần xuống cho hợp lý thay vì mở nhiều kết nối dư thừa; nếu chia không đều thì vài phân đoạn đầu sẽ gánh thêm 1 byte dư.
2. Ứng dụng chuẩn bị tệp đích có đúng độ dài dự kiến rồi tung số luồng làm việc tương ứng ra chạy song song.
3. Mỗi luồng luôn ưu tiên nhận một phân đoạn còn dang dở mà chưa có ai phụ trách. Khi không còn phân đoạn trống nào, nếu bạn đang bật chế độ **chia nhỏ động**, tổng số phân đoạn chưa chạm trần 64 và phân đoạn còn lại dài nhất vẫn đủ lớn (từ 512 KB trở lên), luồng vừa rảnh sẽ xin cắt đôi phần chưa tải của phân đoạn đó để gánh giúp nửa sau.
4. Để hai luồng tuyệt đối **không ghi đè lên nhau và không bỏ sót dù chỉ một byte**, ứng dụng áp dụng **3 lớp bảo vệ**:
   - **Lớp 1 — Giữ chỗ phần đang ghi dở:** Trước khi viết một đợt dữ liệu xuống ổ đĩa, luồng thứ nhất luôn đánh dấu riêng phần mình sắp ghi để luồng kia không bao giờ cắt phạm vào vùng đó; chỉ khi ghi xong mới cập nhật lại vị trí đã hoàn tất và bỏ đánh dấu.
   - **Lớp 2 — Kiểm tra lại ranh giới ngay sau khi nhận mạng:** Khi gói dữ liệu từ mạng về tới nơi, luồng thứ nhất kiểm tra lại xem điểm kết thúc của mình có vừa bị thu hẹp lại hay không; nếu bị cắt ngắn thì tự cắt bớt lượng byte sắp ghi để không vượt ranh giới.
   - **Lớp 3 — Đóng sớm kết nối cũ:** Ngay khi đã chạm đúng điểm kết thúc mới, luồng thứ nhất dừng vòng đọc và đóng ngay kết nối mạng cũ thay vì cố tải hết phạm vi cũ, rồi coi như phân đoạn của mình đã xong trọn vẹn.
5. Nếu gặp lỗi mạng tạm thời hoặc chờ dữ liệu quá 30 giây, phân đoạn đó tự thử tải lại tối đa 5 lần với thời gian nghỉ tăng dần (1, 2, 4, 8 rồi 15 giây) và tiếp tục ngay từ byte cuối cùng đã ghi được; hễ có thêm dữ liệu mới thì bộ đếm số lần thử được đặt lại.
6. Cứ khoảng 0,4 giây, ứng dụng gom tiến độ của từng phân đoạn, tính tốc độ mượt và gửi lên màn hình để cập nhật thanh tiến độ; nếu số phân đoạn tăng lên so với ban đầu, giao diện gắn thêm nhãn **[Chia nhỏ động]**, và khi hoàn tất sẽ ghi rõ cả số luồng làm việc lẫn tổng số phân đoạn.

```mermaid
sequenceDiagram
    participant WA as Luồng A (đang tải phần đầu)
    participant S0 as Bộ theo dõi ranh giới đoạn đầu
    participant WB as Luồng B (vừa rảnh việc)
    participant D as Tệp đích trên ổ đĩa

    WA->>S0: Đánh dấu vùng byte sắp ghi xuống đĩa
    WA->>D: Ghi đợt dữ liệu vừa nhận vào đúng vị trí
    WB->>S0: Xin cắt đôi phần còn lại của đoạn đầu
    Note over S0: Bỏ qua vùng A đang ghi dở, chỉ cắt đôi phần chưa ai chạm tới
    S0-->>WB: Giao nửa sau cho luồng B, thu hẹp điểm cuối của luồng A
    WA->>S0: Xác nhận đã ghi xong và gỡ đánh dấu
    WA->>WA: So lại ranh giới mới, nếu đã chạm đích thì đóng sớm kết nối cũ
    WB->>D: Mở luồng ghi riêng, nhảy tới điểm cắt và tải nốt nửa sau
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
> *"Thưa thầy, đây là phần lõi tải đa luồng và chia nhỏ động. Khi em bật chế độ tự động chia nhỏ trong Cài đặt rồi tải tệp video 134 MB với 4 luồng, thầy nhìn các thanh xanh bên dưới — mỗi thanh đại diện cho một phân đoạn byte riêng. Khi một luồng hoàn thành phần việc sớm, thay vì ngồi chờ nó sẽ xin cắt đôi phần chưa tải dài nhất của luồng chậm hơn để phụ tải, và giao diện sẽ báo thêm nhãn chia nhỏ động; đến khi hoàn tất sẽ ghi rõ cả số luồng làm việc lẫn tổng số phân đoạn. Để hai luồng tuyệt đối không ghi đè hay bỏ sót byte, em có ba lớp bảo vệ: đánh dấu giữ chỗ phần đang ghi dở để không ai cắt phạm vào, kiểm tra lại ranh giới ngay sau khi nhận dữ liệu từ mạng, và đóng sớm kết nối cũ ngay khi đã chạm điểm kết thúc mới."*
- **Mẹo chống lỗi khi demo:** Mặc định chế độ tự động chia nhỏ đang tắt — nhớ vào Cài đặt bật lên trước khi demo phần này, nếu không thầy sẽ chỉ thấy cố định 4 thanh tiến độ.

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
1. Trước khi tạo một tệp tải mới (không phải tác vụ tải tiếp từ lần trước), ứng dụng kiểm tra dung lượng trống thực tế của ổ đĩa đích mà bạn đã chọn.
2. Nếu ổ đích không đủ chỗ trống, ứng dụng quét nhanh các ổ đĩa cố định và ổ di động khác đang sẵn sàng trên máy:
   - Nếu có ổ khác còn đủ dung lượng, ứng dụng lưu trạng thái lỗi, báo cảnh báo lên màn hình kèm dung lượng trống của ổ hiện tại và **đề xuất bạn chuyển thư mục lưu sang ổ còn rộng nhất**.
   - Nếu tất cả các ổ trên máy đều không đủ chỗ, ứng dụng tự hủy lượt tải để bảo vệ hệ thống.
3. Khi ổ đích đủ chỗ, ứng dụng đặt trước kích thước logic của tệp đích bằng đúng tổng dung lượng cần tải (lưu ý thao tác này chỉ đặt độ dài logic chứ không bảo đảm dữ liệu nằm liền mạch một vùng cluster trên ổ đĩa).
4. Mỗi luồng mở quyền ghi chia sẻ riêng vào cùng tệp đích, tắt bộ đệm ẩn ở tầng ứng dụng để dữ liệu vừa ghi xong là chuyển thẳng sang bộ đệm hệ điều hành, rồi nhảy đúng tới vị trí byte của mình để ghi trực tiếp (bỏ hoàn toàn bước tạo tệp tạm rồi ghép lại). Nhắc lại rõ đây là **ghi tệp trực tiếp theo vị trí byte** qua 4 tầng bộ đệm, không phải truyền không sao chép.
5. Nếu trong lúc ghi thật hoặc lúc ép đẩy dữ liệu xuống đĩa phát sinh lỗi **hết dung lượng ổ cứng** (ví dụ trên phân vùng bật nén khiến bước đặt kích thước ban đầu vẫn lọt qua nhưng khi ghi dữ liệu thật lại đầy ổ), ứng dụng nhận diện ngay đây là lỗi không thể tự khắc phục bằng cách tải lại, dừng tức thì và hiện thông báo tiếng Việt/Anh rõ ràng thay vì cố thử lại 5 lần vô ích.
6. Khi toàn bộ các luồng báo đã hoàn tất, ứng dụng thực hiện **kiểm toán toàn vẹn 5 lớp** trước khi công nhận thành công: mọi phân đoạn đều đã tải xong và đủ độ dài; phân đoạn đầu tiên bắt đầu đúng từ byte 0; các phân đoạn nối tiếp khít nhau không hở, không chồng lấn; phân đoạn cuối kết thúc đúng byte cuối cùng của tệp và tổng chiều dài khớp tuyệt đối; cuối cùng kích thước tệp thật trên ổ đĩa phải bằng đúng dung lượng dự kiến. Vượt qua đủ 5 lớp, ứng dụng mới tính mã băm xác thực, xóa tệp theo dõi tiến độ và chuyển sang quét mã độc.

```mermaid
flowchart TD
    A["Bắt đầu một tác vụ tải mới"] --> B["Kiểm tra dung lượng trống của ổ đĩa đích"]
    B -->|"Không đủ chỗ"| C{"Có ổ khác trên máy đủ chỗ?"}
    C -->|"Có"| D["Báo cảnh báo và gợi ý đổi sang ổ trống hơn"]
    C -->|"Không"| E["Hủy lượt tải để bảo vệ hệ thống"]
    B -->|"Đủ chỗ"| F["Đặt trước kích thước logic cho tệp đích"]
    F --> G["Từng luồng mở chung tệp đích theo quyền chia sẻ, bỏ đệm ẩn"]
    G --> H["Nhảy tới đúng vị trí byte và ghi trực tiếp (qua 4 tầng bộ đệm)"]
    H -->|"Đầy đĩa thật lúc ghi hoặc ép lưu"| I["Dừng ngay, báo lỗi hết dung lượng ổ đĩa"]
    H -->|"Mọi luồng đã xong"| J["Kiểm toán toàn vẹn 5 lớp trên mọi phân đoạn và tệp đích"]
    J --> K["Tính mã băm xác thực, xóa tệp tiến độ và quét mã độc"]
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
> *"Thưa thầy, thay vì tải nhiều tệp tạm rồi cuối cùng mới đọc lại để ghép — vừa tốn gấp đôi dung lượng trống vừa tốn thêm một lượt đọc ghi — em chọn cách ghi tệp trực tiếp theo vị trí byte. Khi bắt đầu tải tệp 134 MB, ứng dụng đặt trước kích thước logic của tệp đích, rồi từng luồng mở quyền ghi chia sẻ, tắt bộ đệm ẩn và nhảy thẳng tới đúng vị trí byte của mình để ghi. Em xin nói rõ đây không phải truyền không sao chép, vì dữ liệu vẫn đi qua bốn tầng bộ đệm gồm bộ đệm mạng của hệ điều hành, bộ đệm 80 KB của ứng dụng, bộ nhớ đệm trang của Windows rồi mới xuống ổ đĩa; lợi ích chắc chắn là giảm một nửa lượng đọc ghi logic ở tầng ứng dụng. Trước khi tải ứng dụng cũng kiểm tra dung lượng trống để đề xuất đổi sang ổ rộng hơn nếu thiếu chỗ, và nếu đang tải mà hết đĩa thật thì dừng ngay để báo lỗi chứ không thử lại vô ích."*
- **Mẹo chống lỗi khi demo:** Sau khi thử xong kịch bản hết dung lượng bằng ổ ảo thử nghiệm, nhớ đổi thư mục lưu quay về ổ đĩa rộng (như thư mục Tải về) để không làm lỗi các bước demo kế tiếp.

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
1. **Trong lúc đang tải:** Cứ sau mỗi **2 MiB** dữ liệu mới được ghi vào một phân đoạn, ứng dụng ép hệ điều hành đẩy toàn bộ dữ liệu từ bộ nhớ đệm xuống ổ đĩa vật lý, rồi đọc lại **trọn khối 2 MiB** vừa ghi để tính một mã dấu vân tay số và lưu thành danh sách liên tục tính từ đầu phân đoạn (không giới hạn số mốc kiểm tra ở mức 16 như trước đây).
2. **Cách lưu tệp tiến độ an toàn:** Trong khi đang tải, ứng dụng lưu tệp tiến độ định kỳ khoảng mỗi 2 giây kèm dấu hiệu **tắt không chuẩn**; chỉ khi bạn chủ động bấm **Tạm dừng** hoặc thoát ứng dụng đúng cách thì mới đánh dấu **tắt sạch sẽ**. Mỗi lần lưu, ứng dụng gắn thêm thời điểm lưu và mã kiểm tra toàn vẹn của chính nội dung tệp tiến độ, viết trọn vẹn bản mới ra một tệp tạm, ép ghi xuyên qua bộ nhớ đệm xuống đĩa rồi mới tráo đổi nguyên tử thay cho tệp cũ để tránh tình trạng cụt file khi sập nguồn.
3. **Khi bạn bấm Tiếp tục hoặc mở lại ứng dụng sau sự cố:**
   - Ứng dụng đọc đồng thời cả tệp tiến độ chính lẫn tệp tiến độ tạm (nếu còn sót lại), kiểm tra cấu trúc và mã kiểm tra toàn vẹn, giữ lại bản hợp lệ mới hơn rồi dọn sạch tệp tạm.
   - Tiếp đó, ứng dụng đặt cả hai nguồn thông tin (tệp tiến độ đi kèm tệp tải và bản sao lưu trong cơ sở dữ liệu lịch sử) lên bàn cân kiểm chứng thực tế trên ổ đĩa.
   - Với từng phân đoạn, ứng dụng **duyệt xuôi từ byte đầu tiên** qua từng khối 2 MiB: nếu tất cả các khối đều khớp dấu vân tay và trước đó tắt sạch sẽ thì tiếp tục ngay tại vị trí cũ; hễ gặp khối đầu tiên bị sai lệch dù chỉ 1 byte (ở đầu, giữa hay cuối tệp) hoặc còn phần chưa được ép ghi do tắt đột ngột, ứng dụng dừng ngay tại khối đó, **giữ nguyên toàn bộ các khối lành lặn đứng trước** và chỉ lùi lại để tải bù từ đầu khối hỏng.
   - Cuối cùng, ứng dụng chọn nguồn nào có **tổng lượng byte đã xác minh hợp lệ trên đĩa lớn hơn** để bắt đầu tải tiếp (nếu hai nguồn bằng nhau thì ưu tiên tệp tiến độ cạnh tệp tải). Ngoài ra vẫn giữ đường dự phòng tương thích ngược nếu gặp tệp tiến độ phiên bản cũ chỉ lưu 64 KiB ở phần đuôi.

```mermaid
flowchart TD
    A["Đang tải, đủ mỗi khối 2 MiB"] --> B["Ép ghi xuống đĩa và tạo mã kiểm tra cho trọn khối 2 MiB"]
    B --> C["Gắn thời điểm lưu, cờ tắt sạch hay đột ngột và mã kiểm tra toàn bộ thông tin"]
    C --> D["Ghi ra tệp tạm xuyên thẳng xuống đĩa rồi tráo đổi nguyên tử thành tệp chính"]

    E["Người dùng Tiếp tục hoặc mở lại ứng dụng"] --> F["Đọc cả tệp tiến độ chính lẫn tệp tạm, loại bản hỏng và dọn tệp tạm"]
    F --> G["Đối chiếu hai nguồn: tệp tiến độ và cơ sở dữ liệu lịch sử"]
    G --> H["Duyệt xuôi từ đầu qua từng khối 2 MiB trên ổ đĩa thật"]
    H --> I{"Tất cả các khối đều khớp dấu vân tay?"}
    I -->|"Khớp toàn bộ"| J["Giữ trọn dữ liệu cũ và tải tiếp ngay từ chỗ dừng"]
    I -->|"Lệch tại một khối bất kỳ"| K["Giữ mọi khối lành lặn đứng trước, chỉ lùi về đầu khối hỏng"]
    K --> L["Chọn nguồn có lượng dữ liệu xác minh hợp lệ lớn hơn để tải tiếp"]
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
> *"Thưa thầy, để dữ liệu không bị mất hoặc hỏng ngầm khi ứng dụng bị tắt đột ngột hay mất điện, em kết hợp hai lớp bảo vệ. Thứ nhất, tệp theo dõi tiến độ bên cạnh tệp tải được ghi hoàn chỉnh ra tệp tạm kèm dấu vân tay toàn vẹn, ép ghi xuyên xuống đĩa rồi mới tráo đổi nguyên tử thay thế tệp cũ, và luôn có bản sao đối chiếu trong cơ sở dữ liệu lịch sử. Thứ hai, cứ mỗi 2 MiB dữ liệu, ứng dụng ép ghi xuống đĩa rồi đọc lại trọn khối 2 MiB đó để tính mã kiểm tra — chứ không chỉ kiểm tra phần đuôi nhỏ. Khi tải tiếp, ứng dụng duyệt xuôi từ byte đầu tiên: dù có bị hỏng đúng 1 byte ở đầu, giữa hay cuối tệp cũng đều phát hiện được, đồng thời giữ nguyên toàn bộ các khối lành lặn phía trước và chỉ tải bù từ khối lỗi. Bây giờ em xin tắt cưỡng bức ứng dụng ngay lúc đang tải 30% rồi mở lại tải tiếp để thầy kiểm chứng."*
- **Mẹo chống lỗi khi demo:** Nên chọn tệp lớn 134 MB để có dư thời gian tắt cưỡng bức ở mức 20 đến 40%; nhớ đừng bấm Tạm dừng trước khi tắt cưỡng bức vì lúc đó ứng dụng sẽ đánh dấu là tắt sạch sẽ thay vì sự cố đột ngột.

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
1. **Xếp hàng chờ theo thứ tự vào trước ra trước (FIFO):** Khi bạn thêm một tác vụ tải mới mà số tác vụ đang chạy đã chạm mức tối đa cho phép (mặc định là 2), ứng dụng không mở ngay kết nối mạng để thăm dò máy chủ mà cất tác vụ đó vào cuối danh sách chờ và hiển thị trạng thái **Chờ tải (Trong hàng đợi)**. Nhờ vậy dù bạn thêm liền 50 hay 100 liên kết cũng không làm nghẽn mạng.
2. **Tự động đẩy tác vụ kế tiếp:** Mỗi khi có một tác vụ hoàn tất, gặp lỗi, bị hủy hoặc tạm dừng, ứng dụng lập tức giải phóng chỗ trống và kéo tác vụ đứng đầu hàng ra chạy tiếp theo đúng thứ tự (ưu tiên tác vụ đã chuẩn bị sẵn đang chờ tiếp tục, sau đó đến tác vụ mới nằm đầu hàng chờ).
3. **Bỏ qua hàng đợi khi cần gấp:** Nếu bạn bấm nút **biểu tượng tia chớp** trên một thẻ đang chờ, ứng dụng rút ngay tác vụ đó khỏi hàng đợi và cho chạy lập tức dù đang chạm trần số lượng tải đồng thời.
4. **Điều tiết tốc độ chung toàn ứng dụng:** Khi bạn chỉnh giới hạn băng thông trên thanh tiêu đề hoặc trong Cài đặt, ứng dụng cập nhật ngay một bộ điều tiết duy nhất dùng chung cho mọi luồng của tất cả các tác vụ (cả HTTP lẫn FTP). Mỗi đợt dữ liệu về trước khi ghi xuống đĩa đều xin lượt qua chiếc đồng hồ ảo chung này: nếu chạy nhanh hơn ngưỡng cho phép, luồng đó tự nghỉ bất đồng bộ đúng phần thời gian dư để giữ **tổng tốc độ cả ứng dụng** bám sát mức bạn đặt (có cho phép vọt ngắn trong 0,5 giây sau khi mạng nghỉ để không bị giật cục).

```mermaid
flowchart TD
    A["Người dùng thêm một tác vụ tải mới"] --> B{"Số tác vụ đang chạy đã chạm trần?"}
    B -->|"Đã đầy và không ưu tiên"| C["Đưa vào cuối hàng đợi, chưa mở kết nối mạng"]
    C --> D["Hiển thị trạng thái Chờ tải trên giao diện"]
    B -->|"Còn chỗ trống"| E["Dò thông tin máy chủ và bắt đầu tải"]
    E --> F["Mỗi đợt dữ liệu đều xin lượt qua bộ điều tiết tốc độ chung"]
    F --> G["Ghi xuống đĩa và cập nhật tiến độ mỗi 0,4 giây"]
    G --> H{"Hoàn tất, lỗi, hủy hay tạm dừng?"}
    H -->|"Có"| I["Rút tác vụ đứng đầu hàng đợi ra chạy tiếp theo FIFO"]
    I --> E
    D -->|"Người dùng bấm nút tia chớp ưu tiên"| J["Rút thẳng khỏi hàng đợi để chạy ngay"]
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
> *"Thưa thầy, khi người dùng thêm hàng chục liên kết cùng lúc, ứng dụng không mở ngay toàn bộ kết nối mạng mà giữ những liên kết vượt trần trong một hàng đợi theo đúng thứ tự vào trước ra trước, chưa hề gửi yêu cầu thăm dò cho tới khi có chỗ trống. Nếu có tệp đang cần gấp, người dùng bấm biểu tượng tia chớp để ưu tiên tải ngay. Còn về giới hạn tốc độ, tất cả luồng của mọi tác vụ đều dùng chung một chiếc đồng hồ điều tiết duy nhất cho cả ứng dụng. Thầy nhìn trên biểu đồ tốc độ: khi em đặt trần 2 MB mỗi giây và tải song song 2 tệp, tổng tốc độ của cả hai vẫn bám sát đúng ngưỡng 2 MB mỗi giây chứ không bị nhân đôi lên."*
- **Mẹo chống lỗi khi demo:** Ngay sau khi demo xong chức năng này, nhớ chỉnh giới hạn tốc độ quay về chế độ **Không giới hạn** để các phần demo sau tải nhanh trở lại.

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
1. Bạn mở **Cài đặt**, vào mục **Proxy** và chọn kiểu kết nối: kết nối trực tiếp, dùng Proxy hệ thống Windows, hoặc khai báo thủ công HTTP Proxy (kèm tên đăng nhập và mật khẩu nếu Proxy yêu cầu).
2. Giao diện chỉ cung cấp tùy chọn **HTTP / HTTPS (qua đường hầm CONNECT)** và đã gỡ bỏ hoàn toàn tùy chọn SOCKS5. Nếu tệp cấu hình cũ còn sót lại thiết lập SOCKS5, giao diện sẽ tự báo cảnh báo và chuyển về HTTP.
3. Khi bạn bấm **Kiểm tra kết nối**, ứng dụng kiểm tra tính hợp lệ trước rồi gửi yêu cầu thăm dò thử qua Proxy và trả lại kết quả kèm độ trễ tính bằng mili-giây (nếu Proxy công cộng chặn đường hầm bảo mật HTTPS thì tự thử lại qua HTTP thường).
4. Khi bạn bấm **Lưu cài đặt**, ứng dụng kiểm tra lại một lần nữa để chắn chắn không lưu cấu hình SOCKS5 không được hỗ trợ trên nền tảng .NET Framework 4.8. Nếu hợp lệ, ứng dụng tạo mới bộ kết nối mạng với hai chốt an toàn: **tắt kho Cookie dùng chung** và **tắt tính năng tự động chuyển hướng** để tự kiểm soát từng bước.
5. Trong suốt quá trình tải, hễ máy chủ phản hồi lệnh chuyển hướng (sang địa chỉ mới), bộ kiểm soát chuyển hướng an toàn sẽ đứng ra gác cửa: chặn nếu chuyển hướng quá 8 lần hoặc trỏ sang giao thức không phải web; nếu địa chỉ mới **khác nguồn** (khác giao thức, tên miền hoặc cổng) thì tự động **cắt bỏ các thông tin xác thực nhạy cảm** như Cookie và khóa đăng nhập; còn nếu bị **hạ cấp từ kết nối mã hóa sang không mã hóa** thì cắt thêm luôn thông tin trang giới thiệu.

```mermaid
flowchart TD
    A["Người dùng cấu hình hoặc bấm Kiểm tra Proxy"] --> B{"Cấu hình có được nền tảng hỗ trợ?"}
    B -->|"Là SOCKS5"| C["Từ chối và hiển thị cảnh báo rõ ràng"]
    B -->|"Hợp lệ (Trực tiếp / Hệ thống / HTTP)"| D["Tạo bộ kết nối mạng mới: tắt Cookie chung và tắt tự chuyển hướng"]
    D --> E["Gắn lớp gác cửa kiểm soát chuyển hướng (tối đa 8 lần)"]
    E --> F["Gửi yêu cầu tải dữ liệu"]
    F --> G{"Máy chủ có chuyển hướng sang địa chỉ khác?"}
    G -->|"Không"| H["Chuyển phản hồi cho bước thăm dò hoặc tải tệp"]
    G -->|"Có"| I{"Chưa quá 8 lần và vẫn là địa chỉ web hợp lệ?"}
    I -->|"Không"| J["Từ chối chuyển hướng nguy hiểm và báo lỗi"]
    I -->|"Có"| K{"Cùng nguồn (giao thức, tên miền, cổng)?"}
    K -->|"Khác nguồn"| L["Cắt bỏ Cookie và thông tin đăng nhập"]
    K -->|"Cùng nguồn"| M["Giữ nguyên thông tin cần thiết"]
    L --> N{"Bị hạ từ kết nối mã hóa xuống không mã hóa?"}
    M --> N
    N -->|"Có"| O["Cắt bỏ thêm thông tin trang giới thiệu"]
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
> *"Thưa thầy, ứng dụng hỗ trợ Proxy hệ thống Windows và HTTP Proxy, bao gồm cả xác thực tài khoản và mở đường hầm bảo mật cho kết nối HTTPS. Về phạm vi kỹ thuật, do nền tảng .NET Framework 4.8 không hỗ trợ sẵn giao thức SOCKS5, nhóm em đã chủ động gỡ tùy chọn SOCKS5 khỏi giao diện và chặn thông báo rõ ràng nếu gặp cấu hình cũ. Về mặt bảo mật, em tắt kho Cookie dùng chung và tắt tự động chuyển hướng mặc định để tự kiểm soát từng bước: hễ máy chủ chuyển hướng sang nguồn khác thì tự cắt bỏ toàn bộ Cookie và thông tin đăng nhập, còn nếu hạ từ kết nối mã hóa xuống không mã hóa thì cắt thêm thông tin trang giới thiệu."*
- **Mẹo chống lỗi khi demo:** Sau khi thử nghiệm Proxy thủ công với cổng đóng, nhớ chuyển lại chế độ **Kết nối trực tiếp** hoặc **Proxy hệ thống** để không làm gián đoạn các bước demo kế tiếp.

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
1. Khi nhận một liên kết bắt đầu bằng giao thức FTP, ứng dụng rẽ sang nhánh tải FTP riêng (chạy **đơn luồng** và chưa áp cấu hình Proxy).
2. Đầu tiên, ứng dụng mở kết nối kiểu thụ động (client tự chủ động gọi sang để xuyên tường lửa gia đình), đặt chế độ truyền nhị phân để không làm biến dạng tệp, và hỏi dung lượng tệp từ máy chủ. Nếu máy chủ không trả lời kích thước, ứng dụng vẫn tiếp tục tải với kích thước chưa xác định.
3. Tiếp đó, ứng dụng kiểm tra trên ổ đĩa: nếu là tải mới thì kiểm tra dung lượng trống trước; nếu đã có sẵn tệp tải dở kèm tệp tiến độ khớp đúng đường dẫn và tổng dung lượng thì lấy lại vị trí byte đã tải để nối tiếp.
4. Khi bắt đầu tải, nếu có vị trí dở dang lớn hơn 0, ứng dụng yêu cầu máy chủ FTP **gửi tiếp từ đúng byte đó** bằng lệnh nối tiếp tiêu chuẩn, rồi ghi trực tiếp vào tệp đích qua bộ đệm đọc 80 KB và vẫn đi qua bộ giới hạn tốc độ chung toàn ứng dụng.
5. **Nhánh tự chữa lỗi khi máy chủ cũ không hiểu lệnh nối tiếp:** Nếu máy chủ trả về các mã từ chối lệnh nối tiếp (502, 504 hoặc 550), ứng dụng không bị kẹt thử lại vô ích mà tự động xóa tệp tiến độ cũ, đưa bộ đếm về 0 và **tải lại trọn tệp từ đầu một cách tự động**.
6. Khi tải xong, ứng dụng vẫn tính mã băm SHA-256 kiểm tra toàn vẹn, xóa tệp tiến độ tạm và chuyển sang quét mã độc bằng Windows Defender như mọi lượt tải HTTP khác.

```mermaid
flowchart TD
    A["Người dùng dán liên kết FTP"] --> B["Rẽ sang nhánh tải FTP đơn luồng (không áp Proxy)"]
    B --> C["Hỏi kích thước tệp ở chế độ thụ động và truyền nhị phân"]
    C --> D["Kiểm tra dung lượng đĩa hoặc lấy vị trí dở dang nếu tải tiếp"]
    D --> E["Gửi yêu cầu tải (kèm vị trí nối tiếp nếu lớn hơn 0)"]
    E -->|"Máy chủ chấp nhận"| F["Đọc dữ liệu qua bộ giới hạn tốc độ chung và ghi thẳng vào tệp đích"]
    E -->|"Máy chủ từ chối nối tiếp (502, 504 hoặc 550)"| G["Xóa tiến độ cũ và đưa vị trí tải về 0"]
    G --> H["Tự động tải lại trọn vẹn từ đầu"]
    H --> F
    F --> I["Tính mã băm xác thực, xóa tệp tiến độ và quét mã độc"]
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
> *"Thưa thầy, với liên kết giao thức FTP, ứng dụng chuyển sang nhánh tải thụ động để dễ dàng đi xuyên tường lửa gia đình. Em xin nói rõ phạm vi: FTP trong đồ án hiện chạy đơn luồng, chưa chia nhiều kết nối song song và chưa áp cấu hình Proxy, nhưng vẫn tuân thủ bộ giới hạn tốc độ chung và hỗ trợ tạm dừng rồi tiếp tục tải từ đúng vị trí dở dang. Trường hợp gặp máy chủ FTP cũ không hiểu lệnh nối tiếp và trả mã từ chối 502, 504 hoặc 550, ứng dụng không bị kẹt thử lại mà tự xóa tiến độ cũ và tải lại trọn vẹn từ đầu."*
- **Mẹo chống lỗi khi demo:** Nếu phòng bảo vệ chặn cổng FTP ra Internet, hãy dựng sẵn một máy chủ FTP thử nghiệm ngay trên máy cá nhân để chủ động demo cả tải thường lẫn nối tiếp.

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
1. Khi bạn bấm tải một tệp trên Chrome hoặc Edge, trình duyệt chờ giải quyết xong mọi bước chuyển hướng để có đường dẫn cuối cùng, tên tệp thật, kiểu tệp và dung lượng rồi báo sang tiện ích mở rộng.
2. Tiện ích kiểm tra nhanh: bỏ qua các đường dẫn nội bộ của trình duyệt và đối chiếu đuôi mở rộng (hoặc loại nội dung) với danh sách bạn đang bật trong cửa sổ popup. Đặc biệt tiện ích **không hề thu thập Cookie**.
3. Sau đó tiện ích gửi một tín hiệu hỏi thăm nhanh tới cổng nội bộ của ứng dụng máy tính (chờ tối đa 0,6 giây):
   - **Nếu ứng dụng máy tính đang tắt:** Tiện ích tuyệt đối **không hủy lượt tải**, mà nhường lại ngay để trình duyệt tự tải bình thường.
   - **Nếu ứng dụng máy tính đang mở:** Tiện ích hủy lượt tải mặc định trên trình duyệt, dọn khỏi thanh tải về rồi đóng gói thông tin liên kết (đường dẫn cuối, tên tệp, trang giới thiệu, dung lượng, tùy chọn tự tải ngay) gửi sang ứng dụng kèm **mã xác thực bí mật**.
4. Ứng dụng máy tính kiểm tra tuần tự **4 lớp bảo vệ**: xác minh nguồn gửi đúng định dạng và khớp danh sách tiện ích cho phép (nếu có cài đặt), đối chiếu mã xác thực bí mật theo cách chống đoán thời gian, chặn nội dung quá lớn (vượt trần 64 KB), và xác nhận đường dẫn tải hợp lệ (chỉ chấp nhận web hoặc FTP, không chứa ký tự điều khiển).
5. Khi vượt qua đủ 4 lớp, ứng dụng **tự động khôi phục và phóng to cửa sổ chính toàn màn hình**, đưa lên trước mặt bạn.
6. Giao diện lập tức đóng các hộp thoại phụ đang mở, chuyển về trang chủ, tự điền sẵn đường dẫn, tên tệp và thư mục lưu mặc định, làm nổi bật viền ô nhập bằng hiệu ứng phát sáng kèm thông báo nhỏ. Nếu bạn có bật chế độ **tự động tải ngay** trên popup tiện ích thì ứng dụng tự bấm tải giúp sau khoảng 0,6 giây.

```mermaid
sequenceDiagram
    participant U as Người dùng trên trình duyệt
    participant EX as Tiện ích mở rộng
    participant IPC as Cổng tiếp nhận nội bộ
    participant W as Cửa sổ ứng dụng chính
    participant UI as Giao diện nhập tải

    U->>EX: Bấm tải tệp (trình duyệt đã tìm xong đường dẫn cuối)
    EX->>IPC: Hỏi thăm xem ứng dụng có đang mở không (chờ tối đa 0,6 giây)
    alt Ứng dụng đang tắt
        IPC--xEX: Không phản hồi
        EX->>U: Không hủy, nhường trình duyệt tự tải bình thường
    else Ứng dụng đang mở
        IPC-->>EX: Xác nhận đang hoạt động
        EX->>U: Hủy lượt tải mặc định trên trình duyệt
        EX->>IPC: Gửi thông tin liên kết kèm mã xác thực (tối đa 64 KB)
        IPC->>IPC: Kiểm tra nguồn gửi, mã xác thực, dung lượng và đường dẫn
        IPC-->>EX: Báo đã tiếp nhận thành công
        IPC->>W: Báo có liên kết mới từ trình duyệt
        W->>W: Phóng to toàn màn hình và đưa cửa sổ lên trên cùng
        W->>UI: Chuyển thông tin liên kết lên giao diện
        UI->>UI: Đóng hộp thoại phụ, tự điền ô tải và phát sáng (tự tải nếu bật)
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
> *"Thưa thầy, đây là tiện ích mở rộng trên trình duyệt Chrome và Edge theo chuẩn bảo mật mới nhất. Tiện ích tuân thủ nguyên tắc đặc quyền tối thiểu: chỉ xin đúng bốn quyền cần thiết là quản lý tải về, lưu tùy chọn, thực đơn chuột phải và hiện thông báo — hoàn toàn không xin quyền đọc Cookie và không đòi truy cập mọi trang web. Khi em bấm tải một tệp trên trình duyệt, sau khi trình duyệt xác định xong đường dẫn cuối cùng, tiện ích hỏi thăm cổng nội bộ trên máy; nếu ứng dụng đang mở thì hủy lượt tải của trình duyệt, chuyển thông tin kèm mã xác thực bí mật sang và cửa sổ ứng dụng tự phóng to toàn màn hình. Còn nếu ứng dụng đang tắt, tiện ích tự nhường lại để trình duyệt tải bình thường. Em cũng có thể gửi thử vài yêu cầu giả mạo từ dòng lệnh để chứng minh hệ thống từ chối ngay khi thiếu mã xác thực hoặc giả mạo nguồn gửi."*
- **Mẹo chống lỗi khi demo:** Trước khi bấm tải thử trên trình duyệt, hãy mở cửa sổ popup của tiện ích để xác nhận dòng trạng thái màu xanh báo đã kết nối với ứng dụng.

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
1. Bạn có thể gõ thẳng một đường dẫn chứa quy luật ở ô chính, hoặc mở hộp thoại **Tải nhiều link** để dán nhiều dòng và chọn tệp danh sách từ máy tính.
2. Nếu bạn bấm **Nhập từ file**, ứng dụng mở hộp thoại chọn tệp văn bản hoặc bảng dữ liệu, bỏ qua các dòng ghi chú mở đầu bằng dấu thăng hoặc dấu gạch chéo kép, lọc bỏ các liên kết bị trùng lặp không phân biệt hoa thường, đồng thời tự mở rộng luôn những dòng có chứa quy luật (giới hạn tối đa 1.000 liên kết mỗi lần nhập tệp).
3. Khi bạn bấm bắt đầu tải, giao diện gửi toàn bộ danh sách xuống bộ xử lý phía sau.
4. Với từng dòng, ứng dụng kiểm tra xem trong cặp ngoặc vuông có đúng là quy luật hợp lệ hay không: dải số nguyên có thể kèm đệm số 0 và bước nhảy, dải chữ cái, hoặc danh sách lựa chọn cách nhau bằng dấu phẩy. Những địa chỉ dạng mạng thế hệ mới có cặp dấu hai chấm liên tiếp sẽ được giữ nguyên để không nhận nhầm.
5. Nếu có nhiều cặp ngoặc vuông lồng nhau trong cùng một liên kết, ứng dụng tự nhân tổ hợp để sinh ra trọn bộ các địa chỉ đích (đặt trần an toàn tối đa 500 liên kết cho mỗi mẫu để tránh tràn bộ nhớ).
6. Mỗi liên kết sinh ra được cấp một mã tác vụ riêng (kèm tên tệp tùy chỉnh tương ứng nếu bạn cũng nhập mẫu tên), rồi lần lượt đưa vào hàng đợi theo thứ tự vào trước ra trước — những tác vụ vượt trần chạy đồng thời sẽ nằm chờ êm ái chứ không mở kết nối ồ ạt.

```mermaid
flowchart TD
    A["Người dùng nhập mẫu đường dẫn hoặc chọn tệp danh sách"] --> B{"Nguồn dữ liệu"}
    B -->|"Tệp văn bản hoặc bảng"| C["Đọc tệp, bỏ dòng chú thích, lọc trùng và mở rộng quy luật (tối đa 1000)"]
    B -->|"Nhập trực tiếp trên giao diện"| D["Gửi yêu cầu tải xuống bộ xử lý"]
    C --> E["Hiện trước danh sách liên kết trên hộp thoại"]
    E --> D
    D --> F{"Có chứa quy luật hợp lệ (tránh nhầm địa chỉ mạng mới)?"}
    F -->|"Có"| G["Nhân tổ hợp đệ quy mọi cặp ngoặc vuông (tối đa 500 mỗi mẫu)"]
    F -->|"Không"| H["Giữ nguyên một liên kết duy nhất"]
    G --> I["Tự đặt tên tệp tương ứng nếu có nhập mẫu tên"]
    H --> I
    I --> J["Đưa từng tác vụ vào hàng đợi tải theo thứ tự trước sau"]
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
> *"Thưa thầy, đây là chức năng tải hàng loạt theo mẫu quy luật giúp người dùng không phải dán thủ công từng đường link. Ứng dụng hỗ trợ cả ba dạng: dải số có đệm số 0 kèm bước nhảy, dải chữ cái, danh sách phân tách bằng dấu phẩy và cho phép lồng nhiều mẫu để tự nhân tổ hợp, đồng thời đọc trực tiếp được tệp văn bản hoặc bảng dữ liệu. Nhờ kết hợp với hàng đợi trước khi mở kết nối, dù có sinh ra hàng chục hay hàng trăm tác vụ thì ứng dụng vẫn chỉ mở tối đa đúng số lượt tải đồng thời đã cấu hình. Em cũng đặt trần an toàn 500 liên kết mỗi mẫu và tránh hiểu nhầm định dạng địa chỉ mạng thế hệ mới."*
- **Mẹo chống lỗi khi demo:** Chuẩn bị sẵn một tệp văn bản mẫu vài dòng có cả dòng chú thích và một dòng quy luật ngắn để thao tác nạp tệp trôi chảy trong vài giây.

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
1. Trong mục **Lập lịch** của Cài đặt, bạn bật hẹn giờ, chọn khung giờ bắt đầu trong ngày, chọn cách xử lý nếu mở máy trễ giờ hẹn (**bỏ qua lịch đã lỡ** làm mặc định hoặc **chạy bù đúng một lần trong ngày**), và chọn hành động sau khi tải xong (không làm gì, cho máy ngủ, hoặc tắt máy tính).
2. Khi bạn lưu cài đặt, nếu bạn **giữ nguyên khung giờ cũ** thì ứng dụng vẫn nhớ dấu vết lần đã kích hoạt trong ngày; còn nếu bạn **đổi sang giờ mới**, ứng dụng xóa dấu vết cũ để lịch mới được phép chạy trong ngày hôm nay.
3. Khi ứng dụng đang mở, cứ mỗi giây bộ lập lịch so sánh đồng hồ hiện tại với giờ hẹn (lưu ý ứng dụng **không tự đánh thức máy tính từ chế độ ngủ**):
   - Khi đúng phút hẹn (hoặc đã trễ giờ trong ngày nhưng bạn chọn chế độ chạy bù) **và** lịch ngày hôm nay chưa từng chạy, ứng dụng lập tức **ghi bền vững dấu vết ngày giờ đã kích hoạt xuống tệp cài đặt** trước khi khởi động toàn bộ các tác vụ đang tạm dừng hoặc chờ tải. Nhờ vậy dù có tắt mở lại ứng dụng ngay trong cùng phút đó cũng không bao giờ bị kích hoạt lặp lần hai.
4. Suốt thời gian vẫn còn ít nhất một tác vụ đang tải, ứng dụng báo với Windows giữ hệ thống luôn tỉnh táo để không tự ngủ giữa chừng. Khi toàn bộ hàng đợi đã hoàn tất sạch sẽ, ứng dụng trả lại chế độ quản lý nguồn điện bình thường cho Windows.
5. Nếu bạn có đặt hành động **ngủ** hoặc **tắt máy**, ứng dụng mở hộp thoại đếm ngược **60 giây** cập nhật từng giây lên màn hình (riêng chế độ tắt máy có hẹn giờ đồng bộ với lệnh tắt máy của Windows). Bạn luôn có thể bấm **Hủy** để dừng ngay lập tức, hoặc bấm **Thực hiện ngay** nếu không muốn chờ hết 60 giây.

```mermaid
stateDiagram-v2
    [*] --> Chờ_Lịch: Mở ứng dụng và nạp lịch đã lưu
    Chờ_Lịch --> Đã_Kích_Hoạt: Đúng giờ hẹn (hoặc lỡ giờ và bật chạy bù) và hôm nay chưa chạy
    Đã_Kích_Hoạt --> Chờ_Lịch: Ghi bền vững dấu vết đã chạy và khởi động hàng đợi tải
    Chờ_Lịch --> Giữ_Máy_Thức: Có tác vụ đang tải (ngăn Windows tự ngủ)
    Giữ_Máy_Thức --> Đếm_Ngược_60s: Tải xong toàn bộ và có chọn ngủ hoặc tắt máy (cho phép ngủ lại trước)
    Đếm_Ngược_60s --> Chờ_Lịch: Người dùng bấm Hủy bỏ
    Đếm_Ngược_60s --> Thực_Thi_Nguồn: Hết 60 giây hoặc bấm Thực hiện ngay
    Thực_Thi_Nguồn --> [*]: Cho máy ngủ hoặc tắt máy tính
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
> *"Thưa thầy, phần lập lịch và quản lý nguồn điện giải quyết nhu cầu treo máy tải ban đêm. Trong suốt lúc vẫn còn tác vụ đang tải, ứng dụng báo với Windows giữ máy tỉnh táo để không tự rơi vào chế độ ngủ giữa chừng, rồi trả về bình thường khi tải xong toàn bộ. Với bộ lập lịch, ngay khi đến giờ hẹn kích hoạt, ứng dụng ghi bền vững dấu vết ngày giờ xuống cài đặt nên dù có tắt mở lại ứng dụng ngay trong đúng phút đó cũng không bao giờ bị chạy trùng, đồng thời hỗ trợ rõ hai chính sách khi mở máy trễ giờ là bỏ qua (mặc định) hoặc chạy bù một lần trong ngày. Em xin lưu ý phạm vi: bộ lập lịch chỉ hoạt động khi ứng dụng đang mở, chưa hỗ trợ tự đánh thức máy tính từ chế độ ngủ."*
- **Mẹo chống lỗi khi demo:** Nếu demo hộp thoại đếm ngược tắt máy 60 giây, hãy thao tác bấm **Hủy tắt máy** ngay sau vài giây cho thầy xem — đừng để chạy sát về 0 giây!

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
1. **Ngay sau khi một tệp tải xong và vượt qua kiểm toán toàn vẹn:** Ứng dụng tự động đọc tệp theo từng khối 1 MB để tính mã dấu vân tay SHA-256 (nên không làm tràn bộ nhớ dù tệp rất lớn), chuyển thẻ tải sang trạng thái **Hoàn thành**, xóa tệp tiến độ tạm, phát tiếng chuông nhẹ của Windows (nếu bạn bật âm thanh) và hiện thông báo góc màn hình để bấm mở tệp ngay.
2. **Tự động quét mã độc bằng Windows Defender:** Ngay kế tiếp, ứng dụng tìm công cụ quét dòng lệnh chính thức của Windows Defender trên máy (ưu tiên thư mục mặc định rồi đến bản cập nhật mới nhất của hệ thống), chạy ẩn ở chế độ **chỉ kiểm tra, không tự ý xóa tệp** với giới hạn chờ 60 giây. Khi xong, ứng dụng đọc kỹ **cả mã thoát lẫn toàn bộ chữ phản hồi** để phân loại đúng 1 trong 4 trạng thái:
   - **Không khả dụng:** dịch vụ Windows Defender đang tắt hoặc máy không có công cụ.
   - **Quét thất bại:** gặp lỗi hệ thống, tệp đang bị khóa hoặc hết thời gian chờ.
   - **Phát hiện mối đe dọa:** báo cảnh báo đỏ nổi bật trên thẻ tải.
   - **Không phát hiện mối đe dọa trong lần quét hiện tại:** gắn huy hiệu xanh thận trọng (không bao giờ khẳng định "an toàn tuyệt đối").
   Kết quả được lưu lại vào lịch sử và cập nhật thẳng lên thẻ tải.
3. **Bảo vệ lúc bạn bấm Mở file:** Nếu tệp đang mang cảnh báo phát hiện mối đe dọa, ứng dụng bật hộp thoại cảnh báo đỏ bắt bạn xác nhận rõ ràng trước khi mở; nếu tệp vẫn đang trong quá trình quét thì hỏi bạn có muốn đợi quét xong rồi mới mở hay không.
4. **Kiểm tra mã băm thủ công:** Khi bạn bấm nút **Mã băm** trên thẻ tệp và dán mã tham chiếu, ứng dụng tự nhận dạng độ dài (32 ký tự là MD5, 64 ký tự là SHA-256), tính toán ở nền rồi trả kết quả khớp hay không khớp ngay trên hộp thoại.
5. **Theo dõi hiệu năng, giao diện sáng/tối và đa ngôn ngữ:** Cứ mỗi nửa giây, ứng dụng tự đo tổng tốc độ mạng, phần trăm CPU thực tế của tiến trình và mức RAM tiêu thụ so với tổng RAM máy để đẩy lên vẽ 3 biểu đồ mượt mà. Khi bạn đổi giao diện sáng/tối/hệ thống hoặc chuyển ngôn ngữ Việt–Anh, toàn bộ màn hình chính, huy hiệu quét virus lẫn thực đơn chuột phải ở khay hệ thống đều đổi đồng bộ theo ngay.

```mermaid
flowchart TD
    A["Tải xong và vượt qua kiểm toán toàn vẹn"] --> B["Tính mã băm SHA-256 theo từng khối 1 MB"]
    B --> C["Đánh dấu Hoàn thành, xóa tệp tiến độ, phát chuông và hiện thông báo góc màn hình"]
    C --> D["Gọi ngầm Windows Defender ở chế độ chỉ quét, không tự xóa tệp"]
    D --> E["Đọc kết hợp cả mã thoát lẫn nội dung phản hồi để tránh báo nhầm"]
    E -->|"Dịch vụ tắt hoặc thiếu công cụ"| F["Defender không khả dụng"]
    E -->|"Lỗi lệnh hoặc tệp bị khóa bỏ qua"| G["Quét thất bại"]
    E -->|"Có danh sách mối đe dọa"| H["Cảnh báo đỏ và hỏi xác nhận trước khi mở tệp"]
    E -->|"Xác nhận không thấy mối đe dọa"| I["Không phát hiện mối đe dọa trong lần quét hiện tại"]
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
> *"Thưa thầy, ngay khi tải xong một tệp, ứng dụng tự động tính mã kiểm tra SHA-256 theo từng khối 1 MB để không tốn bộ nhớ, phát một tiếng chuông nhẹ của Windows, hiện thông báo góc màn hình và gọi công cụ dòng lệnh của Windows Defender ở chế độ chỉ quét không tự ý xóa tệp. Em đặc biệt xử lý hai tình huống dễ gây hiểu nhầm của công cụ quét: khi tệp bị khóa hoặc khi gặp lỗi hệ thống, mã thoát vẫn có thể trông giống như quét sạch hoặc phát hiện mã độc, nên em đọc kết hợp cả mã thoát lẫn nội dung chữ trả về và luôn hiển thị thận trọng là Không phát hiện mối đe dọa trong lần quét hiện tại, tuyệt đối không khẳng định an toàn tuyệt đối. Ở mục giám sát tốc độ, ứng dụng đo trực tiếp tốc độ mạng, CPU và RAM của tiến trình mỗi nửa giây để vẽ biểu đồ thời gian thực, đồng thời hỗ trợ đầy đủ giao diện sáng tối và song ngữ Việt Anh đồng bộ cả ở khay hệ thống."*
- **Mẹo chống lỗi khi demo:** Không bao giờ dùng mã độc thật để demo quét virus; nếu giảng viên hỏi tình huống phát hiện mối đe dọa, hãy mở phần giải thích bộ phân loại 4 trạng thái và nêu rõ lý do bảo vệ an toàn.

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
