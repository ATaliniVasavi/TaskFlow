using Microsoft.Extensions.Configuration;
using TaskFlow.Application.Interfaces;
using TaskFlow.CoreModels.Entities;
using TaskFlow.CoreModels.Enums;
using TaskStatus = TaskFlow.CoreModels.Enums.TaskStatus;

namespace TaskFlow.API;

public static class DevelopmentAccountSeeder
{
    private static readonly string[] RoleNames = ["Administrator", "Project Manager", "Member", "Viewer"];

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHashService>();
        var roles = unitOfWork.Roles.Query().ToDictionary(role => role.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var roleName in RoleNames)
        {
            if (roles.ContainsKey(roleName)) continue;
            var role = new Role { Name = roleName };
            roles.Add(roleName, role);
            await unitOfWork.Roles.AddAsync(role, cancellationToken);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var account in configuration.GetSection("DemoAccounts").GetChildren())
        {
            var email = account["Email"]?.Trim();
            var password = account["Password"];
            var displayName = account["DisplayName"]?.Trim();
            var roleName = account["Role"];
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(roleName) || !roles.TryGetValue(roleName, out var role))
                continue;

            var normalizedEmail = email.ToUpperInvariant();
            var user = unitOfWork.Users.Query().FirstOrDefault(existing => existing.NormalizedEmail == normalizedEmail);
            if (user is not null)
            {
                if (!passwordHasher.Verify(password, user.PasswordHash))
                {
                    user.PasswordHash = passwordHasher.Hash(password);
                    unitOfWork.Users.Update(user);
                }
                continue;
            }

            user = new User { Email = email, NormalizedEmail = normalizedEmail, DisplayName = displayName };
            user.PasswordHash = passwordHasher.Hash(password);
            await unitOfWork.Users.AddAsync(user, cancellationToken);
            await unitOfWork.UserRoles.AddAsync(new UserRole { User = user, Role = role }, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var configuredAccounts = configuration.GetSection("DemoAccounts").GetChildren().ToArray();
        var managers = configuredAccounts.Where(account => string.Equals(account["Role"], "Project Manager", StringComparison.OrdinalIgnoreCase))
            .Select(account => account["Email"]?.Trim().ToUpperInvariant())
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => unitOfWork.Users.Query().FirstOrDefault(user => user.NormalizedEmail == email))
            .Where(user => user is not null).Cast<User>().ToArray();
        var members = configuredAccounts.Where(account => string.Equals(account["Role"], "Member", StringComparison.OrdinalIgnoreCase))
            .Select(account => account["Email"]?.Trim().ToUpperInvariant())
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => unitOfWork.Users.Query().FirstOrDefault(user => user.NormalizedEmail == email))
            .Where(user => user is not null).Cast<User>().ToArray();

        foreach (var manager in managers)
        {
            var project = unitOfWork.Projects.Query().Where(existing => existing.ManagerId == manager.Id).OrderBy(existing => existing.Name).FirstOrDefault();
            if (project is null)
            {
                var suffix = manager.Email.Equals("manager@taskflow.local", StringComparison.OrdinalIgnoreCase) ? "Getting Started" : $"{manager.DisplayName}'s Demo Project";
                project = new Project { Name = suffix, Description = "Sample project for exploring task assignment, status tracking, and filters.", ManagerId = manager.Id, Status = ProjectStatus.Active };
                await unitOfWork.Projects.AddAsync(project, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            var team = members.Append(manager).DistinctBy(user => user.Id).ToArray();
            foreach (var member in team)
            {
                if (unitOfWork.ProjectMembers.Query().Any(existing => existing.ProjectId == project.Id && existing.UserId == member.Id)) continue;
                await unitOfWork.ProjectMembers.AddAsync(new ProjectMember { ProjectId = project.Id, UserId = member.Id }, cancellationToken);
            }

            if (!unitOfWork.Tasks.Query().Any(task => task.ProjectId == project.Id))
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var samples = new[]
                {
                    new TaskItem { ProjectId = project.Id, CreatedById = manager.Id, Title = "Review the project plan", Description = "Confirm goals, scope, and owners with the team.", AssigneeId = members.ElementAtOrDefault(0)?.Id, Status = TaskStatus.InProgress, Priority = TaskPriority.High, DueDate = today.AddDays(2) },
                    new TaskItem { ProjectId = project.Id, CreatedById = manager.Id, Title = "Prepare the first milestone", Description = "Break the project into measurable deliverables.", AssigneeId = members.ElementAtOrDefault(1)?.Id, Status = TaskStatus.Todo, Priority = TaskPriority.Medium, DueDate = today.AddDays(5) },
                    new TaskItem { ProjectId = project.Id, CreatedById = manager.Id, Title = "Share a progress update", Description = "Post a short update for project stakeholders.", AssigneeId = members.ElementAtOrDefault(2)?.Id, Status = TaskStatus.InReview, Priority = TaskPriority.Urgent, DueDate = today.AddDays(1) },
                    new TaskItem { ProjectId = project.Id, CreatedById = manager.Id, Title = "Set up the team workspace", Description = "Collect links and useful project references.", AssigneeId = members.ElementAtOrDefault(3)?.Id, Status = TaskStatus.Completed, Priority = TaskPriority.Low, DueDate = today.AddDays(-1), CompletedAt = DateTimeOffset.UtcNow }
                };
                foreach (var task in samples) await unitOfWork.Tasks.AddAsync(task, cancellationToken);
            }
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
