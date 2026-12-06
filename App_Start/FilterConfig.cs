using System.Web;
using System.Web.Mvc;

namespace DoAnPTTK_QuanLiNhaThuoc
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
