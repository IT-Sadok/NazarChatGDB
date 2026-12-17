using ChatGDB.Data;

namespace ChatGDB.Repositories;

public sealed class ApplicationDatabaseRepository(AppDbContext dbContext) : IApplicationDatabaseRepository
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
