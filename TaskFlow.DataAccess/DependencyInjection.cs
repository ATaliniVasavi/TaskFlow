using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskFlow.Application.Interfaces;
using TaskFlow.DataAccess.Repositories;
namespace TaskFlow.DataAccess;
public static class DependencyInjection
{
    public static IServiceCollection AddDataAccess(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TaskFlow")
            ?? throw new InvalidOperationException("Connection string 'TaskFlow' is required. Configure it in Development appsettings or with ConnectionStrings__TaskFlow for deployment.");
        services.AddDbContext<TaskFlowDbContext>(options => options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IDashboardReadRepository, DapperDashboardReadRepository>();
        return services;
    }
}
