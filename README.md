# Quản lý nhà thuốc · Nhóm 11

## Chạy project

1. Mở `DoAnPTTK_QuanLiNhaThuoc.slnx` bằng Visual Studio 2026.
2. Đặt `DoAnPTTK_QuanLiNhaThuoc` làm Startup Project.
3. Khôi phục NuGet packages nếu Visual Studio yêu cầu.
4. Chạy bằng IIS Express. Trang đầu mở dashboard; các màn hình danh sách đọc dữ liệu từ database đã cấu hình trong `Web.config`.

Không đổi connection string hoặc database khi chạy các màn hình. Phần truy vấn giao diện mới dùng ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataAdapter`) và chỉ đọc dữ liệu. Màn hình chưa có nghiệp vụ ghi dữ liệu không tự tạo dữ liệu mẫu.

## Khung giao diện chung

- Layout, sidebar, header và stylesheet chung: `Views/Shared/_Layout.cshtml`, `Content/Site.css`.
- Các màn danh sách dùng bảng chung: `Views/Shared/DataPage.cshtml`.
- Dashboard và báo cáo tổng quan: `BaoCaoController` và `Views/BaoCao/Index.cshtml`.
- Truy vấn đọc dùng chung: `DataAccess/SqlReadRepository.cs`.
- Mục Thuốc, Lô thuốc, Nhà cung cấp, Nhập thuốc, Kiểm kê, Điều chỉnh tồn và Tài khoản dùng `ModuleController` với danh sách action/ID được cho phép rõ trong switch.

## Quy ước để Đạt và Đăng tích hợp module

1. Tạo Controller trong `Controllers/` theo tên nghiệp vụ, action mặc định là `Index`.
2. Tạo view trong `Views/<Controller>/`; view tự dùng layout từ `Views/_ViewStart.cshtml`.
3. Với menu, dùng `Html.ActionLink` hoặc `Url.Action` trỏ tới action đã có. Không thêm link tới action chưa tồn tại.
4. Dùng `UiPageViewModel` hoặc ViewModel riêng cho màn hình; không đặt SQL trong Razor View.
5. Dùng `SqlReadRepository` cho truy vấn đọc. SQL phải dựa trên schema database đã xác minh và truyền giá trị đầu vào bằng `SqlParameter`.
6. Nếu bổ sung file trong project MVC kiểu cũ, thêm đường dẫn vào `.csproj` ở nhóm `Compile` hoặc `Content` tương ứng.
7. Dùng chung `_Layout.cshtml`, `Content/Site.css` và JavaScript chung; không tạo layout/sidebar tổng thể riêng cho module.

## Phạm vi hiện tại

Các màn hình khách hàng, tiếp nhận, đơn thuốc, bán thuốc, hóa đơn, thanh toán, báo cáo và kho hiện là khung đọc dữ liệu. Tìm kiếm khách hàng và lọc nhanh bảng đã có; thao tác thêm/sửa/xóa, luồng POS, xác nhận thanh toán và cập nhật tồn kho chưa được nối nghiệp vụ, để tránh ghi nhầm dữ liệu trong lúc dựng layout. Header hiện hiển thị tài khoản minh họa cho tới khi module đăng nhập/phân quyền được tích hợp.
