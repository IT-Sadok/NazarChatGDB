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

    public async Task<SaveDataSourceResult> CreateAsync(
        Guid projectId,
        SaveDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        var validationProblem = Validate(request);
        if (validationProblem is not null)
        {
            return new(SaveDataSourceStatus.Invalid, Error: validationProblem);
        }

        if (!await _projectRepository.ExistsAsync(projectId, cancellationToken))
        {
            return new(SaveDataSourceStatus.NotFound);
        }

        var dataSource = new DataSource(
            projectId,
            request.Name.Trim(),
            request.Provider,
            _protector.Protect(request.ConnectionString));

        await _dataSourceRepository.AddAsync(dataSource, cancellationToken);

        return new(SaveDataSourceStatus.Success, ToResponse(dataSource));
    }

    public async Task<SaveDataSourceResult> UpdateAsync(
        Guid projectId,
        Guid dataSourceId,
        SaveDataSourceRequest request,
        CancellationToken cancellationToken)
    {
        var validationProblem = Validate(request);
        if (validationProblem is not null)
        {
            return new(SaveDataSourceStatus.Invalid, Error: validationProblem);
        }

        var dataSource = await _dataSourceRepository.FindByIdAsync(projectId, dataSourceId, cancellationToken);

        if (dataSource is null)
        {
            return new(SaveDataSourceStatus.NotFound);
        }

        dataSource.Update(
            request.Name.Trim(),
            request.Provider,
            _protector.Protect(request.ConnectionString));

        await _dataSourceRepository.UpdateAsync(dataSource, cancellationToken);
        return new(SaveDataSourceStatus.Success, ToResponse(dataSource));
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
            return new ConnectionTestResponse(false, "Connection failed. Check the server and credentials.", "DATABASE_CONNECTION_FAILED");
        }
        catch (ArgumentException)
        {
            return new ConnectionTestResponse(false, "Connection failed. The connection string is invalid.", "INVALID_CONNECTION_STRING");
        }
    }

    private static string? Validate(SaveDataSourceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 120)
        {
            return "Name is required and must be at most 120 characters.";
        }

        if (string.IsNullOrWhiteSpace(request.ConnectionString))
        {
            return "ConnectionString is required.";
        }

        if (!Enum.IsDefined(request.Provider) || request.Provider != DatabaseProvider.SqlServer)
        {
            return "Only SqlServer is currently supported.";
        }

        try
        {
            _ = new SqlConnectionStringBuilder(request.ConnectionString);
        }
        catch (ArgumentException)
        {
            return "ConnectionString must be a valid SQL Server connection string.";
        }

        return null;
    }

    private static DataSourceResponse ToResponse(DataSource dataSource) => new(
        dataSource.Id,
        dataSource.ProjectId,
        dataSource.Name,
        dataSource.Provider,
        dataSource.CreatedAtUtc);
}
