using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Quality.Application.Vision;
using Quality.Infrastructure.Vision;

namespace Quality.Web.Tests;

public class VisionClientTests
{
    private sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            => Task.FromResult(respond(request));
    }

    private static HttpClient Http(Func<HttpRequestMessage,HttpResponseMessage> respond) =>
        new(new Handler(respond)) { BaseAddress=new Uri("http://127.0.0.1:8000/") };

    [Fact]
    public async Task MultipartSendsOnlyContractFieldsAndParsesRegions()
    {
        var id=Guid.NewGuid();
        using var http=Http(request =>
        {
            Assert.Equal("/v1/inspections/analyze",request.RequestUri!.AbsolutePath);
            Assert.Equal(HttpMethod.Post,request.Method);
            var parts=Assert.IsType<MultipartFormDataContent>(request.Content);
            Assert.Equal(["request_id","model_profile","image"],parts.Select(p=>p.Headers.ContentDisposition!.Name!.Trim('"')));
            Assert.Equal("image/png",parts.Last().Headers.ContentType!.MediaType);
            return new(HttpStatusCode.OK) { Content=JsonContent.Create(new
            {
                request_id=id,model_version="stub",score=1.3,threshold=1.1,
                regions=new[]{new {x=0.1,y=0.2,width=0.4,height=0.1}},inference_ms=16
            })};
        });
        var result=await new VisionClient(http).AnalyzeAsync(id,new byte[]{1},"image/png","fabric");
        Assert.Equal(0.4,Assert.Single(result.Regions).Width);
    }

    [Theory]
    [InlineData(true,0.5)]
    [InlineData(false,0.95)]
    public async Task RejectsMismatchedIdOrOutOfBoundsRegion(bool wrongId,double x)
    {
        var id=Guid.NewGuid();
        using var http=Http(_=>new(HttpStatusCode.OK) {Content=JsonContent.Create(new
        {
            request_id=wrongId?Guid.NewGuid():id,model_version="stub",score=0.3,threshold=0.1,
            regions=new[]{new {x,y=0.2,width=0.4,height=0.1}},inference_ms=16
        })});
        await Assert.ThrowsAsync<InvalidDataException>(()=>new VisionClient(http).AnalyzeAsync(id,new byte[]{1},"image/png","fabric"));
    }

    [Fact]
    public async Task LearnSendsPhotosAndExplainsRejection()
    {
        var id=Guid.NewGuid();
        ReferencePhoto[] photos=[new(new byte[]{1},"image/png"),new(new byte[]{2},"image/jpeg"),new(new byte[]{3},"image/png")];
        using var http=Http(request=>
        {
            Assert.Equal("/v1/profiles",request.RequestUri!.AbsolutePath);
            var parts=Assert.IsType<MultipartFormDataContent>(request.Content);
            Assert.Equal(["profile_id","images","images","images"],parts.Select(p=>p.Headers.ContentDisposition!.Name!.Trim('"')));
            return new(HttpStatusCode.OK) {Content=JsonContent.Create(new {profile="ref-"+id.ToString("N"),photos=3,threshold=2.5})};
        });
        Assert.Equal(2.5,(await new VisionClient(http).LearnAsync(id,photos)).Threshold);

        using var odd=Http(_=>new(HttpStatusCode.UnprocessableEntity) {Content=JsonContent.Create(new {detail=new {reason="outlier",photo=2}})});
        var error=await Assert.ThrowsAsync<ReferenceRejectedException>(()=>new VisionClient(odd).LearnAsync(id,photos));
        Assert.Equal(("outlier",2),(error.Reason,error.Photo!.Value));
        using var plain=Http(_=>new(HttpStatusCode.UnprocessableEntity) {Content=JsonContent.Create(new {detail="Unprocessable Content"})});
        Assert.Null((await Assert.ThrowsAsync<ReferenceRejectedException>(()=>new VisionClient(plain).LearnAsync(id,photos))).Reason);
        using var other=Http(_=>new(HttpStatusCode.OK) {Content=JsonContent.Create(new {profile="ref-baska",photos=3,threshold=2.5})});
        await Assert.ThrowsAsync<InvalidDataException>(()=>new VisionClient(other).LearnAsync(id,photos));
    }

    [Fact]
    public async Task MissingFieldsCannotBecomeZeroScore()
    {
        using var http=Http(_=>new(HttpStatusCode.OK) {Content=JsonContent.Create(new {model_version="stub"})});
        await Assert.ThrowsAsync<JsonException>(()=>new VisionClient(http).AnalyzeAsync(Guid.NewGuid(),new byte[]{1},"image/jpeg","fabric"));
    }

    [Fact]
    public async Task NotReady()
    {
        using var http=Http(request=>{
            Assert.Equal("/health/ready",request.RequestUri!.AbsolutePath);
            return new(HttpStatusCode.ServiceUnavailable);
        });
        Assert.False(await new VisionClient(http).ReadyAsync());
    }
}
