/* Vendor master and EOD invoice entry. */

IF OBJECT_ID(N'dbo.Vendors', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vendors
    (
        VendorId   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        VendorCode NVARCHAR(20)  NOT NULL,
        VendorName NVARCHAR(120) NOT NULL,
        Address    NVARCHAR(250) NULL,
        IsActive   BIT NOT NULL CONSTRAINT DF_Vendors_IsActive DEFAULT (1),
        CONSTRAINT UQ_Vendors_VendorCode UNIQUE (VendorCode)
    );
END
GO

IF OBJECT_ID(N'dbo.EodInvoices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EodInvoices
    (
        EodInvoiceId       INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId            INT            NOT NULL,
        ReceiptDate        DATE           NOT NULL,
        IssuedOn           DATE           NOT NULL,
        SeqNo              INT            NOT NULL,
        ReceiptNo          NVARCHAR(40)   NOT NULL,
        InvoiceNo          NVARCHAR(40)   NULL,
        InvoiceDate        DATE           NULL,
        DeliveryDocumentNo NVARCHAR(40)   NULL,
        DeliveryDate       DATE           NULL,
        VendorId           INT            NULL,
        Address            NVARCHAR(250)  NULL,
        InvoiceAmount      DECIMAL(18,2)  NULL,
        InvoiceGstAmount   DECIMAL(18,2)  NULL,
        CheckedByUserId    INT            NULL,
        VerifiedByUserId   INT            NULL,
        UpdatedBy          INT            NOT NULL,
        UpdatedAt          DATETIME2(0)   NOT NULL CONSTRAINT DF_EodInvoices_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_EodInvoices_ReceiptNo UNIQUE (ReceiptNo),
        CONSTRAINT UQ_EodInvoices_StoreIssuedSeq UNIQUE (StoreId, IssuedOn, SeqNo),
        CONSTRAINT FK_EodInvoices_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_EodInvoices_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors (VendorId)
    );
END
GO

IF COL_LENGTH(N'dbo.EodInvoices', N'EodFileId') IS NULL
    ALTER TABLE dbo.EodInvoices ADD EodFileId INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EodInvoices_StoreDate' AND object_id = OBJECT_ID(N'dbo.EodInvoices'))
    CREATE INDEX IX_EodInvoices_StoreDate ON dbo.EodInvoices (StoreId, ReceiptDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_Vendor_GetAll
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT VendorID AS VendorId, VendorCode, VendorName,
           CONVERT(NVARCHAR(250), VendorAdd) AS Address, IsActive
    FROM dbo.tbl_Vendor
    WHERE (@ActiveOnly = 0 OR IsActive = 1)
      AND NULLIF(LTRIM(RTRIM(VendorName)), N'') IS NOT NULL
    ORDER BY VendorName, VendorCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Vendor_GetById
    @VendorId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT VendorID AS VendorId, VendorCode, VendorName,
           CONVERT(NVARCHAR(250), VendorAdd) AS Address, IsActive
    FROM dbo.tbl_Vendor
    WHERE VendorID = @VendorId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Vendor_Save
    @VendorId    INT,
    @VendorCode  NVARCHAR(20),
    @VendorName  NVARCHAR(120),
    @Address     NVARCHAR(250),
    @IsActive    BIT,
    @NewVendorId INT OUTPUT,
    @Success     BIT OUTPUT,
    @Message     NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewVendorId = @VendorId;
    SET @VendorCode = UPPER(LTRIM(RTRIM(@VendorCode)));
    SET @VendorName = LTRIM(RTRIM(@VendorName));
    SET @Address = NULLIF(LTRIM(RTRIM(@Address)), N'');

    IF @VendorCode = N'' OR @VendorName = N''
    BEGIN
        SET @Message = N'Vendor code and name are required.';
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.tbl_Vendor WHERE VendorCode = @VendorCode AND VendorID <> ISNULL(@VendorId, 0))
    BEGIN
        SET @Message = N'That vendor code is already used.';
        RETURN;
    END

    IF ISNULL(@VendorId, 0) = 0
    BEGIN
        INSERT INTO dbo.tbl_Vendor (VendorCode, VendorName, VendorAdd, MOPID, IsActive)
        VALUES (@VendorCode, @VendorName, @Address, 0, @IsActive);
        SET @NewVendorId = SCOPE_IDENTITY();
        SET @Message = N'Vendor added.';
    END
    ELSE
    BEGIN
        UPDATE dbo.tbl_Vendor
        SET VendorCode = @VendorCode,
            VendorName = @VendorName,
            VendorAdd = @Address,
            IsActive = @IsActive
        WHERE VendorID = @VendorId;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Message = N'Vendor was not found.';
            RETURN;
        END

        SET @Message = N'Vendor saved.';
    END

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodInvoice_List
    @StoreId     INT,
    @ReceiptDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        i.EodInvoiceId,
        i.ReceiptNo,
        i.InvoiceNo,
        i.EodFileId,
        i.InvoiceAmount,
        i.InvoiceGstAmount,
        v.VendorName
    FROM dbo.EodInvoices i
    LEFT JOIN dbo.tbl_Vendor v ON v.VendorID = i.VendorId
    WHERE i.StoreId = @StoreId
      AND i.ReceiptDate = @ReceiptDate
    ORDER BY i.EodInvoiceId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodInvoice_Get
    @EodInvoiceId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        EodInvoiceId, StoreId, ReceiptDate, ReceiptNo, InvoiceNo, InvoiceDate,
        DeliveryDocumentNo, DeliveryDate, VendorId, Address, EodFileId,
        InvoiceAmount, InvoiceGstAmount, CheckedByUserId, VerifiedByUserId
    FROM dbo.EodInvoices
    WHERE EodInvoiceId = @EodInvoiceId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodInvoice_NextReceiptNo
    @StoreId INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @StoreCode NVARCHAR(20) =
    (
        SELECT LTRIM(RTRIM(StoreCode))
        FROM dbo.Stores
        WHERE StoreId = @StoreId
    );
    DECLARE @Issued DATE = CAST(GETDATE() AS DATE);
    DECLARE @Seq INT =
    (
        SELECT ISNULL(MAX(SeqNo), 0) + 1
        FROM dbo.EodInvoices
        WHERE StoreId = @StoreId
          AND IssuedOn = @Issued
    );

    SELECT CONCAT(N'INV', @StoreCode, N'/', FORMAT(@Issued, 'yyMMdd'), N'/', RIGHT(CONCAT(N'00000', @Seq), 5)) AS ReceiptNo;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodInvoice_Save
    @EodInvoiceId       INT,
    @StoreId            INT,
    @ReceiptDate        DATE,
    @InvoiceNo          NVARCHAR(40),
    @InvoiceDate        DATE,
    @DeliveryDocumentNo NVARCHAR(40),
    @DeliveryDate       DATE,
    @VendorId           INT,
    @Address            NVARCHAR(250),
    @EodFileId          INT,
    @InvoiceAmount      DECIMAL(18,2),
    @InvoiceGstAmount   DECIMAL(18,2),
    @CheckedByUserId    INT,
    @VerifiedByUserId   INT,
    @UserId             INT,
    @NewInvoiceId       INT OUTPUT,
    @Success            BIT OUTPUT,
    @Message            NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewInvoiceId = ISNULL(@EodInvoiceId, 0);
    SET @InvoiceNo = NULLIF(LTRIM(RTRIM(@InvoiceNo)), N'');
    SET @DeliveryDocumentNo = NULLIF(LTRIM(RTRIM(@DeliveryDocumentNo)), N'');
    SET @Address = NULLIF(LTRIM(RTRIM(@Address)), N'');

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreId = @StoreId)
    BEGIN
        SET @Message = N'Store was not found.';
        RETURN;
    END

    IF @ReceiptDate IS NULL
    BEGIN
        SET @Message = N'Choose the entry date on the Dashboard.';
        RETURN;
    END

    IF @InvoiceNo IS NULL
    BEGIN
        SET @Message = N'Enter the invoice number.';
        RETURN;
    END

    IF @InvoiceDate IS NULL
    BEGIN
        SET @Message = N'Enter the invoice date.';
        RETURN;
    END

    IF @DeliveryDocumentNo IS NULL
    BEGIN
        SET @Message = N'Enter the delivery document number.';
        RETURN;
    END

    IF @DeliveryDate IS NULL
    BEGIN
        SET @Message = N'Enter the delivery date.';
        RETURN;
    END

    IF @VendorId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.tbl_Vendor WHERE VendorID = @VendorId AND IsActive = 1)
    BEGIN
        SET @Message = N'Choose a vendor.';
        RETURN;
    END

    IF @InvoiceAmount IS NULL
    BEGIN
        SET @Message = N'Enter the invoice amount.';
        RETURN;
    END

    IF @InvoiceGstAmount IS NULL
    BEGIN
        SET @Message = N'Enter the invoice GST amount.';
        RETURN;
    END

    IF @CheckedByUserId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @CheckedByUserId AND IsActive = 1 AND StoreId = @StoreId)
    BEGIN
        SET @Message = N'Choose an employee from this store for Checked by.';
        RETURN;
    END

    IF @VerifiedByUserId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @VerifiedByUserId AND IsActive = 1 AND StoreId = @StoreId)
    BEGIN
        SET @Message = N'Choose an employee from this store for Verified by.';
        RETURN;
    END

    IF @EodFileId IS NULL OR NOT EXISTS
    (
        SELECT 1
        FROM dbo.EodFiles
        WHERE EodFileId = @EodFileId
          AND StoreId = @StoreId
          AND EodDate = @ReceiptDate
          AND ReportType = N'Purchase Invoice'
    )
    BEGIN
        SET @Message = N'Select a purchase invoice file from EOD preparation.';
        RETURN;
    END

    IF @EodFileId IS NOT NULL AND EXISTS
    (
        SELECT 1
        FROM dbo.EodInvoices
        WHERE StoreId = @StoreId
          AND EodFileId = @EodFileId
          AND EodInvoiceId <> ISNULL(@EodInvoiceId, 0)
    )
    BEGIN
        SET @Message = N'That purchase invoice file is already entered.';
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM dbo.EodInvoices
        WHERE StoreId = @StoreId
          AND InvoiceNo = @InvoiceNo
          AND EodInvoiceId <> ISNULL(@EodInvoiceId, 0)
    )
    BEGIN
        SET @Message = N'That invoice number is already entered for this store.';
        RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        IF ISNULL(@EodInvoiceId, 0) = 0
        BEGIN
            DECLARE @StoreCode NVARCHAR(20) =
            (
                SELECT LTRIM(RTRIM(StoreCode))
                FROM dbo.Stores WITH (UPDLOCK, HOLDLOCK)
                WHERE StoreId = @StoreId
            );
            DECLARE @Issued DATE = CAST(GETDATE() AS DATE);
            DECLARE @Seq INT =
            (
                SELECT ISNULL(MAX(SeqNo), 0) + 1
                FROM dbo.EodInvoices WITH (UPDLOCK, HOLDLOCK)
                WHERE StoreId = @StoreId
                  AND IssuedOn = @Issued
            );
            DECLARE @ReceiptNo NVARCHAR(40) =
                CONCAT(N'INV', @StoreCode, N'/', FORMAT(@Issued, 'yyMMdd'), N'/', RIGHT(CONCAT(N'00000', @Seq), 5));

            INSERT INTO dbo.EodInvoices
            (
                StoreId, ReceiptDate, IssuedOn, SeqNo, ReceiptNo, InvoiceNo, InvoiceDate,
                DeliveryDocumentNo, DeliveryDate, VendorId, Address, EodFileId,
                InvoiceAmount, InvoiceGstAmount, CheckedByUserId, VerifiedByUserId, UpdatedBy
            )
            VALUES
            (
                @StoreId, @ReceiptDate, @Issued, @Seq, @ReceiptNo, @InvoiceNo, @InvoiceDate,
                @DeliveryDocumentNo, @DeliveryDate, @VendorId, @Address, @EodFileId,
                @InvoiceAmount, @InvoiceGstAmount, @CheckedByUserId, @VerifiedByUserId, @UserId
            );

            SET @NewInvoiceId = SCOPE_IDENTITY();
            SET @Message = N'Invoice saved.';
        END
        ELSE
        BEGIN
            UPDATE dbo.EodInvoices
            SET InvoiceNo = @InvoiceNo,
                InvoiceDate = @InvoiceDate,
                DeliveryDocumentNo = @DeliveryDocumentNo,
                DeliveryDate = @DeliveryDate,
                VendorId = @VendorId,
                Address = @Address,
                EodFileId = @EodFileId,
                InvoiceAmount = @InvoiceAmount,
                InvoiceGstAmount = @InvoiceGstAmount,
                CheckedByUserId = @CheckedByUserId,
                VerifiedByUserId = @VerifiedByUserId,
                UpdatedBy = @UserId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE EodInvoiceId = @EodInvoiceId
              AND StoreId = @StoreId
              AND ReceiptDate = @ReceiptDate;

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK;
                SET @Message = N'That invoice was not found for this date.';
                RETURN;
            END

            SET @Message = N'Invoice saved.';
        END

        COMMIT;
        SET @Success = 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryDate_List
    @StoreId INT
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Dates (EntryDate DATE NOT NULL PRIMARY KEY);

    IF OBJECT_ID(N'dbo.EodInvoices', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.EodInvoices', N'ReceiptDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT i.ReceiptDate
        FROM dbo.EodInvoices i
        WHERE i.StoreId = @StoreId
          AND i.ReceiptDate IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = i.ReceiptDate);

    IF OBJECT_ID(N'dbo.DailySales', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.DailySales', N'SaleDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT s.SaleDate
        FROM dbo.DailySales s
        WHERE s.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = s.SaleDate);

    IF OBJECT_ID(N'dbo.CashReconciliations', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.CashReconciliations', N'SaleDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT c.SaleDate
        FROM dbo.CashReconciliations c
        WHERE c.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = c.SaleDate);

    IF OBJECT_ID(N'dbo.CashManagement', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.CashManagement', N'SaleDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT c.SaleDate
        FROM dbo.CashManagement c
        WHERE c.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = c.SaleDate);

    IF OBJECT_ID(N'dbo.DiscountSummaries', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.DiscountSummaries', N'SaleDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT s.SaleDate
        FROM dbo.DiscountSummaries s
        WHERE s.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = s.SaleDate);

    IF OBJECT_ID(N'dbo.AttendanceEntries', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.AttendanceEntries', N'WorkDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT a.WorkDate
        FROM dbo.AttendanceEntries a
        WHERE a.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = a.WorkDate);

    IF OBJECT_ID(N'dbo.EodPreparations', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.EodPreparations', N'EodDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT e.EodDate
        FROM dbo.EodPreparations e
        WHERE e.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = e.EodDate);

    IF OBJECT_ID(N'dbo.EodFiles', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.EodFiles', N'EodDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT f.EodDate
        FROM dbo.EodFiles f
        WHERE f.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = f.EodDate);

    IF OBJECT_ID(N'dbo.Settlements', N'U') IS NOT NULL AND COL_LENGTH(N'dbo.Settlements', N'SaleDate') IS NOT NULL
        INSERT INTO #Dates (EntryDate)
        SELECT DISTINCT s.SaleDate
        FROM dbo.Settlements s
        WHERE s.StoreId = @StoreId
          AND NOT EXISTS (SELECT 1 FROM #Dates d WHERE d.EntryDate = s.SaleDate);

    SELECT EntryDate
    FROM #Dates
    ORDER BY EntryDate DESC;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'admin-vendors')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'admin-vendors', N'Vendors', N'bi-truck', N'Vendors', N'Index', 25);
GO

UPDATE child
SET ParentMenuId = parent.MenuId,
    SortOrder = 25
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'admin'
WHERE child.MenuKey = N'admin-vendors'
  AND (ISNULL(child.ParentMenuId, 0) <> parent.MenuId OR child.SortOrder <> 25);
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode = N'ADMIN'
WHERE m.MenuKey = N'admin-vendors'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MenuRoles mr
      WHERE mr.MenuId = m.MenuId
        AND mr.RoleCode = r.RoleCode
  );
GO
