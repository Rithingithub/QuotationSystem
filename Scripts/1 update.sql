-- 1. Create new table
CREATE TABLE [QuotationStatuses] (
    [QuotationStatusId] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_QuotationStatuses] PRIMARY KEY ([QuotationStatusId])
);

-- 2. Insert statuses
SET IDENTITY_INSERT [QuotationStatuses] ON;
INSERT INTO [QuotationStatuses] ([QuotationStatusId], [Name]) VALUES
(1, N'Pending'),
(2, N'Approved'),
(3, N'Declined');
SET IDENTITY_INSERT [QuotationStatuses] OFF;

-- 3. Add new column (nullable first)
ALTER TABLE [Quotations] ADD [QuotationStatusId] int NULL;

-- 4. Migrate data from old Status -> new FK
UPDATE q
SET QuotationStatusId =
    CASE q.Status
        WHEN 'Pending' THEN 1
        WHEN 'Approved' THEN 2
        WHEN 'Declined' THEN 3
        ELSE 1
    END
FROM Quotations q;

-- 5. Make it NOT NULL
ALTER TABLE [Quotations] ALTER COLUMN [QuotationStatusId] int NOT NULL;

-- 6. Add FK + index
CREATE INDEX [IX_Quotations_QuotationStatusId] ON [Quotations] ([QuotationStatusId]);
ALTER TABLE [Quotations] 
    ADD CONSTRAINT [FK_Quotations_QuotationStatuses_QuotationStatusId] 
    FOREIGN KEY ([QuotationStatusId]) REFERENCES [QuotationStatuses] ([QuotationStatusId]);

-- 7. Drop old Status column
ALTER TABLE [Quotations] DROP COLUMN [Status];
