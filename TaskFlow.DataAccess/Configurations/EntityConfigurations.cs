using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.CoreModels.Entities;
namespace TaskFlow.DataAccess.Configurations;
internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b) { b.ToTable("Users"); b.HasKey(x => x.Id); b.Property(x => x.Email).HasMaxLength(320).IsRequired(); b.Property(x => x.NormalizedEmail).HasMaxLength(320).IsRequired(); b.HasIndex(x => x.NormalizedEmail).IsUnique(); b.Property(x => x.DisplayName).HasMaxLength(160).IsRequired(); b.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired(); }
}
internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> b) { b.ToTable("Roles"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(80).IsRequired(); b.HasIndex(x => x.Name).IsUnique(); }
}
internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> b) { b.ToTable("UserRoles"); b.HasKey(x => new { x.UserId, x.RoleId }); b.HasIndex(x => x.UserId).IsUnique(); b.HasOne(x => x.User).WithMany(x => x.UserRoles).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Role).WithMany(x => x.UserRoles).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b) { b.ToTable("Permissions"); b.HasKey(x => x.Id); b.Property(x => x.Code).HasMaxLength(120).IsRequired(); b.HasIndex(x => x.Code).IsUnique(); }
}
internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> b) { b.ToTable("RolePermissions"); b.HasKey(x => new { x.RoleId, x.PermissionId }); b.HasOne(x => x.Role).WithMany(x => x.RolePermissions).HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Permission).WithMany(x => x.RolePermissions).HasForeignKey(x => x.PermissionId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b) { b.ToTable("RefreshTokens"); b.HasKey(x => x.Id); b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired(); b.Property(x => x.RevokedAt).IsConcurrencyToken(); b.HasIndex(x => x.TokenHash).IsUnique(); b.HasIndex(x => new { x.UserId, x.ExpiresAt }); b.HasOne(x => x.User).WithMany(x => x.RefreshTokens).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); }
}
internal sealed class PasswordResetOtpConfiguration : IEntityTypeConfiguration<PasswordResetOtp>
{
    public void Configure(EntityTypeBuilder<PasswordResetOtp> b) { b.ToTable("PasswordResetOtps"); b.HasKey(x => x.Id); b.Property(x => x.OtpHash).HasMaxLength(256).IsRequired(); b.HasIndex(x => new { x.UserId, x.CreatedAt }); b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade); }
}
internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> b) { b.ToTable("Projects"); b.HasKey(x => x.Id); b.Property(x => x.Name).HasMaxLength(200).IsRequired(); b.Property(x => x.Description).HasMaxLength(4000); b.HasIndex(x => new { x.ManagerId, x.Status }); b.HasOne(x => x.Manager).WithMany().HasForeignKey(x => x.ManagerId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> b) { b.ToTable("ProjectMembers"); b.HasKey(x => new { x.ProjectId, x.UserId }); b.HasOne(x => x.Project).WithMany(x => x.Members).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class TaskConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> b) { b.ToTable("Tasks"); b.HasKey(x => x.Id); b.Property(x => x.Title).HasMaxLength(240).IsRequired(); b.Property(x => x.Description).HasMaxLength(8000); b.Property(x => x.EstimatedHours).HasPrecision(9, 2); b.Property(x => x.ActualHours).HasPrecision(9, 2); b.Property(x => x.RowVersion).IsRowVersion(); b.HasIndex(x => new { x.ProjectId, x.Status, x.DueDate }); b.HasIndex(x => new { x.AssigneeId, x.Status }); b.HasIndex(x => x.CreatedAt); b.HasIndex(x => x.CreatedById); b.HasOne(x => x.Project).WithMany(x => x.Tasks).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssigneeId).OnDelete(DeleteBehavior.Restrict); b.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> b) { b.ToTable("TaskComments"); b.HasKey(x => x.Id); b.Property(x => x.Body).HasMaxLength(8000).IsRequired(); b.HasIndex(x => new { x.TaskId, x.CreatedAt }); b.HasOne(x => x.Task).WithMany(x => x.Comments).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class TaskAttachmentConfiguration : IEntityTypeConfiguration<TaskAttachment>
{
    public void Configure(EntityTypeBuilder<TaskAttachment> b) { b.ToTable("TaskAttachments"); b.HasKey(x => x.Id); b.Property(x => x.FileName).HasMaxLength(260).IsRequired(); b.Property(x => x.StorageKey).HasMaxLength(500).IsRequired(); b.Property(x => x.ContentType).HasMaxLength(160).IsRequired(); b.HasOne(x => x.Task).WithMany(x => x.Attachments).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class TaskHistoryConfiguration : IEntityTypeConfiguration<TaskHistory>
{
    public void Configure(EntityTypeBuilder<TaskHistory> b) { b.ToTable("TaskHistory"); b.HasKey(x => x.Id); b.Property(x => x.Field).HasMaxLength(100).IsRequired(); b.Property(x => x.OldValue).HasMaxLength(1000); b.Property(x => x.NewValue).HasMaxLength(1000); b.HasIndex(x => new { x.TaskId, x.ChangedAt }); b.HasOne(x => x.Task).WithMany(x => x.History).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade); b.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict); }
}
internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> b) { b.ToTable("Notifications"); b.HasKey(x => x.Id); b.Property(x => x.Type).HasMaxLength(100).IsRequired(); b.Property(x => x.PayloadJson).IsRequired(); b.HasIndex(x => new { x.RecipientId, x.ReadAt, x.CreatedAt }); b.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.Cascade); }
}
internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b) { b.ToTable("AuditLogs"); b.HasKey(x => x.Id); b.Property(x => x.Action).HasMaxLength(120).IsRequired(); b.Property(x => x.EntityType).HasMaxLength(120).IsRequired(); b.Property(x => x.EntityId).HasMaxLength(100); b.HasIndex(x => x.OccurredAt); b.HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.SetNull); }
}
