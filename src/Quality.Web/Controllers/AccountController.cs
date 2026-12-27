using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static Quality.Web.Localization.Texts;

namespace Quality.Web.Controllers;

/// <summary>Demo hesabı. Yalnız parola özeti saklanır. Key, karar ve denetim kayıtlarına yazılır.</summary>
public sealed record Account(string User,string Key,string Role,string PasswordHash);

public static class Access
{
    public const string Manager="Manager", Operator="Operator";
    /// <summary>Personelin de açabildiği ekranlar. Bu işaret yoksa ekran yalnız yöneticiye açıktır.</summary>
    public const string Floor="Floor";
}

[AllowAnonymous,AutoValidateAntiforgeryToken]
public sealed class AccountController(IConfiguration configuration) : Controller
{
    private static readonly PasswordHasher<string> Hasher=new();
    // Olmayan kullanıcıda da aynı süre harcansın diye karşılaştırılan özet.
    private static readonly string Unknown=Hasher.HashPassword("",Guid.NewGuid().ToString());

    private IActionResult Home(string? returnUrl) => Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl)
        : User.IsInRole(Access.Operator) ? RedirectToAction("Station","Operations") : RedirectToAction("Index","Home");

    [HttpGet]
    public IActionResult Login(string? returnUrl=null)
    {
        if(User.Identity?.IsAuthenticated==true) return Home(returnUrl);
        ViewData["ReturnUrl"]=returnUrl;
        return View();
    }

    [HttpPost,EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string? user,string? password,string? returnUrl=null)
    {
        var accounts=configuration.GetSection("Accounts").Get<Account[]>()??[];
        var account=accounts.FirstOrDefault(a=>a.User==user?.Trim());
        var result=Hasher.VerifyHashedPassword("",account?.PasswordHash??Unknown,password??"");
        if(account==null || result==PasswordVerificationResult.Failed)
        {
            ViewData["ReturnUrl"]=returnUrl;
            ViewData["Error"]=T("Kullanıcı adı veya parola yanlış.");
            Response.StatusCode=StatusCodes.Status401Unauthorized;
            return View();
        }
        var identity=new ClaimsIdentity([new(ClaimTypes.Name,account.Key),new(ClaimTypes.Role,account.Role)],"demo");
        HttpContext.User=new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(HttpContext.User);
        return Home(returnUrl);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Denied()
    {
        if(!User.IsInRole(Access.Operator)) return RedirectToAction(nameof(Login));
        TempData["Notice"]=T("Bu ekran yalnızca yönetici hesabına açık.");
        return RedirectToAction("Station","Operations");
    }

    [HttpGet]
    public IActionResult Language(string? culture,string? returnUrl=null)
    {
        var chosen=culture=="en" ? British : Turkish;
        Response.Cookies.Append(CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(chosen)),
            new CookieOptions {MaxAge=TimeSpan.FromDays(365),IsEssential=true,SameSite=SameSiteMode.Lax,HttpOnly=true});
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToAction("Index","Home");
    }
}
