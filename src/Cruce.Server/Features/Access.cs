using System.Security.Claims;
using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed class ApiError(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public sealed class Access(CruceDb db, IHttpContextAccessor accessor, IConfiguration configuration)
{
    private Member? current;
    public async Task<Member> MemberAsync()
    {
        if (current is not null) return current;
        var principal = accessor.HttpContext!.User;
        if (principal.Identity?.IsAuthenticated != true) throw new ApiError(401, "Inicia sesión para continuar.");
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        var issuer = principal.FindFirst(ClaimTypes.NameIdentifier)?.Issuer
            ?? principal.FindFirst("sub")?.Issuer;
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(issuer))
            throw new ApiError(401, "La sesión no contiene una identidad válida.");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Members" ("Id", "Issuer", "Subject", "Name", "ProfessionalRole", "Organization",
                "JobTitle", "Specialties", "Location", "ProfessionalUrl", "Contact", "Verification",
                "VerificationNote", "EvidenceUrl", "Suspended", "CreatedAt", "UpdatedAt")
            VALUES ({Guid.NewGuid()}, {issuer}, {subject}, {principal.Identity.Name ?? ""}, '', '', '', '', '', '', '',
                'pending', '', '', false, {DateTimeOffset.UtcNow}, {DateTimeOffset.UtcNow})
            ON CONFLICT ("Issuer", "Subject") DO NOTHING
            """);
        current = await db.Members.SingleAsync(x => x.Issuer == issuer && x.Subject == subject);
        if (current.Suspended) throw new ApiError(403, "Tu cuenta está suspendida. Contacta con administración.");
        // Bootstrap requires an exact identity configured on the server.
        if (subject == configuration["Bootstrap:AdminSubject"] &&
            issuer.TrimEnd('/') == configuration["Bootstrap:AdminIssuer"]?.TrimEnd('/'))
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "MemberRoles" ("MemberId", "RoleCode") VALUES ({current.Id}, 'admin') ON CONFLICT DO NOTHING
                """);
        }
        return current;
    }

    public async Task<string[]> PermissionsAsync()
    {
        var member = await MemberAsync();
        return await (from mr in db.MemberRoles
                      join rp in db.RolePermissions on mr.RoleCode equals rp.RoleCode
                      where mr.MemberId == member.Id
                      select rp.PermissionCode).Distinct().ToArrayAsync();
    }
    public async Task<bool> HasAsync(string permission) => (await PermissionsAsync()).Contains(permission);
    public async Task<Member> RequireAsync(string permission)
    {
        var member = await MemberAsync();
        if (!await HasAsync(permission)) throw new ApiError(403, "Tu perfil no tiene permiso para esta acción.");
        return member;
    }
    public static void Complete(Member member)
    {
        if (string.IsNullOrWhiteSpace(member.Name) || string.IsNullOrWhiteSpace(member.ProfessionalRole) ||
            string.IsNullOrWhiteSpace(member.Organization))
            throw new ApiError(409, "Completa tu perfil profesional antes de continuar.");
    }
}

public static class Validation
{
    public static string Text(string? value, string label, int max, bool required = false)
    {
        var text = value?.Trim() ?? "";
        if ((required && text.Length == 0) || text.Length > max)
            throw new ApiError(400, $"{label} debe contener {(required ? "entre 1 y" : "hasta")} {max} caracteres.");
        return text;
    }
    public static string Url(string? value)
    {
        var text = Text(value, "El enlace", 2000);
        if (text.Length > 0 && (!Uri.TryCreate(text, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("https" or "http") || !string.IsNullOrEmpty(uri.UserInfo)))
            throw new ApiError(400, "Ingresa un enlace http o https válido.");
        return text;
    }
    public static void Choice(string value, params string[] options)
    {
        if (!options.Contains(value)) throw new ApiError(400, "Selecciona una opción válida.");
    }
    public static void Version(Publication post, int version)
    {
        if (post.Version != version) throw new ApiError(409, "El contenido cambió. Recarga antes de continuar.");
    }
    public static string Status(Publication post) =>
        post.Status == "active" && post.Deadline <= DateTimeOffset.UtcNow ? "expired" : post.Status;
}
