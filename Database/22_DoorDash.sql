/* DoorDash payout sheet, one row per store and entry date. DEO enters it. */

IF OBJECT_ID(N'dbo.DoorDashPayout', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DoorDashPayout
    (
        DoorDashPayoutId    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId             INT            NOT NULL,
        SaleDate            DATE           NOT NULL,
        Sales               DECIMAL(18,2)  NULL,
        PayoutSales         DECIMAL(18,2)  NULL,
        Subtotal            DECIMAL(18,2)  NULL,
        Tax                 DECIMAL(18,2)  NULL,
        CustomerFees        DECIMAL(18,2)  NULL,
        TaxOnCustomerFees   DECIMAL(18,2)  NULL,
        Commission          DECIMAL(18,2)  NULL,
        TaxOnCommission     DECIMAL(18,2)  NULL,
        MerchantFees        DECIMAL(18,2)  NULL,
        TaxOnMerchantFees   DECIMAL(18,2)  NULL,
        MarketingFees       DECIMAL(18,2)  NULL,
        CustomerDiscount    DECIMAL(18,2)  NULL,
        MarketingCredit     DECIMAL(18,2)  NULL,
        ErrorCharges        DECIMAL(18,2)  NULL,
        Adjustments         DECIMAL(18,2)  NULL,
        TotalGstReceived    DECIMAL(18,2)  NULL,
        AdFees              DECIMAL(18,2)  NULL,
        MonthlyCommission   DECIMAL(18,2)  NULL,
        MonthlyMarketingFees DECIMAL(18,2) NULL,
        GstPaidToDoorDash   DECIMAL(18,2)  NULL,
        PstPaidToDoorDash   DECIMAL(18,2)  NULL,
        PosSales            DECIMAL(18,2)  NULL,
        TipDiscount         DECIMAL(18,2)  NULL,
        UpdatedBy           INT            NOT NULL,
        UpdatedAt           DATETIME2(0)   NOT NULL CONSTRAINT DF_DoorDashPayout_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_DoorDashPayout_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_DoorDashPayout_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DoorDashPayout_StoreDate' AND object_id = OBJECT_ID(N'dbo.DoorDashPayout'))
    CREATE INDEX IX_DoorDashPayout_StoreDate ON dbo.DoorDashPayout (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_DoorDashPayout_Get
    @StoreId  INT,
    @SaleDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate, Sales, PayoutSales, Subtotal, Tax, CustomerFees, TaxOnCustomerFees,
        Commission, TaxOnCommission, MerchantFees, TaxOnMerchantFees,
        MarketingFees, CustomerDiscount, MarketingCredit, ErrorCharges, Adjustments,
        TotalGstReceived, AdFees, MonthlyCommission, MonthlyMarketingFees,
        GstPaidToDoorDash, PstPaidToDoorDash, PosSales, TipDiscount
    FROM dbo.DoorDashPayout
    WHERE StoreId = @StoreId
      AND SaleDate = @SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DoorDashPayout_ListRecent
    @StoreId  INT,
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate, Sales, PayoutSales, Subtotal, Tax, CustomerFees, TaxOnCustomerFees,
        Commission, TaxOnCommission, MerchantFees, TaxOnMerchantFees,
        MarketingFees, CustomerDiscount, MarketingCredit, ErrorCharges, Adjustments,
        TotalGstReceived, AdFees, MonthlyCommission, MonthlyMarketingFees,
        GstPaidToDoorDash, PstPaidToDoorDash, PosSales, TipDiscount
    FROM dbo.DoorDashPayout
    WHERE StoreId = @StoreId
      AND SaleDate >= @FromDate
      AND SaleDate <= @ToDate
    ORDER BY SaleDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DoorDashPayout_SaveDay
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

        DELETE FROM dbo.DoorDashPayout
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.DoorDashPayout
        (
            StoreId, SaleDate,
            Sales, PayoutSales, Subtotal, Tax, CustomerFees, TaxOnCustomerFees,
            Commission, TaxOnCommission, MerchantFees, TaxOnMerchantFees,
            MarketingFees, CustomerDiscount, MarketingCredit, ErrorCharges, Adjustments,
            TotalGstReceived, AdFees, MonthlyCommission, MonthlyMarketingFees,
            GstPaidToDoorDash, PstPaidToDoorDash, PosSales, TipDiscount, UpdatedBy
        )
        SELECT
            @StoreId, @SaleDate,
            j.Sales, j.PayoutSales, j.Subtotal, j.Tax, j.CustomerFees, j.TaxOnCustomerFees,
            j.Commission, j.TaxOnCommission, j.MerchantFees, j.TaxOnMerchantFees,
            j.MarketingFees, j.CustomerDiscount, j.MarketingCredit, j.ErrorCharges, j.Adjustments,
            j.TotalGstReceived, j.AdFees, j.MonthlyCommission, j.MonthlyMarketingFees,
            j.GstPaidToDoorDash, j.PstPaidToDoorDash, j.PosSales, j.TipDiscount, @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            Sales                DECIMAL(18,2) '$.sales',
            PayoutSales          DECIMAL(18,2) '$.payoutSales',
            Subtotal             DECIMAL(18,2) '$.subtotal',
            Tax                  DECIMAL(18,2) '$.tax',
            CustomerFees         DECIMAL(18,2) '$.customerFees',
            TaxOnCustomerFees    DECIMAL(18,2) '$.taxOnCustomerFees',
            Commission           DECIMAL(18,2) '$.commission',
            TaxOnCommission      DECIMAL(18,2) '$.taxOnCommission',
            MerchantFees         DECIMAL(18,2) '$.merchantFees',
            TaxOnMerchantFees    DECIMAL(18,2) '$.taxOnMerchantFees',
            MarketingFees        DECIMAL(18,2) '$.marketingFees',
            CustomerDiscount     DECIMAL(18,2) '$.customerDiscount',
            MarketingCredit      DECIMAL(18,2) '$.marketingCredit',
            ErrorCharges         DECIMAL(18,2) '$.errorCharges',
            Adjustments          DECIMAL(18,2) '$.adjustments',
            TotalGstReceived     DECIMAL(18,2) '$.totalGstReceived',
            AdFees               DECIMAL(18,2) '$.adFees',
            MonthlyCommission    DECIMAL(18,2) '$.monthlyCommission',
            MonthlyMarketingFees DECIMAL(18,2) '$.monthlyMarketingFees',
            GstPaidToDoorDash    DECIMAL(18,2) '$.gstPaidToDoorDash',
            PstPaidToDoorDash    DECIMAL(18,2) '$.pstPaidToDoorDash',
            PosSales             DECIMAL(18,2) '$.posSales',
            TipDiscount          DECIMAL(18,2) '$.tipDiscount'
        ) j
        WHERE COALESCE(
            j.Sales, j.PayoutSales, j.Subtotal, j.Tax, j.CustomerFees, j.TaxOnCustomerFees,
            j.Commission, j.TaxOnCommission, j.MerchantFees, j.TaxOnMerchantFees,
            j.MarketingFees, j.CustomerDiscount, j.MarketingCredit, j.ErrorCharges, j.Adjustments,
            j.TotalGstReceived, j.AdFees, j.MonthlyCommission, j.MonthlyMarketingFees,
            j.GstPaidToDoorDash, j.PstPaidToDoorDash, j.PosSales, j.TipDiscount
        ) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'DoorDash saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-doordash')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-doordash', N'DoorDash', N'bi-bag-check', N'DoorDash', N'Index', 26);
GO

UPDATE child
SET ParentMenuId = parent.MenuId,
    SortOrder = 26,
    Title = N'DoorDash',
    Icon = N'bi-bag-check',
    ControllerName = N'DoorDash',
    ActionName = N'Index'
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
WHERE child.MenuKey = N'eod-doordash';
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'eod-doordash'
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
WHERE m.MenuKey = N'eod-doordash'
  AND mr.RoleCode = N'SSVR';
GO
