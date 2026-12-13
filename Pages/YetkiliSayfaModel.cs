using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace StajSistemiWeb.Pages
{
    // Rol adları tek yerde tanımlanır; sayfalarda "ROLE_ADMIN" gibi metinler tekrar yazılmaz.
    public static class Roller
    {
        public const string Admin = "ROLE_ADMIN";
        public const string Ogrenci = "ROLE_STUDENT";
    }

    // Rol isteyen bütün sayfalar bu sınıftan türer. Yetki kontrolü tek yerde yapılır.
    public abstract class YetkiliSayfaModel : PageModel
    {
        // Her alt sınıf hangi rolü istediğini söylemek ZORUNDA (abstract).
        protected abstract string GerekenRol { get; }

        // PageModel'deki virtual metot. ASP.NET bunu her handler'dan
        // (OnGet, OnPost, OnPostXxx...) ÖNCE çağırır.
        public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
        {
            string? rol = HttpContext.Session.GetString("KullaniciRolu");

            if (rol == null)
            {
                // Giriş yapılmamış: giriş sayfasına yönlendir
                context.Result = RedirectToPage("/Index");
            }
            else if (rol != GerekenRol)
            {
                // Giriş yapılmış ama bu sayfaya yetkisi yok: 403 Forbidden
                context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
            }
            // context.Result atanırsa handler hiç çalıştırılmaz.
        }
    }
}
