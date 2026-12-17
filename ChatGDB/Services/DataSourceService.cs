using ChatGDB.Contracts;
using ChatGDB.Models;
using ChatGDB.Repositories;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;

namespace ChatGDB.Services;

public sealed class DataSourceService
{
    private readonly IProjectRepository _projectRepository;
    private readonly IDataSourceRepository _dataSourceRepository;
    private readonly IDataProtector _protector;

    public DataSourceService(
        IProjectRepository projectRepository,
        IDataSourceRepository dataSourceRepository,
        IDataProtectionProvider protectionProvider)
    {
        _projectRepository = projectRepository;
        _dataSourceRepository = dataSourceRepository;
        _protector = protectionProvider.CreateProtector("ChatGDB.DataSource.ConnectionString.v1");
    }

    public async Task<IReadOnlyList<DataSourceResponse>?> ListAsync(Guid projectId, CancellationToken cancellationToken)
    {
        if (!await _projectRepository.ExistsAsync(projectId, cancellationToken))
        {
            return null;
        }

        var dataSources = await _dataSourceRepository.ListByProjectAsync(projectId, cancellationToken);
        return dataSources.Select(ToResponse).ToList();
    }

    public async Task<DataSourceResponse?> GetAsync(
        Guid projectId,
        Guid dataSourceId,
        CancellationToken cancellationToken)
    {
        var dataSource = await _dataSourceRepository.FindByIdAsync(projectId, dataSourceId, cancellationToken);

        return dataSource is null ? null : ToResponse(dataSource);
    }

    public async Task<DataSourceResponse?> CreateAsync(
        Guid projectId,
        SaveDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        if (!await _projectRepository.ExistsAsync(projectId, cancellationToken))
        {
            return null;
        }

        var dataSource = new DataSource(
            projectId,
            request.Name.Trim(),
            request.Provider,
            _protector.Protect(request.ConnectionString));

        await _dataSourceRepository.AddAsync(dataSource, cancellationToken);

        return ToResponse(dataSource);
    }

    public async Task<DataSourceResponse?> UpdateAsync(
        Guid projectId,
        Guid dataSourceId,
        SaveDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        var dataSource = await _dataSourceRepository.FindByIdAsync(projectId, dataSourceId, cancellationToken);

        if (dataSource is null)
        {
            return null;
        }

        dataSource.Update(
            request.Name.Trim(),
            request.Provider,
            _protector.Protect(request.ConnectionString));

        await _dataSourceRepository.UpdateAsync(dataSource, cancellationToken);
        return ToResponse(dataSource);
    }

    public async Task<bool> DeleteAsync(Guid projectId, Guid dataSourceId, CancellationToken cancellationToken)
    {
        return await _dataSourceRepository.DeleteAsync(projectId, dataSourceId, cancellationToken);
    }

    public async Task<ConnectionTestResponse?> TestConnectionAsync(
        Guid projectId,
        Guid dataSourceId,
        CancellationToken cancellationToken)
    {
        var dataSource = await _dataSourceRepository.FindByIdAsync(projectId, dataSourceId, cancellationToken);

        if (dataSource is null)
        {
            return null;
        }

        var connectionString = _protector.Unprotect(dataSource.ProtectedConnectionString);

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            return new ConnectionTestResponse(true, "Connection succeeded.");
        }
        catch (SqlException)
        {
            return new ConnectionTestResponse(false, "Connection failed. Check the server and credentials.");
        }
        catch (ArgumentException)
        {
            return new ConnectionTestResponse(false, "Connection failed. The connection string is invalid.");
        }
    }

    private static DataSourceResponse ToResponse(DataSource dataSource) => new(
        dataSource.Id,
        dataSource.ProjectId,
        dataSource.Name,
        dataSource.Provider,
        dataSource.CreatedAtUtc);
}
