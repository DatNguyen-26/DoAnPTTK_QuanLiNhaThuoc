using System;
using System.Collections.Generic;

namespace DoAnPTTK_QuanLiNhaThuoc.Security
{
    public static class AccessPolicy
    {
        private static readonly AppRole[] All = { AppRole.QuanLy, AppRole.NhanVien, AppRole.Kho, AppRole.DuocSi };
        private static readonly AppRole[] Manager = { AppRole.QuanLy };
        private static readonly AppRole[] Sales = { AppRole.QuanLy, AppRole.NhanVien, AppRole.DuocSi };
        private static readonly AppRole[] Pharmacists = { AppRole.QuanLy, AppRole.DuocSi };
        private static readonly AppRole[] Stock = { AppRole.QuanLy, AppRole.Kho };

        // Thứ tự xét: "controller:id" -> "controller/action" -> "controller".
        // MẶC ĐỊNH TỪ CHỐI: controller/action chưa có luật thì không ai được vào.
        // Thêm controller mới thì BẮT BUỘC khai báo luật ở đây.
        private static readonly Dictionary<string, AppRole[]> Rules = new Dictionary<string, AppRole[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "home", All },
            { "account", All },                      // Logout; Login/Register đã có [AllowAnonymous]
            { "baocao", All },
            { "baocao/thongke", Manager },          // báo cáo doanh thu: chỉ quản lý

            // Bán hàng (phần của Đạt)
            { "khachhang", Sales }, { "tiepnhan", Sales }, { "donthuoc", Sales },
            { "banthuoc", Sales }, { "hoadon", Sales }, { "thanhtoan", Sales },
            { "onlineorders", Sales },
            { "prescriptionreview", Pharmacists },

            // Trang khách hàng online: khách dùng phiên riêng, action thực tế đã có [AllowAnonymous].
            // Khai báo rõ ở đây để nhân viên đã đăng nhập không bị chặn nhầm.
            { "storefront", All }, { "storeaccount", All }, { "prescriptionrequest", All },

            // Danh mục & kho (phần của Đăng)
            { "thuoc/index", All },                  // ai cũng được tra cứu thuốc
            { "thuoc", Manager },
            { "lothuoc", Stock }, { "nhacungcap", Stock },
            { "nhanvien", Manager }, { "taikhoan", Manager },
            { "nhapthuoc", Stock },
            { "kiemke", Stock },
            { "kiemke/review", Manager },            // BR-10: chỉ quản lý duyệt/trả phiếu kiểm kê
            { "dieuchinh", Stock },

            // Màn hình đọc cũ (Module/Index/{id}): phân quyền theo id
            { "module:taikhoan", Manager },
            { "module:nhanvien", Manager },
            { "module:thuoc", All },
            { "module", Stock }                      // lot, nhacungcap, nhapthuoc, kiemke, dieuchinh
        };

        public static bool CanAccess(AppRole role, string controller, string action, string id = null)
        {
            if (role == AppRole.None) return false;

            AppRole[] allowed;
            if ((!string.IsNullOrEmpty(id) && Rules.TryGetValue(controller + ":" + id, out allowed)) ||
                Rules.TryGetValue(controller + "/" + action, out allowed) ||
                Rules.TryGetValue(controller, out allowed))
                return Array.IndexOf(allowed, role) >= 0;

            return false; // mặc định từ chối
        }
    }
}