using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Soma.Api.IntegrationTests.Fixtures;
using Soma.Modules.Identity.Dtos.Auth;
using Soma.Modules.Identity.Dtos.Schools;

namespace Soma.Api.IntegrationTests;

[Collection("Soma")]
public sealed class SchoolsLogoTests
{
    private const string DevOwnerEmail = "owner@kilimani.local";
    private const string DevOwnerPassword = "change-me-in-prod";

    private readonly SomaWebFactory _factory;
    private readonly SeededPostgresFixture _pg;

    public SchoolsLogoTests(SomaWebFactory factory, SeededPostgresFixture pg, RedisFixture redis)
    {
        factory.Bind(pg, redis);
        _factory = factory;
        _pg = pg;
    }

    [Fact]
    public async Task Logo_upload_returns_school_with_logo_url_and_persists_change()
    {
        using var client = await AuthenticatedClient();
        using var form = BuildLogoForm("logo.png", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47 });

        var resp = await client.PostAsync("/schools/me/logo", form);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<SchoolResponseDto>();
        Assert.NotNull(dto);
        Assert.False(string.IsNullOrWhiteSpace(dto!.LogoUrl));
        Assert.Contains("logos/", dto.LogoUrl);

        await using var verify = _pg.CreateAdminContext();
        var stored = await verify.Schools.FirstAsync(s => s.Id == _pg.SeededSchoolId);
        Assert.Equal(dto.LogoUrl, stored.LogoUrl);
    }

    [Fact]
    public async Task Logo_upload_rejects_unsupported_content_type_with_400()
    {
        using var client = await AuthenticatedClient();
        using var form = BuildLogoForm("logo.bmp", "image/bmp", new byte[] { 0x42, 0x4D });

        var resp = await client.PostAsync("/schools/me/logo", form);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Logo_upload_rejects_mime_extension_mismatch_with_400()
    {
        using var client = await AuthenticatedClient();
        using var form = BuildLogoForm("logo.jpg", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47 });

        var resp = await client.PostAsync("/schools/me/logo", form);

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Logo_upload_requires_authentication()
    {
        using var client = _factory.ClientForSubdomain("kilimani");
        using var form = BuildLogoForm("logo.png", "image/png", new byte[] { 0x89 });

        var resp = await client.PostAsync("/schools/me/logo", form);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    private async Task<HttpClient> AuthenticatedClient()
    {
        var client = _factory.ClientForSubdomain("kilimani");
        var loginResp = await client.PostAsJsonAsync("/auth/login",
            new LoginRequestDto(DevOwnerEmail, DevOwnerPassword));
        loginResp.EnsureSuccessStatusCode();
        var login = (await loginResp.Content.ReadFromJsonAsync<LoginResponseDto>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private static MultipartFormDataContent BuildLogoForm(string fileName, string contentType, byte[] payload)
    {
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "file", fileName);
        return content;
    }
}
