-- Migration script to add new fields to existing tables

-- Add new columns to Quotations table
ALTER TABLE Quotations
ADD Notes NVARCHAR(MAX) NULL,
    AdminNotes NVARCHAR(MAX) NULL,
    ReviewedAt DATETIME2 NULL;

-- Add new columns to QuotationCourses table
ALTER TABLE QuotationCourses
ADD FullCourseStudentCount INT NOT NULL DEFAULT 0,
    HalfCourseStudentCount INT NOT NULL DEFAULT 0;

-- Add constraints for student counts (ensure they're not negative)
ALTER TABLE QuotationCourses
ADD CONSTRAINT CK_QuotationCourses_FullCourseStudentCount CHECK (FullCourseStudentCount >= 0);

ALTER TABLE QuotationCourses
ADD CONSTRAINT CK_QuotationCourses_HalfCourseStudentCount CHECK (HalfCourseStudentCount >= 0);

-- Optional: Add check constraint to ensure at least one student count is greater than 0
-- (You might want to handle this in application logic instead)
-- ALTER TABLE QuotationCourses
-- ADD CONSTRAINT CK_QuotationCourses_AtLeastOneStudent 
-- CHECK (FullCourseStudentCount > 0 OR HalfCourseStudentCount > 0);