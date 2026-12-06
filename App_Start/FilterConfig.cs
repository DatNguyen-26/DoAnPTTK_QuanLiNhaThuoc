using System.Web;
using System.Web.Mvc;

namespace DoAnPTTK_QuanLiNhaThuoc
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new DoAnPTTK_QuanLiNhaThuoc.Security.AppAuthorizeAttribute()); // bắt buộc đăng nhập + phân quyền
        }
    }
}
