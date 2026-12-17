using ChatGDB.Data;
using ChatGDB.Models;
using Microsoft.EntityFrameworkCore;

namespace ChatGDB.Repositories;

public sealed class DataSourceRepository(AppDbContext dbContext) : IDataSourceRepository
{
    public async Task<IReadOnlyList<DataSource>> ListByProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken) =>
        await dbContext.DataSources
            .Where(dataSource => dataSource.ProjectId == projectId)
            .OrderBy(dataSource => dataSource.Name)
            .ToListAsync(cancellationToken);

    public Task<DataSource?> FindByIdAsync(
        Guid projectId,
        Guid dataSourceId,
        CancellationToken cancellationToken) =>
        dbContext.DataSources.FirstOrDefaultAsync(
            dataSource => dataSource.ProjectId == projectId && dataSource.Id == dataSourceId,
            cancellationToken);

    public async Task AddAsync(DataSource dataSource, CancellationToken cancellationToken)
    {
        dbContext.DataSources.Add(dataSource);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(DataSource dataSource, CancellationToken cancellationToken)
    {
        dbContext.DataSources.Update(dataSource);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        Guid projectId,
        Guid dataSourceId,
        CancellationToken cancellationToken)
    {
        var dataSource = await FindByIdAsync(projectId, dataSourceId, cancellationToken);
        if (dataSource is null)
        {
            return false;
        }

        dbContext.DataSources.Remove(dataSource);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
