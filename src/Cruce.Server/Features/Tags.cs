using System.Text;
using System.Text.RegularExpressions;
using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed record TagInput(string Name, bool Active);
public static class Tags
{
    public static string Normalize(string name) => name.Trim().TrimStart('#').Normalize(NormalizationForm.FormKC).ToLowerInvariant();
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/tags", async (CruceDb db) => await db.Tags.Where(t => t.Active).OrderBy(t => t.Name).ToArrayAsync());
        api.MapGet("/admin/tags", async (Access access, CruceDb db) => {
            await access.RequireAsync("tags.manage");
            return Results.Ok(await db.Tags.OrderBy(t => t.Name).Select(t => new { t.Id, t.Name, t.Slug, t.Active,
                usage = db.PublicationTags.Count(pt => pt.TagId == t.Id) }).ToArrayAsync());
        });
        api.MapPost("/admin/tags", async (TagInput input, Access access, CruceDb db) => {
            var actor = await access.RequireAsync("tags.manage");
            var tag = new Tag();
            Fill(tag, input);
            db.Tags.Add(tag);
            Administration.AddAudit(db, actor.Id, "tag.create", tag.Id, tag.Name);
            await db.SaveChangesAsync();
            return Results.Ok(tag);
        });
        api.MapPut("/admin/tags/{id:guid}", async (Guid id, TagInput input, Access access, CruceDb db) => {
            var actor = await access.RequireAsync("tags.manage");
            var tag = await db.Tags.FindAsync(id) ?? throw new ApiError(404, "Etiqueta no encontrada.");
            await using var tx = await db.Database.BeginTransactionAsync();
            Fill(tag, input);
            Administration.AddAudit(db, actor.Id, "tag.update", tag.Id, tag.Name + (tag.Active ? "" : " | inactive"));
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Publications" p SET "Tags" = coalesce((
                    SELECT string_agg('#' || t."Name", ' ' ORDER BY t."Slug")
                    FROM "PublicationTags" pt JOIN "Tags" t ON t."Id" = pt."TagId"
                    WHERE pt."PublicationId" = p."Id"), ''), "Version" = "Version" + 1
                WHERE EXISTS (SELECT 1 FROM "PublicationTags" pt WHERE pt."PublicationId" = p."Id" AND pt."TagId" = {id})
                """);
            await tx.CommitAsync();
            return Results.Ok(tag);
        });
    }
    private static void Fill(Tag tag, TagInput input)
    {
        var name = Validation.Text(input.Name, "La etiqueta", 40, true).TrimStart('#').Normalize(NormalizationForm.FormKC);
        if (!Regex.IsMatch(name, @"^[\p{L}\p{N}][\p{L}\p{N}_-]{0,39}$"))
            throw new ApiError(400, "Usa letras, números, guiones o guiones bajos, sin espacios.");
        tag.Name = name; tag.Slug = Normalize(name); tag.Active = input.Active;
    }
    public static async Task SetAsync(Publication post, string? text, CruceDb db)
    {
        var names = Regex.Split(Validation.Text(text, "Las etiquetas", 500), @"[\s,;]+")
            .Where(x => x.Length > 0).Select(Normalize).Distinct().ToArray();
        if (names.Length > 8) throw new ApiError(400, "Selecciona hasta ocho etiquetas.");
        var old = await db.PublicationTags.Where(pt => pt.PublicationId == post.Id).ToArrayAsync();
        var tags = await db.Tags.Where(t => names.Contains(t.Slug)).OrderBy(t => t.Slug).ToArrayAsync();
        if (tags.Length != names.Length || tags.Any(t => !t.Active && !old.Any(pt => pt.TagId == t.Id)))
            throw new ApiError(400, "Selecciona etiquetas activas del catálogo. Administración puede añadir otras.");
        db.PublicationTags.RemoveRange(old.Where(pt => !tags.Any(t => t.Id == pt.TagId)));
        db.PublicationTags.AddRange(tags.Where(t => !old.Any(pt => pt.TagId == t.Id))
            .Select(t => new PublicationTag { PublicationId = post.Id, TagId = t.Id }));
        post.Tags = string.Join(' ', tags.Select(t => "#" + t.Name));
    }
}
