# Báo cáo rà soát và hoàn thiện các phân hệ bán hàng

## Phạm vi và kết luận

Đã rà soát 7 phân hệ được giao: khách hàng, tiếp nhận, đơn thuốc, bán thuốc, hóa đơn, thanh toán, báo cáo. Trước thay đổi, phần lớn controller chỉ có action danh sách dùng chung, chưa có form và view thao tác; quy trình database đã có tiếp nhận, lập hóa đơn FEFO và thanh toán thành công, nhưng chưa lưu được nhiều lần thất bại để thử lại. 

| Phân hệ | Phân loại sau rà soát |
|---|---|
| Khách hàng | Đã bổ sung danh sách/tìm kiếm, thêm, sửa, chi tiết/lịch sử hóa đơn, xóa có kiểm tra liên kết. Quy tắc điện thoại trùng được kiểm tra ở ứng dụng vì schema hiện tại không có unique constraint cho điện thoại. |
| Tiếp nhận | Đã bổ sung tạo phiếu nhiều thuốc, chọn khách cũ/khách lẻ/khách mới, chi tiết, sửa và hủy trước khi lập hóa đơn. Procedure hiện có xác nhận phiếu ngay khi tạo. |
| Đơn thuốc | Đã bổ sung ghi nhận và cập nhật đơn theo phiếu tiếp nhận, chi tiết liều lượng/hướng dẫn do người dùng cung cấp. Không có chức năng chẩn đoán hoặc đề xuất điều trị. |
| Bán thuốc | Đã nối lập hóa đơn với `sp_LapHoaDon`; procedure kiểm tra lại thuốc đang kinh doanh, đơn thuốc và lô hợp lệ, phân bổ FEFO, khóa giao dịch. Hóa đơn chờ thanh toán chưa trừ kho. |
| Hóa đơn | Đã bổ sung tìm/lọc, chi tiết thuốc/lô/giá/thanh toán và hủy hóa đơn đang chờ thanh toán. Không sửa/xóa hóa đơn đã thanh toán. |
| Thanh toán | Đã bổ sung ghi nhận thành công/thất bại, cho thử lại; chỉ thành công mới đổi trạng thái hóa đơn và giảm tồn trong cùng transaction. Việc ghi nhận nhiều lần thanh toán thất bại được tích hợp trực tiếp vào script SQL chính. |
| Báo cáo | Đã bổ sung lọc ngày, doanh thu và hóa đơn từ giao dịch thành công, tiền nhập đã xác nhận, số lượng tồn hiện tại, thuốc bán theo số lượng/doanh thu, bảng doanh thu theo ngày và biểu đồ cùng nguồn dữ liệu. |

## Kiểm tra tích hợp với phân hệ kho/đăng nhập

- Thuốc bị ngừng kinh doanh sau khi tiếp nhận bị chặn lúc lập hóa đơn; procedure thanh toán cũng kiểm tra lại trạng thái thuốc.
- Lô hết hạn, tạm ngưng, hư hỏng hoặc chờ xử lý không được chọn để bán; SQL chỉ lấy lô `DangBan` còn hạn và có tồn.
- Lập hóa đơn phân bổ FEFO và không giảm tồn. Thanh toán thành công khóa hóa đơn/lô, kiểm tra đủ tồn rồi mới ghi giao dịch, trừ kho và xác nhận hóa đơn trong transaction.
- Hủy phiếu tiếp nhận/hóa đơn chỉ áp dụng trước khi thanh toán; không xóa dấu vết hóa đơn.
- Không sửa `AccountController`, `Security/AccessPolicy.cs` hoặc controller kho. Các route bán hàng tiếp tục dùng các luật quyền hiện có.
- Đã siết kiểm tra số lượng thuốc kê đơn: lượng yêu cầu không được vượt lượng trong đơn; điều kiện được kiểm tra lại trong procedure lập hóa đơn.

## Thay đổi file

- Controllers: `KhachHangController.cs`, `TiepNhanController.cs`, `DonThuocController.cs`, `BanThuocController.cs`, `HoaDonController.cs`, `ThanhToanController.cs`, `BaoCaoController.cs`.
- ViewModel mới: `Models/BanHangViewModels.cs`.
- Views mới: thư mục `Views/KhachHang`, `Views/TiepNhan`, `Views/DonThuoc`, `Views/BanThuoc`, `Views/HoaDon`, `Views/ThanhToan`; thêm `Views/BaoCao/ThongKe.cshtml`.
- Database: schema và dữ liệu được quản lý tập trung trong `QuanLyNhaThuoc.sql`, chỉ tạo 18 bảng gốc. Bán hàng trực tuyến dùng lại các bảng gốc; không còn migration tạo bảng riêng.
- Project/UI/docs: đăng ký file trong `.csproj`, mở rộng `Views/Shared/_Alerts.cshtml`, cập nhật `README.md` theo quy trình chỉ dùng script SQL chính. `Web.config` đang trỏ SQL Server mặc định cục bộ (`.`) theo môi trường hiện tại.

## Build và môi trường xác minh

- **PASS** — MSBuild Debug: tạo `bin/DoAnPTTK_QuanLiNhaThuoc.dll`.
- **BLOCKED** — compile Razor views bằng `MvcBuildViews=true`: ASP.NET compiler dừng ở cấu hình máy `C:\Windows\Microsoft.NET\Framework\v4.0.30319\Config\web.config`, không nạp được `System.Data.Entity.Design.AspNet.EntityDesignerBuildProvider` cho `.edmx`. Đây là giới hạn môi trường compile; không phải kết quả xác nhận view chạy được.
- **BLOCKED** — kết nối database từ môi trường thực thi: SQL Client trả `The target principal name is incorrect. Cannot generate SSPI context.` Vì vậy không chạy migration, SQL procedure hoặc kiểm tra luồng giao dịch trên DB thật.
- Không có kết quả PASS giả cho kiểm thử nghiệp vụ; ma trận dưới đây đang BLOCKED cho tới khi kết nối DB và chạy ứng dụng trong IIS Express/Visual Studio.

## Ma trận kiểm thử nghiệp vụ

`BLOCKED` nghĩa là chưa chạy được vì thiếu kết nối SQL Server; cột kết quả thực tế không khẳng định chức năng chạy thành công.

| Mã | Chức năng / dữ liệu và bước kiểm tra | Kết quả mong đợi | Kết quả thực tế | Trạng thái |
|---|---|---|---|---|
| KH-01 | Thêm tên và điện thoại hợp lệ; lưu khách hàng | Sinh mã, lưu và mở chi tiết | Chưa chạy; DB không kết nối | BLOCKED |
| KH-02 | Thêm khách thiếu tên | Báo lỗi, không ghi | Chưa chạy; DB không kết nối | BLOCKED |
| KH-03 | Thêm điện thoại đã có | Báo số trùng, không ghi | Chưa chạy; DB không kết nối | BLOCKED |
| KH-04 | Sửa tên/địa chỉ khách hiện có | Lưu thay đổi, giữ mã và lịch sử | Chưa chạy; DB không kết nối | BLOCKED |
| KH-05 | Tìm bằng tên, mã, số điện thoại | Danh sách lọc khớp | Chưa chạy; DB không kết nối | BLOCKED |
| KH-06 | Xóa khách có phiếu tiếp nhận/hóa đơn | Chặn xóa, giữ quan hệ | Chưa chạy; DB không kết nối | BLOCKED |
| TN-01 | Tiếp nhận khách cũ, nhiều thuốc gồm thuốc kê đơn | Tạo một phiếu và đủ chi tiết | Chưa chạy; DB không kết nối | BLOCKED |
| TN-02 | Tiếp nhận khách lẻ với thuốc không kê đơn | Tạo phiếu hợp lệ không có MaKH | Chưa chạy; DB không kết nối | BLOCKED |
| TN-03 | Tiếp nhận không có thuốc hoặc số lượng <= 0 | Từ chối và không ghi phiếu | Chưa chạy; DB không kết nối | BLOCKED |
| TN-04 | Chọn thuốc không tồn tại/ngừng kinh doanh | Từ chối ở validation/database | Chưa chạy; DB không kết nối | BLOCKED |
| TN-05 | Sửa phiếu `DaXacNhan`, chưa có hóa đơn | Cập nhật header và chi tiết nguyên tử | Chưa chạy; DB không kết nối | BLOCKED |
| TN-06 | Sửa/hủy phiếu đã lập hóa đơn | Từ chối, không đổi dữ liệu | Chưa chạy; DB không kết nối | BLOCKED |
| TN-07 | Hủy phiếu chưa lập hóa đơn | Chuyển `DaHuy`, không xóa lịch sử | Chưa chạy; DB không kết nối | BLOCKED |
| DT-01 | Ghi đơn cho toàn bộ thuốc kê trong phiếu | Lưu header và chi tiết liên kết | Chưa chạy; DB không kết nối | BLOCKED |
| DT-02 | Thiếu thuốc kê hoặc số lượng vượt yêu cầu | Báo lỗi, không lưu đơn | Chưa chạy; DB không kết nối | BLOCKED |
| DT-03 | Cập nhật đơn trước khi lập hóa đơn | Cập nhật chi tiết nguyên tử | Chưa chạy; DB không kết nối | BLOCKED |
| DT-04 | Sửa đơn sau khi lập hóa đơn | Từ chối sửa | Chưa chạy; DB không kết nối | BLOCKED |
| BH-01 | Lập hóa đơn đủ tồn từ phiếu hợp lệ | Hóa đơn chờ thanh toán, kho chưa giảm | Chưa chạy; DB không kết nối | BLOCKED |
| BH-02 | Yêu cầu số lượng vượt mọi lô hợp lệ | Rollback, không có hóa đơn dở dang | Chưa chạy; DB không kết nối | BLOCKED |
| BH-03 | Thuốc bị ngừng sau lúc tiếp nhận | Procedure lập hóa đơn từ chối | Chưa chạy; DB không kết nối | BLOCKED |
| BH-04 | Chỉ còn lô hết hạn | Không xuất lô đó | Chưa chạy; DB không kết nối | BLOCKED |
| BH-05 | Lô `TamNgung`/`HuHong`/`ChoXuLy` | Không xuất lô đó | Chưa chạy; DB không kết nối | BLOCKED |
| BH-06 | Một thuốc có nhiều lô đủ điều kiện | Chi tiết hóa đơn đi theo hạn gần trước (FEFO) | Chưa chạy; DB không kết nối | BLOCKED |
| BH-07 | Hai hóa đơn cùng dùng một lượng tồn | Không âm kho; giao dịch thiếu tồn bị rollback | Chưa chạy; DB không kết nối | BLOCKED |
| BH-08 | Thuốc bị ngừng sau lập hóa đơn, trước trả tiền | Procedure thanh toán từ chối thành công | Chưa chạy; DB không kết nối | BLOCKED |
| BH-09 | Hủy giao dịch trước thanh toán | Hóa đơn/phiếu hủy, tồn không đổi | Chưa chạy; DB không kết nối | BLOCKED |
| HD-01 | Lập hóa đơn từ phiếu hợp lệ | Liên kết khách, nhân viên, phiếu và chi tiết đúng | Chưa chạy; DB không kết nối | BLOCKED |
| HD-02 | Mở chi tiết hóa đơn | Hiện từng thuốc, lô, hạn, SL, giá, tổng | Chưa chạy; DB không kết nối | BLOCKED |
| HD-03 | Lọc mã/khách/trạng thái | Danh sách lọc đúng | Chưa chạy; DB không kết nối | BLOCKED |
| HD-04 | Hủy hóa đơn đã thanh toán | Từ chối, giữ chứng từ | Chưa chạy; DB không kết nối | BLOCKED |
| TT-01 | Giao dịch thành công, đủ tồn | Ghi thành công, hóa đơn trả tiền, giảm đúng lô | Chưa chạy; DB không kết nối | BLOCKED |
| TT-02 | Giao dịch thất bại | Ghi `ThatBai`, hóa đơn chờ, kho không đổi | Chưa chạy; DB không kết nối | BLOCKED |
| TT-03 | Thử lại sau lần thất bại | Lần sau thành công, chỉ giảm kho một lần | Chưa chạy; DB không kết nối | BLOCKED |
| TT-04 | Thanh toán hóa đơn đã trả tiền lần nữa | Từ chối giao dịch thứ hai | Chưa chạy; DB không kết nối | BLOCKED |
| TT-05 | Hủy hóa đơn chờ thanh toán | Ghi trạng thái hủy, không giảm tồn | Chưa chạy; DB không kết nối | BLOCKED |
| TT-06 | Lỗi thiếu tồn tại thời điểm thanh toán | Rollback cả giao dịch và hóa đơn vẫn chưa trả | Chưa chạy; DB không kết nối | BLOCKED |
| BC-01 | Chọn một ngày có giao dịch | Tổng khớp payment thành công ngày đó | Chưa chạy; DB không kết nối | BLOCKED |
| BC-02 | Chọn cả tháng | Tổng hợp đúng toàn bộ tháng | Chưa chạy; DB không kết nối | BLOCKED |
| BC-03 | Chọn khoảng ngày tùy ý | Áp dụng ngày đầu/cuối bao gồm cả ngày cuối | Chưa chạy; DB không kết nối | BLOCKED |
| BC-04 | Ngày bắt đầu sau ngày kết thúc | Báo lỗi, không hiểu thành khoảng hợp lệ | Chưa chạy; DB không kết nối | BLOCKED |
| BC-05 | Khoảng ngày không có dữ liệu | Hiện thông báo rỗng, không lỗi | Chưa chạy; DB không kết nối | BLOCKED |
| BC-06 | So doanh thu với payment thành công | Không cộng hóa đơn chờ/thất bại | Chưa chạy; DB không kết nối | BLOCKED |
| BC-07 | So tồn với `v_TonKho` | Tổng lượng và mã lô khớp database | Chưa chạy; DB không kết nối | BLOCKED |
| BC-08 | So biểu đồ với bảng doanh thu theo ngày | Giá trị cùng lấy từ một tập payment thành công | Chưa chạy; DB không kết nối | BLOCKED |

## Việc cần làm tại môi trường chạy thật

1. Sao lưu `QuanLyNhaThuoc`.
2. Xác nhận `Web.config` trỏ đúng SQL Server và tài khoản chạy IIS Express có quyền Windows Authentication; lỗi hiện tại là SSPI nên chưa xác minh được database có tồn tại hay không.
3. Nếu cần dựng lại database từ script SQL, hãy sao lưu dữ liệu trước: `QuanLyNhaThuoc.sql` sẽ DROP và tạo lại schema cùng dữ liệu mẫu. Script tạo 18 bảng nghiệp vụ, đồng thời dọn các bảng web riêng cũ nếu chúng còn tồn tại.
4. Chạy ứng dụng trong Visual Studio, hoàn tất ma trận BLOCKED và ghi kết quả thực tế trước khi bàn giao.
5. Nếu cần compile Razor tự động, cài/khôi phục Entity Framework Designer Build Provider tương thích với ASP.NET compiler của máy; build C# thông thường đã thành công.
