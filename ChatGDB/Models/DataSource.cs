namespace ChatGDB.Models;

public sealed class DataSource
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public DatabaseProvider Provider { get; private set; }

    public string ProtectedConnectionString { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    public Project Project { get; private set; } = null!;

    public DataSource(Guid projectId, string name, DatabaseProvider provider, string protectedConnectionString)
    {
        ProjectId = projectId;
        Name = name;
        Provider = provider;
        ProtectedConnectionString = protectedConnectionString;
    }

    public void Update(string name, DatabaseProvider provider, string protectedConnectionString)
    {
        Name = name;
        Provider = provider;
        ProtectedConnectionString = protectedConnectionString;
    }
}
