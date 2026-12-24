using ChatGDB.Models;
using ChatGDB.Repositories;

namespace ChatGDB.Tests;

internal sealed class TestProjects : IProjectRepository
{
    public HashSet<Guid> Ids { get; } = [];
    public Task<bool> ExistsAsync(Guid projectId, CancellationToken cancellationToken) => Task.FromResult(Ids.Contains(projectId));
}

internal sealed class TestDataSources : IDataSourceRepository
{
    public List<DataSource> Items { get; } = [];
    public Task<IReadOnlyList<DataSource>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DataSource>>(Items.Where(x => x.ProjectId == projectId).ToList());
    public Task<DataSource?> FindByIdAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(x => x.ProjectId == projectId && x.Id == dataSourceId));
    public Task AddAsync(DataSource dataSource, CancellationToken cancellationToken)
    {
        Items.Add(dataSource);
        return Task.CompletedTask;
    }
    public Task UpdateAsync(DataSource dataSource, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<bool> DeleteAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.RemoveAll(x => x.ProjectId == projectId && x.Id == dataSourceId) != 0);
}
