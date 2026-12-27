using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Quality.Web.Tests;

[Collection("PostgreSQL")]
public class AccessTests(PostgresFixture fixture)
{
    private HttpClient Client() => fixture.SignedOut.CreateClient(new WebApplicationFactoryClientOptions {AllowAutoRedirect=false});
    private static string Token(string html) =>
        Regex.Match(html,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]*)\"").Groups[1].Value;

    private static async Task<HttpResponseMessage> SignIn(HttpClient client,string user,string password,string? returnUrl=null)
    {
        var token=Token(await client.GetStringAsync("/Account/Login"));
        return await client.PostAsync("/Account/Login",new FormUrlEncodedContent(new Dictionary<string,string>{
            ["__RequestVerificationToken"]=token,["user"]=user,["password"]=password,["returnUrl"]=returnUrl??""}));
    }

    [Theory]
    [InlineData("/")] [InlineData("/Analysis")] [InlineData("/Analysis/Upload")] [InlineData("/Analysis/Photo/1")]
    [InlineData("/Operations/Station")] [InlineData("/Operations/Daily?from=2026-12-22&to=2026-12-26")]
    [InlineData("/?section=quality&download=csv")] [InlineData("/Home/Sample?group=grey&kind=line&image=1")]
    public async Task AnonymousVisitorIsSentToLogin(string path)
    {
        using var client=Client();
        using var response=await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        Assert.Equal("/Account/Login",response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task OperatorOpensOnlyFloorScreens()
    {
        using var client=Client();
        using(var entered=await SignIn(client,"personel","demo-2026"))
            Assert.Equal("/Operations/Station",entered.Headers.Location!.OriginalString);
        foreach(var path in new[]{"/Operations/Station","/Operations/Reworks","/Analysis/Upload"})
        {
            using var open=await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK,open.StatusCode);
            Assert.DoesNotContain("Yönetici demosuna dön",WebUtility.HtmlDecode(await open.Content.ReadAsStringAsync()));
        }
        foreach(var path in new[]{"/","/Analysis","/Analysis/Fabrics","/Analysis/Photo/1","/Operations/Staff","/Operations/Planning",
            "/Operations/Orders","/?section=reports&download=csv","/Operations/Daily?from=2026-12-22&to=2026-12-26"})
        {
            using var closed=await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.Redirect,closed.StatusCode);
            Assert.Equal("/Account/Denied",closed.Headers.Location!.AbsolutePath);
        }
        var token=Token(await client.GetStringAsync("/Operations/Station"));
        foreach(var path in new[]{"/Analysis/Approve","/Analysis/Recheck","/Analysis/Learn","/Operations/Approve","/Operations/Delete"})
        {
            using var refused=await client.PostAsync(path,new FormUrlEncodedContent(new Dictionary<string,string>{["__RequestVerificationToken"]=token,["id"]="1"}));
            Assert.Equal("/Account/Denied",refused.Headers.Location!.AbsolutePath);
        }
    }

    [Fact]
    public async Task ManagerSignsInAndOut()
    {
        using var client=Client();
        using(var wrong=await SignIn(client,"yonetici","yanlış")) Assert.Equal(HttpStatusCode.Unauthorized,wrong.StatusCode);
        using(var unknown=await SignIn(client,"baska","demo-2026")) Assert.Equal(HttpStatusCode.Unauthorized,unknown.StatusCode);
        // Dış adrese yönlendirme kabul edilmez.
        using(var entered=await SignIn(client,"yonetici","demo-2026","https://example.com/"))
            Assert.Equal("/",entered.Headers.Location!.OriginalString);
        var page=await client.GetStringAsync("/Analysis");
        Assert.Contains("ÜY",WebUtility.HtmlDecode(page));
        using(var left=await client.PostAsync("/Account/Logout",new FormUrlEncodedContent(new Dictionary<string,string>{["__RequestVerificationToken"]=Token(page)})))
            Assert.Equal(HttpStatusCode.Redirect,left.StatusCode);
        using var after=await client.GetAsync("/Analysis");
        Assert.Equal(HttpStatusCode.Redirect,after.StatusCode);
    }
}
