/* Skip payout sheet, one row per store and entry date. DEO enters it. */

IF OBJECT_ID(N'dbo.SkipPayout', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SkipPayout
    (
        SkipPayoutId           INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId                INT            NOT NULL,
        SaleDate               DATE           NOT NULL,
        GrossEarnings          DECIMAL(18,2)  NULL,
        FoodBeverageTotal      DECIMAL(18,2)  NULL,
        GrossRevenueSubtotal   DECIMAL(18,2)  NULL,
        BagFees                DECIMAL(18,2)  NULL,
        Adjustments            DECIMAL(18,2)  NULL,
        NetworkAccess          DECIMAL(18,2)  NULL,
        FoodBeverageSalesTax   DECIMAL(18,2)  NULL,
        BagFeesSalesTax        DECIMAL(18,2)  NULL,
        PstHeld                DECIMAL(18,2)  NULL,
        TaxPaidByStore         DECIMAL(18,2)  NULL,
        Gst                    DECIMAL(18,2)  NULL,
        TotalSettlement        DECIMAL(18,2)  NULL,
        TotalGstReceived       DECIMAL(18,2)  NULL,
        TotalPstReceived       DECIMAL(18,2)  NULL,
        PosSales               DECIMAL(18,2)  NULL,
        TipDiscount            DECIMAL(18,2)  NULL,
        UpdatedBy              INT            NOT NULL,
        UpdatedAt              DATETIME2(0)   NOT NULL CONSTRAINT DF_SkipPayout_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_SkipPayout_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_SkipPayout_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_SkipPayout_StoreDate' AND object_id = OBJECT_ID(N'dbo.SkipPayout'))
    CREATE INDEX IX_SkipPayout_StoreDate ON dbo.SkipPayout (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_Skip_Get
    @StoreId  INT,
    @SaleDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate,
        GrossEarnings,
        FoodBeverageTotal,
        GrossRevenueSubtotal,
        BagFees,
        Adjustments,
        NetworkAccess,
        FoodBeverageSalesTax,
        BagFeesSalesTax,
        PstHeld,
        TaxPaidByStore,
        Gst,
        TotalSettlement,
        TotalGstReceived,
        TotalPstReceived,
        PosSales,
        TipDiscount
    FROM dbo.SkipPayout
    WHERE StoreId = @StoreId
      AND SaleDate = @SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Skip_ListRecent
    @StoreId  INT,
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate, GrossEarnings, FoodBeverageTotal, GrossRevenueSubtotal, BagFees, Adjustments, NetworkAccess,
        FoodBeverageSalesTax, BagFeesSalesTax, PstHeld, TaxPaidByStore, Gst, TotalSettlement,
        TotalGstReceived, TotalPstReceived, PosSales, TipDiscount
    FROM dbo.SkipPayout
    WHERE StoreId = @StoreId
      AND SaleDate >= @FromDate
      AND SaleDate <= @ToDate
    ORDER BY SaleDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Skip_SaveDay
    @StoreId  INT,
    @SaleDate DATE,
    @Entry    NVARCHAR(MAX),
    @UserId   INT,
    @Success  BIT OUTPUT,
    @Message  NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreId = @StoreId)
    BEGIN
        SET @Message = N'Store was not found.';
        RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        DELETE FROM dbo.SkipPayout
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.SkipPayout
        (
            StoreId, SaleDate,
            GrossEarnings, FoodBeverageTotal, GrossRevenueSubtotal, BagFees, Adjustments, NetworkAccess,
            FoodBeverageSalesTax, BagFeesSalesTax, PstHeld, TaxPaidByStore, Gst,
            TotalSettlement, TotalGstReceived, TotalPstReceived, PosSales, TipDiscount,
            UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.GrossEarnings, j.FoodBeverageTotal, j.GrossRevenueSubtotal, j.BagFees, j.Adjustments, j.NetworkAccess,
            j.FoodBeverageSalesTax, j.BagFeesSalesTax, j.PstHeld, j.TaxPaidByStore, j.Gst,
            j.TotalSettlement, j.TotalGstReceived, j.TotalPstReceived, j.PosSales, j.TipDiscount,
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            GrossEarnings        DECIMAL(18,2) '$.grossEarnings',
            FoodBeverageTotal    DECIMAL(18,2) '$.foodBeverageTotal',
            GrossRevenueSubtotal DECIMAL(18,2) '$.grossRevenueSubtotal',
            BagFees              DECIMAL(18,2) '$.bagFees',
            Adjustments          DECIMAL(18,2) '$.adjustments',
            NetworkAccess        DECIMAL(18,2) '$.networkAccess',
            FoodBeverageSalesTax DECIMAL(18,2) '$.foodBeverageSalesTax',
            BagFeesSalesTax      DECIMAL(18,2) '$.bagFeesSalesTax',
            PstHeld              DECIMAL(18,2) '$.pstHeld',
            TaxPaidByStore       DECIMAL(18,2) '$.taxPaidByStore',
            Gst                  DECIMAL(18,2) '$.gst',
            TotalSettlement      DECIMAL(18,2) '$.totalSettlement',
            TotalGstReceived     DECIMAL(18,2) '$.totalGstReceived',
            TotalPstReceived     DECIMAL(18,2) '$.totalPstReceived',
            PosSales             DECIMAL(18,2) '$.posSales',
            TipDiscount          DECIMAL(18,2) '$.tipDiscount'
        ) j
        WHERE COALESCE(
            j.GrossEarnings, j.FoodBeverageTotal, j.GrossRevenueSubtotal, j.BagFees, j.Adjustments, j.NetworkAccess,
            j.FoodBeverageSalesTax, j.BagFeesSalesTax, j.PstHeld, j.TaxPaidByStore, j.Gst,
            j.TotalSettlement, j.TotalGstReceived, j.TotalPstReceived, j.PosSales, j.TipDiscount
        ) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Skip saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-skip')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-skip', N'Skip', N'bi-bag', N'Skip', N'Index', 24);
GO

UPDATE child
SET ParentMenuId = parent.MenuId,
    SortOrder = 24,
    Title = N'Skip',
    Icon = N'bi-bag',
    ControllerName = N'Skip',
    ActionName = N'Index'
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
WHERE child.MenuKey = N'eod-skip';
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'eod-skip'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MenuRoles mr
      WHERE mr.MenuId = m.MenuId
        AND mr.RoleCode = r.RoleCode
  );
GO

DELETE mr
FROM dbo.MenuRoles mr
INNER JOIN dbo.Menus m ON m.MenuId = mr.MenuId
WHERE m.MenuKey = N'eod-skip'
  AND mr.RoleCode = N'SSVR';
GO
