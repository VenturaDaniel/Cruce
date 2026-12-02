using Amazon.S3;
using Amazon.S3.Model;
using Cruce.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Features;

public sealed record UploadInput(Guid? PublicationId, Guid? ProposalId, string Name, string MimeType, long Size);

public sealed class ObjectStorage : IDisposable
{
    private readonly AmazonS3Client? client;
    private readonly string bucket;
    public bool Configured => client is not null && bucket.Length > 0;
    public ObjectStorage(IConfiguration config)
    {
        var r2 = config.GetSection("R2");
        bucket = r2["Bucket"] ?? "";
        if (new[] { "AccountId", "AccessKeyId", "SecretAccessKey", "Bucket" }.All(k => !string.IsNullOrWhiteSpace(r2[k])))
            client = new AmazonS3Client(r2["AccessKeyId"], r2["SecretAccessKey"], new AmazonS3Config
            {
                ServiceURL = $"https://{r2["AccountId"]}.r2.cloudflarestorage.com",
                ForcePathStyle = true
            });
    }
    public async Task<string> UploadAsync(Attachment file)
    {
        if (!Configured) throw new ApiError(503, "La carga de archivos estará disponible cuando se configure el almacenamiento.");
        return await client!.GetPreSignedURLAsync(new GetPreSignedUrlRequest { BucketName = bucket,
            Key = file.Key, Verb = HttpVerb.PUT, Expires = DateTime.UtcNow.AddMinutes(5), ContentType = file.MimeType });
    }
    public async Task<string> DownloadAsync(Attachment file)
    {
        if (!Configured) throw new ApiError(503, "El almacenamiento de archivos no está disponible.");
        try
        {
            var meta = await client!.GetObjectMetadataAsync(bucket, file.Key);
            if (meta.ContentLength != file.Size || meta.Headers.ContentType != file.MimeType)
                throw new ApiError(409, "El archivo no coincide con la carga autorizada.");
        }
        catch (AmazonS3Exception e) when (e.StatusCode == System.Net.HttpStatusCode.NotFound)
        { throw new ApiError(404, "El archivo aún no se ha cargado."); }
        return await client!.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = bucket, Key = file.Key, Verb = HttpVerb.GET, Expires = DateTime.UtcNow.AddMinutes(2),
            ResponseHeaderOverrides = new ResponseHeaderOverrides { ContentDisposition = "attachment", ContentType = file.MimeType }
        });
    }
    public void Dispose() => client?.Dispose();
}

public static class Files
{
    public static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/files/status", (ObjectStorage storage) => new { configured = storage.Configured });
        api.MapPost("/files/upload", async (UploadInput input, Access access, CruceDb db, ObjectStorage storage) =>
        {
            var member = await access.MemberAsync();
            if (input.PublicationId.HasValue == input.ProposalId.HasValue) throw new ApiError(400, "Selecciona un único destino.");
            Validation.Choice(input.MimeType, "image/jpeg", "image/png", "image/webp", "application/pdf");
            if (input.Size <= 0 || input.Size > 10 * 1024 * 1024) throw new ApiError(400, "El archivo debe tener hasta 10 MB.");
            if (input.PublicationId is { } id)
            {
                var post = await db.Publications.FindAsync(id) ?? throw new ApiError(404, "Publicación no encontrada.");
                if (post.AuthorId != member.Id || post.Status != "draft") throw new ApiError(403, "Adjunta archivos a un borrador propio.");
            }
            else
            {
                var proposal = await db.Proposals.FindAsync(input.ProposalId!.Value) ?? throw new ApiError(404, "Propuesta no encontrada.");
                if (proposal.AuthorId != member.Id) throw new ApiError(403, "Solo el autor puede adjuntar archivos.");
                var post = await db.Publications.FindAsync(proposal.PublicationId);
                if (post!.Status != "active" || post.Deadline <= DateTimeOffset.UtcNow)
                    throw new ApiError(409, "La solicitud ya no admite archivos adicionales.");
            }
            var targetCount = await db.Attachments.CountAsync(a => a.PublicationId == input.PublicationId && a.ProposalId == input.ProposalId);
            if (targetCount >= 5) throw new ApiError(409, "El límite es de cinco archivos por publicación o propuesta.");
            var file = new Attachment { OwnerId = member.Id, PublicationId = input.PublicationId, ProposalId = input.ProposalId,
                Name = Validation.Text(input.Name, "El nombre del archivo", 180, true), Size = input.Size, MimeType = input.MimeType,
                Key = member.Id.ToString("N") + "/" + Guid.NewGuid().ToString("N") };
            var url = await storage.UploadAsync(file);
            db.Attachments.Add(file);
            await db.SaveChangesAsync();
            return Results.Ok(new { file.Id, url });
        });
        api.MapGet("/files", async (Guid? publicationId, Guid? proposalId, Access access, CruceDb db) =>
        {
            if (publicationId.HasValue == proposalId.HasValue) throw new ApiError(400, "Selecciona un destino.");
            if (publicationId.HasValue) await Publications.VisibleAsync(publicationId.Value, access, db);
            else await ReadProposalAsync(proposalId!.Value, access, db);
            return Results.Ok(await db.Attachments.Where(a => a.PublicationId == publicationId && a.ProposalId == proposalId)
                .Select(a => new { a.Id, a.Name, a.Size }).ToArrayAsync());
        });
        api.MapGet("/files/{id:guid}", async (Guid id, Access access, CruceDb db, ObjectStorage storage) =>
        {
            var file = await db.Attachments.FindAsync(id) ?? throw new ApiError(404, "Archivo no encontrado.");
            if (file.PublicationId.HasValue) await Publications.VisibleAsync(file.PublicationId.Value, access, db);
            else await ReadProposalAsync(file.ProposalId!.Value, access, db);
            return Results.Ok(new { url = await storage.DownloadAsync(file) });
        });
    }
    private static async Task ReadProposalAsync(Guid id, Access access, CruceDb db)
    {
        var member = await access.MemberAsync();
        var proposal = await db.Proposals.FindAsync(id) ?? throw new ApiError(404, "Propuesta no encontrada.");
        var post = await db.Publications.FindAsync(proposal.PublicationId);
        if (proposal.AuthorId != member.Id && post!.AuthorId != member.Id)
            throw new ApiError(404, "Archivo no disponible.");
    }
}
