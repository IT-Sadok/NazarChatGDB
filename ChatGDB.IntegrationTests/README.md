# SQL Server schema integration tests

These tests run against a real, dedicated SQL Server database. They read its schema and deliberately execute a read-only query against a missing test table to verify SQL error handling. They do not change existing data or drop objects.

The database is deliberately separate from `ChatGDB` and `ChatGDB_TestShop`. On a fresh local SQL Server, run `CreateSchemaFixture.sql` once using Rider or another SQL client with permission to create a database. The script creates `ChatGDB_SchemaIntegration` and two empty tables. It does not replace an existing database; if the name already exists, inspect it before proceeding.

Set `CHATGDB_SCHEMA_TEST_CONNECTION` in the test process or Rider run configuration to a SQL Server connection string whose database is `ChatGDB_SchemaIntegration`. Keep credentials in local environment configuration, not in source control. The tests reject a different database name.

Run the integration project separately:

```powershell
dotnet test ChatGDB.IntegrationTests/ChatGDB.IntegrationTests.csproj
```

Object-check integration tests also require `CHATGDB_OBJECT_TEST_CONNECTION` pointing to the isolated `ChatGDB_DemoShop` database with the `dbo.Customers` table and `Id` and `Name` columns. They query SQL Server metadata without executing the supplied SELECT or changing data. To run only those tests, use `--filter FullyQualifiedName~SqlServerObjectCheckerIntegrationTests`.

SQL execution integration tests use the same `CHATGDB_OBJECT_TEST_CONNECTION` and require `dbo.Customers` to contain at least one row. They execute read-only SELECT statements to verify the result format and row limit; they do not change data. Run them with `--filter FullyQualifiedName~SqlServerQueryExecutorIntegrationTests`.

The integration project requires a live SQL Server. A missing integration connection is reported as a test failure, not silently skipped.
