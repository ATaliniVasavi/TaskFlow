using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Entities;
using Microsoft.EntityFrameworkCore.Storage;
namespace TaskFlow.DataAccess.Repositories;
internal sealed class UnitOfWork(TaskFlowDbContext db) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;
    private IRepository<User>? _users;
    private IRepository<UserRole>? _userRoles;
    private IRepository<PasswordResetOtp>? _passwordResetOtps;
    private IRepository<RefreshToken>? _refreshTokens;
    private IRepository<Role>? _roles;
    private IRepository<Project>? _projects;
    private IRepository<TaskItem>? _tasks;
    private IRepository<TaskHistory>? _taskHistory;
    private IRepository<ProjectMember>? _projectMembers;
    private IRepository<Notification>? _notifications;
    public IRepository<User> Users => _users ??= new EfRepository<User>(db);
    public IRepository<UserRole> UserRoles => _userRoles ??= new EfRepository<UserRole>(db);
    public IRepository<PasswordResetOtp> PasswordResetOtps => _passwordResetOtps ??= new EfRepository<PasswordResetOtp>(db);
    public IRepository<RefreshToken> RefreshTokens => _refreshTokens ??= new EfRepository<RefreshToken>(db);
    public IRepository<Role> Roles => _roles ??= new EfRepository<Role>(db);
    public IRepository<Project> Projects => _projects ??= new EfRepository<Project>(db);
    public IRepository<TaskItem> Tasks => _tasks ??= new EfRepository<TaskItem>(db);
    public IRepository<TaskHistory> TaskHistory => _taskHistory ??= new EfRepository<TaskHistory>(db);
    public IRepository<ProjectMember> ProjectMembers => _projectMembers ??= new EfRepository<ProjectMember>(db);
    public IRepository<Notification> Notifications => _notifications ??= new EfRepository<Notification>(db);
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is not null) throw new InvalidOperationException("A transaction is already active.");
        _transaction = await db.Database.BeginTransactionAsync(cancellationToken);
    }
    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction ?? throw new InvalidOperationException("There is no active transaction to commit.");
        await transaction.CommitAsync(cancellationToken);
        await transaction.DisposeAsync();
        _transaction = null;
    }
    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        var transaction = _transaction ?? throw new InvalidOperationException("There is no active transaction to roll back.");
        await transaction.RollbackAsync(cancellationToken);
        await transaction.DisposeAsync();
        _transaction = null;
    }
    public async ValueTask DisposeAsync()
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync();
        await _transaction.DisposeAsync();
        _transaction = null;
    }
}
