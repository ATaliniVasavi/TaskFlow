using Moq;
using NUnit.Framework;
using TaskFlow.Application.Interfaces;
using TaskFlow.Business.Services;
using TaskFlow.CoreModels.Dtos.Tasks;
using TaskFlow.CoreModels.Entities;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.Tests.Services;

[TestFixture]
public sealed class TaskServiceTests
{
    [Test]
    public async Task CreateTaskAsync_WhenProjectExists_SavesAndReturnsTask()
    {
        var projectId = 1;
        var projects = new Mock<IRepository<Project>>();
        projects.Setup(repository => repository.GetByIdAsync(projectId, It.IsAny<CancellationToken>()))
            .Returns(ValueTask.FromResult<Project?>(new Project { Id = projectId, ManagerId = projectId }));
        var tasks = new Mock<IRepository<TaskItem>>();
        tasks.Setup(repository => repository.AddAsync(It.IsAny<TaskItem>(), It.IsAny<CancellationToken>()))
            .Callback<TaskItem, CancellationToken>((task, _) => task.Id = 42)
            .Returns(ValueTask.CompletedTask);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(work => work.Projects).Returns(projects.Object);
        unitOfWork.SetupGet(work => work.Tasks).Returns(tasks.Object);
        unitOfWork.Setup(work => work.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var service = new TaskService(unitOfWork.Object);
        var response = await service.CreateTaskAsync(new CreateTaskRequest("Plan kickoff", null, projectId, null));

        Assert.That(response.Id, Is.Not.EqualTo(0));
        Assert.That(response.Title, Is.EqualTo("Plan kickoff"));
        Assert.That(response.Status, Is.EqualTo(TaskStatus.Todo));
        tasks.Verify(repository => repository.AddAsync(It.Is<TaskItem>(task => task.Title == "Plan kickoff"), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void CreateTaskAsync_WhenTitleIsBlank_RejectsRequestBeforePersistence()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        var service = new TaskService(unitOfWork.Object);

        Assert.ThrowsAsync<ArgumentException>(() => service.CreateTaskAsync(new CreateTaskRequest("  ", null, 0, null)));
        unitOfWork.VerifyGet(work => work.Projects, Times.Never);
        unitOfWork.Verify(work => work.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
