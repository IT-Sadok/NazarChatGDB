namespace ChatGDB.Repositories;

public interface IApplicationDatabaseRepository
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
