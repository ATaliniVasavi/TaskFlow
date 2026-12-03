using TaskFlow.CoreModels.Entities;

namespace TaskFlow.Application.Interfaces;

public interface IUnitOfWork : IAsyncDisposable
{
    IRepository<User> Users { get; }
    IRepository<UserRole> UserRoles { get; }
    IRepository<PasswordResetOtp> PasswordResetOtps { get; }
    IRepository<RefreshToken> RefreshTokens { get; }
    IRepository<Role> Roles { get; }
    IRepository<Project> Projects { get; }
    IRepository<TaskItem> Tasks { get; }
    IRepository<TaskHistory> TaskHistory { get; }
    IRepository<ProjectMember> ProjectMembers { get; }
    IRepository<Notification> Notifications { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
