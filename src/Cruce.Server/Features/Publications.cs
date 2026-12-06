using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed record PublicationInput(string Kind, string Title, string Type, string Summary, string Description,
    string Offer, string Speaker, string Section, string Location, string Modality, DateTimeOffset? EventAt,
    DateTimeOffset Deadline, Guid CategoryId, string Tags, string Contact, string SupportUrl, int Version);
public sealed record VersionInput(int Version);
public sealed record ProposalInput(string Offer, string Justification, string Availability, string Contact, string SupportUrl);
public sealed record ReportInput(string Reason);

public static class Publications
{
    public static readonly string[] OpportunityTypes = ["Entrevista", "Nota o comunicado", "Evento o convocatoria", "Oportunidad de cobertura"];
    public static readonly string[] RequestTypes = ["Vocero o especialista", "Información o datos", "Estudio o investigación", "Testimonio o caso", "Entrevista o fuente", "Otro"];

    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/publications", List);
        api.MapGet("/publications/{id:guid}", Detail);
        api.MapPost("/publications", async (PublicationInput input, Access access, CruceDb db) =>
        {
            var member = await access.RequireAsync(PermissionFor(input.Kind));
            Access.Complete(member);
            var post = new Publication { AuthorId = member.Id, Kind = input.Kind };
            await FillAsync(post, input, db);
            db.Publications.Add(post);
            await db.SaveChangesAsync();
            return Results.Ok(post);
        });
        api.MapPut("/publications/{id:guid}", async (Guid id, PublicationInput input, Access access, CruceDb db) =>
        {
            var post = await OwnedAsync(id, access, db);
            Validation.Version(post, input.Version);
            if (post.Status is not ("draft" or "rejected")) throw new ApiError(409, "Solo puedes editar borradores o publicaciones rechazadas.");
            if (input.Kind != post.Kind) throw new ApiError(400, "El tipo de publicación no puede cambiar.");
            await FillAsync(post, input, db);
            post.Status = "draft";
            post.ModerationNote = "";
            post.Version++;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(post);
        });
        api.MapPost("/publications/{id:guid}/submit", async (Guid id, VersionInput input, Access access, CruceDb db) =>
        {
            var post = await OwnedAsync(id, access, db);
            await access.RequireAsync(PermissionFor(post.Kind));
            Access.Complete(await access.MemberAsync());
            Validation.Version(post, input.Version);
            if (post.Status != "draft") throw new ApiError(409, "La publicación ya fue enviada.");
            if (post.Deadline <= DateTimeOffset.UtcNow) throw new ApiError(400, "Actualiza la vigencia antes de enviar.");
            if (!await db.Categories.AnyAsync(c => c.Id == post.CategoryId && c.Active))
                throw new ApiError(400, "Selecciona una categoría activa.");
            post.Status = "pending";
            post.Version++;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(post);
        });
        api.MapPost("/publications/{id:guid}/close", async (Guid id, CloseInput input, Access access, CruceDb db) =>
        {
            var post = await OwnedAsync(id, access, db);
            Validation.Version(post, input.Version);
            Validation.Choice(input.Status, "closed", "resolved");
            if (input.Status == "resolved" && post.Kind != "request") throw new ApiError(400, "Solo una solicitud puede marcarse resuelta.");
            if (post.Status is not ("active" or "pending")) throw new ApiError(409, "Esta publicación ya no admite cierre.");
            post.Status = input.Status;
            post.Version++;
            post.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(post);
        });
        api.MapPost("/publications/{id:guid}/proposals", Propose);
        api.MapGet("/proposals", Proposals);
        api.MapPost("/publications/{id:guid}/reports", async (Guid id, ReportInput input, Access access, CruceDb db) =>
        {
            var member = await access.MemberAsync();
            await VisibleAsync(id, access, db);
            var report = new Report { ReporterId = member.Id, PublicationId = id, Reason = Validation.Text(input.Reason, "El motivo", 2000, true) };
            db.Reports.Add(report);
            await db.SaveChangesAsync();
            return Results.Ok(new { report.Id });
        });
    }
    public sealed record CloseInput(int Version, string Status);
    private static string PermissionFor(string kind) => kind switch
    {
        "opportunity" => "opportunities.create",
        "request" => "requests.create",
        _ => throw new ApiError(400, "Selecciona oportunidad o solicitud.")
    };
    private static async Task FillAsync(Publication p, PublicationInput i, CruceDb db)
    {
        Validation.Choice(i.Type, i.Kind == "opportunity" ? OpportunityTypes : RequestTypes);
        if (!await db.Categories.AnyAsync(c => c.Id == i.CategoryId && c.Active))
            throw new ApiError(400, "Selecciona una categoría activa.");
        if (i.Deadline <= DateTimeOffset.UtcNow || i.Deadline > DateTimeOffset.UtcNow.AddYears(2))
            throw new ApiError(400, "La fecha límite debe ser futura y estar dentro de los próximos dos años.");
        p.Title = Validation.Text(i.Title, "El título", 200, true);
        p.Type = i.Type;
        p.Summary = Validation.Text(i.Summary, "El resumen", 500, i.Kind == "opportunity");
        p.Description = Validation.Text(i.Description, "La descripción", 10000, true);
        p.Offer = Validation.Text(i.Offer, "La oferta o perfil de fuente", 2000, true);
        p.Speaker = Validation.Text(i.Speaker, "El vocero", 300);
        p.Section = Validation.Text(i.Section, "La sección", 200);
        p.Location = Validation.Text(i.Location, "La ubicación", 200);
        p.Modality = Validation.Text(i.Modality, "La modalidad", 100);
        p.EventAt = i.EventAt;
        p.Deadline = i.Deadline;
        p.CategoryId = i.CategoryId;
        await Tags.SetAsync(p, i.Tags, db);
        p.Contact = Validation.Text(i.Contact, "El contacto autorizado", 300);
        p.SupportUrl = Validation.Url(i.SupportUrl);
    }
    public static async Task<Publication> VisibleAsync(Guid id, Access access, CruceDb db)
    {
        var member = await access.MemberAsync();
        var post = await db.Publications.FindAsync(id) ?? throw new ApiError(404, "Publicación no encontrada.");
        if (post.AuthorId == member.Id || await access.HasAsync("content.moderate")) return post;
        var counterpart = (member.ProfessionalRole == "pr" && post.Kind == "request") ||
            (member.ProfessionalRole == "journalist" && post.Kind == "opportunity");
        var participated = await db.Proposals.AnyAsync(p => p.PublicationId == id && p.AuthorId == member.Id);
        if (!(counterpart && post.Status == "active" && post.Deadline > DateTimeOffset.UtcNow) &&
            !(participated && post.Status is "active" or "closed" or "resolved"))
            throw new ApiError(404, "Publicación no disponible.");
        if (await db.Members.AnyAsync(m => m.Id == post.AuthorId && m.Suspended))
            throw new ApiError(404, "Publicación no disponible.");
        return post;
    }
    private static async Task<Publication> OwnedAsync(Guid id, Access access, CruceDb db)
    {
        var member = await access.MemberAsync();
        var post = await db.Publications.FindAsync(id) ?? throw new ApiError(404, "Publicación no encontrada.");
        if (post.AuthorId != member.Id) throw new ApiError(403, "Solo el autor puede gestionar esta publicación.");
        return post;
    }
    private static async Task<IResult> List(HttpRequest request, Access access, CruceDb db)
    {
        var member = await access.MemberAsync();
        var mode = request.Query["mode"].ToString();
        var query = db.Publications.AsNoTracking().Where(p => !db.Members.Any(m => m.Id == p.AuthorId && m.Suspended));
        if (mode == "own") query = query.Where(p => p.AuthorId == member.Id);
        else
        {
            var kind = member.ProfessionalRole == "pr" ? "request" : "opportunity";
            query = query.Where(p => p.Kind == kind && p.Status == "active" && p.Deadline > DateTimeOffset.UtcNow);
        }
        var term = Validation.Text(request.Query["q"], "La búsqueda", 200);
        if (term.Length > 0)
            query = query.Where(p => EF.Functions.ToTsVector("spanish", p.Title + " " + p.Description)
                .Matches(EF.Functions.WebSearchToTsQuery("spanish", term)));
        if (Guid.TryParse(request.Query["category"], out var category))
            query = query.Where(p => p.CategoryId == category || db.Categories.Any(c => c.Id == p.CategoryId && c.ParentId == category));
        var type = Validation.Text(request.Query["type"], "El tipo", 100);
        if (type.Length > 0) query = query.Where(p => p.Type == type);
        var tag = Tags.Normalize(Validation.Text(request.Query["tag"], "La etiqueta", 40));
        if (tag.Length > 0) query = query.Where(p => db.PublicationTags.Any(pt => pt.PublicationId == p.Id &&
            db.Tags.Any(t => t.Id == pt.TagId && t.Slug == tag)));
        foreach (var key in new[] { "location", "section" })
        {
            var value = Validation.Text(request.Query[key], "El filtro", 200).ToLower();
            if (value.Length == 0) continue;
            query = key switch
            {
                "location" => query.Where(p => p.Location.ToLower().Contains(value)),
                "section" => query.Where(p => p.Section.ToLower().Contains(value)),
                _ => query.Where(p => p.Tags.ToLower().Contains(value))
            };
        }
        if (DateTimeOffset.TryParse(request.Query["date"], out var date)) query = query.Where(p => p.Deadline >= date.ToUniversalTime());
        var status = request.Query["status"].ToString();
        if (mode == "own" && status.Length > 0)
            query = status == "expired" ? query.Where(p => p.Status == "active" && p.Deadline <= DateTimeOffset.UtcNow)
                : status == "active" ? query.Where(p => p.Status == "active" && p.Deadline > DateTimeOffset.UtcNow)
                : query.Where(p => p.Status == status);
        var page = int.TryParse(request.Query["page"], out var n) ? Math.Clamp(n, 1, 10000) : 1;
        var pageSize = int.TryParse(request.Query["pageSize"], out var requestedSize) && new[] { 6, 12, 24 }.Contains(requestedSize) ? requestedSize : 12;
        var total = await query.CountAsync();
        var items = await (from post in query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id)
                           join author in db.Members on post.AuthorId equals author.Id
                           join cat in db.Categories on post.CategoryId equals cat.Id
                           select new { post.Id, post.Title, post.Kind, post.Type, post.Summary, post.Status,
                               post.Deadline, post.Location, post.Tags, post.Section, post.CreatedAt,
                               author = author.Name, organization = author.Organization, category = cat.Name })
                           .Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync();
        return Results.Ok(new { items = items.Select(p => new { p.Id, p.Title, p.Kind, p.Type, p.Summary,
            status = p.Status == "active" && p.Deadline <= DateTimeOffset.UtcNow ? "expired" : p.Status,
            p.Deadline, p.Location, p.Tags, p.Section, p.CreatedAt, p.author, p.organization, p.category }), total, page, pageSize });
    }
    private static async Task<IResult> Detail(Guid id, Access access, CruceDb db)
    {
        var post = await VisibleAsync(id, access, db);
        var author = await db.Members.FindAsync(post.AuthorId);
        var attachments = await db.Attachments.Where(a => a.PublicationId == id).Select(a => new { a.Id, a.Name, a.Size }).ToArrayAsync();
        var member = await access.MemberAsync();
        var hasProposed = await db.Proposals.AnyAsync(p => p.PublicationId == id && p.AuthorId == member.Id);
        var proposalCount = post.AuthorId == member.Id ? await db.Proposals.CountAsync(p => p.PublicationId == id) : (int?)null;
        return Results.Ok(new { publication = post, status = Validation.Status(post), hasProposed, proposalCount, author = new {
            author!.Id, author.Name, author.Organization, author.Verification }, attachments });
    }
    private static async Task<IResult> Propose(Guid id, ProposalInput input, Access access, CruceDb db)
    {
        var member = await access.RequireAsync("requests.respond");
        Access.Complete(member);
        await using var tx = await db.Database.BeginTransactionAsync();
        var post = await db.Publications.FromSqlInterpolated($"""SELECT * FROM "Publications" WHERE "Id" = {id} FOR UPDATE""")
            .SingleOrDefaultAsync() ?? throw new ApiError(404, "Solicitud no encontrada.");
        if (post.Kind != "request" || post.Status != "active" || post.Deadline <= DateTimeOffset.UtcNow || post.AuthorId == member.Id)
            throw new ApiError(409, "La solicitud ya no admite propuestas.");
        if (await db.Members.AnyAsync(m => m.Id == post.AuthorId && m.Suspended)) throw new ApiError(404, "Solicitud no disponible.");
        if (await db.Proposals.AnyAsync(p => p.PublicationId == id && p.AuthorId == member.Id))
            throw new ApiError(409, "Ya enviaste una propuesta para esta solicitud.");
        var proposal = new Proposal { PublicationId = id, AuthorId = member.Id,
            Offer = Validation.Text(input.Offer, "La fuente o información", 2000, true),
            Justification = Validation.Text(input.Justification, "La justificación", 4000, true),
            Availability = Validation.Text(input.Availability, "La disponibilidad", 500),
            Contact = Validation.Text(input.Contact, "El contacto autorizado", 300),
            SupportUrl = Validation.Url(input.SupportUrl) };
        db.Proposals.Add(proposal);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Results.Ok(proposal);
    }
    private static async Task<IResult> Proposals(HttpRequest request, Access access, CruceDb db)
    {
        var member = await access.MemberAsync();
        if (member.ProfessionalRole.Length == 0) throw new ApiError(403, "Completa tu perfil.");
        var query = from proposal in db.Proposals.AsNoTracking()
                    join post in db.Publications on proposal.PublicationId equals post.Id
                    join author in db.Members on proposal.AuthorId equals author.Id
                    where proposal.AuthorId == member.Id || post.AuthorId == member.Id
                    select new { proposal, title = post.Title, status = post.Status == "active" && post.Deadline <= DateTimeOffset.UtcNow ? "expired" : post.Status, author = author.Name, authorId = author.Id };
        if (Guid.TryParse(request.Query["publicationId"], out var postId)) query = query.Where(x => x.proposal.PublicationId == postId);
        var page = int.TryParse(request.Query["page"], out var n) ? Math.Clamp(n, 1, 10000) : 1;
        var total = await query.CountAsync();
        var items = await query.OrderByDescending(x => x.proposal.CreatedAt).ThenBy(x => x.proposal.Id).Skip((page - 1) * 12).Take(12).ToArrayAsync();
        return Results.Ok(new { items, total, page });
    }
}
