using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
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

    public static void AddAccess(this IServiceCollection services,IHostEnvironment environment)
    {
        // Yerel geliştirme HTTP ile çalışır. Diğer ortamlarda çerezler yalnız HTTPS üzerinden gider.
        var secure=environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        services.AddAntiforgery(options=>options.Cookie.SecurePolicy=secure);
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options=>
        {
            options.LoginPath="/Account/Login";
            options.AccessDeniedPath="/Account/Denied";
            options.ExpireTimeSpan=TimeSpan.FromHours(8);
            options.Cookie.HttpOnly=true;
            options.Cookie.SecurePolicy=secure;
            options.Cookie.SameSite=SameSiteMode.Lax;
        });
        services.AddAuthorizationBuilder()
            // İşaretlenmemiş her ekran yöneticiye aittir. Yeni eklenen ekran yanlışlıkla açık kalmaz.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireRole(Access.Manager).Build())
            .AddPolicy(Access.Floor,policy=>policy.RequireRole(Access.Manager,Access.Operator));
        services.AddRateLimiter(options=>
        {
            options.RejectionStatusCode=StatusCodes.Status429TooManyRequests;
            // Her ziyaretçinin sayacı ayrı. Bir bot başkalarının girişini kilitleyemez.
            options.AddPolicy("login",context=>RateLimitPartition.GetFixedWindowLimiter(Visitor(context.Connection.RemoteIpAddress),
                _=>new FixedWindowRateLimiterOptions {PermitLimit=10,Window=TimeSpan.FromMinutes(1)}));
        });
    }

    /// <summary>IPv6'da tek ziyaretçi /64 bloğundaki bütün adresleri kullanabilir. Blok tek sayaçta toplanır.</summary>
    public static string Visitor(IPAddress? address)
    {
        if(address==null) return "";
        if(address.IsIPv4MappedToIPv6) address=address.MapToIPv4();
        return address.AddressFamily==AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(),0,8) : address.ToString();
    }

    /// <summary>Sayfa yalnız kendi betiklerini çalıştırır ve başka sitenin çerçevesinde açılmaz.</summary>
    public static void UseSecurityHeaders(this IApplicationBuilder app) => app.Use((context,next)=>
    {
        var headers=context.Response.Headers;
        // Grafikler ve kutular satır içi stil kullanır. blob: seçilen fotoğrafın önizlemesi içindir.
        headers.ContentSecurityPolicy="default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; "+
            "object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";
        headers.XContentTypeOptions="nosniff";
        headers["Referrer-Policy"]="same-origin";
        headers["Permissions-Policy"]="camera=(), microphone=(), geolocation=()";
        return next(context);
    });
}
