-- Drop old tables if they exist
IF OBJECT_ID(N'[QuotationCoursePrices]', N'U') IS NOT NULL
    DROP TABLE [QuotationCoursePrices];

IF OBJECT_ID(N'[QuotationCourses]', N'U') IS NOT NULL
    DROP TABLE [QuotationCourses];

-- Create new QuotationDetails table
CREATE TABLE [QuotationDetails] (
    [QuotationDetailId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [QuotationId] INT NOT NULL,
    [CourseId] INT NOT NULL,
    [CourseTypeId] INT NOT NULL,
    [FullCoursePrice] DECIMAL(18,2) NOT NULL,
    [HalfCoursePrice] DECIMAL(18,2) NOT NULL,
    [IsCustomPrice] BIT NOT NULL,
    [FullCourseStudentCount] INT NULL,
    [HalfCourseStudentCount] INT NULL,
    [CreatedAt] DATETIME2 NOT NULL,

    CONSTRAINT [FK_QuotationDetails_Quotations_QuotationId] FOREIGN KEY ([QuotationId]) REFERENCES [Quotations]([QuotationId]) ON DELETE CASCADE,
    CONSTRAINT [FK_QuotationDetails_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses]([CourseId]) ON DELETE CASCADE,
    CONSTRAINT [FK_QuotationDetails_CourseTypes_CourseTypeId] FOREIGN KEY ([CourseTypeId]) REFERENCES [CourseTypes]([CourseTypeId]) ON DELETE CASCADE
);

-- Indexes
CREATE INDEX [IX_QuotationDetails_CourseId] ON [QuotationDetails]([CourseId]);
CREATE INDEX [IX_QuotationDetails_CourseTypeId] ON [QuotationDetails]([CourseTypeId]);
CREATE INDEX [IX_QuotationDetails_QuotationId] ON [QuotationDetails]([QuotationId]);
