IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Courses] (
    [CourseId] int NOT NULL IDENTITY,
    [CourseName] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Courses] PRIMARY KEY ([CourseId])
);

CREATE TABLE [Users] (
    [UserId] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NOT NULL,
    [Password] nvarchar(max) NOT NULL,
    [Role] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([UserId])
);

CREATE TABLE [Quotations] (
    [QuotationId] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [CompanyName] nvarchar(max) NOT NULL,
    [ContactDetails] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NOT NULL,
    [Status] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Quotations] PRIMARY KEY ([QuotationId]),
    CONSTRAINT [FK_Quotations_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE CASCADE
);

CREATE TABLE [Notifications] (
    [NotificationId] int NOT NULL IDENTITY,
    [UserId] int NULL,
    [QuotationId] int NOT NULL,
    [Message] nvarchar(max) NOT NULL,
    [IsSeen] bit NOT NULL,
    CONSTRAINT [PK_Notifications] PRIMARY KEY ([NotificationId]),
    CONSTRAINT [FK_Notifications_Quotations_QuotationId] FOREIGN KEY ([QuotationId]) REFERENCES [Quotations] ([QuotationId]) ON DELETE CASCADE,
    CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId])
);

CREATE TABLE [QuotationCourses] (
    [Id] int NOT NULL IDENTITY,
    [QuotationId] int NOT NULL,
    [CourseId] int NOT NULL,
    CONSTRAINT [PK_QuotationCourses] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_QuotationCourses_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([CourseId]) ON DELETE CASCADE,
    CONSTRAINT [FK_QuotationCourses_Quotations_QuotationId] FOREIGN KEY ([QuotationId]) REFERENCES [Quotations] ([QuotationId]) ON DELETE CASCADE
);

CREATE INDEX [IX_Notifications_QuotationId] ON [Notifications] ([QuotationId]);

CREATE INDEX [IX_Notifications_UserId] ON [Notifications] ([UserId]);

CREATE INDEX [IX_QuotationCourses_CourseId] ON [QuotationCourses] ([CourseId]);

CREATE INDEX [IX_QuotationCourses_QuotationId] ON [QuotationCourses] ([QuotationId]);

CREATE INDEX [IX_Quotations_UserId] ON [Quotations] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250702023832_InitialCreate', N'9.0.8');

CREATE TABLE [Enquiries] (
    [EnquiryId] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NOT NULL,
    [Message] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [QuotationId] int NOT NULL,
    CONSTRAINT [PK_Enquiries] PRIMARY KEY ([EnquiryId]),
    CONSTRAINT [FK_Enquiries_Quotations_QuotationId] FOREIGN KEY ([QuotationId]) REFERENCES [Quotations] ([QuotationId]) ON DELETE CASCADE
);

CREATE INDEX [IX_Enquiries_QuotationId] ON [Enquiries] ([QuotationId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250703130710_AddEnquiryQuotationRelation', N'9.0.8');

ALTER TABLE [QuotationCourses] DROP CONSTRAINT [FK_QuotationCourses_Courses_CourseId];

EXEC sp_rename N'[QuotationCourses].[CourseId]', N'CourseOptionId', 'COLUMN';

EXEC sp_rename N'[QuotationCourses].[Id]', N'QuotationCourseId', 'COLUMN';

EXEC sp_rename N'[QuotationCourses].[IX_QuotationCourses_CourseId]', N'IX_QuotationCourses_CourseOptionId', 'INDEX';

ALTER TABLE [QuotationCourses] ADD [SelectedDuration] nvarchar(max) NOT NULL DEFAULT N'';

ALTER TABLE [Courses] ADD [VehicleType] nvarchar(max) NOT NULL DEFAULT N'';

CREATE TABLE [CourseTypes] (
    [CourseTypeId] int NOT NULL IDENTITY,
    [TypeName] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_CourseTypes] PRIMARY KEY ([CourseTypeId])
);

CREATE TABLE [CourseOptions] (
    [CourseOptionId] int NOT NULL IDENTITY,
    [CourseId] int NOT NULL,
    [CourseTypeId] int NOT NULL,
    [FullCoursePrice] decimal(18,2) NOT NULL,
    [HalfCoursePrice] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_CourseOptions] PRIMARY KEY ([CourseOptionId]),
    CONSTRAINT [FK_CourseOptions_CourseTypes_CourseTypeId] FOREIGN KEY ([CourseTypeId]) REFERENCES [CourseTypes] ([CourseTypeId]) ON DELETE CASCADE,
    CONSTRAINT [FK_CourseOptions_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([CourseId]) ON DELETE CASCADE
);

CREATE INDEX [IX_CourseOptions_CourseId] ON [CourseOptions] ([CourseId]);

CREATE INDEX [IX_CourseOptions_CourseTypeId] ON [CourseOptions] ([CourseTypeId]);

ALTER TABLE [QuotationCourses] ADD CONSTRAINT [FK_QuotationCourses_CourseOptions_CourseOptionId] FOREIGN KEY ([CourseOptionId]) REFERENCES [CourseOptions] ([CourseOptionId]) ON DELETE CASCADE;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250704141800_coursetypechange', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250704144703_AddCourseOptionsAndTypes', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250704145522_CourseTypeOptionUpdate', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250704153110_SelectedOptionChange', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250705235021_SelectedOptionFeeUpdate', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250705235518_SelectedOptionFeeUpdateChanges', N'9.0.8');

ALTER TABLE [CourseOptions] DROP CONSTRAINT [FK_CourseOptions_CourseTypes_CourseTypeId];

ALTER TABLE [QuotationCourses] DROP CONSTRAINT [FK_QuotationCourses_CourseOptions_CourseOptionId];

ALTER TABLE [Quotations] DROP CONSTRAINT [FK_Quotations_Users_UserId];

ALTER TABLE [CourseOptions] ADD CONSTRAINT [FK_CourseOptions_CourseTypes_CourseTypeId] FOREIGN KEY ([CourseTypeId]) REFERENCES [CourseTypes] ([CourseTypeId]) ON DELETE NO ACTION;

ALTER TABLE [QuotationCourses] ADD CONSTRAINT [FK_QuotationCourses_CourseOptions_CourseOptionId] FOREIGN KEY ([CourseOptionId]) REFERENCES [CourseOptions] ([CourseOptionId]) ON DELETE NO ACTION;

ALTER TABLE [Quotations] ADD CONSTRAINT [FK_Quotations_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([UserId]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706000925_UpdateDbContext', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706010145_RemoveSelectedOptionInput', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706053826_RemoveUnusedModels', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706053934_RemoveUnusedModelsChanges', N'9.0.8');

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706054613_UpdateQuotationModel', N'9.0.8');

DECLARE @var sysname;
SELECT @var = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[QuotationCourses]') AND [c].[name] = N'SelectedDuration');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [QuotationCourses] DROP CONSTRAINT [' + @var + '];');
ALTER TABLE [QuotationCourses] DROP COLUMN [SelectedDuration];

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250706113029_RemoveSelectedDuration', N'9.0.8');

CREATE TABLE [QuotationCoursePrices] (
    [QuotationCoursePriceId] int NOT NULL IDENTITY,
    [QuotationCourseId] int NOT NULL,
    [FullCoursePrice] decimal(18,2) NOT NULL,
    [HalfCoursePrice] decimal(18,2) NOT NULL,
    [IsCustomPrice] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_QuotationCoursePrices] PRIMARY KEY ([QuotationCoursePriceId]),
    CONSTRAINT [FK_QuotationCoursePrices_QuotationCourses_QuotationCourseId] FOREIGN KEY ([QuotationCourseId]) REFERENCES [QuotationCourses] ([QuotationCourseId]) ON DELETE CASCADE
);

CREATE UNIQUE INDEX [IX_QuotationCoursePrices_QuotationCourseId] ON [QuotationCoursePrices] ([QuotationCourseId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250724151600_QuotationCoursePrice', N'9.0.8');

DECLARE @var1 sysname;
SELECT @var1 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Quotations]') AND [c].[name] = N'Status');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Quotations] DROP CONSTRAINT [' + @var1 + '];');
ALTER TABLE [Quotations] DROP COLUMN [Status];

ALTER TABLE [Quotations] ADD [QuotationStatusId] int NOT NULL DEFAULT 0;

CREATE TABLE [QuotationStatuses] (
    [QuotationStatusId] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_QuotationStatuses] PRIMARY KEY ([QuotationStatusId])
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'QuotationStatusId', N'Name') AND [object_id] = OBJECT_ID(N'[QuotationStatuses]'))
    SET IDENTITY_INSERT [QuotationStatuses] ON;
INSERT INTO [QuotationStatuses] ([QuotationStatusId], [Name])
VALUES (1, N'Pending'),
(2, N'Approved'),
(3, N'Declined');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'QuotationStatusId', N'Name') AND [object_id] = OBJECT_ID(N'[QuotationStatuses]'))
    SET IDENTITY_INSERT [QuotationStatuses] OFF;

CREATE INDEX [IX_Quotations_QuotationStatusId] ON [Quotations] ([QuotationStatusId]);

ALTER TABLE [Quotations] ADD CONSTRAINT [FK_Quotations_QuotationStatuses_QuotationStatusId] FOREIGN KEY ([QuotationStatusId]) REFERENCES [QuotationStatuses] ([QuotationStatusId]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20250831083730_AddQuotationStatusTable', N'9.0.8');

COMMIT;
GO

