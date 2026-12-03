namespace TaskFlow.Application.Interfaces;

public interface IRepository<TEntity> where TEntity : class
{
    IQueryable<TEntity> Query();
    Task<IReadOnlyList<TEntity>> ListAsync(CancellationToken cancellationToken = default);
    ValueTask<TEntity?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    ValueTask AddAsync(TEntity entity, CancellationToken cancellationToken = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);
}
