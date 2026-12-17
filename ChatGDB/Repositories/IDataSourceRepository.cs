using ChatGDB.Models;

namespace ChatGDB.Repositories;

public interface IDataSourceRepository
{
    Task<IReadOnlyList<DataSource>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken);

    Task<DataSource?> FindByIdAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken);

    Task AddAsync(DataSource dataSource, CancellationToken cancellationToken);

    Task UpdateAsync(DataSource dataSource, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken);
}
