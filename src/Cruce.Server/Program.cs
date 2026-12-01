using Auth0.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);
var auth0 = builder.Configuration.GetSection("Auth0");
var domain = auth0["Domain"] ?? string.Empty;
var clientId = auth0["ClientId"] ?? string.Empty;
var clientSecret = auth0["ClientSecret"] ?? string.Empty;
var auth0Configured = !string.IsNullOrWhiteSpace(domain)
    && !string.IsNullOrWhiteSpace(clientId)
    && !string.IsNullOrWhiteSpace(clientSecret);

if (auth0Configured)
{
    builder.Services.AddAuth0WebAppAuthentication(options =>
    {
        options.Domain = domain;
        options.ClientId = clientId;
        options.ClientSecret = clientSecret;
        options.CallbackPath = "/callback";
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.Scope = "openid profile";
        options.OpenIdConnectEvents = new OpenIdConnectEvents
        {
            OnRemoteFailure = context =>
            {
                context.HandleResponse();
                context.Response.Redirect("/?acceso=error");
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.Configure<OpenIdConnectOptions>(Auth0Constants.AuthenticationScheme, options =>
    {
        options.UsePkce = true;
        options.SaveTokens = false;
    });

    builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = "__Host-cruce-session";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
}
else if (!builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Configura Auth0:Domain, Auth0:ClientId y Auth0:ClientSecret para activar el acceso.");
}

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-cruce-csrf";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddProblemDetails();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
if (auth0Configured)
{
    app.UseAuthentication();
}

app.MapGet("/api/session", (HttpContext context, IAntiforgery antiforgery) =>
{
    if (context.User.Identity?.IsAuthenticated != true)
    {
        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new SessionResponse(null, null, auth0Configured));
    }

    var user = new SessionUser(context.User.Identity.Name);
    var logoutToken = antiforgery.GetAndStoreTokens(context).RequestToken;
    return Results.Ok(new SessionResponse(user, logoutToken, auth0Configured));
});

app.MapGet("/auth/login", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (!auth0Configured)
    {
        return Results.Problem("El inicio de sesión requiere la configuración local de Auth0.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    var properties = new LoginAuthenticationPropertiesBuilder()
        .WithRedirectUri("/")
        .Build();
    return Results.Challenge(properties, [Auth0Constants.AuthenticationScheme]);
});

app.MapPost("/auth/logout", async (HttpContext context, IAntiforgery antiforgery) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (context.User.Identity?.IsAuthenticated != true)
    {
        return Results.Unauthorized();
    }

    if (!await antiforgery.IsRequestValidAsync(context))
    {
        return Results.BadRequest();
    }

    var properties = new LogoutAuthenticationPropertiesBuilder()
        .WithRedirectUri("/")
        .Build();
    await context.SignOutAsync(Auth0Constants.AuthenticationScheme, properties);
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Empty;
});

app.Run();

internal sealed record SessionResponse(SessionUser? User, string? LogoutToken, bool Auth0Configured);
internal sealed record SessionUser(string? Name);
