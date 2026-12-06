using Auth0.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Cruce.Server.Data;
using Cruce.Server.Features;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
// Solo el conector local puede comunicar el HTTPS original. El Host se
// conserva y sigue limitado mediante AllowedHosts; no se acepta X-Forwarded-Host.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    if (!builder.Configuration.GetValue<bool>("LocalProxy:Enabled")) return;
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(System.Net.IPAddress.Loopback);
    options.KnownProxies.Add(System.Net.IPAddress.IPv6Loopback);
});
var auth0 = builder.Configuration.GetSection("Auth0");
var domain = auth0["Domain"] ?? string.Empty;
var clientId = auth0["ClientId"] ?? string.Empty;
var clientSecret = auth0["ClientSecret"] ?? string.Empty;
var auth0Configured = !string.IsNullOrWhiteSpace(domain)
    && !string.IsNullOrWhiteSpace(clientId)
    && !string.IsNullOrWhiteSpace(clientSecret);
var databaseConfigured = !string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Cruce"));
builder.Services.AddDbContext<CruceDb>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("Cruce") ?? "Host=localhost;Database=cruce_unconfigured"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Access>();
builder.Services.AddSingleton<ObjectStorage>();
builder.Services.AddAuthentication();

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
else if (!builder.Environment.IsDevelopment() && !args.Contains("--migrate") && !args.Contains("--schema-script"))
{
    throw new InvalidOperationException("Configura Auth0:Domain, Auth0:ClientId y Auth0:ClientSecret para activar el acceso.");
}

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-cruce-csrf";
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddProblemDetails();

var app = builder.Build();
var localProxyEnabled = app.Configuration.GetValue<bool>("LocalProxy:Enabled");
if (args.Contains("--seed-demo") || args.Contains("--seed-demo-proposals"))
{
    if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("La demostración solo se permite en Development.");
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<CruceDb>();
    await DatabaseMigration.ApplyAsync(db);
    if (args.Contains("--seed-demo")) await DemoData.SeedAsync(db, builder.Configuration);
    else await DemoData.ProposalsAsync(db, builder.Configuration);
    return;
}
if (args.Contains("--schema-script"))
{
    await using var scope = app.Services.CreateAsyncScope();
    Console.Write(scope.ServiceProvider.GetRequiredService<CruceDb>().Database.GenerateCreateScript());
    return;
}
if (args.Contains("--migrate"))
{
    if (!databaseConfigured) throw new InvalidOperationException("Configura ConnectionStrings:Cruce.");
    await using var scope = app.Services.CreateAsyncScope();
    await DatabaseMigration.ApplyAsync(scope.ServiceProvider.GetRequiredService<CruceDb>());
    Console.WriteLine("Migraciones aplicadas.");
    return;
}

if (localProxyEnabled) app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment() || localProxyEnabled)
{
    app.UseExceptionHandler();
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/health/ready", async (HttpContext context, CruceDb db) => {
    context.Response.Headers.CacheControl = "no-store";
    if (!auth0Configured || !databaseConfigured) return Results.Json(new { ready = false }, statusCode: 503);
    using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
    deadline.CancelAfter(TimeSpan.FromSeconds(5));
    try
    {
        var applied = await db.Database.SqlQueryRaw<string>("SELECT name AS \"Value\" FROM cruce_migrations").ToArrayAsync(deadline.Token);
        var expected = typeof(DatabaseMigration).Assembly.GetManifestResourceNames().Where(name => name.EndsWith(".sql"));
        var ready = expected.All(applied.Contains);
        return Results.Json(new { ready }, statusCode: ready ? 200 : 503);
    }
    catch (Exception error) when (error is NpgsqlException or OperationCanceledException)
    { return Results.Json(new { ready = false }, statusCode: 503); }
});
if (auth0Configured)
{
    app.UseAuthentication();
}

app.MapGet("/api/session", (HttpContext context, IAntiforgery antiforgery) =>
{
    context.Response.Headers.CacheControl = "no-store";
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

var api = app.MapGroup("/api");
api.AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;
    http.Response.Headers.CacheControl = "no-store";
    if (http.User.Identity?.IsAuthenticated != true) return Results.Problem("Inicia sesión para continuar.", statusCode: 401);
    if (!databaseConfigured) return Results.Problem("Configura PostgreSQL para usar los perfiles y publicaciones.", statusCode: 503);
    if (http.Request.Method is not ("GET" or "HEAD") &&
        !await http.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(http))
        return Results.Problem("La sesión de formulario caducó. Recarga la página.", statusCode: 400);
    try
    {
        await http.RequestServices.GetRequiredService<Access>().MemberAsync();
        return await next(context);
    }
    catch (ApiError e) { return Results.Problem(e.Message, statusCode: e.Status); }
    catch (DbUpdateConcurrencyException) { return Results.Problem("El contenido cambió. Recarga para continuar.", statusCode: 409); }
    catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" })
    { return Results.Problem("Ya existe un registro con esos datos.", statusCode: 409); }
    catch (PostgresException e) when (e.SqlState == "23505")
    { return Results.Problem("La operación ya se completó. Recarga para continuar.", statusCode: 409); }
    catch (NpgsqlException)
    { return Results.Problem("No se pudo conectar con los datos de CRUCE. Comprueba PostgreSQL y sus migraciones.", statusCode: 503); }
});
Profiles.Map(api);
Publications.Map(api);
Administration.Map(api);
Files.Map(api);
Tags.Map(api);

app.Run();

internal sealed record SessionResponse(SessionUser? User, string? LogoutToken, bool Auth0Configured);
internal sealed record SessionUser(string? Name);

public partial class Program { }
