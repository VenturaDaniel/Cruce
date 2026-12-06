using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json.Nodes;
using Cruce.Server.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace Cruce.Tests;

public sealed class TestLogin(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var subject = Request.Headers["X-Test-User"].ToString();
        if (subject.Length == 0) return Task.FromResult(AuthenticateResult.NoResult());
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, subject, ClaimValueTypes.String, "https://test.cruce/"),
            new Claim(ClaimTypes.Name, subject) };
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name)), Scheme.Name)));
    }
}

public sealed class WorkflowTests
{
    [Fact]
    public async Task ModerationPermissionsPrivacyAndConcurrentResponses()
    {
        var config = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build();
        var source = config.GetConnectionString("Cruce") ?? throw new InvalidOperationException("Configura PostgreSQL con scripts/Database.ps1.");
        var connection = new NpgsqlConnectionStringBuilder(source);
        var testDatabase = "cruce_test_" + Guid.NewGuid().ToString("N");
        var adminBuilder = new NpgsqlConnectionStringBuilder(source) { Database = "postgres" };
        await using var adminConnection = new NpgsqlConnection(adminBuilder.ConnectionString);
        await adminConnection.OpenAsync();
        await using (var create = new NpgsqlCommand($"CREATE DATABASE \"{testDatabase}\"", adminConnection))
            await create.ExecuteNonQueryAsync();
        connection.Database = testDatabase;
        try
        {
            await using var factory = new Factory(connection.ConnectionString);
            using var first = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
            using var scope = factory.Services.CreateScope();
            await DatabaseMigration.ApplyAsync(scope.ServiceProvider.GetRequiredService<CruceDb>());
            await DatabaseMigration.ApplyAsync(scope.ServiceProvider.GetRequiredService<CruceDb>());
            Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/me")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/health/ready")).StatusCode);
            using var pr = await Client(factory, "pr");
            using var journalist = await Client(factory, "journalist");
            using var other = await Client(factory, "other");
            using var admin = await Client(factory, "admin");
            using var pr2 = await Client(factory, "pr2");
            await Profile(pr, "pr"); await Profile(pr2, "pr"); await Profile(journalist, "journalist"); await Profile(other, "journalist");
            var filteredMembers = await admin.GetFromJsonAsync<JsonObject>("/api/admin/members?role=journalist&q=Independiente&verification=pending");
            Assert.Equal(2, filteredMembers!["total"]!.GetValue<int>());
            var adminMe = await admin.GetFromJsonAsync<JsonObject>("/api/me");
            var adminId = adminMe!["profile"]!["id"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/admin/members/" + adminId + "/verify", new { status = "verified", note = "No tiene perfil profesional" })).StatusCode);
            var categories = await pr.GetFromJsonAsync<JsonArray>("/api/categories");
            var category = categories![0]!["id"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.Forbidden, (await pr.PostAsJsonAsync("/api/admin/tags", new { name = "TIC", active = true })).StatusCode);
            var createdTag = await admin.PostAsJsonAsync("/api/admin/tags", new { name = "TIC", active = true });
            Assert.True(createdTag.IsSuccessStatusCode);
            var ticId = (await createdTag.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/admin/tags", new { name = "#tic", active = true })).StatusCode);
            foreach (var tagName in new[] { "#TI", "#TIC" })
            {
                var response = await pr.PostAsJsonAsync("/api/publications", Input("opportunity", "Etiqueta " + tagName, category, tags: tagName));
                Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
                var taggedId = (await response.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
                await Send(pr, taggedId, "submit", new { version = 1 });
                await Ok(admin.PostAsJsonAsync("/api/admin/publications/" + taggedId + "/review", new { status = "active", note = "Ejemplo de filtro exacto", version = 2 }));
            }
            var exactTag = await journalist.GetFromJsonAsync<JsonObject>("/api/publications?tag=%23ti");
            Assert.Equal(1, exactTag!["total"]!.GetValue<int>());
            var moderatedTag = await admin.GetFromJsonAsync<JsonObject>("/api/admin/publications?tag=ti&status=active&q=Etiqueta");
            Assert.Equal(1, moderatedTag!["total"]!.GetValue<int>());
            await Ok(admin.PutAsJsonAsync("/api/admin/tags/" + ticId, new { name = "Innovación", active = false }));
            Assert.Equal(1, (await journalist.GetFromJsonAsync<JsonObject>("/api/publications?tag=innovaci%C3%B3n"))!["total"]!.GetValue<int>());
            var activeTags = await pr.GetFromJsonAsync<JsonArray>("/api/tags");
            Assert.DoesNotContain(activeTags!, t => t!["id"]!.GetValue<string>() == ticId);
            Assert.Equal(HttpStatusCode.BadRequest, (await pr.PostAsJsonAsync("/api/publications", Input("opportunity", "Inactiva", category, tags: "#Innovación"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await pr.PostAsJsonAsync("/api/publications", Input("opportunity", "Desconocida", category, tags: "#NoExiste"))).StatusCode);
            var opportunity = await Post(pr, "opportunity", "Entrevista sobre ciencia urbana", category);
            var opportunityId = opportunity["id"]!.GetValue<string>();
            await Send(pr, opportunityId, "submit", new { version = 1 });
            Assert.Equal(HttpStatusCode.NotFound, (await journalist.GetAsync("/api/publications/" + opportunityId)).StatusCode);
            await Ok(admin.PostAsJsonAsync("/api/admin/publications/" + opportunityId + "/review", new { status = "rejected", note = "Precisar alcance", version = 2 }));
            Assert.Equal(HttpStatusCode.Conflict, (await pr.PutAsJsonAsync("/api/publications/" + opportunityId,
                Input("opportunity", "Entrevista corregida", category, 2))).StatusCode);
            await Ok(pr.PutAsJsonAsync("/api/publications/" + opportunityId, Input("opportunity", "Entrevista corregida", category, 3)));
            await Send(pr, opportunityId, "submit", new { version = 4 });
            await Ok(admin.PostAsJsonAsync("/api/admin/publications/" + opportunityId + "/review", new { status = "active", note = "Alcance corregido", version = 5 }));
            Assert.True((await journalist.GetAsync("/api/publications/" + opportunityId)).IsSuccessStatusCode);
            for (var extra = 0; extra < 4; extra++) await Post(pr, "opportunity", "Borrador para paginación " + extra, category);
            var adminPage = await admin.GetFromJsonAsync<JsonObject>("/api/admin/publications?pageSize=6");
            Assert.Equal(6, adminPage!["pageSize"]!.GetValue<int>());
            Assert.Equal(6, adminPage["items"]!.AsArray().Count);
            var secondPage = await admin.GetFromJsonAsync<JsonObject>("/api/admin/publications?pageSize=6&page=2");
            Assert.Single(secondPage!["items"]!.AsArray());
            Assert.DoesNotContain(secondPage["items"]![0]!["id"]!.GetValue<string>(), adminPage["items"]!.AsArray().Select(p => p!["id"]!.GetValue<string>()));
            Assert.All(adminPage["items"]!.AsArray(), item => Assert.NotNull(item!["tags"]));
            var reportResponse = await journalist.PostAsJsonAsync("/api/publications/" + opportunityId + "/reports", new { reason = "Revisar la fuente" });
            Assert.True(reportResponse.IsSuccessStatusCode);
            var reportId = (await reportResponse.Content.ReadFromJsonAsync<JsonObject>())!["id"]!.GetValue<string>();
            await Ok(admin.PostAsJsonAsync("/api/admin/reports/" + reportId + "/review", new { status = "closed", note = "Revisado" }));
            Assert.Equal(HttpStatusCode.Forbidden, (await journalist.GetAsync("/api/admin/reports")).StatusCode);
            var request = await Post(journalist, "request", "Solicitud de agua urbana", category);
            var id = request["id"]!.GetValue<string>();
            Assert.Equal(HttpStatusCode.Forbidden, (await pr.PostAsJsonAsync("/api/publications", Input("request", "Inválida", category))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await pr.GetAsync("/api/publications/" + id)).StatusCode);
            var submitted = await Send(journalist, id, "submit", new { version = 1 });
            Assert.Equal("pending", submitted["status"]!.GetValue<string>());
            Assert.Equal(0, (await pr.GetFromJsonAsync<JsonObject>("/api/publications"))!["total"]!.GetValue<int>());
            await Ok(admin.PostAsJsonAsync("/api/admin/publications/" + id + "/review", new { status = "active", note = "Contenido pertinente", version = 2 }));
            Assert.False((await pr.GetFromJsonAsync<JsonObject>("/api/publications/" + id))!["hasProposed"]!.GetValue<bool>());
            var search = await pr.GetFromJsonAsync<JsonObject>("/api/publications?q=agua");
            Assert.Equal(1, search!["total"]!.GetValue<int>());
            var answers = await Task.WhenAll(
                pr.PostAsJsonAsync("/api/publications/" + id + "/proposals", Proposal()),
                pr.PostAsJsonAsync("/api/publications/" + id + "/proposals", Proposal()));
            Assert.Single(answers, r => r.IsSuccessStatusCode);
            Assert.Single(answers, r => r.StatusCode == HttpStatusCode.Conflict);
            var participantDetail = await pr.GetFromJsonAsync<JsonObject>("/api/publications/" + id);
            Assert.True(participantDetail!["hasProposed"]!.GetValue<bool>());
            Assert.Null(participantDetail["proposalCount"]);
            Assert.Equal(1, (await journalist.GetFromJsonAsync<JsonObject>("/api/publications/" + id))!["proposalCount"]!.GetValue<int>());
            var received = await journalist.GetFromJsonAsync<JsonObject>("/api/proposals");
            Assert.Equal(1, received!["total"]!.GetValue<int>());
            Assert.Equal("Contacto autorizado", received["items"]![0]!["proposal"]!["contact"]!.GetValue<string>());
            Assert.Equal(0, (await other.GetFromJsonAsync<JsonObject>("/api/proposals"))!["total"]!.GetValue<int>());
            Assert.Equal(HttpStatusCode.Forbidden, (await other.PostAsJsonAsync("/api/publications/" + id + "/close", new { version = 3, status = "closed" })).StatusCode);
            var profile = await pr.GetFromJsonAsync<JsonObject>("/api/me");
            var prId = profile!["profile"]!["id"]!.GetValue<string>();
            var visible = await other.GetFromJsonAsync<JsonObject>("/api/profiles/" + prId);
            Assert.Null(visible!["contact"]); Assert.Null(visible["evidenceUrl"]); Assert.Null(visible["subject"]);
            await Send(journalist, id, "close", new { version = 3, status = "resolved" });
            Assert.Equal(HttpStatusCode.Conflict, (await pr2.PostAsJsonAsync("/api/publications/" + id + "/proposals", Proposal())).StatusCode);
            var role = new { code = "moderator", name = "Moderador", permissions = new[] { "content.moderate" } };
            await Ok(admin.PutAsJsonAsync("/api/admin/roles/moderator", role));
            Assert.Equal(HttpStatusCode.Forbidden, (await pr.GetAsync("/api/admin/publications")).StatusCode);
            await Ok(admin.PutAsJsonAsync("/api/admin/members/" + prId + "/access", new { suspended = false, roles = new[] { "pr", "moderator" } }));
            Assert.True((await pr.GetAsync("/api/admin/publications")).IsSuccessStatusCode);
            await Ok(admin.PutAsJsonAsync("/api/admin/members/" + prId + "/access", new { suspended = false, roles = new[] { "pr" } }));
            Assert.Equal(HttpStatusCode.Forbidden, (await pr.GetAsync("/api/admin/publications")).StatusCode);
            pr.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
            Assert.Equal(HttpStatusCode.BadRequest, (await pr.PutAsJsonAsync("/api/me", new { })).StatusCode);
            await Ok(admin.PutAsJsonAsync("/api/admin/members/" + prId + "/access", new { suspended = true, roles = new[] { "pr" } }));
            Assert.Equal(HttpStatusCode.Forbidden, (await pr.GetAsync("/api/me")).StatusCode);
            Assert.True((await admin.GetFromJsonAsync<JsonObject>("/api/admin/audit"))!["total"]!.GetValue<int>() >= 4);
        }
        finally
        {
            NpgsqlConnection.ClearAllPools();
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{testDatabase}\" WITH (FORCE)", adminConnection);
            await drop.ExecuteNonQueryAsync();
        }
    }
    private static async Task<HttpClient> Client(Factory factory, string subject)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add("X-Test-User", subject);
        var session = await client.GetFromJsonAsync<JsonObject>("/api/session");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", session!["logoutToken"]!.GetValue<string>());
        return client;
    }
    private static Task Profile(HttpClient c, string role) => Ok(c.PutAsJsonAsync("/api/me", new {
        name = role, role, organization = "Independiente", jobTitle = "", specialties = "Ciencia", location = "Lima",
        professionalUrl = "", contact = "Contacto privado", evidenceUrl = "https://example.com/portfolio" }));
    private static object Input(string kind, string title, string category, int version = 0, string tags = "agua") => new {
        kind, title, type = kind == "request" ? "Otro" : "Entrevista", summary = "Resumen", description = "Análisis del agua urbana",
        offer = "Una especialista", speaker = "", section = "Ciencia", location = "Lima", modality = "", eventAt = (string?)null,
        deadline = DateTimeOffset.UtcNow.AddDays(2), categoryId = category, tags, contact = "Contacto público autorizado", supportUrl = "", version };
    private static object Proposal() => new { offer = "Fuente", justification = "Conoce la necesidad", availability = "Mañana", contact = "Contacto autorizado", supportUrl = "" };
    private static async Task<JsonObject> Post(HttpClient c, string kind, string title, string category)
    {
        var r = await c.PostAsJsonAsync("/api/publications", Input(kind, title, category));
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JsonObject>())!;
    }
    private static async Task<JsonObject> Send(HttpClient c, string id, string action, object body)
    {
        var r = await c.PostAsJsonAsync("/api/publications/" + id + "/" + action, body);
        Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
        return (await r.Content.ReadFromJsonAsync<JsonObject>())!;
    }
    private static async Task Ok(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }
    private sealed class Factory(string connection) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Cruce"] = connection, ["Bootstrap:AdminSubject"] = "admin",
                ["Bootstrap:AdminIssuer"] = "https://test.cruce/"
            }));
            builder.ConfigureServices(services => services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Test";
                options.DefaultChallengeScheme = "Test";
            }).AddScheme<AuthenticationSchemeOptions, TestLogin>("Test", _ => { }));
        }
    }
}
