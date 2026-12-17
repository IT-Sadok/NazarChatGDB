using ChatGDB.Data;
using Microsoft.EntityFrameworkCore;

namespace ChatGDB.Repositories;

public sealed class ProjectRepository(AppDbContext dbContext) : IProjectRepository
{
    public Task<bool> ExistsAsync(Guid projectId, CancellationToken cancellationToken) =>
        dbContext.Projects.AnyAsync(project => project.Id == projectId, cancellationToken);
}
