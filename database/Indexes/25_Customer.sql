
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customer_Account_User' AND object_id = OBJECT_ID(N'dbo.Customer'))
    CREATE INDEX IX_Customer_Account_User
        ON dbo.Customer (AccountId, UserId)
        INCLUDE (CustomerId, Name)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_Customer_Account_Code' AND object_id = OBJECT_ID(N'dbo.Customer'))
    CREATE UNIQUE INDEX UQ_Customer_Account_Code
        ON dbo.Customer (AccountId, Code)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Customer_Account_Phone' AND object_id = OBJECT_ID(N'dbo.Customer'))
    CREATE INDEX IX_Customer_Account_Phone
        ON dbo.Customer (AccountId, Phone)
        INCLUDE (CustomerId, Name)
        WHERE IsDeleted = 0;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CustomerAddress_Customer' AND object_id = OBJECT_ID(N'dbo.CustomerAddress'))
    CREATE INDEX IX_CustomerAddress_Customer
        ON dbo.CustomerAddress (AccountId, CustomerId)
        INCLUDE (Label, IsDefaultShipping, City)
        WHERE IsDeleted = 0;
GO
