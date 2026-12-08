using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using DoAnPTTK_QuanLiNhaThuoc.DataAccess;
using DoAnPTTK_QuanLiNhaThuoc.Models;

namespace DoAnPTTK_QuanLiNhaThuoc.Controllers
{
    [AllowAnonymous]
    public class StorefrontController : Controller
    {
        private const string CartKey = "StoreCart";
        private const int PageSize = 12;
        private const string AvailableStockApply = "OUTER APPLY(SELECT CASE WHEN " +
            "ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WHERE l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS date)),0) " +
            "- ISNULL((SELECT SUM(c.SoLuong) FROM dbo.ChiTietHoaDon c JOIN dbo.HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE c.MaThuoc=t.MaThuoc AND h.TrangThai=N'ChoThanhToan'),0) " +
            "- ISNULL((SELECT SUM(c.SoLuongYeuCau) FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=c.MaPhieuTiepNhan WHERE c.MaThuoc=t.MaThuoc AND p.LaDonTrucTuyen=1 AND p.TrangThai=N'ChoXacNhan'),0) < 0 THEN 0 ELSE " +
            "ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WHERE l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS date)),0) " +
            "- ISNULL((SELECT SUM(c.SoLuong) FROM dbo.ChiTietHoaDon c JOIN dbo.HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE c.MaThuoc=t.MaThuoc AND h.TrangThai=N'ChoThanhToan'),0) " +
            "- ISNULL((SELECT SUM(c.SoLuongYeuCau) FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.PhieuTiepNhan p ON p.MaPhieuTiepNhan=c.MaPhieuTiepNhan WHERE c.MaThuoc=t.MaThuoc AND p.LaDonTrucTuyen=1 AND p.TrangThai=N'ChoXacNhan'),0) END Ton) stock ";
        private readonly SqlReadRepository _read = new SqlReadRepository();
        private readonly SqlWriteRepository _write = new SqlWriteRepository();

        public ActionResult Index(string q, string manufacturer, decimal? minPrice, decimal? maxPrice, string sort, int page = 1)
        {
            if (minPrice < 0 || maxPrice < 0 || (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice))
                ModelState.AddModelError("", "Khoảng giá không hợp lệ.");
            if (minPrice < 0) minPrice = null;
            if (maxPrice < 0 || (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)) maxPrice = null;
            page = Math.Max(1, page);
            sort = new[] { "name_desc", "price_asc", "price_desc" }.Contains(sort) ? sort : "name_asc";
            var vm = new StoreProductListViewModel
            {
                Query = q, Manufacturer = manufacturer, MinPrice = minPrice, MaxPrice = maxPrice,
                Sort = sort, Page = page, Products = new DataTable(), Manufacturers = new List<string>()
            };
            try
            {
                vm.Manufacturers = _read.Query("SELECT DISTINCT NhaSanXuat FROM dbo.Thuoc WHERE TrangThai=N'DangKinhDoanh' AND NULLIF(LTRIM(RTRIM(NhaSanXuat)),N'') IS NOT NULL ORDER BY NhaSanXuat")
                    .AsEnumerable().Select(r => Convert.ToString(r[0])).ToList();
                var filter = "WHERE t.TrangThai=N'DangKinhDoanh' AND t.TenThuoc LIKE @q AND (@manufacturer=N'' OR t.NhaSanXuat=@manufacturer) " +
                    "AND (@min IS NULL OR t.DonGiaBan>=@min) AND (@max IS NULL OR t.DonGiaBan<=@max)";
                var parameters = SearchParameters(q, manufacturer, minPrice, maxPrice);
                vm.Total = Convert.ToInt32(_read.Scalar("SELECT COUNT(*) FROM dbo.Thuoc t " + filter, parameters));
                vm.PageCount = Math.Max(1, (int)Math.Ceiling(vm.Total / (double)PageSize));
                vm.Page = Math.Min(vm.Page, vm.PageCount);
                var order = sort == "name_desc" ? "t.TenThuoc DESC" : sort == "price_asc" ? "t.DonGiaBan,t.TenThuoc" : sort == "price_desc" ? "t.DonGiaBan DESC,t.TenThuoc" : "t.TenThuoc";
                vm.Products = _read.Query(
                    "SELECT t.MaThuoc,t.TenThuoc,t.HamLuong,t.DangBaoChe,t.DonViTinh,t.DonGiaBan,t.NhaSanXuat,t.LaThuocKeDon, " +
                    "ISNULL(stock.Ton,0) TonKhaDung FROM dbo.Thuoc t " + AvailableStockApply + filter +
                    " ORDER BY " + order + ",t.MaThuoc OFFSET @offset ROWS FETCH NEXT @take ROWS ONLY",
                    SearchParameters(q, manufacturer, minPrice, maxPrice).Concat(new[] {
                        new SqlParameter("@offset", SqlDbType.Int) { Value = (vm.Page - 1) * PageSize },
                        new SqlParameter("@take", SqlDbType.Int) { Value = PageSize }
                    }).ToArray());
            }
            catch (SqlException ex)
            {
                // Do not show a successful COUNT result when loading product rows failed.
                vm.Total = 0;
                vm.Products = new DataTable();
                ViewBag.Loi = "Không tải được danh sách sản phẩm (SQL " + ex.Number + "). Vui lòng kiểm tra cấu hình cơ sở dữ liệu hoặc liên hệ quản trị viên.";
            }
            ViewBag.CartCount = CartItems.Sum(x => x.SoLuong);
            ViewBag.Customer = StoreAccountController.Get(HttpContext);
            ViewBag.Title = "Thuốc và sản phẩm chăm sóc sức khỏe";
            return View(vm);
        }

        public ActionResult Details(string id)
        {
            var product = _read.Query(
                "SELECT t.MaThuoc,t.TenThuoc,t.HamLuong,t.DangBaoChe,t.DonViTinh,t.DonGiaBan,t.NhaSanXuat,t.TacDung,t.TacDungPhu,t.LaThuocKeDon,t.TrangThai, " +
                "ISNULL(stock.Ton,0) TonKhaDung FROM dbo.Thuoc t " + AvailableStockApply +
                "WHERE t.MaThuoc=@id AND t.TrangThai=N'DangKinhDoanh'",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            if (product.Rows.Count == 0) return HttpNotFound();
            ViewBag.Customer = StoreAccountController.Get(HttpContext);
            ViewBag.CartCount = CartItems.Sum(x => x.SoLuong);
            ViewBag.Related = _read.Query(
                "SELECT TOP(4) t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonGiaBan,t.LaThuocKeDon FROM dbo.Thuoc t " +
                "WHERE t.TrangThai=N'DangKinhDoanh' AND t.MaThuoc<>@id ORDER BY CASE WHEN t.NhaSanXuat=(SELECT NhaSanXuat FROM dbo.Thuoc WHERE MaThuoc=@id) THEN 0 ELSE 1 END,t.TenThuoc",
                new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id });
            ViewBag.Title = Convert.ToString(product.Rows[0]["TenThuoc"]);
            return View(product.Rows[0]);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Add(string id, int quantity = 1)
        {
            if (quantity < 1 || quantity > 99) { TempData["StoreError"] = "Số lượng cần từ 1 đến 99."; return RedirectToAction("Details", new { id }); }
            var product = LoadProduct(id);
            if (product == null) return HttpNotFound();
            if (Convert.ToBoolean(product["LaThuocKeDon"]))
            {
                TempData["StoreError"] = "Thuốc kê đơn cần được dược sĩ kiểm tra. Sản phẩm này không thể thêm vào giỏ hàng trực tuyến.";
                return RedirectToAction("Details", new { id });
            }
            var available = Convert.ToInt32(product["TonKhaDung"]);
            var lines = CartItems;
            var line = lines.FirstOrDefault(x => x.MaThuoc == id);
            var next = quantity + (line == null ? 0 : line.SoLuong);
            if (next > 99) { TempData["StoreError"] = "Tổng số lượng mỗi sản phẩm không được vượt 99."; return RedirectToAction("Details", new { id }); }
            if (available < next) { TempData["StoreError"] = available <= 0 ? "Sản phẩm hiện đã hết hàng." : "Số lượng vượt quá tồn khả dụng (" + available + ")."; return RedirectToAction("Details", new { id }); }
            if (line == null) lines.Add(new StoreCartLine { MaThuoc = id, TenThuoc = Convert.ToString(product["TenThuoc"]), HamLuong = Convert.ToString(product["HamLuong"]), DonViTinh = Convert.ToString(product["DonViTinh"]), DonGia = Convert.ToDecimal(product["DonGiaBan"]), TonKhaDung = available, SoLuong = quantity });
            else { line.SoLuong = next; line.DonGia = Convert.ToDecimal(product["DonGiaBan"]); line.TonKhaDung = available; }
            Session[CartKey] = lines;
            TempData["StoreSuccess"] = "Đã thêm sản phẩm vào giỏ.";
            return RedirectToAction("Cart");
        }

        public ActionResult Cart()
        {
            RefreshCart();
            ViewBag.Customer = StoreAccountController.Get(HttpContext);
            ViewBag.CartCount = CartItems.Sum(x => x.SoLuong);
            ViewBag.Title = "Giỏ hàng";
            return View(CartItems);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Update(string id, int quantity)
        {
            var line = CartItems.FirstOrDefault(x => x.MaThuoc == id);
            if (line == null) return RedirectToAction("Cart");
            if (quantity <= 0) CartItems.Remove(line);
            else
            {
                var product = LoadProduct(id);
                if (product == null || Convert.ToBoolean(product["LaThuocKeDon"]))
                { CartItems.Remove(line); TempData["StoreError"] = "Sản phẩm không còn được phép đặt trực tuyến."; }
                else if (quantity > 99 || quantity > Convert.ToInt32(product["TonKhaDung"]))
                { TempData["StoreError"] = "Số lượng vượt quá tồn khả dụng (" + Convert.ToInt32(product["TonKhaDung"]) + ")."; }
                else { line.SoLuong = quantity; line.DonGia = Convert.ToDecimal(product["DonGiaBan"]); line.TonKhaDung = Convert.ToInt32(product["TonKhaDung"]); }
            }
            Session[CartKey] = CartItems;
            return RedirectToAction("Cart");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Remove(string id)
        {
            foreach (var line in CartItems.Where(x => x.MaThuoc == id).ToList()) CartItems.Remove(line);
            Session[CartKey] = CartItems;
            return RedirectToAction("Cart");
        }

        public ActionResult Checkout()
        {
            var customer = StoreAccountController.Get(HttpContext);
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Checkout") });
            RefreshCart();
            if (CartItems.Count == 0) return RedirectToAction("Cart");
            var contact = _read.Query("SELECT TenKH,SoDienThoai,DiaChi FROM dbo.KhachHang WHERE MaKH=@id", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = customer.MaKH });
            var row = contact.Rows.Count == 0 ? null : contact.Rows[0];
            ViewBag.Customer = customer;
            ViewBag.CartCount = CartItems.Sum(x => x.SoLuong);
            ViewBag.Title = "Thông tin nhận hàng";
            return View(new StoreCheckoutViewModel
            {
                TenNguoiNhan = row == null ? customer.HoTen : Convert.ToString(row["TenKH"]),
                SoDienThoai = row == null || row["SoDienThoai"] == DBNull.Value ? "" : Convert.ToString(row["SoDienThoai"]),
                DiaChi = row == null || row["DiaChi"] == DBNull.Value ? "" : Convert.ToString(row["DiaChi"]),
                PhuongThucThanhToan = "TienMat", Lines = CartItems.ToList(), TongTien = CartItems.Sum(x => x.ThanhTien)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Checkout(StoreCheckoutViewModel model)
        {
            var customer = StoreAccountController.Get(HttpContext);
            if (customer == null) return RedirectToAction("Login", "StoreAccount", new { returnUrl = Url.Action("Checkout") });
            if (model.PhuongThucThanhToan != "TienMat" && model.PhuongThucThanhToan != "ChuyenKhoan") ModelState.AddModelError("PhuongThucThanhToan", "Phương thức thanh toán không hợp lệ.");
            RefreshCart();
            if (CartItems.Count == 0) ModelState.AddModelError("", "Giỏ hàng đang trống.");
            if (!ModelState.IsValid) return CheckoutView(model, customer);
            try
            {
                var orderId = _write.InSerializableTransaction((connection, tx) =>
                {
                    decimal total = 0;
                    foreach (var item in CartItems)
                    {
                        using (var cmd = new SqlCommand(
                            "SELECT t.TenThuoc,t.DonGiaBan,t.LaThuocKeDon,t.TrangThai, " +
                            "ISNULL((SELECT SUM(l.SoLuongTon) FROM dbo.LoThuoc l WITH(UPDLOCK,HOLDLOCK) WHERE l.MaThuoc=t.MaThuoc AND l.TrangThai=N'DangBan' AND l.HanSuDung>CAST(GETDATE() AS date)),0) " +
                            "- ISNULL((SELECT SUM(c.SoLuong) FROM dbo.ChiTietHoaDon c JOIN dbo.HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE c.MaThuoc=t.MaThuoc AND h.TrangThai=N'ChoThanhToan'),0) " +
                            "- ISNULL((SELECT SUM(c.SoLuongYeuCau) FROM dbo.ChiTietPhieuTiepNhan c JOIN dbo.PhieuTiepNhan p WITH(UPDLOCK,HOLDLOCK) ON p.MaPhieuTiepNhan=c.MaPhieuTiepNhan WHERE c.MaThuoc=t.MaThuoc AND p.LaDonTrucTuyen=1 AND p.TrangThai=N'ChoXacNhan'),0) AS Ton " +
                            "FROM dbo.Thuoc t WITH(UPDLOCK,HOLDLOCK) WHERE t.MaThuoc=@id AND t.TrangThai=N'DangKinhDoanh'", connection, tx))
                        {
                            cmd.Parameters.Add(new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = item.MaThuoc });
                            using (var r = cmd.ExecuteReader())
                            {
                                if (!r.Read() || r.GetBoolean(2)) throw new InvalidOperationException("Một sản phẩm không còn đủ điều kiện mua trực tuyến.");
                                var available = r.IsDBNull(4) ? 0 : r.GetInt32(4);
                                if (available < item.SoLuong) throw new InvalidOperationException("Tồn kho đã thay đổi. Số lượng khả dụng của " + r.GetString(0) + " là " + Math.Max(0, available) + ".");
                                item.TenThuoc = r.GetString(0); item.DonGia = r.GetDecimal(1); item.TonKhaDung = available;
                                total += item.DonGia * item.SoLuong;
                            }
                        }
                    }
                    var newId = "TN" + Guid.NewGuid().ToString("N").Substring(0, 18).ToUpperInvariant();
                    SqlHelper.Exec(connection, tx,
                        "INSERT dbo.PhieuTiepNhan(MaPhieuTiepNhan,NoiDungYeuCau,TrangThai,MaKH,MaNV,GhiChu,TenNguoiNhan,SoDienThoaiNhan,DiaChiNhan,PhuongThucThanhToan,LaDonTrucTuyen) " +
                        "VALUES(@id,@content,N'ChoXacNhan',@customer,NULL,@note,@name,@phone,@address,@method,1)",
                        new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = newId }, new SqlParameter("@customer", SqlDbType.VarChar, 20) { Value = customer.MaKH },
                        new SqlParameter("@content", SqlDbType.NVarChar, 1000) { Value = "Đặt hàng trực tuyến" },
                        new SqlParameter("@name", SqlDbType.NVarChar, 150) { Value = model.TenNguoiNhan.Trim() }, new SqlParameter("@phone", SqlDbType.VarChar, 20) { Value = model.SoDienThoai.Trim() },
                        new SqlParameter("@address", SqlDbType.NVarChar, 500) { Value = model.DiaChi.Trim() }, new SqlParameter("@note", SqlDbType.NVarChar, 1000) { Value = (object)(model.GhiChu ?? "").Trim() ?? DBNull.Value },
                        new SqlParameter("@method", SqlDbType.NVarChar, 30) { Value = model.PhuongThucThanhToan });
                    foreach (var item in CartItems)
                        SqlHelper.Exec(connection, tx,
                            "INSERT dbo.ChiTietPhieuTiepNhan(MaCTTiepNhan,MaPhieuTiepNhan,MaThuoc,SoLuongYeuCau,GhiChu,DonGiaLucDat) VALUES(@line,@order,@product,@quantity,@note,@price)",
                            new SqlParameter("@line", SqlDbType.VarChar, 20) { Value = "CT" + Guid.NewGuid().ToString("N").Substring(0, 18).ToUpperInvariant() },
                            new SqlParameter("@order", SqlDbType.VarChar, 20) { Value = newId }, new SqlParameter("@product", SqlDbType.VarChar, 20) { Value = item.MaThuoc },
                            new SqlParameter("@quantity", SqlDbType.Int) { Value = item.SoLuong }, new SqlParameter("@note", SqlDbType.NVarChar, 300) { Value = "Đặt trực tuyến" },
                            new SqlParameter("@price", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = item.DonGia });
                    return newId;
                });
                Session.Remove(CartKey);
                TempData["StoreSuccess"] = "Đặt hàng thành công. Nhà thuốc sẽ kiểm tra tồn và xác nhận đơn; chưa có khoản thanh toán nào được ghi nhận.";
                return RedirectToAction("Order", "StoreAccount", new { id = orderId });
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
            catch (SqlException) { ModelState.AddModelError("", "Không tạo được đơn hàng. Tồn kho có thể vừa thay đổi; vui lòng thử lại."); }
            return CheckoutView(model, customer);
        }

        private ActionResult CheckoutView(StoreCheckoutViewModel model, StoreCustomer customer)
        {
            ViewBag.Customer = customer; ViewBag.CartCount = CartItems.Sum(x => x.SoLuong); ViewBag.Title = "Thông tin nhận hàng";
            model.Lines = CartItems.ToList(); model.TongTien = CartItems.Sum(x => x.ThanhTien);
            return View(model);
        }

        private DataRow LoadProduct(string id)
        {
            var rows = _read.Query(
                "SELECT t.MaThuoc,t.TenThuoc,t.HamLuong,t.DonViTinh,t.DonGiaBan,t.LaThuocKeDon,ISNULL(stock.Ton,0) TonKhaDung " +
                "FROM dbo.Thuoc t " + AvailableStockApply +
                "WHERE t.MaThuoc=@id AND t.TrangThai=N'DangKinhDoanh'", new SqlParameter("@id", SqlDbType.VarChar, 20) { Value = id ?? "" });
            return rows.Rows.Count == 0 ? null : rows.Rows[0];
        }

        private IList<StoreCartLine> CartItems { get { return Session[CartKey] as IList<StoreCartLine> ?? new List<StoreCartLine>(); } }

        private void RefreshCart()
        {
            var lines = CartItems;
            foreach (var line in lines.ToList())
            {
                var product = LoadProduct(line.MaThuoc);
                if (product == null || Convert.ToBoolean(product["LaThuocKeDon"])) { lines.Remove(line); continue; }
                line.TenThuoc = Convert.ToString(product["TenThuoc"]); line.HamLuong = Convert.ToString(product["HamLuong"]);
                line.DonViTinh = Convert.ToString(product["DonViTinh"]); line.DonGia = Convert.ToDecimal(product["DonGiaBan"]);
                line.TonKhaDung = Convert.ToInt32(product["TonKhaDung"]);
            }
            Session[CartKey] = lines;
        }

        private static SqlParameter[] SearchParameters(string q, string manufacturer, decimal? min, decimal? max)
        {
            return new[] {
                new SqlParameter("@q", SqlDbType.NVarChar, 402) { Value = "%" + (q ?? "").Trim() + "%" },
                new SqlParameter("@manufacturer", SqlDbType.NVarChar, 200) { Value = (object)(manufacturer ?? "") },
                new SqlParameter("@min", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = (object)min ?? DBNull.Value },
                new SqlParameter("@max", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = (object)max ?? DBNull.Value }
            };
        }
    }
}
