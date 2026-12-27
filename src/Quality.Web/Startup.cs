using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Quality.Web.Controllers;
using Quality.Web.Localization;

namespace Quality.Web;

public static class Startup
{
    /// <summary>Dil yalnızca kullanıcının seçiminden gelir. Tarayıcı dili Türkçe varsayılanı değiştirmez.</summary>
    public static void AddLocalizationOptions(this IServiceCollection services) =>
        services.Configure<RequestLocalizationOptions>(options=>
        {
            options.DefaultRequestCulture=new RequestCulture(Texts.Turkish);
            options.SupportedCultures=options.SupportedUICultures=[Texts.Turkish,Texts.British];
            options.RequestCultureProviders=[new CookieRequestCultureProvider()];
        });

    public static void AddAccess(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options=>
        {
            options.LoginPath="/Account/Login";
            options.AccessDeniedPath="/Account/Denied";
            options.ExpireTimeSpan=TimeSpan.FromHours(8);
            options.Cookie.HttpOnly=true;
            options.Cookie.SameSite=SameSiteMode.Lax;
        });
        services.AddAuthorizationBuilder()
            // İşaretlenmemiş her ekran yöneticiye aittir. Yeni eklenen ekran yanlışlıkla açık kalmaz.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireRole(Access.Manager).Build())
            .AddPolicy(Access.Floor,policy=>policy.RequireRole(Access.Manager,Access.Operator));
        services.AddRateLimiter(options=>
        {
            options.RejectionStatusCode=StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter("login",limit=>{limit.PermitLimit=10;limit.Window=TimeSpan.FromMinutes(1);});
        });
    }
}
