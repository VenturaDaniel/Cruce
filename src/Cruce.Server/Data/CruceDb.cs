using Microsoft.EntityFrameworkCore;

namespace Cruce.Server.Data;

public sealed class CruceDb(DbContextOptions<CruceDb> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<MemberRole> MemberRoles => Set<MemberRole>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<Audit> Audits => Set<Audit>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<PublicationTag> PublicationTags => Set<PublicationTag>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Member>().HasIndex(x => new { x.Issuer, x.Subject }).IsUnique();
        b.Entity<Role>().HasKey(x => x.Code);
        b.Entity<Permission>().HasKey(x => x.Code);
        b.Entity<RolePermission>().HasKey(x => new { x.RoleCode, x.PermissionCode });
        b.Entity<RolePermission>().HasOne<Role>().WithMany().HasForeignKey(x => x.RoleCode).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RolePermission>().HasOne<Permission>().WithMany().HasForeignKey(x => x.PermissionCode).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MemberRole>().HasKey(x => new { x.MemberId, x.RoleCode });
        b.Entity<MemberRole>().HasOne<Member>().WithMany().HasForeignKey(x => x.MemberId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MemberRole>().HasOne<Role>().WithMany().HasForeignKey(x => x.RoleCode).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Category>().HasOne<Category>().WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Publication>().HasOne<Member>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Publication>().HasOne<Category>().WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Publication>().Property(x => x.Version).IsConcurrencyToken();
        b.Entity<Tag>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<PublicationTag>().HasKey(x => new { x.PublicationId, x.TagId });
        b.Entity<PublicationTag>().HasOne<Publication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<PublicationTag>().HasOne<Tag>().WithMany().HasForeignKey(x => x.TagId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Publication>().HasIndex(x => new { x.Kind, x.Status, x.Deadline });
        b.Entity<Publication>().HasIndex(x => new { x.AuthorId, x.CreatedAt });
        b.Entity<Proposal>().HasOne<Publication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Proposal>().HasOne<Member>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Proposal>().HasIndex(x => new { x.PublicationId, x.AuthorId }).IsUnique();
        b.Entity<Report>().HasOne<Member>().WithMany().HasForeignKey(x => x.ReporterId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Report>().HasOne<Publication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Audit>().HasOne<Member>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Attachment>().HasOne<Member>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Attachment>().HasOne<Publication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Attachment>().HasOne<Proposal>().WithMany().HasForeignKey(x => x.ProposalId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Attachment>().HasIndex(x => x.Key).IsUnique();
        b.Entity<Attachment>().ToTable(t => t.HasCheckConstraint("AttachmentOneTarget",
            """("PublicationId" IS NOT NULL)::int + ("ProposalId" IS NOT NULL)::int = 1"""));
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(string)))
                property.SetMaxLength(12000);
    }
}
