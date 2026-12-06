namespace Cruce.Server.Data;

public sealed class Member
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Issuer { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Name { get; set; } = "";
    public string ProfessionalRole { get; set; } = "";
    public string Organization { get; set; } = "";
    public string JobTitle { get; set; } = "";
    public string Specialties { get; set; } = "";
    public string Location { get; set; } = "";
    public string ProfessionalUrl { get; set; } = "";
    public string Contact { get; set; } = "";
    public string Verification { get; set; } = "pending";
    public string VerificationNote { get; set; } = "";
    public string EvidenceUrl { get; set; } = "";
    public bool Suspended { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Role
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}
public sealed class Permission { public string Code { get; set; } = ""; }
public sealed class RolePermission
{
    public string RoleCode { get; set; } = "";
    public string PermissionCode { get; set; } = "";
}
public sealed class MemberRole
{
    public Guid MemberId { get; set; }
    public string RoleCode { get; set; } = "";
}
public sealed class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public Guid? ParentId { get; set; }
    public bool Active { get; set; } = true;
}
public sealed class Publication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AuthorId { get; set; }
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Description { get; set; } = "";
    public string Offer { get; set; } = "";
    public string Speaker { get; set; } = "";
    public string Section { get; set; } = "";
    public string Location { get; set; } = "";
    public string Modality { get; set; } = "";
    public DateTimeOffset? EventAt { get; set; }
    public DateTimeOffset Deadline { get; set; }
    public Guid CategoryId { get; set; }
    public string Tags { get; set; } = "";
    public string Contact { get; set; } = "";
    public string SupportUrl { get; set; } = "";
    public string Status { get; set; } = "draft";
    public string ModerationNote { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public int Version { get; set; } = 1;
}
public sealed class Tag
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public bool Active { get; set; } = true;
}
public sealed class PublicationTag
{
    public Guid PublicationId { get; set; }
    public Guid TagId { get; set; }
}
public sealed class Proposal
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PublicationId { get; set; }
    public Guid AuthorId { get; set; }
    public string Offer { get; set; } = "";
    public string Justification { get; set; } = "";
    public string Availability { get; set; } = "";
    public string Contact { get; set; } = "";
    public string SupportUrl { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class Report
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReporterId { get; set; }
    public Guid PublicationId { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "received";
    public string Note { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class Audit
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ActorId { get; set; }
    public string Action { get; set; } = "";
    public string Target { get; set; } = "";
    public string Note { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
public sealed class Attachment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerId { get; set; }
    public Guid? PublicationId { get; set; }
    public Guid? ProposalId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string MimeType { get; set; } = "";
    public long Size { get; set; }
}
