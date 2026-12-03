using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Interfaces;
namespace TaskFlow.DataAccess.Repositories;
internal sealed class EfRepository<TEntity>(TaskFlowDbContext db) : IRepository<TEntity> where TEntity : class
{
    public IQueryable<TEntity> Query() => db.Set<TEntity>();
    public async Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Set<TEntity>().ToListAsync(cancellationToken);
    public ValueTask<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => db.Set<TEntity>().FindAsync([id], cancellationToken);
    public async ValueTask AddAsync(TEntity entity, CancellationToken cancellationToken = default) => await db.Set<TEntity>().AddAsync(entity, cancellationToken);
    public void Update(TEntity entity) => db.Set<TEntity>().Update(entity);
    public void Remove(TEntity entity) => db.Set<TEntity>().Remove(entity);
}
