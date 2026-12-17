/* Uber payout sheet, one row per store and entry date. DEO enters it. */

IF OBJECT_ID(N'dbo.UberPayout', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UberPayout
    (
        UberPayoutId        INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId             INT            NOT NULL,
        SaleDate            DATE           NOT NULL,
        GrossSales          DECIMAL(18,2)  NULL,
        Sales               DECIMAL(18,2)  NULL,
        TaxOnSales          DECIMAL(18,2)  NULL,
        Marketing           DECIMAL(18,2)  NULL,
        UberFee             DECIMAL(18,2)  NULL,
        DeliveryByUber      DECIMAL(18,2)  NULL,
        TaxOnDelivery       DECIMAL(18,2)  NULL,
        PickUp              DECIMAL(18,2)  NULL,
        TaxOnPickUp         DECIMAL(18,2)  NULL,
        Amendments          DECIMAL(18,2)  NULL,
        PayoutGrossSales    DECIMAL(18,2)  NULL,
        PayoutSales         DECIMAL(18,2)  NULL,
        PayoutTaxOnSales    DECIMAL(18,2)  NULL,
        PayoutMarketing     DECIMAL(18,2)  NULL,
        PayoutUberFees      DECIMAL(18,2)  NULL,
        PayoutDelivery      DECIMAL(18,2)  NULL,
        PayoutTaxOnDelivery DECIMAL(18,2)  NULL,
        PayoutPickUp        DECIMAL(18,2)  NULL,
        PayoutTaxOnPickUp   DECIMAL(18,2)  NULL,
        PayoutAmendments    DECIMAL(18,2)  NULL,
        TotalGstReceived    DECIMAL(18,2)  NULL,
        InvoiceNetAmount    DECIMAL(18,2)  NULL,
        InvoiceGst          DECIMAL(18,2)  NULL,
        InvoicePst          DECIMAL(18,2)  NULL,
        PosSales            DECIMAL(18,2)  NULL,
        TipDiscount         DECIMAL(18,2)  NULL,
        UpdatedBy           INT            NOT NULL,
        UpdatedAt           DATETIME2(0)   NOT NULL CONSTRAINT DF_UberPayout_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_UberPayout_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_UberPayout_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_UberPayout_StoreDate' AND object_id = OBJECT_ID(N'dbo.UberPayout'))
    CREATE INDEX IX_UberPayout_StoreDate ON dbo.UberPayout (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_Uber_Get
    @StoreId  INT,
    @SaleDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate,
        GrossSales,
        Sales,
        TaxOnSales,
        Marketing,
        UberFee,
        DeliveryByUber,
        TaxOnDelivery,
        PickUp,
        TaxOnPickUp,
        Amendments,
        PayoutGrossSales,
        PayoutSales,
        PayoutTaxOnSales,
        PayoutMarketing,
        PayoutUberFees,
        PayoutDelivery,
        PayoutTaxOnDelivery,
        PayoutPickUp,
        PayoutTaxOnPickUp,
        PayoutAmendments,
        TotalGstReceived,
        InvoiceNetAmount,
        InvoiceGst,
        InvoicePst,
        PosSales,
        TipDiscount
    FROM dbo.UberPayout
    WHERE StoreId = @StoreId
      AND SaleDate = @SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Uber_ListRecent
    @StoreId  INT,
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate, GrossSales, Sales, TaxOnSales, Marketing, UberFee, DeliveryByUber, TaxOnDelivery,
        PickUp, TaxOnPickUp, Amendments, PayoutGrossSales, PayoutSales, PayoutTaxOnSales, PayoutMarketing,
        PayoutUberFees, PayoutDelivery, PayoutTaxOnDelivery, PayoutPickUp, PayoutTaxOnPickUp, PayoutAmendments,
        TotalGstReceived, InvoiceNetAmount, InvoiceGst, InvoicePst, PosSales, TipDiscount
    FROM dbo.UberPayout
    WHERE StoreId = @StoreId
      AND SaleDate >= @FromDate
      AND SaleDate <= @ToDate
    ORDER BY SaleDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Uber_SaveDay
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

        DELETE FROM dbo.UberPayout
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.UberPayout
        (
            StoreId, SaleDate,
            GrossSales, Sales, TaxOnSales, Marketing, UberFee, DeliveryByUber, TaxOnDelivery, PickUp, TaxOnPickUp, Amendments,
            PayoutGrossSales, PayoutSales, PayoutTaxOnSales, PayoutMarketing, PayoutUberFees, PayoutDelivery, PayoutTaxOnDelivery, PayoutPickUp, PayoutTaxOnPickUp, PayoutAmendments,
            TotalGstReceived, InvoiceNetAmount, InvoiceGst, InvoicePst, PosSales, TipDiscount,
            UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.GrossSales, j.Sales, j.TaxOnSales, j.Marketing, j.UberFee, j.DeliveryByUber, j.TaxOnDelivery, j.PickUp, j.TaxOnPickUp, j.Amendments,
            j.PayoutGrossSales, j.PayoutSales, j.PayoutTaxOnSales, j.PayoutMarketing, j.PayoutUberFees, j.PayoutDelivery, j.PayoutTaxOnDelivery, j.PayoutPickUp, j.PayoutTaxOnPickUp, j.PayoutAmendments,
            j.TotalGstReceived, j.InvoiceNetAmount, j.InvoiceGst, j.InvoicePst, j.PosSales, j.TipDiscount,
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            GrossSales          DECIMAL(18,2) '$.grossSales',
            Sales               DECIMAL(18,2) '$.sales',
            TaxOnSales          DECIMAL(18,2) '$.taxOnSales',
            Marketing           DECIMAL(18,2) '$.marketing',
            UberFee             DECIMAL(18,2) '$.uberFee',
            DeliveryByUber      DECIMAL(18,2) '$.deliveryByUber',
            TaxOnDelivery       DECIMAL(18,2) '$.taxOnDelivery',
            PickUp              DECIMAL(18,2) '$.pickUp',
            TaxOnPickUp         DECIMAL(18,2) '$.taxOnPickUp',
            Amendments          DECIMAL(18,2) '$.amendments',
            PayoutGrossSales    DECIMAL(18,2) '$.payoutGrossSales',
            PayoutSales         DECIMAL(18,2) '$.payoutSales',
            PayoutTaxOnSales    DECIMAL(18,2) '$.payoutTaxOnSales',
            PayoutMarketing     DECIMAL(18,2) '$.payoutMarketing',
            PayoutUberFees      DECIMAL(18,2) '$.payoutUberFees',
            PayoutDelivery      DECIMAL(18,2) '$.payoutDelivery',
            PayoutTaxOnDelivery DECIMAL(18,2) '$.payoutTaxOnDelivery',
            PayoutPickUp        DECIMAL(18,2) '$.payoutPickUp',
            PayoutTaxOnPickUp   DECIMAL(18,2) '$.payoutTaxOnPickUp',
            PayoutAmendments    DECIMAL(18,2) '$.payoutAmendments',
            TotalGstReceived    DECIMAL(18,2) '$.totalGstReceived',
            InvoiceNetAmount    DECIMAL(18,2) '$.invoiceNetAmount',
            InvoiceGst          DECIMAL(18,2) '$.invoiceGst',
            InvoicePst          DECIMAL(18,2) '$.invoicePst',
            PosSales            DECIMAL(18,2) '$.posSales',
            TipDiscount         DECIMAL(18,2) '$.tipDiscount'
        ) j
        WHERE COALESCE(
            j.GrossSales, j.Sales, j.TaxOnSales, j.Marketing, j.UberFee, j.DeliveryByUber, j.TaxOnDelivery, j.PickUp, j.TaxOnPickUp, j.Amendments,
            j.PayoutGrossSales, j.PayoutSales, j.PayoutTaxOnSales, j.PayoutMarketing, j.PayoutUberFees, j.PayoutDelivery, j.PayoutTaxOnDelivery, j.PayoutPickUp, j.PayoutTaxOnPickUp, j.PayoutAmendments,
            j.TotalGstReceived, j.InvoiceNetAmount, j.InvoiceGst, j.InvoicePst, j.PosSales, j.TipDiscount
        ) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Uber saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-uber')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-uber', N'Uber', N'bi-car-front', N'Uber', N'Index', 22);
GO

UPDATE child
SET ParentMenuId = parent.MenuId,
    SortOrder = 22,
    Title = N'Uber',
    Icon = N'bi-car-front',
    ControllerName = N'Uber',
    ActionName = N'Index'
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
WHERE child.MenuKey = N'eod-uber';
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'eod-uber'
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
WHERE m.MenuKey = N'eod-uber'
  AND mr.RoleCode = N'SSVR';
GO
