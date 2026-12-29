CREATE DATABASE ChatGDB_SchemaIntegration;
GO
USE ChatGDB_SchemaIntegration;
GO
CREATE TABLE dbo.IntegrationParents (
    TenantId int NOT NULL,
    Id int NOT NULL,
    Code nvarchar(60) NOT NULL,
    Price decimal(10,2) NULL,
    CONSTRAINT PK_IntegrationParents PRIMARY KEY (TenantId, Id),
    CONSTRAINT UQ_IntegrationParents_Code UNIQUE (Code)
);
CREATE TABLE dbo.IntegrationChildren (
    Id int NOT NULL PRIMARY KEY,
    TenantId int NOT NULL,
    ParentId int NOT NULL,
    CONSTRAINT FK_IntegrationChildren_Parents FOREIGN KEY (TenantId, ParentId)
        REFERENCES dbo.IntegrationParents (TenantId, Id)
);
