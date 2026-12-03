using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using TaskFlow.API;
using TaskFlow.Application.Interfaces;
using TaskFlow.Business.Services;
using TaskFlow.CoreModels.Entities;
using TaskFlow.DataAccess;

namespace TaskFlow.Tests.Services;

[TestFixture]
public sealed class ProjectMemberRemovalTests
{
    [Test]
    public async Task RemoveMemberAsync_ReassignsTasksAndRemovesMembershipInOneSave()
    {
        await using var context = await CreateContextAsync();
        var publisher = new Mock<IRealtimeUpdatePublisher>();
        var service = new ProjectService(CreateUnitOfWork(context), publisher.Object);

        var movedCount = await service.RemoveMemberAsync(10, 2, 3, 1, ["Project Manager"]);

        Assert.That(movedCount, Is.EqualTo(2));
        Assert.That(await context.Tasks.Where(task => task.ProjectId == 10).Select(task => task.AssigneeId).ToArrayAsync(), Is.All.EqualTo(3));
        Assert.That(await context.ProjectMembers.AnyAsync(member => member.ProjectId == 10 && member.UserId == 2), Is.False);
        Assert.That(await context.TaskHistory.CountAsync(history => history.Field == "Assignee"), Is.EqualTo(2));
        Assert.That(await context.Notifications.CountAsync(notification => notification.RecipientId == 3), Is.EqualTo(2));
        publisher.Verify(x => x.TaskChangedAsync(10, It.IsAny<int>(), "updated", It.IsAny<CancellationToken>()), Times.Exactly(2));
        publisher.Verify(x => x.NotificationCreatedAsync(3, It.IsAny<TaskFlow.CoreModels.Dtos.Notifications.NotificationResponse>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task RemoveMemberAsync_WithNoReplacementLeavesTasksUnassigned()
    {
        await using var context = await CreateContextAsync();
        var service = new ProjectService(CreateUnitOfWork(context));

        var movedCount = await service.RemoveMemberAsync(10, 2, null, 1, ["Project Manager"]);

        Assert.That(movedCount, Is.EqualTo(2));
        Assert.That(await context.Tasks.Where(task => task.ProjectId == 10).AllAsync(task => task.AssigneeId == null), Is.True);
        Assert.That(await context.Notifications.CountAsync(), Is.Zero);
        Assert.That(await context.ProjectMembers.AnyAsync(member => member.ProjectId == 10 && member.UserId == 2), Is.False);
    }

    [Test]
    public async Task RemoveMemberAsync_WhenReplacementIsNotInProjectLeavesDataUnchanged()
    {
        await using var context = await CreateContextAsync();
        context.ProjectMembers.RemoveRange(context.ProjectMembers.Where(member => member.ProjectId == 10 && member.UserId == 3));
        await context.SaveChangesAsync();
        var service = new ProjectService(CreateUnitOfWork(context));

        Assert.ThrowsAsync<ArgumentException>(() => service.RemoveMemberAsync(10, 2, 3, 1, ["Project Manager"]));
        Assert.That(await context.Tasks.CountAsync(task => task.AssigneeId == 2), Is.EqualTo(2));
        Assert.That(await context.ProjectMembers.AnyAsync(member => member.ProjectId == 10 && member.UserId == 2), Is.True);
    }

    [Test]
    public async Task RemoveMemberAsync_WhenReplacementAccountIsInactiveLeavesDataUnchanged()
    {
        await using var context = await CreateContextAsync();
        var replacement = await context.Users.SingleAsync(user => user.Id == 3);
        replacement.IsActive = false;
        await context.SaveChangesAsync();
        var service = new ProjectService(CreateUnitOfWork(context));

        Assert.ThrowsAsync<ArgumentException>(() => service.RemoveMemberAsync(10, 2, 3, 1, ["Project Manager"]));
        Assert.That(await context.Tasks.CountAsync(task => task.AssigneeId == 2), Is.EqualTo(2));
        Assert.That(await context.ProjectMembers.AnyAsync(member => member.ProjectId == 10 && member.UserId == 2), Is.True);
    }

    private static async Task<TaskFlowDbContext> CreateContextAsync()
    {
        var options = new DbContextOptionsBuilder<TaskFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new TaskFlowDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var manager = new User { Id = 1, Email = "manager@example.com", NormalizedEmail = "MANAGER@EXAMPLE.COM", DisplayName = "Manager", PasswordHash = "hash" };
        var departing = new User { Id = 2, Email = "departing@example.com", NormalizedEmail = "DEPARTING@EXAMPLE.COM", DisplayName = "Departing", PasswordHash = "hash" };
        var replacement = new User { Id = 3, Email = "replacement@example.com", NormalizedEmail = "REPLACEMENT@EXAMPLE.COM", DisplayName = "Replacement", PasswordHash = "hash" };
        var memberRole = new Role { Id = 1, Name = "Member" };
        var project = new Project { Id = 10, Name = "Demo", ManagerId = manager.Id, Manager = manager };
        context.Users.AddRange(manager, departing, replacement);
        context.Roles.Add(memberRole);
        context.UserRoles.Add(new UserRole { UserId = replacement.Id, User = replacement, RoleId = memberRole.Id, Role = memberRole });
        context.Projects.Add(project);
        context.ProjectMembers.AddRange(
            new ProjectMember { ProjectId = 10, Project = project, UserId = 1, User = manager },
            new ProjectMember { ProjectId = 10, Project = project, UserId = 2, User = departing },
            new ProjectMember { ProjectId = 10, Project = project, UserId = 3, User = replacement });
        context.Tasks.AddRange(
            new TaskItem { Id = 100, ProjectId = 10, Project = project, Title = "First", AssigneeId = 2, Assignee = departing },
            new TaskItem { Id = 101, ProjectId = 10, Project = project, Title = "Second", AssigneeId = 2, Assignee = departing });
        await context.SaveChangesAsync();
        return context;
    }

    private static IUnitOfWork CreateUnitOfWork(TaskFlowDbContext context)
    {
        var work = new Mock<IUnitOfWork>();
        work.SetupGet(x => x.Projects).Returns(Repository<Project>(context).Object);
        work.SetupGet(x => x.ProjectMembers).Returns(Repository<ProjectMember>(context).Object);
        work.SetupGet(x => x.Tasks).Returns(Repository<TaskItem>(context).Object);
        work.SetupGet(x => x.TaskHistory).Returns(Repository<TaskHistory>(context).Object);
        work.SetupGet(x => x.UserRoles).Returns(Repository<UserRole>(context).Object);
        work.SetupGet(x => x.Notifications).Returns(Repository<Notification>(context).Object);
        work.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns<CancellationToken>(ct => context.SaveChangesAsync(ct));
        return work.Object;
    }

    private static Mock<IRepository<TEntity>> Repository<TEntity>(TaskFlowDbContext context) where TEntity : class
    {
        var repository = new Mock<IRepository<TEntity>>();
        var set = context.Set<TEntity>();
        repository.Setup(x => x.Query()).Returns(set);
        repository.Setup(x => x.GetByIdAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns<int, CancellationToken>((id, _) => new ValueTask<TEntity?>(set.Find(id)));
        repository.Setup(x => x.AddAsync(It.IsAny<TEntity>(), It.IsAny<CancellationToken>()))
            .Returns<TEntity, CancellationToken>(async (entity, ct) => { await set.AddAsync(entity, ct); });
        repository.Setup(x => x.Update(It.IsAny<TEntity>())).Callback<TEntity>(entity => set.Update(entity));
        repository.Setup(x => x.Remove(It.IsAny<TEntity>())).Callback<TEntity>(entity => set.Remove(entity));
        return repository;
    }
}
