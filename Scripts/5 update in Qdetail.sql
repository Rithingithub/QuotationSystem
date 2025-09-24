IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'QuotationDetails' AND COLUMN_NAME = 'UpdatedAt')
BEGIN
    ALTER TABLE QuotationDetails
    ADD UpdatedAt DATETIME2 NULL;
END


UPDATE QuotationDetails 
SET UpdatedAt = CreatedAt 
WHERE UpdatedAt IS NULL;

alter table Quotations add TotalAmount decimal;
UPDATE Quotations SET TotalAmount = 0 WHERE TotalAmount IS NULL;
