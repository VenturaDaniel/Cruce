using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed record ProfileInput(string Name, string Role, string Organization, string JobTitle,
    string Specialties, string Location, string ProfessionalUrl, string Contact, string EvidenceUrl);

public static class Profiles
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/overview", async (Access access, CruceDb db) => {
            var member = await access.MemberAsync();
            var permissions = await access.PermissionsAsync();
            var kind = member.ProfessionalRole == "pr" ? "request" : "opportunity";
            return Results.Ok(new {
                own = await db.Publications.CountAsync(p => p.AuthorId == member.Id),
                available = member.ProfessionalRole.Length == 0 ? 0 : await db.Publications.CountAsync(p => p.Kind == kind &&
                    p.Status == "active" && p.Deadline > DateTimeOffset.UtcNow && !db.Members.Any(m => m.Id == p.AuthorId && m.Suspended)),
                proposals = await db.Proposals.CountAsync(p => p.AuthorId == member.Id || db.Publications.Any(x => x.Id == p.PublicationId && x.AuthorId == member.Id)),
                pending = permissions.Contains("content.moderate") ? await db.Publications.CountAsync(p => p.Status == "pending") : 0,
                members = permissions.Contains("profiles.verify") ? await db.Members.CountAsync() : 0,
                reports = permissions.Contains("reports.manage") ? await db.Reports.CountAsync(r => r.Status != "closed") : 0
            });
        });
        api.MapGet("/me", async (Access access) =>
        {
            var member = await access.MemberAsync();
            return Results.Ok(new { profile = member, permissions = await access.PermissionsAsync() });
        });
        api.MapPut("/me", async (ProfileInput input, Access access, CruceDb db) =>
        {
            var member = await access.MemberAsync();
            Validation.Choice(input.Role, "pr", "journalist");
            if (member.ProfessionalRole.Length > 0 && member.ProfessionalRole != input.Role)
                throw new ApiError(409, "El tipo de perfil se conserva para mantener la autoría. Solicita su cambio a administración.");
            var name = Validation.Text(input.Name, "El nombre", 160, true);
            var org = Validation.Text(input.Organization, "La organización o medio", 200, true);
            var evidence = Validation.Url(input.EvidenceUrl);
            var requiresReview = member.EvidenceUrl != evidence || member.Name != name || member.Organization != org;
            member.Name = name;
            member.Organization = org;
            member.JobTitle = Validation.Text(input.JobTitle, "El cargo", 160);
            member.Specialties = Validation.Text(input.Specialties, "Las especialidades", 500);
            member.Location = Validation.Text(input.Location, "La ubicación", 200);
            member.ProfessionalUrl = Validation.Url(input.ProfessionalUrl);
            member.Contact = Validation.Text(input.Contact, "El contacto privado", 300);
            member.EvidenceUrl = evidence;
            if (requiresReview)
            {
                member.Verification = "pending";
                member.VerificationNote = "";
            }
            member.UpdatedAt = DateTimeOffset.UtcNow;
            await using var tx = await db.Database.BeginTransactionAsync();
            if (member.ProfessionalRole.Length == 0)
            {
                var count = await db.Members.Where(x => x.Id == member.Id && x.ProfessionalRole == "")
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ProfessionalRole, input.Role));
                if (count == 0) throw new ApiError(409, "El perfil se actualizó en otra sesión. Recarga para continuar.");
                member.ProfessionalRole = input.Role;
                db.MemberRoles.Add(new MemberRole { MemberId = member.Id, RoleCode = input.Role });
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok(new { profile = member, permissions = await access.PermissionsAsync() });
        });
        api.MapGet("/profiles/{id:guid}", async (Guid id, Access access, CruceDb db) =>
        {
            await access.MemberAsync();
            var member = await db.Members.FindAsync(id) ?? throw new ApiError(404, "Perfil no encontrado.");
            if (member.Suspended) throw new ApiError(404, "Perfil no disponible.");
            return Results.Ok(new
            {
                member.Id, member.Name, member.ProfessionalRole, member.Organization, member.JobTitle,
                member.Specialties, member.Location, member.ProfessionalUrl, member.Verification, member.UpdatedAt
            });
        });
        api.MapGet("/categories", async (CruceDb db) =>
            await db.Categories.Where(c => c.Active).OrderBy(c => c.Name).ToArrayAsync());
    }
}
