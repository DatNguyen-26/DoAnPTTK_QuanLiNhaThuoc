using System;
using System.Web.Mvc;
using System.Web.Routing;

namespace DoAnPTTK_QuanLiNhaThuoc.Security
{
    public sealed class AppAuthorizeAttribute : FilterAttribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            if (filterContext.IsChildAction) return;

            var action = filterContext.ActionDescriptor;
            if (action.IsDefined(typeof(AllowAnonymousAttribute), true) ||
                action.ControllerDescriptor.IsDefined(typeof(AllowAnonymousAttribute), true)) return;

            var user = CurrentUser.Get(filterContext.HttpContext);
            if (user == null)
            {
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
                {
                    controller = "Account",
                    action = "Login",
                    returnUrl = filterContext.HttpContext.Request.RawUrl
                }));
                return;
            }

            // Kiểm tra lại trạng thái tài khoản/nhân viên/vai trò/mật khẩu ở MỖI request,
            // để tài khoản bị khóa, nhân viên nghỉ việc hoặc đổi quyền không dùng tiếp phiên cũ.
            var reason = CurrentUser.Revalidate(filterContext.HttpContext, user);
            if (reason != null)
            {
                CurrentUser.SignOut(filterContext.HttpContext);
                filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary(new
                {
                    controller = "Account",
                    action = "Login",
                    reason = reason
                }));
                return;
            }

            var id = Convert.ToString(filterContext.RouteData.Values["id"]);
            if (!AccessPolicy.CanAccess(user.Role, action.ControllerDescriptor.ControllerName, action.ActionName, id))
            {
                filterContext.HttpContext.Response.StatusCode = 403;
                filterContext.HttpContext.Response.TrySkipIisCustomErrors = true;
                filterContext.Result = new ViewResult
                {
                    ViewName = "~/Views/Shared/AccessDenied.cshtml",
                    ViewData = new ViewDataDictionary(),
                    TempData = new TempDataDictionary()
                };
            }
        }
    }
}