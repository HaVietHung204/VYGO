using System.Net;
using System.Net.Http.Json;
using ChoThongMinh.Contracts;

namespace ChoThongMinh.Tests;

[Collection("app")]
public class AccountTests(AppFixture app)
{
    static readonly HttpMethod Get = HttpMethod.Get, Post = HttpMethod.Post, Put = HttpMethod.Put;

    [Fact]
    public async Task Setup_only_once() =>
        Assert.Equal(HttpStatusCode.Conflict, (await app.CreateClient().PostAsJsonAsync("api/v1/auth/setup", new SetupRequest { FullName = "x", Phone = "0988888888", Password = "matkhau123" })).StatusCode);

    [Fact]
    public async Task Register_validates_and_rejects_duplicate()
    {
        var u = await app.NewUser();
        await u.Fails(HttpStatusCode.Conflict, Post, "auth/register", new RegisterRequest { FullName = "Trùng", Phone = "+84" + u.Auth.User.Phone[1..], Password = "matkhau123" }, "phone_taken");
        await u.Fails(HttpStatusCode.BadRequest, Post, "auth/register", new RegisterRequest { FullName = "Ngắn", Phone = "0987654321", Password = "123" }, "validation");
        await u.Fails(HttpStatusCode.BadRequest, Post, "auth/register", new RegisterRequest { FullName = "Sai", Phone = "12345", Password = "matkhau123" }, "bad_phone");
        Assert.Empty((await u.Get<MeDto>("me")).Roles);
    }

    [Fact]
    public async Task Locks_after_five_wrong_passwords()
    {
        var u = await app.NewUser();
        for (var i = 0; i < 5; i++) await u.Fails(HttpStatusCode.Unauthorized, Post, "auth/login", new LoginRequest { Phone = u.Auth.User.Phone, Password = "saimatkhau" }, "bad_credentials");
        await u.Fails(HttpStatusCode.TooManyRequests, Post, "auth/login", new LoginRequest { Phone = u.Auth.User.Phone, Password = "matkhau123" }, "locked");
    }

    [Fact]
    public async Task Refresh_rotates_and_logout_revokes()
    {
        var u = await app.NewUser();
        var r = await u.Post<AuthResponse>("auth/refresh", new RefreshRequest { RefreshToken = u.Auth.RefreshToken });
        Assert.NotEqual(u.Auth.RefreshToken, r.RefreshToken);
        await u.Ok(Post, "auth/logout", new RefreshRequest { RefreshToken = r.RefreshToken });
        await u.Fails(HttpStatusCode.Unauthorized, Post, "auth/refresh", new RefreshRequest { RefreshToken = r.RefreshToken }, "session_expired");
        await u.Fails(HttpStatusCode.Unauthorized, Post, "auth/refresh", new RefreshRequest { RefreshToken = "bịa" });
    }

    [Fact]
    public async Task Web_gets_refresh_token_only_in_httponly_cookie()
    {
        var c = app.CreateClient(); c.DefaultRequestHeaders.Add("X-Client", "web");
        var phone = (await app.NewUser()).Auth.User.Phone;
        var r = await c.PostAsJsonAsync("api/v1/auth/login", new LoginRequest { Phone = phone, Password = "matkhau123" });
        Assert.Null((await r.Read<AuthResponse>()).RefreshToken);
        var cookie = Assert.Single(r.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie); Assert.Contains("samesite=strict", cookie);
        Assert.Equal(phone, (await (await c.PostAsJsonAsync("api/v1/auth/refresh", new RefreshRequest())).Read<AuthResponse>()).User.Phone);
    }

    [Fact]
    public async Task Changing_password_signs_out_other_devices()
    {
        var u = await app.NewUser();
        await u.Fails(HttpStatusCode.BadRequest, Post, "auth/change-password", new ChangePasswordRequest { CurrentPassword = "sai", NewPassword = "matkhaumoi1" }, "wrong_password");
        var fresh = await u.Post<AuthResponse>("auth/change-password", new ChangePasswordRequest { CurrentPassword = "matkhau123", NewPassword = "matkhaumoi1" });
        await u.Fails(HttpStatusCode.Unauthorized, Post, "auth/refresh", new RefreshRequest { RefreshToken = u.Auth.RefreshToken });
        await u.Ok(Post, "auth/refresh", new RefreshRequest { RefreshToken = fresh.RefreshToken });
    }

    [Fact]
    public async Task Admin_can_lock_and_reset_and_effect_is_immediate()
    {
        var u = await app.NewUser();
        await u.Fails(HttpStatusCode.Forbidden, Get, "users");
        var pw = await app.Admin.Post<TemporaryPasswordDto>($"users/{u.Id}/reset-password", new { });
        await u.Fails(HttpStatusCode.Unauthorized, Post, "auth/login", new LoginRequest { Phone = u.Auth.User.Phone, Password = "matkhau123" });
        await u.Ok(Post, "auth/login", new LoginRequest { Phone = u.Auth.User.Phone, Password = pw.Password });
        await app.Admin.Ok(Put, $"users/{u.Id}/active", new SetActiveRequest { IsActive = false });
        await u.Fails(HttpStatusCode.Unauthorized, Get, "me");
        await u.Fails(HttpStatusCode.Unauthorized, Get, "me/stalls");
        await app.Admin.Fails(HttpStatusCode.BadRequest, Put, $"users/{app.Admin.Id}/active", new SetActiveRequest(), "self");
        Assert.Contains((await app.Admin.Get<Page<UserDto>>("users?q=" + u.Auth.User.Phone)).Items, x => x.Id == u.Id && !x.IsActive);
    }

    [Fact]
    public async Task Everything_private_needs_login()
    {
        var c = app.CreateClient(); var id = Guid.NewGuid();
        foreach (var url in new[] { "me", "me/stalls", "users", $"stalls/{id}/detail", $"stalls/{id}/members", $"stalls/{id}/products/manage", $"products/{id}/prices", $"products/{id}/stock" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("api/v1/" + url)).StatusCode);
        foreach (var url in new[] { "markets", "catalog/categories", "catalog/products", $"markets/{app.MarketId}/products", $"markets/{app.MarketId}/stalls" })
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("api/v1/" + url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("api/v1/khong-co")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("openapi/v1.json")).StatusCode);
    }
}
