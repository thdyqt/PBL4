# Những vấn đề cần chỉnh sửa, bổ sung

## A. Các yêu cầu bắt buộc

### 1. Sửa cách sử dụng thuật ngữ Zero-Copy

**Vị trí:** Mục 1.1.4, 2.4.2, 3.1.4 và Kết luận.

Đây là vấn đề kỹ thuật cần sửa đầu tiên.

Báo cáo gọi cơ chế sử dụng:

```csharp
FileStream.SetLength(totalBytes);
FileStream.Seek(offset, SeekOrigin.Begin);
FileStream.WriteAsync(...);
```

là Zero-Copy.

Tuy nhiên, đây không phải là cơ chế Zero-Copy theo nghĩa thông thường trong hệ điều hành và lập trình mạng.

Zero-Copy thường đề cập đến việc giảm hoặc loại bỏ các thao tác sao chép dữ liệu giữa những vùng nhớ trong quá trình truyền I/O, chẳng hạn thông qua các cơ chế như `sendfile`, `TransmitFile` hoặc các API tương ứng.

Trong khi đó, `FileStream.Seek` chỉ thay đổi vị trí ghi trong tệp.

`FileStream.WriteAsync` vẫn thực hiện truyền dữ liệu từ bộ đệm của ứng dụng đến hệ thống I/O.

Cách gọi chính xác hơn:

- Ghi trực tiếp vào tệp đích theo vị trí byte (Direct Segmented File Writing).
- Hoặc: Ghi tệp truy cập ngẫu nhiên, không cần ghép các tệp phân đoạn.

**Yêu cầu:**

- [ ] Sửa thuật ngữ Zero-Copy trong toàn bộ báo cáo.
- [ ] Giải thích sự khác biệt giữa:
  - Zero-Copy.
  - Buffered I/O.
  - Unbuffered I/O.
  - Random-access file writing.
- [ ] Làm rõ dữ liệu được sao chép qua những bộ đệm nào.
- [ ] Bổ sung sơ đồ đường đi dữ liệu từ socket đến ổ đĩa.
- [ ] Giải thích chính xác lợi ích của việc không cần ghép tệp tạm.

> **Đặc biệt:** Không nên tiếp tục khẳng định nhóm đã triển khai Zero-Copy nếu mã nguồn chỉ sử dụng `FileStream.Seek` và `WriteAsync`.

---

### 2. Kiểm tra lại cơ chế cấp phát trước dung lượng tệp

**Vị trí:** Mục 1.1.4 và 3.1.4.

Báo cáo khẳng định `FileStream.SetLength()`:

- Cấp phát trước một vùng cluster liên tục.
- Loại bỏ hoàn toàn phân mảnh.
- Kiểm tra được dung lượng trống ngay từ đầu.
- Bảo đảm đủ không gian cho toàn bộ tệp.

Những khẳng định này chưa chính xác.

`SetLength()` thay đổi kích thước logic của tệp, nhưng không bảo đảm dữ liệu được cấp phát trong một vùng vật lý liên tục.

Trên NTFS, kích thước logic và dung lượng thực sự đã cấp phát có thể khác nhau.

**Yêu cầu:**

- [ ] Phân biệt:
  - Logical file size.
  - Allocated size.
  - Valid data length.
- [ ] Giải thích `SetLength()` thực sự thực hiện những thao tác nào.
- [ ] Kiểm tra khả năng phân mảnh tệp sau khi cấp phát.
- [ ] Kiểm thử trên ổ đĩa có ít dung lượng trống.
- [ ] Kiểm thử trường hợp `SetLength()` thành công nhưng ghi dữ liệu sau đó thất bại.
- [ ] Không sử dụng ảnh Properties của Windows làm bằng chứng duy nhất cho việc cấp phát liên tục.

> Báo cáo hiện sử dụng ảnh thuộc tính tệp để kết luận dữ liệu đã được cấp phát liền mạch. Bằng chứng này chưa đủ.

---

### 3. Kiểm tra tính đúng đắn của thuật toán Work Stealing

**Vị trí:** Mục 2.4.2 và 3.1.3.

Nhóm sử dụng thuật toán chia đôi phân đoạn đang tải khi có Worker nhàn rỗi.

Trong đoạn mã:

```csharp
long next = Start + Interlocked.Read(ref _downloaded);
long remaining = _end - next + 1;
long splitPoint = next + remaining / 2;

_end = splitPoint - 1;
newSegment = new Segment(newIndex, splitPoint, oldEnd);
```

Về ý tưởng, thuật toán hợp lý.

Tuy nhiên, cần kiểm tra vấn đề đồng bộ giữa Worker đang tải và Worker thực hiện chia đoạn.

Tình huống cần xem xét:

- Worker A đang tải segment `[0, 999]`.
- Worker A đã tải đến byte 400.
- Worker B chia segment tại byte 700.
- Worker A vẫn đang có một HTTP response được yêu cầu đến byte 999.
- Worker B bắt đầu tải từ byte 700.

Nếu Worker A không cập nhật giới hạn đọc và ghi sau khi segment bị chia, hai Worker có thể ghi chồng lấn.

**Yêu cầu:**

- [ ] Làm rõ Worker A có kiểm tra lại `EndOffset` sau mỗi lần đọc hay không.
- [ ] Xác định cách xử lý HTTP response đã được mở trước khi chia segment.
- [ ] Kiểm tra khả năng hai Worker ghi cùng một vùng byte.
- [ ] Kiểm tra khả năng bỏ sót byte.
- [ ] Kiểm thử nhiều Worker đồng thời yêu cầu chia một segment.
- [ ] Kiểm thử khi một Worker bị lỗi ngay sau khi chia segment.
- [ ] Kiểm thử Pause trong lúc đang chia segment.
- [ ] Kết quả cần bổ sung: Bảng kiểm tra tính bao phủ của các segment trước và sau Work Stealing.

Các điều kiện bắt buộc:

$$\bigcup_i [Start_i, End_i] = [0, L-1]$$

và các khoảng không được chồng lấn.

> **Đặc biệt:** Cần chứng minh các điều kiện này vẫn đúng khi nhiều Worker hoạt động đồng thời.

---

### 4. Kiểm chứng cơ chế Resume sau mất điện

**Vị trí:** Mục 2.5 và 3.1.5.

Đây là một vấn đề rất quan trọng đối với ứng dụng tải tệp.

Nhóm sử dụng SQLite WAL kết hợp `.dlmeta` để lưu tiến độ.

Tuy nhiên, báo cáo khẳng định cơ chế này bảo đảm không mất dữ liệu ngay cả khi mất điện đột ngột.

Khẳng định đó chưa được chứng minh đầy đủ.

**Vấn đề:** Tiến độ ghi nhận trong SQLite có thể không tương ứng với dữ liệu thực sự đã được lưu bền vững trên ổ đĩa.

Ví dụ:

1. Worker ghi 1 MB dữ liệu.
2. `WriteAsync()` hoàn tất.
3. Metadata ghi nhận đã tải thêm 1 MB.
4. Hệ thống mất điện trước khi dữ liệu được ghi bền vững xuống thiết bị.
5. Khi khởi động lại, ứng dụng bỏ qua 1 MB đã được ghi nhận.
6. Kết quả là tệp có thể chứa dữ liệu không hợp lệ trong vùng đó.

Đặc biệt, báo cáo sử dụng:

```sql
PRAGMA journal_mode = WAL;
PRAGMA synchronous = NORMAL;
```

Cấu hình này có những đánh đổi về độ bền vững khi mất điện.

**Yêu cầu:**

- [ ] Phân biệt hoàn tất `WriteAsync()` với dữ liệu đã được ghi bền vững.
- [ ] Giải thích vai trò của `Flush()` và `Flush(true)`.
- [ ] Làm rõ thời điểm cập nhật metadata.
- [ ] Xác định cách khôi phục khi metadata đi trước dữ liệu.
- [ ] Kiểm thử cưỡng bức tắt tiến trình.
- [ ] Kiểm thử khởi động lại hệ điều hành.
- [ ] Nếu có điều kiện, kiểm thử mất nguồn trên môi trường thử nghiệm phù hợp.
- [ ] Bổ sung cơ chế xác minh lại dữ liệu đã tải trước khi Resume.

> **Đặc biệt:** Không nên khẳng định Resume chính xác từng byte sau mất điện nếu chỉ dựa vào con trỏ `DownloadedBytes`.

---

### 5. Làm rõ giới hạn của cơ chế ghi nguyên tử `.dlmeta`

**Vị trí:** Mục 3.1.5.

Nhóm sử dụng:

```csharp
File.WriteAllText(tmp, ...);

if (File.Exists(path))
    File.Replace(tmp, path, null);
else
    File.Move(tmp, path);
```

Cách làm này giúp giảm nguy cơ metadata bị ghi dở.

Tuy nhiên, cần phân biệt:

- Atomic replacement.
- Durability.
- Consistency giữa metadata và dữ liệu.
- Khả năng khôi phục sau mất điện.

`File.Replace()` không tự động chứng minh mọi dữ liệu liên quan đã được ghi bền vững xuống thiết bị.

**Yêu cầu:**

- [ ] Giải thích cơ chế ghi tệp tạm và thay thế.
- [ ] Kiểm tra khi ứng dụng bị dừng giữa các bước.
- [ ] Kiểm tra khi tệp `.tmp` tồn tại sau sự cố.
- [ ] Xác định cách lựa chọn metadata hợp lệ khi có nhiều phiên bản.
- [ ] Kiểm tra trường hợp SQLite và `.dlmeta` có tiến độ khác nhau.
- [ ] Bổ sung cơ chế phát hiện metadata bị hỏng.
- [ ] Nên bổ sung một bảng mô tả các tình huống lỗi và cách phục hồi.

---

### 6. Kiểm tra lại cơ chế HTTP Range và If-Range

**Vị trí:** Mục 1.2.2, 2.4.1 và 3.1.2.

Nhóm sử dụng HEAD và GET Range để xác định khả năng tải song song.

Tuy nhiên, cần làm rõ một số vấn đề.

- **Thứ nhất:** `Accept-Ranges` không phải là điều kiện duy nhất để xác định hỗ trợ Range. Một máy chủ có thể hỗ trợ Range dù không trả về `Accept-Ranges: bytes`. Ngược lại, ứng dụng vẫn phải kiểm tra kết quả thực tế của từng request.
- **Thứ hai:** Mỗi phản hồi HTTP 206 cần được xác minh. Không nên chỉ dựa vào mã trạng thái 206.

**Yêu cầu:**

- [ ] Kiểm tra `Content-Range`.
- [ ] Xác minh Start và End đúng với yêu cầu.
- [ ] Kiểm tra tổng kích thước tệp.
- [ ] Kiểm tra dữ liệu nhận không vượt quá giới hạn segment.
- [ ] Kiểm tra `Content-Encoding`.
- [ ] Xử lý trường hợp máy chủ trả HTTP 200 thay vì 206.
- [ ] Xử lý HTTP 416.
- [ ] Kiểm tra ETag yếu và ETag mạnh.
- [ ] Kiểm thử khi nội dung tệp thay đổi trong lúc đang tải.

> **Đặc biệt:** Cần kiểm tra cách xử lý khi một segment nhận HTTP 200 OK trong khi các segment khác đã tải thành công. Nếu ứng dụng không hủy và thiết lập lại trạng thái phù hợp, dữ liệu có thể bị ghi sai vị trí.

---

### 7. Kiểm tra cơ chế bảo vệ IPC giữa Browser Extension và Desktop

**Vị trí:** Mục 2.4.3 và 3.1.6.

Nhóm sử dụng máy chủ HTTP nội bộ tại `127.0.0.1:8989` và kiểm tra CORS Origin.

Tuy nhiên, CORS không phải là cơ chế xác thực danh tính của ứng dụng gửi request.

Báo cáo cho biết chỉ chấp nhận Origin có dạng:

- `chrome-extension://`
- `edge-extension://`

Cách kiểm tra này chưa đủ chặt chẽ nếu chỉ dựa vào tiền tố.

**Yêu cầu:**

- [ ] Làm rõ cách xác thực Browser Extension.
- [ ] Chỉ cho phép Extension ID đã đăng ký.
- [ ] Bổ sung token xác thực giữa Extension và Desktop.
- [ ] Kiểm thử request từ một tiến trình cục bộ không phải Extension.
- [ ] Kiểm thử request với Origin giả mạo.
- [ ] Giới hạn kích thước JSON.
- [ ] Kiểm tra URL đầu vào trước khi tạo tác vụ tải.
- [ ] Không ghi Cookie hoặc token nhạy cảm vào log.

> **Đặc biệt:** Cần đánh giá nguy cơ một chương trình khác trên cùng máy gửi request trực tiếp đến cổng 8989.

---

### 8. Kiểm tra việc xử lý Cookie và thông tin xác thực

**Vị trí:** Mục 1.3.3 và 3.1.6.

Nhóm cho biết Browser Extension gửi:

- URL.
- Cookie.
- Referrer.

đến ứng dụng Desktop.

Đây là các thông tin có thể chứa dữ liệu xác thực nhạy cảm.

**Yêu cầu:**

- [ ] Làm rõ Extension lấy Cookie bằng cách nào.
- [ ] Kiểm tra các quyền khai báo trong Manifest V3.
- [ ] Xác định phạm vi website được phép thu thập Cookie.
- [ ] Làm rõ Cookie có được lưu vào SQLite không.
- [ ] Kiểm tra nguy cơ lộ Cookie qua log.
- [ ] Bảo đảm Cookie chỉ được gửi đến đúng máy chủ đích.
- [ ] Kiểm thử redirect sang domain khác.
- [ ] Làm rõ cách xử lý Cookie hết hạn.

> **Đặc biệt:** Không nên chuyển tiếp toàn bộ Cookie sang mọi URL sau redirect.

---

### 9. Kiểm tra tính đúng đắn của cơ chế quét mã độc

**Vị trí:** Mục 3.1.6.

Nhóm sử dụng Microsoft Defender CLI:

```bash
MpCmdRun.exe -Scan -ScanType 3 -File "..." -DisableRemediation
```

Sau đó dựa vào Exit Code để kết luận tệp an toàn hoặc nguy hiểm.

Tuy nhiên, cần kiểm tra lại cách diễn giải mã thoát và trạng thái quét.

**Yêu cầu:**

- [ ] Kiểm tra mã thoát thực tế của `MpCmdRun.exe`.
- [ ] Phân biệt:
  - Quét hoàn tất và không phát hiện mã độc.
  - Phát hiện mã độc.
  - Quét thất bại.
  - Defender không khả dụng.
- [ ] Làm rõ tác dụng của `-DisableRemediation`.
- [ ] Kiểm tra khi Defender bị tắt.
- [ ] Kiểm tra khi tệp bị khóa.
- [ ] Bổ sung log quét thực tế.
- [ ] Không hiển thị “Tệp an toàn” chỉ vì không phát hiện mã độc.

Nên sử dụng thông báo:

> Không phát hiện mối đe dọa trong lần quét hiện tại.

Thay vì khẳng định tệp hoàn toàn an toàn.

---

## B. Các vấn đề cần chỉnh sửa về thực nghiệm

### 10. Kiểm chứng kết quả tăng tốc 7 đến 8 lần

**Vị trí:** Mục 3.2.2.

Báo cáo ghi:

| Phương pháp | Thời gian |
|---|---|
| Chrome | 1062 giây |
| DUT 1 luồng | 1015 giây |
| DUT 2 luồng | 528 giây |
| DUT 4 luồng | 276 giây |
| DUT 8 luồng | 148 giây |
| DUT 16 luồng | 132 giây |

Những số liệu này cho thấy mức cải thiện rất lớn.

Tuy nhiên, cần làm rõ:

- Có thực sự tải cùng một URL cuối cùng không?
- Có cùng máy chủ CDN không?
- Có cùng thời điểm thử nghiệm không?
- Có cùng giao thức HTTP không?
- Có cùng điều kiện mạng không?
- Có bị giới hạn tốc độ theo kết nối không?

**Yêu cầu:**

- [ ] Bổ sung URL thử nghiệm và thời điểm đo.
- [ ] Ghi nhận địa chỉ IP máy chủ.
- [ ] Ghi nhận HTTP version.
- [ ] Đo RTT thực tế.
- [ ] Đo băng thông khả dụng.
- [ ] Lặp lại từng cấu hình ít nhất năm lần.
- [ ] Công bố toàn bộ số liệu từng lần đo.
- [ ] Tính trung bình và độ lệch chuẩn.
- [ ] Thực hiện thử nghiệm theo thứ tự ngẫu nhiên để giảm ảnh hưởng thời điểm mạng.
- [ ] Bổ sung biểu đồ thời gian tải theo số luồng.

> **Quan trọng:** Cần phân biệt kết quả tăng tốc trong một điều kiện cụ thể với khả năng tăng tốc phổ quát của phần mềm.

---

### 11. Làm rõ cơ sở lý thuyết giải thích mức tăng tốc

**Vị trí:** Mục 1.2.1 và 3.2.2.

Báo cáo giải thích rằng tốc độ tải một kết nối bị giới hạn bởi:

$$Throughput \leq \frac{TCPWindow}{RTT}$$

Đây là một quan hệ có ý nghĩa trong những điều kiện nhất định.

Tuy nhiên, không thể sử dụng công thức này để kết luận rằng mọi kết nối TCP đơn đều bị giới hạn nghiêm trọng trên mạng có RTT cao.

TCP hiện đại có:

- Window Scaling.
- Receive Window Autotuning.
- Các thuật toán điều khiển tắc nghẽn.
- Các cơ chế tối ưu truyền dữ liệu.

**Yêu cầu:**

- [ ] Đo TCP Receive Window thực tế.
- [ ] Phân biệt giới hạn do TCP Window và giới hạn do máy chủ.
- [ ] Kiểm tra máy chủ có giới hạn tốc độ theo kết nối không.
- [ ] Bổ sung kết quả đo thông lượng một kết nối bằng công cụ độc lập.
- [ ] Giải thích tại sao Chrome chỉ đạt khoảng 3,5 MB/s.
- [ ] Không quy toàn bộ nguyên nhân cho RTT nếu chưa có bằng chứng.

---

### 12. Kiểm tra tính nhất quán của số liệu

**Vị trí:** Chương 2 và Chương 3.

Báo cáo có một số điểm chưa thống nhất.

- **Thứ nhất — Số luồng tối đa:** Mục tiêu đề tài ghi 1 đến 16 luồng. Phần yêu cầu chức năng ghi 1 đến 32 luồng. Use Case và giao diện ghi 1 đến 16 luồng.
  - **Yêu cầu:** Thống nhất giới hạn thực tế của phần mềm.
- **Thứ hai — Kích thước segment tối thiểu:** Phần mục tiêu đề cập ngưỡng 512 KB. Phần thuật toán có `MinSegmentSize` 256 KB. Work Stealing sử dụng `MinSplitSize` 512 KB.
  - Hai ngưỡng có thể phục vụ các mục đích khác nhau, nhưng cần giải thích rõ.
- **Thứ ba — Cấu hình số luồng tối ưu:** Báo cáo kết luận tám luồng là tối ưu, nhưng bảng thực nghiệm cho thấy 16 luồng có thời gian tải thấp hơn.
  - Cần làm rõ tiêu chí tối ưu:
    - Thời gian tải ngắn nhất.
    - Mức sử dụng CPU.
    - Số kết nối.
    - Mức tiêu thụ tài nguyên.
    - Hiệu quả tăng tốc trên mỗi kết nối.
  - Không nên sử dụng thuật ngữ “tối ưu” khi chưa xác định hàm mục tiêu.

---

### 13. Kiểm tra lại bảng đánh giá I/O

**Vị trí:** Bảng 8.

Báo cáo ghi:

- Ghi tệp tạm: 190,5 giây.
- Ghi trực tiếp: 148 giây.
- Mức cải thiện: 28,7%.

Tuy nhiên:

$$\frac{190.5 - 148}{190.5} \times 100\% \approx 22.31\%$$

Như vậy, nếu lấy thời gian phương pháp cũ làm cơ sở, mức giảm thời gian là khoảng 22,3%, không phải 28,7%.

Con số 28,7% tương ứng với tỷ lệ thời gian tiết kiệm so với thời gian của phương pháp mới.

**Yêu cầu:**

- [ ] Sửa lại cách tính phần trăm cải thiện.
- [ ] Ghi rõ mẫu số của công thức.
- [ ] Phân biệt giảm thời gian với tăng tốc độ.
- [ ] Bổ sung log đo thời gian ghép tệp.
- [ ] Làm rõ phương pháp ghi tệp tạm được dùng để đối chứng.
- [ ] Kiểm tra lại kết luận giảm 50% hao mòn SSD.

> **Đặc biệt:** Giảm lượng dữ liệu ghi ở tầng ứng dụng không đồng nghĩa trực tiếp với giảm đúng 50% hao mòn vật lý của SSD.

---

### 14. Bổ sung kiểm thử khi tệp nguồn thay đổi trong quá trình tải

**Vị trí:** Mục 2.4 và 3.1.

Nhóm tập trung vào việc kiểm tra ETag khi Resume.

Tuy nhiên, tệp nguồn có thể thay đổi ngay trong lúc các Worker đang tải song song.

**Yêu cầu:**

- [ ] Kiểm thử tệp nguồn bị thay đổi giữa các request Range.
- [ ] Kiểm thử ETag thay đổi.
- [ ] Kiểm thử `Last-Modified` thay đổi.
- [ ] Kiểm thử `Content-Length` thay đổi.
- [ ] Kiểm thử máy chủ trả dữ liệu không đúng `Content-Range`.
- [ ] Kiểm tra cơ chế hủy toàn bộ tác vụ khi phát hiện phiên bản không nhất quán.
- [ ] Cần chứng minh tất cả các segment thuộc cùng một phiên bản nội dung.

---

### 15. Bổ sung kiểm thử giới hạn băng thông

**Vị trí:** Mục 2.4.5 và 3.1.6.

Nhóm sử dụng Token Bucket để giới hạn tốc độ tải.

Tuy nhiên, báo cáo chưa có bảng thực nghiệm riêng chứng minh tính chính xác của chức năng này.

**Yêu cầu:**

- [ ] Kiểm thử với các giới hạn:
  - 1 MB/s.
  - 5 MB/s.
  - 10 MB/s.
- [ ] Ở các cấu hình:
  - Một tác vụ, một luồng.
  - Một tác vụ, tám luồng.
  - Hai tác vụ, mỗi tác vụ bốn luồng.
- [ ] Đo tốc độ trung bình trong ít nhất 60 giây.
- [ ] Cần kiểm tra giới hạn được áp dụng cho từng luồng, từng tác vụ hay toàn bộ ứng dụng.

---

### 16. Bổ sung kiểm thử hàng đợi và lập lịch

**Vị trí:** Mục 2.4.5, 2.4.6 và 3.1.6.

Nhóm đã triển khai hàng đợi và lập lịch, nhưng chưa có bằng chứng kiểm thử đầy đủ.

**Yêu cầu:**

- [ ] Thêm 10 tác vụ với giới hạn hai tác vụ đồng thời.
- [ ] Kiểm tra thứ tự FIFO.
- [ ] Kiểm tra khi một tác vụ thất bại.
- [ ] Kiểm tra khi người dùng hủy tác vụ.
- [ ] Kiểm tra khi thay đổi giới hạn số tác vụ.
- [ ] Kiểm tra khi đến giờ hẹn nhưng máy tính đang Sleep.
- [ ] Kiểm tra khi thay đổi giờ hệ thống.
- [ ] Kiểm tra khi ứng dụng được khởi động lại.
- [ ] Cần phân biệt lập lịch khi ứng dụng đang chạy với khả năng tự đánh thức máy tính để bắt đầu tải.

---

### 17. Kiểm tra chức năng FTP và Proxy

**Vị trí:** Mục 1.2.3 và 3.1.6.

Báo cáo mô tả hỗ trợ FTP và Proxy, nhưng phần thực nghiệm tập trung chủ yếu vào HTTP/HTTPS.

**Yêu cầu:**

- Đối với FTP:
  - [ ] Kiểm thử FTP Passive Mode.
  - [ ] Kiểm thử REST/RETR.
  - [ ] Kiểm thử Resume.
  - [ ] Kiểm thử nhiều kết nối đồng thời.
  - [ ] Kiểm thử khi máy chủ không hỗ trợ REST.
- Đối với Proxy:
  - [ ] Kiểm thử HTTP Proxy.
  - [ ] Kiểm thử HTTPS qua CONNECT.
  - [ ] Kiểm thử SOCKS5.
  - [ ] Kiểm thử Proxy yêu cầu xác thực.
  - [ ] Kiểm thử Proxy bị mất kết nối.

Nếu chưa kiểm thử đầy đủ, cần ghi rõ phạm vi hỗ trợ thực tế.

---

## IV. Các vấn đề cần chỉnh sửa về tính khoa học và hình thức

### 1. Rà soát các khẳng định chưa chính xác

| Nội dung hiện tại | Yêu cầu chỉnh sửa |
|---|---|
| Zero-Copy bằng `FileStream.Seek` | Ghi trực tiếp theo offset |
| `SetLength` loại bỏ hoàn toàn phân mảnh | Chỉ khẳng định thay đổi kích thước logic và có thể hỗ trợ chuẩn bị tệp |
| Resume không mất một byte | Giới hạn theo phạm vi kiểm thử |
| SQLite WAL bảo đảm tuyệt đối khi mất điện | Làm rõ điều kiện durability |
| Tăng tốc 7 đến 8 lần | Nêu rõ điều kiện thực nghiệm |
| Giảm 50% hao mòn SSD | Phân biệt lượng ghi logic và hao mòn vật lý |
| Tệp an toàn 100% khi hash khớp | Chỉ xác nhận khớp với mã băm tham chiếu |
| Hoàn thành 100% chức năng | Bổ sung minh chứng kiểm thử |

---

### 2. Bổ sung bảng kiểm thử chi tiết

Nên xây dựng bảng:

| Mã | Kịch bản | Kết quả mong đợi |
|---|---|---|
| TC01 | Server hỗ trợ Range | Tải đa luồng thành công |
| TC02 | Server không hỗ trợ Range | Chuyển về một luồng |
| TC03 | Server trả sai `Content-Range` | Từ chối dữ liệu |
| TC04 | Hai Worker chia cùng segment | Không chồng lấn byte |
| TC05 | Mất mạng khi tải 50% | Resume chính xác |
| TC06 | Tệp nguồn thay đổi | Không ghép dữ liệu khác phiên bản |
| TC07 | Metadata bị hỏng | Phát hiện và xử lý an toàn |
| TC08 | Giới hạn 5 MB/s | Tổng tốc độ tuân thủ giới hạn |
| TC09 | Proxy yêu cầu xác thực | Xử lý đúng |
| TC10 | Tệp tải bị phát hiện mã độc | Cảnh báo đúng trạng thái |

Mỗi kịch bản cần có:

- [ ] Điều kiện đầu vào.
- [ ] Các bước thực hiện.
- [ ] Kết quả mong đợi.
- [ ] Kết quả thực tế.
- [ ] Log hoặc minh chứng.
- [ ] Kết luận đạt/không đạt.

---

### 3. Bổ sung quá trình thực hiện PBL

Báo cáo hiện tập trung nhiều vào sản phẩm và công nghệ, chưa làm rõ đóng góp của từng thành viên.

**Yêu cầu:**

- [ ] Kế hoạch thực hiện.
- [ ] Phân công công việc.
- [ ] Tiến độ từng giai đoạn.
- [ ] Khó khăn kỹ thuật.
- [ ] Quá trình tìm lỗi và khắc phục.
- [ ] Minh chứng commit Git.
- [ ] Bài học kinh nghiệm.

Nên làm rõ thành viên nào trực tiếp xây dựng:

- HTTP Range Engine.
- Work Stealing.
- Resume.
- SQLite.
- Browser Extension.
- WebView2.
- Bộ kiểm thử.

---

### 4. Rà soát hình thức và tài liệu tham khảo

- [ ] Hoàn thiện thông tin trang bìa.
- [ ] Kiểm tra mục lục.
- [ ] Chuẩn hóa công thức toán học.
- [ ] Rà soát các bảng có số liệu không thống nhất.
- [ ] Bổ sung nguồn số liệu thống kê Internet.
- [ ] Kiểm tra lại các thuật ngữ kỹ thuật.
- [ ] Bổ sung thông tin phiên bản mã nguồn.
- [ ] Làm rõ công cụ đo và điều kiện thực nghiệm.
