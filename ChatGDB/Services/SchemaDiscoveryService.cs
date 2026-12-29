using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Repositories;
using Microsoft.AspNetCore.DataProtection;

namespace ChatGDB.Services;

public sealed class SchemaDiscoveryService(
    IDataSourceRepository repository, IDataProtectionProvider protectionProvider, ISchemaReader reader)
{
    public async Task<DatabaseSchema?> ReadAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken)
    {
        var source = await repository.FindByIdAsync(projectId, dataSourceId, cancellationToken);
        if (source is null) return null;
        if (source.Provider != DatabaseProvider.SqlServer) throw new NotSupportedException("Unsupported database provider.");
        var protector = protectionProvider.CreateProtector("ChatGDB.DataSource.ConnectionString.v1");
        return await reader.ReadAsync(protector.Unprotect(source.ProtectedConnectionString), cancellationToken);
    }
}
