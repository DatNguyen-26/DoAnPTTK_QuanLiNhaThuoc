# Quản lý nhà thuốc Dược Tâm An · Nhóm 11

Ứng dụng web quản lý nhà thuốc: tiếp nhận khách, đơn thuốc, bán hàng, thanh toán,
kho (thuốc, lô, nhà cung cấp, nhập thuốc, kiểm kê, điều chỉnh tồn), báo cáo và phân quyền người dùng.

## 1. Công nghệ

- ASP.NET MVC (.NET Framework), Razor, Visual Studio 2026
- SQL Server, truy cập dữ liệu bằng ADO.NET (`SqlHelper`, `SqlReadRepository`, `SqlWriteRepository`)
  và stored procedure cho các nghiệp vụ nhiều bước. `Model1.edmx` chỉ dùng để giữ connection string.
- Mật khẩu băm PBKDF2-SHA256 (100.000 vòng, salt riêng mỗi tài khoản)

## 2. Cài đặt và chạy

1. Mở SQL Server Management Studio, chạy file `QuanLyNhaThuoc.sql`.
   **Cảnh báo:** script xóa (DROP) toàn bộ bảng cũ rồi tạo lại và nạp dữ liệu mẫu. Không chạy trên DB đang có dữ liệu thật.
2. Mở `DoAnPTTK_QuanLiNhaThuoc.slnx` bằng Visual Studio 2026 và đặt `DoAnPTTK_QuanLiNhaThuoc` làm Startup Project.
3. Khôi phục NuGet packages nếu Visual Studio yêu cầu.
4. Trong `Web.config`, sửa connection string tên `QuanLyNhaThuocEntities` cho đúng tên máy chủ SQL Server của bạn
   (giữ nguyên dạng chuỗi Entity Framework, ứng dụng tự lấy phần ProviderConnectionString).
5. File `QuanLyNhaThuoc.sql` là nguồn schema và dữ liệu duy nhất, gồm đúng 18 bảng nghiệp vụ gốc. Các chức năng bán hàng trực tuyến dùng lại `TaiKhoan`, `PhieuTiepNhan`, `ChiTietPhieuTiepNhan`, `DonThuoc` và `ChiTietDonThuoc`; không cần chạy migration hay tạo bảng bổ sung.
   **Lưu ý:** script tạo lại cấu trúc và nạp dữ liệu mẫu, vì vậy chỉ chạy khi đã sao lưu và chấp nhận thay thế dữ liệu trong database đích.
6. Chạy bằng IIS Express (F5).

Khách hàng và nhân viên đều đăng nhập tại `/Account/Login`. Khách chưa có tài khoản có thể đăng ký tại `/Account/Register` hoặc dùng liên kết đăng ký trên trang bán hàng.


## 3. Tài khoản demo

Sau khi chạy script SQL, các tài khoản nhân viên mẫu có mật khẩu demo (đã lưu hash PBKDF2 trong bảng `TaiKhoan`). Thông tin đăng nhập cần được trao đổi riêng, không lưu trong tài liệu công khai.

| Tên đăng nhập | Vai trò |
|---|---|
| admin | Quản lý |
| kho01 | Nhân viên kho |
| banhang01 | Nhân viên bán hàng |
| duocsi01 | Dược sĩ |

## 4. Cấu trúc và khung giao diện chung

- `Controllers/` bộ điều khiển. Nhóm danh mục (`ThuocController`, `LoThuocController`, `NhaCungCapController`,
  `NhanVienController`, `TaiKhoanController`) kế thừa `DanhMucControllerBase`.
  `ModuleController` là màn hình đọc cũ, giữ lại nhưng menu không còn trỏ tới.
- `DataAccess/` `SqlHelper`, `SqlReadRepository` (chỉ đọc), `SqlWriteRepository` (transaction, sinh mã tự động `NextCode`), `KiemKeQueries`.
- `Models/` ViewModel. `DanhMucViewModels.cs` chứa ViewModel và nhãn trạng thái của nhóm danh mục.
- `Security/` `AccessPolicy` (bảng phân quyền), `AppAuthorizeAttribute` (bộ lọc áp dụng toàn ứng dụng), `CurrentUser`, `PasswordHasher`.
- `Views/Shared/_Layout.cshtml`, `Content/Site.css`: layout, sidebar, header và stylesheet chung.
- `Views/Shared/_KhoStyles.cshtml`: CSS dùng chung cho các trang kho và danh mục.
  `_Alerts.cshtml` hiển thị thông báo; `_PostButton.cshtml` là nút thao tác POST (xóa, đổi trạng thái) có token chống giả mạo.
- `Views/Shared/DataPage.cshtml`: bảng dữ liệu chung cho các màn hình đọc (`UiPageViewModel`).
- Dashboard và báo cáo: `BaoCaoController`, `Views/BaoCao/Index.cshtml`.

## 5. Phân quyền

Vai trò trong DB (`NhanVien.VaiTro`) được ánh xạ như sau: `QuanLy` → Quản lý, `NhanVienKho` → Kho,
`NhanVienBanHang` → Nhân viên bán hàng, `DuocSi` → Dược sĩ. Mọi quy tắc nằm trong `Security/AccessPolicy.cs`.

| Chức năng | Quản lý | Kho | Nhân viên (bán hàng, dược sĩ) |
|---|---|---|---|
| Dashboard | ✔ | ✔ | ✔ |
| Báo cáo doanh thu | ✔ | | |
| Khách hàng, tiếp nhận, đơn thuốc, bán thuốc, hóa đơn, thanh toán, đơn online | ✔ | | ✔ |
| Duyệt yêu cầu đơn thuốc trực tuyến | ✔ | | Dược sĩ |
| Thuốc: xem danh sách | ✔ | ✔ | ✔ |
| Thuốc: thêm, sửa, xóa, ngừng kinh doanh | ✔ | | |
| Lô thuốc, nhà cung cấp, nhập thuốc, kiểm kê, điều chỉnh tồn | ✔ | ✔ | |
| Duyệt hoặc trả phiếu kiểm kê | ✔ | | |
| Nhân viên, tài khoản | ✔ | | |

Vai trò được nạp vào phiên lúc đăng nhập, nên đổi vai trò của một người có hiệu lực ở lần đăng nhập kế tiếp của người đó.
Tài khoản bị khóa hoặc nhân viên đã nghỉ làm thì không đăng nhập được nữa.

## 6. Chức năng danh mục

- **Thuốc**: thêm, sửa, tìm kiếm, lọc trạng thái. Dùng "Ngừng KD" thay cho xóa khi thuốc đã có phát sinh;
  chỉ xóa được thuốc chưa dùng ở đâu. Chặn trùng (tên + hàm lượng + dạng bào chế).
  Thuốc ngừng kinh doanh không nhập thêm và không tiếp nhận mới được.
- **Lô thuốc**: tạo lô (tồn = 0), sửa số lô, hạn sử dụng, vị trí, trạng thái. Cảnh báo lô sắp hết hạn (trong 90 ngày) và quá hạn;
  có nút "Cập nhật lô hết hạn". Không đặt "Đang bán" cho lô đã quá hạn. Chỉ xóa được lô tồn 0 và chưa có phát sinh.
  Tồn kho chỉ thay đổi qua nhập thuốc, bán hàng, kiểm kê và điều chỉnh.
- **Nhà cung cấp**: thêm, sửa, xóa (khi chưa có phiếu nhập). Số điện thoại bắt buộc và duy nhất.
- **Nhân viên**: thêm, sửa, đổi vai trò, cho nghỉ hoặc đi làm lại, xóa (khi chưa có phát sinh và chưa có tài khoản).
  Không thể tự hạ quyền, tự cho nghỉ hoặc tự xóa.
- **Tài khoản**: cấp tài khoản cho nhân viên đang làm và chưa có tài khoản, đổi tên đăng nhập, khóa hoặc mở khóa,
  đặt lại mật khẩu, xóa. Mật khẩu 8–100 ký tự, có cả chữ và số. Không thể tự khóa hoặc tự xóa tài khoản của mình.

Mã (`THUOCxxx`, `LOxxx`, `NCCxxx`, `NVxxx`, `TKxxx`) được sinh tự động trong transaction nên không bị trùng khi nhiều người thao tác cùng lúc.

Các màn bán hàng (khách hàng, tiếp nhận, đơn thuốc, bán thuốc, hóa đơn, thanh toán) do Đạt phụ trách;
CSDL cung cấp sẵn các stored procedure `sp_TiepNhanKhachHang`, `sp_LapHoaDon`, `sp_XacNhanThanhToan`.
Nhập thuốc, kiểm kê và điều chỉnh tồn dùng `sp_XacNhanPhieuNhap`, `sp_GuiPhieuKiemKe`, `sp_DuyetPhieuKiemKe`, `sp_DieuChinhTonKho`.

## 7. Quy ước để tích hợp module mới

1. Tạo Controller trong `Controllers/` theo tên nghiệp vụ, action mặc định là `Index`.
   Controller danh mục có thêm/sửa/xóa nên kế thừa `DanhMucControllerBase`.
2. Tạo view trong `Views/<Controller>/`; view tự dùng layout từ `Views/_ViewStart.cshtml`.
   Không tạo layout hoặc sidebar riêng cho module.
3. Thêm mục menu trong `_Layout.cshtml` bằng helper `Nav` hoặc `ControllerNav`, và **thêm luật vào `AccessPolicy.cs`**.
   Controller không có luật thì mọi người đã đăng nhập đều vào được.
4. Dùng ViewModel riêng (hoặc `UiPageViewModel`) cho màn hình; không đặt SQL trong Razor View.
5. Truy vấn chỉ đọc dùng `SqlReadRepository`. Ghi dữ liệu dùng `SqlWriteRepository` trong transaction,
   mã mới sinh bằng `NextCode`. Mọi giá trị đầu vào truyền bằng `SqlParameter`, không nối chuỗi SQL.
6. Mọi action POST phải có `[ValidateAntiForgeryToken]` và form có `@Html.AntiForgeryToken()`.
7. Nếu thêm file bằng tay (không qua Add → New Item) vào project MVC kiểu cũ, thêm đường dẫn vào `.csproj`
   ở nhóm `Compile` hoặc `Content` tương ứng, hoặc chuột phải file → Include In Project.
8. Dùng chung `Content/Site.css`, `_KhoStyles.cshtml` và JavaScript chung.

## 8. Kịch bản kiểm thử nhanh

1. Đăng nhập `admin` → Thuốc → thêm thuốc mới → thấy mã tiếp theo (ví dụ `THUOC007`).
2. Thêm lại đúng thuốc đó → báo trùng.
3. Lô thuốc → thêm lô cho thuốc vừa tạo (tồn 0) → Nhập thuốc → lập phiếu, thêm dòng, xác nhận → tồn tăng.
4. Sửa lô, đặt hạn sử dụng trong quá khứ cùng trạng thái "Đang bán" → bị chặn.
5. Xóa lô đang có tồn → bị chặn. Xóa thuốc đã có lô → báo nên dùng "Ngừng KD".
6. Nhà cung cấp → thêm NCC trùng số điện thoại → báo lỗi. Xóa NCC đã có phiếu nhập → bị chặn.
7. Nhân viên → thêm nhân viên mới → Tài khoản → cấp tài khoản → đăng nhập bằng tài khoản mới ở trình duyệt khác.
8. Khóa tài khoản đó → đăng nhập lại bị từ chối. Đặt lại mật khẩu → đăng nhập bằng mật khẩu mới.
9. Với `admin`: tự hạ vai trò, tự khóa, tự xóa → đều bị chặn.
10. Đăng nhập `kho01`: thấy Thuốc (chỉ xem), Lô thuốc, Nhà cung cấp; không thấy Nhân viên, Tài khoản.
    Gõ trực tiếp `/TaiKhoan` → trang "không có quyền".
11. Đăng nhập `banhang01`: không vào được Lô thuốc, Nhà cung cấp, Nhập thuốc.

## 9. Checklist trước khi bàn giao

- [ ] Nếu bản bàn giao dùng ngoài môi trường demo: đổi mật khẩu của các tài khoản mẫu sang mật khẩu riêng
      (Tài khoản → Đặt lại MK) hoặc xóa các tài khoản mẫu sau khi đã cấp tài khoản thật.
- [ ] Sao lưu DB (file `.bak`) trước khi chạy lại `QuanLyNhaThuoc.sql`, vì script xóa toàn bộ dữ liệu cũ.
- [ ] Kiểm tra connection string `QuanLyNhaThuocEntities` trỏ đúng máy chủ của môi trường triển khai.
- [ ] Build Release và chạy lại toàn bộ kịch bản ở mục 8.

## 10. Hạn chế đã biết

- Bảng `NhaCungCap` chưa có cột trạng thái, nên không thể "ngừng hợp tác"; chỉ xóa được khi chưa có phiếu nhập.
- Danh sách chỉ hiển thị tối đa 500 dòng (chưa phân trang).
- Giới hạn đăng nhập sai (5 lần trong 5 phút) lưu trong bộ nhớ ứng dụng, khởi động lại ứng dụng là mất.
- Đơn giá thuốc tính theo đồng, số nguyên.
- Vai trò chỉ được đọc lúc đăng nhập, nên người đang đăng nhập giữ quyền cũ cho tới khi đăng xuất.

## 11. Website bán hàng trực tuyến

- Trang chủ `/` mở khu vực khách hàng; `/Storefront` tra cứu thuốc đang kinh doanh, lọc theo tên, nhà sản xuất, khoảng giá, sắp xếp và phân trang. Tồn khả dụng chỉ tính lô đang bán, còn hạn, sau khi trừ số lượng đang nằm trong hóa đơn chờ thanh toán và đơn trực tuyến chờ xác nhận.
- Khách có thể xem chi tiết, tạo tài khoản riêng, đăng nhập, sửa thông tin cá nhân/địa chỉ thường dùng, đổi mật khẩu, thêm thuốc không kê đơn vào giỏ, gửi đơn và xem lịch sử/trạng thái đơn. Tài khoản khách được lưu riêng trong `TaiKhoan` với liên kết khách hàng qua `MaKH`; tài khoản nhân viên dùng `MaNV`.
- Khách có thể gửi tài liệu đơn thuốc cho sản phẩm kê đơn; chỉ nhận PDF/JPEG/PNG tối đa 5 MB. Dược sĩ hoặc quản lý xem/tải tài liệu trong khu vực được bảo vệ và có thể xác minh, từ chối hoặc yêu cầu bổ sung; hệ thống lưu người xử lý và lịch sử. Xác minh tài liệu không tự tạo đơn mua hoặc tự cho phép bán thuốc kê đơn.
- Gửi đơn chỉ tạo trạng thái `ChoXacNhan`, lưu giá tại thời điểm đặt và lịch sử; không trừ tồn, không coi phương thức chuyển khoản là thanh toán thành công. Giỏ hàng là session trên trình duyệt và cần đặt lại nếu phiên hết hạn.
- Nhân viên bán hàng/dược sĩ/quản lý dùng mục “Đơn trực tuyến” để xác nhận. Hệ thống tạo phiếu tiếp nhận và hóa đơn qua stored procedure hiện có; procedure áp dụng FEFO và từ chối nếu thiếu lô hợp lệ. Thanh toán vẫn do quy trình nhà thuốc ghi nhận. Chỉ được hoàn tất đơn sau khi hóa đơn đã thanh toán; hủy đơn đã thanh toán bị chặn.
- Thuốc kê đơn bị chặn khỏi giỏ/checkout, kể cả sau khi tài liệu được xác minh; dược sĩ xử lý tiếp theo quy trình nhà thuốc hiện có. Cơ sở dữ liệu gốc không có danh mục sản phẩm, ảnh, thành phần chi tiết, xuất xứ hoặc hướng dẫn dùng được xác minh. Trang sản phẩm không tự bịa các thông tin này.
- Bộ lọc hiện hỗ trợ nhà sản xuất và giá; ảnh dùng placeholder vì dữ liệu chưa có. Chưa có cổng thanh toán trực tuyến, theo dõi vận chuyển, nhiều địa chỉ lưu trữ hoặc email/SMS thông báo. Tệp đơn thuốc được kiểm tra định dạng/kích thước, chưa quét mã độc; cần triển khai quét trước khi dùng công khai.
