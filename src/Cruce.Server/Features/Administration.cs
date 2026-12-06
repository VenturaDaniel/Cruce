using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed record ReviewInput(string Status, string Note, int Version = 0);
public sealed record CategoryInput(string Name, Guid? ParentId, bool Active);
public sealed record RoleInput(string Code, string Name, string[] Permissions);
public sealed record MemberAccessInput(bool Suspended, string[] Roles);

public static class Administration
{
    public static void Map(RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin");
        admin.MapGet("/members", async (HttpRequest request, Access access, CruceDb db) =>
        {
            await access.RequireAsync("profiles.verify");
            var query = db.Members.AsNoTracking();
            var term = Validation.Text(request.Query["q"], "La búsqueda", 160).ToLowerInvariant();
            if (term.Length > 0) query = query.Where(m => m.Name.ToLower().Contains(term) || m.Organization.ToLower().Contains(term));
            var role = request.Query["role"].ToString();
            if (role.Length > 0) query = query.Where(m => m.ProfessionalRole == role || db.MemberRoles.Any(r => r.MemberId == m.Id && r.RoleCode == role));
            var verification = request.Query["verification"].ToString();
            if (verification.Length > 0) query = query.Where(m => m.ProfessionalRole != "" && m.Verification == verification);
            var page = Page(request);
            return Results.Ok(new { items = await query.OrderBy(m => m.Verification != "pending")
                .ThenByDescending(m => m.CreatedAt).ThenBy(m => m.Id).Skip((page - 1) * 20).Take(20)
                .Select(m => new { m.Id, m.Name, m.ProfessionalRole, m.Organization, m.Verification,
                    m.VerificationNote, m.EvidenceUrl, m.Suspended, m.Subject, m.Issuer,
                    roles = db.MemberRoles.Where(r => r.MemberId == m.Id).Select(r => r.RoleCode).ToArray() }).ToArrayAsync(),
                total = await query.CountAsync(), page });
        });
        admin.MapPost("/members/{id:guid}/verify", async (Guid id, ReviewInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("profiles.verify");
            Validation.Choice(input.Status, "pending", "verified", "additional-info", "not-approved");
            var member = await db.Members.FindAsync(id) ?? throw new ApiError(404, "Usuario no encontrado.");
            if (member.ProfessionalRole.Length == 0) throw new ApiError(409, "Esta cuenta no tiene un perfil profesional para verificar.");
            member.Verification = input.Status;
            member.VerificationNote = Validation.Text(input.Note, "La observación", 2000, true);
            member.UpdatedAt = DateTimeOffset.UtcNow;
            AddAudit(db, actor.Id, "profile." + input.Status, id, member.VerificationNote);
            await db.SaveChangesAsync();
            return Results.Ok();
        });
        admin.MapPut("/members/{id:guid}/access", async (Guid id, MemberAccessInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("users.manage");
            if (id == actor.Id) throw new ApiError(400, "Otra persona administradora debe cambiar tu propio acceso.");
            var member = await db.Members.FindAsync(id) ?? throw new ApiError(404, "Usuario no encontrado.");
            if (input.Roles is null || input.Roles.Length > 30) throw new ApiError(400, "Selecciona roles válidos.");
            var codes = input.Roles.Distinct().ToArray();
            if (await db.Roles.CountAsync(r => codes.Contains(r.Code)) != codes.Length) throw new ApiError(400, "Hay roles que no existen.");
            if (codes.Any(r => r is "pr" or "journalist" && r != member.ProfessionalRole))
                throw new ApiError(400, "El rol profesional debe coincidir con el perfil.");
            if (member.ProfessionalRole.Length > 0 && !codes.Contains(member.ProfessionalRole))
                throw new ApiError(400, "Conserva el rol del perfil profesional.");
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(842732)");
            if (await db.MemberRoles.AnyAsync(r => r.MemberId == id && r.RoleCode == "admin") &&
                (input.Suspended || !codes.Contains("admin")))
            {
                var others = await (from r in db.MemberRoles join m in db.Members on r.MemberId equals m.Id
                                    where r.RoleCode == "admin" && m.Id != id && !m.Suspended select m.Id).CountAsync();
                if (others == 0) throw new ApiError(409, "Debe permanecer una cuenta administradora activa.");
            }
            await db.MemberRoles.Where(r => r.MemberId == id).ExecuteDeleteAsync();
            db.MemberRoles.AddRange(codes.Select(r => new MemberRole { MemberId = id, RoleCode = r }));
            member.Suspended = input.Suspended;
            AddAudit(db, actor.Id, "member.access", id, string.Join(", ", codes) + (input.Suspended ? " | suspended" : ""));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok();
        });
        admin.MapGet("/publications", async (HttpRequest request, Access access, CruceDb db) =>
        {
            await access.RequireAsync("content.moderate");
            var query = db.Publications.AsNoTracking();
            var status = request.Query["status"].ToString();
            if (status.Length > 0) query = status == "expired" ? query.Where(p => p.Status == "active" && p.Deadline <= DateTimeOffset.UtcNow)
                : status == "active" ? query.Where(p => p.Status == "active" && p.Deadline > DateTimeOffset.UtcNow)
                : query.Where(p => p.Status == status);
            var term = Validation.Text(request.Query["q"], "La búsqueda", 200);
            if (term.Length > 0) query = query.Where(p => EF.Functions.ToTsVector("spanish", p.Title + " " + p.Description)
                .Matches(EF.Functions.WebSearchToTsQuery("spanish", term)));
            var tag = Tags.Normalize(Validation.Text(request.Query["tag"], "La etiqueta", 40));
            if (tag.Length > 0) query = query.Where(p => db.PublicationTags.Any(pt => pt.PublicationId == p.Id && db.Tags.Any(t => t.Id == pt.TagId && t.Slug == tag)));
            var page = Page(request);
            var pageSize = int.TryParse(request.Query["pageSize"], out var requestedSize) && new[] { 6, 12, 24 }.Contains(requestedSize) ? requestedSize : 20;
            var items = await (from post in query.OrderBy(p => p.Status != "pending").ThenByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
                               join author in db.Members on post.AuthorId equals author.Id
                               join category in db.Categories on post.CategoryId equals category.Id
                               select new { post.Id, post.Title, post.Kind, post.Type, post.Summary, post.Status,
                                   post.Deadline, post.Location, post.Tags, category = category.Name, organization = author.Organization })
                .Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync();
            return Results.Ok(new { items = items.Select(p => new { p.Id, p.Title, p.Kind, p.Type, p.Summary,
                status = p.Status == "active" && p.Deadline <= DateTimeOffset.UtcNow ? "expired" : p.Status,
                p.Deadline, p.Location, p.Tags, p.category, p.organization }), total = await query.CountAsync(), page, pageSize });
        });
        admin.MapPost("/publications/{id:guid}/review", async (Guid id, ReviewInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("content.moderate");
            Validation.Choice(input.Status, "active", "rejected", "withdrawn");
            var post = await db.Publications.FindAsync(id) ?? throw new ApiError(404, "Publicación no encontrada.");
            Validation.Version(post, input.Version);
            if (input.Status is "active" or "rejected" && post.Status != "pending")
                throw new ApiError(409, "Solo puedes aprobar o rechazar contenido pendiente.");
            if (input.Status == "withdrawn" && post.Status is not ("active" or "pending" or "closed" or "resolved"))
                throw new ApiError(409, "El contenido ya no admite retiro.");
            if (input.Status == "active" && (post.Deadline <= DateTimeOffset.UtcNow ||
                await db.Members.AnyAsync(m => m.Id == post.AuthorId && m.Suspended)))
                throw new ApiError(409, "El autor debe estar habilitado y la vigencia debe ser futura.");
            post.Status = input.Status;
            post.ModerationNote = Validation.Text(input.Note, "El motivo", 2000, true);
            post.Version++;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            AddAudit(db, actor.Id, "content." + input.Status, id, post.ModerationNote);
            await db.SaveChangesAsync();
            return Results.Ok();
        });
        admin.MapGet("/reports", async (HttpRequest request, Access access, CruceDb db) =>
        {
            await access.RequireAsync("reports.manage");
            var page = Page(request);
            return Results.Ok(new { items = await db.Reports.OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * 20).Take(20).ToArrayAsync(), total = await db.Reports.CountAsync(), page });
        });
        admin.MapPost("/reports/{id:guid}/review", async (Guid id, ReviewInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("reports.manage");
            Validation.Choice(input.Status, "reviewing", "closed");
            var report = await db.Reports.FindAsync(id) ?? throw new ApiError(404, "Reporte no encontrado.");
            report.Status = input.Status;
            report.Note = Validation.Text(input.Note, "La respuesta", 2000, true);
            AddAudit(db, actor.Id, "report." + input.Status, id, report.Note);
            await db.SaveChangesAsync();
            return Results.Ok();
        });
        admin.MapGet("/categories", async (Access access, CruceDb db) =>
        {
            await access.RequireAsync("categories.manage");
            return Results.Ok(await db.Categories.OrderBy(c => c.Name).ToArrayAsync());
        });
        admin.MapPost("/categories", async (CategoryInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("categories.manage");
            var category = new Category();
            await FillCategory(category, input, db);
            db.Categories.Add(category);
            AddAudit(db, actor.Id, "category.create", category.Id, category.Name);
            await db.SaveChangesAsync();
            return Results.Ok(category);
        });
        admin.MapPut("/categories/{id:guid}", async (Guid id, CategoryInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("categories.manage");
            var category = await db.Categories.FindAsync(id) ?? throw new ApiError(404, "Categoría no encontrada.");
            await FillCategory(category, input, db);
            AddAudit(db, actor.Id, "category.update", id, category.Name);
            await db.SaveChangesAsync();
            return Results.Ok(category);
        });
        admin.MapGet("/roles", async (Access access, CruceDb db) =>
        {
            await access.RequireAsync("users.manage");
            var roles = await db.Roles.OrderBy(r => r.Name).ToArrayAsync();
            var grants = await db.RolePermissions.ToArrayAsync();
            return Results.Ok(new { roles = roles.Select(r => new { r.Code, r.Name,
                permissions = grants.Where(g => g.RoleCode == r.Code).Select(g => g.PermissionCode) }),
                permissions = await db.Permissions.Select(p => p.Code).Order().ToArrayAsync() });
        });
        admin.MapPut("/roles/{code}", async (string code, RoleInput input, Access access, CruceDb db) =>
        {
            var actor = await access.RequireAsync("users.manage");
            if (code != input.Code || code.Length > 50 || !System.Text.RegularExpressions.Regex.IsMatch(code, "^[a-z][a-z0-9-]*$"))
                throw new ApiError(400, "Usa un código de rol con letras minúsculas y guiones.");
            if (code is "admin" or "pr" or "journalist") throw new ApiError(400, "Conserva los roles base. Puedes crear roles adicionales.");
            if (input.Permissions is null || input.Permissions.Length > 30) throw new ApiError(400, "Permisos inválidos.");
            var permissions = input.Permissions.Distinct().ToArray();
            if (await db.Permissions.CountAsync(p => permissions.Contains(p.Code)) != permissions.Length)
                throw new ApiError(400, "Hay permisos que no existen.");
            await using var tx = await db.Database.BeginTransactionAsync();
            var role = await db.Roles.FindAsync(code);
            if (role is null) { role = new Role { Code = code }; db.Roles.Add(role); }
            role.Name = Validation.Text(input.Name, "El nombre del rol", 120, true);
            await db.RolePermissions.Where(p => p.RoleCode == code).ExecuteDeleteAsync();
            db.RolePermissions.AddRange(permissions.Select(p => new RolePermission { RoleCode = code, PermissionCode = p }));
            AddAudit(db, actor.Id, "role.update", actor.Id, code + " | " + string.Join(", ", permissions));
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return Results.Ok();
        });
        admin.MapGet("/audit", async (HttpRequest request, Access access, CruceDb db) =>
        {
            await access.RequireAsync("audit.read");
            var page = Page(request);
            return Results.Ok(new { items = await (from audit in db.Audits.OrderByDescending(a => a.CreatedAt).ThenBy(a => a.Id)
                join actor in db.Members on audit.ActorId equals actor.Id
                select new { audit.Id, audit.Action, audit.Target, audit.Note, audit.CreatedAt, actor = actor.Name })
                .Skip((page - 1) * 20).Take(20).ToArrayAsync(), total = await db.Audits.CountAsync(), page });
        });
    }
    private static int Page(HttpRequest r) => int.TryParse(r.Query["page"], out var p) ? Math.Clamp(p, 1, 10000) : 1;
    private static async Task FillCategory(Category category, CategoryInput input, CruceDb db)
    {
        category.Name = Validation.Text(input.Name, "El nombre", 100, true);
        if (input.ParentId == category.Id) throw new ApiError(400, "Una categoría no puede depender de sí misma.");
        if (input.ParentId is { } parent && !await db.Categories.AnyAsync(c => c.Id == parent && c.ParentId == null && c.Active))
            throw new ApiError(400, "Selecciona una categoría principal activa.");
        if (input.ParentId is not null && await db.Categories.AnyAsync(c => c.ParentId == category.Id))
            throw new ApiError(400, "Una categoría con subcategorías debe permanecer en el primer nivel.");
        if (!input.Active && await db.Categories.AnyAsync(c => c.ParentId == category.Id && c.Active))
            throw new ApiError(400, "Desactiva antes sus subcategorías.");
        category.ParentId = input.ParentId;
        category.Active = input.Active;
    }
    public static void AddAudit(CruceDb db, Guid actor, string action, Guid target, string note) =>
        db.Audits.Add(new Audit { ActorId = actor, Action = action, Target = target.ToString(), Note = note });
}
