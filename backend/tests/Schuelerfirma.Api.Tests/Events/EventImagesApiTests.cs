using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Schuelerfirma.Api.Contracts.Images;
using Schuelerfirma.Api.Tests.Auth;
using Schuelerfirma.Api.Tests.Images;
using Schuelerfirma.Api.Tests.Integration;

namespace Schuelerfirma.Api.Tests.Events;

/// <summary>The images of events over HTTP: upload, edit, delete with the <c>images.*</c> permissions, and delivery.</summary>
public class EventImagesApiTests : IDisposable
{
    private readonly AuthApiFactory factory = new();

    public void Dispose() => factory.Dispose();

    private static async Task<HttpClient> LoginAsync(WebApplicationFactory<Program> host, string username, string password)
    {
        var client = host.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.NoContent, (await AuthApiFactory.LoginAsync(client, username, password)).StatusCode);
        return client;
    }

    private Task<HttpClient> AdminAsync() => LoginAsync(factory, AuthApiFactory.AdminUsername, AuthApiFactory.AdminPassword);

    private async Task<HttpClient> MemberAsync()
    {
        await factory.AddUserAsync("member");
        return await LoginAsync(factory, "member", AuthApiFactory.MemberPassword);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<int> CreateEventAsync(HttpClient client, string name = "Weihnachtsbasar")
    {
        var response = await client.PostAsJsonAsync(
            "/api/admin/events", new { name, location = "Aula", startDate = "2026-12-05", startTime = "18:00" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await JsonAsync(response)).GetProperty("eventId").GetInt32();
    }

    private static Task<HttpResponseMessage> UploadAsync(HttpClient client, int eventId, params (string Name, byte[] Data)[] files)
    {
        var content = new MultipartFormDataContent();
        foreach (var (name, data) in files)
        {
            var part = new ByteArrayContent(data);
            part.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            content.Add(part, "files", name);
        }

        return client.PostAsync($"/api/admin/events/{eventId}/images", content);
    }

    private static async Task<JsonElement> UploadOkAsync(HttpClient client, int eventId, params (string Name, byte[] Data)[] files)
    {
        var response = await UploadAsync(client, eventId, files);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await JsonAsync(response);
    }

    private static (string, byte[]) Jpeg(string name = "foto.jpg") => (name, TestImages.Jpeg());

    private static string FileUrl(int eventId, int imageId) => $"/api/public/events/{eventId}/images/{imageId}/file";

    [Fact]
    public async Task RoleUser_MayUploadChangeAndDeleteImages()
    {
        var member = await MemberAsync();
        var eventId = await CreateEventAsync(member);

        var image = (await UploadOkAsync(member, eventId, Jpeg()))[0];
        var imageId = image.GetProperty("imageId").GetInt32();
        var updated = await member.PutAsJsonAsync(
            $"/api/admin/events/{eventId}/images/{imageId}", new { description = "Stand der Schülerfirma", sortOrder = 3, isPrimary = true });
        var deleted = await member.DeleteAsync($"/api/admin/events/{eventId}/images/{imageId}");

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var changed = await JsonAsync(updated);
        Assert.Equal(("Stand der Schülerfirma", 3), (changed.GetProperty("description").GetString(), changed.GetProperty("sortOrder").GetInt32()));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateHttpsClient().GetAsync(FileUrl(eventId, imageId))).StatusCode);
    }

    [Fact]
    public async Task AnonymousVisitors_GetTheImages_WithOneDayCaching_ButCannotUpload()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);
        var imageId = (await UploadOkAsync(admin, eventId, Jpeg()))[0].GetProperty("imageId").GetInt32();
        var anonymous = factory.CreateHttpsClient();

        var file = await anonymous.GetAsync(FileUrl(eventId, imageId));

        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("image/jpeg", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal(ImageCaching.PublicCacheControl, file.Headers.CacheControl?.ToString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await UploadAsync(anonymous, eventId, Jpeg())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync($"/api/admin/events/{eventId}/images/{imageId}")).StatusCode);
    }

    [Fact]
    public async Task TheEvent_ListsItsImages_ForVisitorsWithoutFileNames_AndForTheAdminAreaWithIds()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);
        var created = await UploadOkAsync(admin, eventId, Jpeg("eins.jpg"), Jpeg("zwei.jpg"));
        var firstId = created[0].GetProperty("imageId").GetInt32();

        var publicImages = (await JsonAsync(await factory.CreateHttpsClient().GetAsync($"/api/public/events/{eventId}"))).GetProperty("images");
        var adminImages = (await JsonAsync(await admin.GetAsync($"/api/admin/events/{eventId}"))).GetProperty("images");

        Assert.Equal(2, publicImages.GetArrayLength());
        Assert.Equal(FileUrl(eventId, firstId), publicImages[0].GetProperty("url").GetString());
        Assert.True(publicImages[0].GetProperty("isPrimary").GetBoolean());
        Assert.False(publicImages[0].TryGetProperty("fileName", out _));
        Assert.False(publicImages[0].TryGetProperty("imageId", out _));
        Assert.Equal(["eins.jpg", "zwei.jpg"], adminImages.EnumerateArray().Select(i => i.GetProperty("fileName").GetString()));
        Assert.Equal(firstId, adminImages[0].GetProperty("imageId").GetInt32());
        Assert.Equal(FileUrl(eventId, firstId), adminImages[0].GetProperty("url").GetString());
    }

    [Fact]
    public async Task AnImage_IsOnlyDeliveredWithItsOwnEvent()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);
        var otherId = await CreateEventAsync(admin, "Adventscafé");
        var imageId = (await UploadOkAsync(admin, eventId, Jpeg()))[0].GetProperty("imageId").GetInt32();

        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateHttpsClient().GetAsync(FileUrl(otherId, imageId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"/api/admin/events/{otherId}/images/{imageId}")).StatusCode);
    }

    [Fact]
    public async Task DeletingTheEvent_DeletesItsImages()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);
        var imageId = (await UploadOkAsync(admin, eventId, Jpeg()))[0].GetProperty("imageId").GetInt32();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/admin/events/{eventId}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await factory.CreateHttpsClient().GetAsync(FileUrl(eventId, imageId))).StatusCode);
    }

    [Fact]
    public async Task UploadingToAnUnknownEvent_IsNotFound_AndAFileThatIsNoImage_IsRejected()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);

        Assert.Equal(HttpStatusCode.NotFound, (await UploadAsync(admin, 9999, Jpeg())).StatusCode);
        var rejected = await UploadAsync(admin, eventId, ("kein-bild.jpg", "<html></html>"u8.ToArray()));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.True((await JsonAsync(rejected)).GetProperty("errors").TryGetProperty("files", out _));
        Assert.Equal(0, (await JsonAsync(await admin.GetAsync($"/api/admin/events/{eventId}"))).GetProperty("images").GetArrayLength());
    }

    [Fact]
    public async Task TooLargeFiles_AreRejectedWith413()
    {
        var admin = await AdminAsync();
        var eventId = await CreateEventAsync(admin);

        var response = await UploadAsync(admin, eventId, ("riesig.jpg", new byte[11 * 1024 * 1024]));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }
}
