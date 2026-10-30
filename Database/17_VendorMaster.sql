/* Vendor master used by the invoice vendor list. Login passwords are not stored. */

IF OBJECT_ID(N'dbo.tbl_Vendor', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tbl_Vendor
    (
        VendorID       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_tbl_Vendor PRIMARY KEY,
        SNo            NUMERIC(18, 0) NULL,
        VendorCode     VARCHAR(20)    NOT NULL,
        VendorName     NVARCHAR(120)  NOT NULL,
        GSTNo          VARCHAR(20)    NULL,
        PANNo          VARCHAR(20)    NULL,
        TINNo          VARCHAR(20)    NULL,
        VendorAdd      NVARCHAR(MAX)  NULL,
        MOPID          INT            NOT NULL,
        MOP            NVARCHAR(100)  NULL,
        Country        VARCHAR(80)    NULL,
        State          VARCHAR(80)    NULL,
        City           VARCHAR(80)    NULL,
        Pin            VARCHAR(20)    NULL,
        ContactNo1     VARCHAR(20)    NULL,
        ContactNo2     VARCHAR(20)    NULL,
        EmailId        VARCHAR(50)    NULL,
        Website        VARCHAR(50)    NULL,
        AccountNo      VARCHAR(50)    NULL,
        SalesRep       VARCHAR(50)    NULL,
        SalesRepContNo VARCHAR(20)    NULL,
        CompId         VARCHAR(20)    NULL,
        SiteId         VARCHAR(20)    NULL,
        IsActive       BIT            NOT NULL CONSTRAINT DF_tbl_Vendor_IsActive DEFAULT (1)
    );
END
GO

IF COL_LENGTH(N'dbo.tbl_Vendor', N'IsActive') IS NULL
    ALTER TABLE dbo.tbl_Vendor ADD IsActive BIT NOT NULL CONSTRAINT DF_tbl_Vendor_IsActive DEFAULT (1);
GO

IF DB_ID(N'RetailERPDb_Park') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.tbl_Vendor)
BEGIN
    INSERT INTO dbo.tbl_Vendor
    (
        SNo, VendorCode, VendorName, GSTNo, PANNo, TINNo, VendorAdd, MOPID, MOP,
        Country, State, City, Pin, ContactNo1, ContactNo2, EmailId, Website,
        AccountNo, SalesRep, SalesRepContNo, CompId, SiteId, IsActive
    )
    SELECT
        SNo, VendorCode, VendorName, GSTNo, PANNo, TINNo, CONVERT(NVARCHAR(MAX), VendorAdd), MOPID, MOP,
        Country, State, City, Pin, ContactNo1, ContactNo2, EmailId, Website,
        AccountNo, SalesRep, SalesRepContNo, CompId, SiteId, 1
    FROM RetailERPDb_Park.dbo.tbl_Vendor
    WHERE SiteId = N'40163'
      AND NULLIF(LTRIM(RTRIM(VendorName)), N'') IS NOT NULL;
END
GO

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_EodInvoices_Vendors')
    ALTER TABLE dbo.EodInvoices DROP CONSTRAINT FK_EodInvoices_Vendors;
GO

IF OBJECT_ID(N'dbo.EodInvoices', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.tbl_Vendor', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_EodInvoices_tbl_Vendor')
    ALTER TABLE dbo.EodInvoices ADD CONSTRAINT FK_EodInvoices_tbl_Vendor
        FOREIGN KEY (VendorId) REFERENCES dbo.tbl_Vendor (VendorID);
GO
