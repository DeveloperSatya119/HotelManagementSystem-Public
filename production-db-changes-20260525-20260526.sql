BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE TABLE [BedTypes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        CONSTRAINT [PK_BedTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE TABLE [IdProofTypes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        CONSTRAINT [PK_IdProofTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE TABLE [Nationalities] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        CONSTRAINT [PK_Nationalities] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BedTypes_Name] ON [BedTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_IdProofTypes_Name] ON [IdProofTypes] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Nationalities_Name] ON [Nationalities] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525113253_AddMasterTables'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260525113253_AddMasterTables', N'9.0.16');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525123343_AddCustomerUniqueId'
)
BEGIN
    ALTER TABLE [Customers] ADD [CustomerUniqueId] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525123343_AddCustomerUniqueId'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Customers_CustomerUniqueId] ON [Customers] ([CustomerUniqueId]) WHERE [CustomerUniqueId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525123343_AddCustomerUniqueId'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260525123343_AddCustomerUniqueId', N'9.0.16');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525131737_AddCustomerGst'
)
BEGIN
    ALTER TABLE [Customers] ADD [CustomerGst] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260525131737_AddCustomerGst'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260525131737_AddCustomerGst', N'9.0.16');
END;

COMMIT;
GO

