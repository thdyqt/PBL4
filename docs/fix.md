# NHỮNG VẤN ĐỀ QUAN TRỌNG CẦN CHỈNH SỬA LẦN 2

## A. CÁC YÊU CẦU BẮT BUỘC

### 1. Đánh giá lại kết luận về khả năng tăng tốc tải về

> **Đây là vấn đề quan trọng nhất của báo cáo.**

- **Vị trí:** Phần đánh giá hiệu năng.
- **Mức độ:** Bắt buộc.

Báo cáo có hai nhóm kết quả rất khác nhau:
- **Kết quả sơ bộ:**
  - Tăng tốc khoảng 7,18 lần.
  - Tăng tốc khoảng 8,05 lần.
- **Thử nghiệm có kiểm soát hơn** (30 lượt đo trên tệp 50 MiB): mức tăng tốc chỉ khoảng 1,03–1,08 lần (mức cải thiện chỉ khoảng 3–8%).

Đây là sự khác biệt rất lớn.

#### Vấn đề
Không thể lấy kết quả tăng tốc 7–8 lần để đại diện cho hiệu năng chung nếu phép đo có kiểm soát chỉ cho thấy mức cải thiện nhỏ.

Cần phân tích nguyên nhân:
1. Máy chủ có giới hạn tốc độ mỗi kết nối không?
2. Máy chủ có giới hạn tổng băng thông theo IP không?
3. Có sử dụng cùng một tệp và cùng máy chủ không?
4. Có ảnh hưởng của bộ nhớ đệm không?
5. Các phép thử có được thực hiện xen kẽ để giảm sai lệch theo thời gian không?
6. Số kết nối có giống nhau giữa các lượt thử không?
7. Có tính cả thời gian khởi tạo kết nối và hoàn tất tệp không?

#### Yêu cầu chỉnh sửa
Bổ sung bảng tổng hợp:

| Cấu hình | Số lần thử | Thời gian trung vị | Tốc độ trung bình | Mức tăng tốc |
| :--- | :---: | :---: | :---: | :---: |
| 1 kết nối | ≥10 | Đo thực tế | Đo thực tế | 1,00× |
| 2 kết nối | ≥10 | Đo thực tế | Đo thực tế | Tính toán |
| 4 kết nối | ≥10 | Đo thực tế | Đo thực tế | Tính toán |
| 8 kết nối | ≥10 | Đo thực tế | Đo thực tế | Tính toán |
| 16 kết nối | ≥10 | Đo thực tế | Đo thực tế | Tính toán |

Nên thử ít nhất hai môi trường:
- Máy chủ không giới hạn tốc độ theo từng kết nối.
- Máy chủ có giới hạn tốc độ theo từng kết nối.

Nếu sử dụng máy chủ thử nghiệm tự quản lý, cần công bố cấu hình giới hạn băng thông.

**Yêu cầu quan trọng:** Sửa phần kết luận để phản ánh kết quả thực nghiệm có kiểm soát, không sử dụng kết quả sơ bộ như bằng chứng tăng tốc phổ quát.

---

### 2. Đánh giá lại kết luận về hiệu quả ghi đĩa

- **Vị trí:** Phần đánh giá Disk I/O.
- **Mức độ:** Bắt buộc.

Báo cáo có nhận định về lợi ích của việc ghi trực tiếp thay vì tải các phần riêng rồi hợp nhất. Tuy nhiên, phép thử đĩa có kiểm soát trên dữ liệu 1 GiB cho kết quả:
- Hợp nhất dữ liệu: khoảng 1,922 giây.
- Ghi trực tiếp: khoảng 5,319 giây.
- Đồng bộ bổ sung: khoảng 0,555 giây.

#### Vấn đề
Các số liệu này chưa chứng minh ghi trực tiếp nhanh hơn trong mọi trường hợp. Đồng thời, cần phân biệt:
- Thời gian tải dữ liệu từ mạng.
- Thời gian ghi từng phần.
- Thời gian hợp nhất.
- Thời gian đồng bộ xuống đĩa.
- Tổng thời gian hoàn thành.

Việc không cần hợp nhất không đồng nghĩa chi phí I/O bằng 0.

#### Yêu cầu
1. Đo tổng thời gian hoàn thành của hai phương pháp.
2. Sử dụng cùng kích thước tệp.
3. Sử dụng cùng thiết bị lưu trữ.
4. Kiểm soát ảnh hưởng của bộ nhớ đệm.
5. Đo lượng dữ liệu thực tế được ghi.
6. Phân biệt ghi logic và ghi vật lý.
7. Không khẳng định giảm 50% hao mòn ổ đĩa nếu chưa có bằng chứng.

---

### 3. Hoàn thiện kiểm tra tính toàn vẹn khi máy chủ thay đổi nội dung

- **Vị trí:** HTTP Range và Resume.
- **Mức độ:** Bắt buộc.

Đây là vấn đề trực tiếp ảnh hưởng đến độ tin cậy của sản phẩm.

#### Tình huống
Giả sử ứng dụng tải tệp 1 GiB bằng tám kết nối. Sau khi tải được 500 MiB, máy chủ cập nhật tệp tại cùng URL. Ứng dụng tiếp tục tải các phần còn lại.

Nếu không kiểm tra phiên bản tài nguyên, tệp cuối cùng có thể chứa:
- 500 MiB của phiên bản cũ.
- 524 MiB của phiên bản mới.

Tệp có thể đủ kích thước nhưng không hợp lệ.

#### Yêu cầu
1. Kiểm tra `ETag` và `Last-Modified`.
2. Ưu tiên Strong `ETag` khi xác thực tài nguyên.
3. Sử dụng `If-Range` phù hợp.
4. Xử lý khi máy chủ trả HTTP `200` thay vì `206`.
5. Xử lý khi `Content-Range` không đúng.
6. Hủy hoặc tải lại khi không chứng minh được tính nhất quán.
7. Kiểm tra SHA-256 nếu có giá trị băm tin cậy.

---

### 4. Hoàn thiện kiểm tra dữ liệu khi Resume

- **Vị trí:** Phần Crash Recovery.
- **Mức độ:** Bắt buộc.

Báo cáo mô tả cơ chế kiểm tra một phần dữ liệu ở cuối vùng đã tải, với phạm vi khoảng 64 KiB. Cơ chế này có giá trị trong việc phát hiện một số lỗi ghi hoặc sai lệch dữ liệu gần checkpoint. Tuy nhiên, nó không thể phát hiện mọi lỗi xảy ra ở những vùng dữ liệu trước đó.

#### Yêu cầu
Tạo các tình huống:
1. Thay đổi một byte ở đầu tệp.
2. Thay đổi một byte ở giữa tệp.
3. Thay đổi một byte ở cuối tệp.
4. Làm hỏng metadata.
5. Dừng tiến trình ngay sau khi cập nhật metadata.
6. Dừng tiến trình khi dữ liệu chưa được đồng bộ xuống đĩa.
7. Thay đổi nội dung trên máy chủ trước khi Resume.

Với mỗi trường hợp, ghi rõ:
- Lỗi có được phát hiện không?
- Ứng dụng tiếp tục hay tải lại?
- Tệp cuối cùng có đúng SHA-256 không?
- Có mất dữ liệu đã tải hợp lệ không?

---

### 5. Khắc phục lỗi lập lịch tải

- **Vị trí:** Phần kiểm thử Scheduler.
- **Mức độ:** Bắt buộc.

Báo cáo đã nhận diện tình huống khởi động lại ứng dụng trong cùng phút có thể làm tác vụ được kích hoạt lại. Đồng thời, việc đánh thức máy từ Sleep chưa được xử lý đầy đủ.

#### Yêu cầu
1. Lưu trạng thái thực hiện của từng lịch.
2. Tránh kích hoạt trùng cùng một lần chạy.
3. Kiểm thử khởi động lại ứng dụng trước và sau thời điểm lịch.
4. Kiểm thử Windows Sleep/Resume.
5. Kiểm thử thay đổi giờ hệ thống.
6. Kiểm thử lịch khi ứng dụng không chạy.

Cần xác định rõ chính sách:
- Bỏ qua tác vụ đã quá hạn.
- Chạy bù khi ứng dụng khởi động.
- Chạy đúng một lần cho mỗi lịch.

---

### 6. Làm rõ phạm vi hỗ trợ FTP và Proxy

- **Vị trí:** Phần kiểm thử FTP/Proxy.
- **Mức độ:** Bắt buộc làm rõ, không bắt buộc mở rộng chức năng.

Báo cáo ghi nhận:
- SOCKS5 chưa được hỗ trợ.
- FTP `REST` có trường hợp nhận phản hồi `502`.
- HTTPS qua HTTP `CONNECT` Proxy mới được kiểm chứng một phần.

Nhóm cần lựa chọn một trong hai hướng:

- **Hướng 1: Hoàn thiện chức năng**
  - Xử lý FTP `REST` không được hỗ trợ.
  - Kiểm thử HTTP `CONNECT` Proxy.
  - Kiểm thử Proxy Authentication.
  - Bổ sung SOCKS5 nếu thực sự thuộc phạm vi sản phẩm.

- **Hướng 2: Thu hẹp phạm vi hỗ trợ**
  - Không quảng bá SOCKS5 nếu chưa triển khai.
  - Ghi rõ giới hạn FTP Resume.
  - Phân biệt HTTP Proxy và HTTPS qua `CONNECT`.
  - Hiển thị thông báo khi cấu hình không được hỗ trợ.

> *Ghi chú: Với PBL4, nên nghiêng về hướng 2 nếu thời gian còn hạn chế.*

---

### 7. Kiểm chứng an toàn của cơ chế IPC

- **Vị trí:** Phần kiểm thử IPC.
- **Mức độ:** Bắt buộc làm rõ mô hình bảo mật.

Nhóm cần kiểm tra thêm:
1. Tiến trình khác cùng tài khoản Windows có thể truy cập IPC không?
2. Token xác thực được lưu ở đâu?
3. Token có thể bị đọc từ tệp cấu hình không?
4. Có giới hạn quyền truy cập Named Pipe không?
5. Có kiểm tra kích thước thông điệp không?
6. Khi ứng dụng nhận không hoạt động, Extension xử lý thế nào?

Đặc biệt, cần phân biệt bảo vệ trước tiến trình thuộc tài khoản Windows khác với tiến trình độc hại chạy dưới cùng tài khoản.

---

### 8. Bổ sung bằng chứng cho các chỉ tiêu phi chức năng

- **Vị trí:** Phần tổng hợp kết quả.
- **Mức độ:** Bắt buộc chỉnh sửa cách diễn giải.

Báo cáo có những nhận định như:
- Hoàn thành 100%.
- Giao diện đạt 60 FPS.

Tuy nhiên, chưa có bằng chứng đo lường đầy đủ tương ứng.

#### Yêu cầu
- **Đối với tỷ lệ hoàn thành:**
  - Công bố tổng số tác vụ.
  - Số thành công.
  - Số thất bại.
  - Số bị hủy.
  - Số phải thử lại.
- **Đối với giao diện:**
  - Đo thời gian phản hồi khi thêm tác vụ.
  - Đo độ trễ nút Pause/Resume.
  - Đo độ trễ khi cập nhật 50–100 tác vụ.
  - Nếu khẳng định 60 FPS, cần đo frame time hoặc FPS thực tế.

---

## V. CÁC NỘI DUNG NÊN BỔ SUNG

### 1. Kiểm thử Windows Defender
Nhóm đã thực hiện bảy tình huống kiểm thử. Tuy nhiên, cần phân biệt lỗi truy cập tệp được mô phỏng với việc Windows Defender thực sự cách ly tệp.

Nên bổ sung kiểm thử an toàn bằng tệp thử nghiệm **EICAR** trong môi trường được phép, hoặc ghi rõ chưa kiểm chứng tình huống Defender thực sự phát hiện và cách ly. **Không nên sử dụng mã độc thật.**

### 2. Kiểm thử giới hạn tốc độ trong điều kiện tải song song
Nên đo các mức:
- 1 kết nối.
- 4 kết nối.
- 8 kết nối.
- 16 kết nối.

Với giới hạn:
- 2 MiB/s.
- 5 MiB/s.
- 10 MiB/s.

Cần kiểm tra tổng tốc độ của tất cả kết nối, không chỉ từng kết nối riêng lẻ.

### 3. Đối chiếu với công cụ tải về khác
Báo cáo đã có phép đo đối chứng với `curl`. Nên phân biệt rõ:
- `curl` một kết nối.
- DUT Download Accelerator một kết nối.
- DUT Download Accelerator nhiều kết nối.

Không nên diễn giải kết quả so với `curl` thành kết quả so với Chrome nếu không đo Chrome trực tiếp.

### 4. Chuẩn hóa thông tin môi trường kiểm thử
Cần công bố:
- Phiên bản Windows.
- CPU.
- RAM.
- Loại ổ đĩa.
- Loại kết nối mạng.
- Tốc độ đường truyền.
- Máy chủ HTTP.
- Kích thước tệp.
- Số kết nối.
- Cấu hình giới hạn băng thông.
- Phiên bản mã nguồn.

Nhóm đã bổ sung thông tin quản lý mã nguồn với commit `824d052` và 98 commit trong quá trình thực hiện. Nên gắn kết quả kiểm thử cuối cùng với đúng phiên bản mã nguồn được bàn giao.