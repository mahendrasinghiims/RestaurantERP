/* Cash reconciliation entry, one row per store and date. */

IF OBJECT_ID(N'dbo.CashReconciliations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashReconciliations
    (
        CashReconciliationId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId             INT            NOT NULL,
        SaleDate            DATE           NOT NULL,
        TotalSalesPerPcs    DECIMAL(18,2)  NULL,
        Hst                 DECIMAL(18,2)  NULL,
        VisaGiftSales       DECIMAL(18,2)  NULL,
        AmexSales           DECIMAL(18,2)  NULL,
        DrSales             DECIMAL(18,2)  NULL,
        McSales             DECIMAL(18,2)  NULL,
        DbSales             DECIMAL(18,2)  NULL,
        DineInCash          DECIMAL(18,2)  NULL,
        GiftCard            DECIMAL(18,2)  NULL,
        DoorDash            DECIMAL(18,2)  NULL,
        Skip                DECIMAL(18,2)  NULL,
        Uber                DECIMAL(18,2)  NULL,
        PciCredit           DECIMAL(18,2)  NULL,
        DebitCard           DECIMAL(18,2)  NULL,
        VisaMc              DECIMAL(18,2)  NULL,
        AmexCard            DECIMAL(18,2)  NULL,
        GiftCardDeposit     DECIMAL(18,2)  NULL,
        DoorDashDeposit     DECIMAL(18,2)  NULL,
        SkipDeposit         DECIMAL(18,2)  NULL,
        UberDeposit         DECIMAL(18,2)  NULL,
        HstPaid             DECIMAL(18,2)  NULL,
        Tips                DECIMAL(18,2)  NULL,
        GiftCardSales       DECIMAL(18,2)  NULL,
        DepositPerPcs       DECIMAL(18,2)  NULL,
        OverShort           DECIMAL(18,2)  NULL,
        PettyCashRec        DECIMAL(18,2)  NULL,
        ChangedPrice        DECIMAL(18,2)  NULL,
        CashRefund          DECIMAL(18,2)  NULL,
        UpdatedBy           INT            NOT NULL,
        UpdatedAt           DATETIME2(0)   NOT NULL CONSTRAINT DF_CashReconciliations_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_CashReconciliations_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_CashReconciliations_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CashReconciliations_StoreDate' AND object_id = OBJECT_ID(N'dbo.CashReconciliations'))
    CREATE INDEX IX_CashReconciliations_StoreDate ON dbo.CashReconciliations (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashReconciliation_Get
    @StoreId INT,
    @Year    INT,
    @Month   INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @From DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @To DATE = DATEADD(MONTH, 1, @From);

    SELECT
        SaleDate, TotalSalesPerPcs, Hst, VisaGiftSales, AmexSales, DrSales, McSales, DbSales,
        DineInCash, GiftCard, DoorDash, Skip, Uber, PciCredit, DebitCard, VisaMc, AmexCard,
        GiftCardDeposit, DoorDashDeposit, SkipDeposit, UberDeposit, HstPaid, Tips, GiftCardSales,
        DepositPerPcs, OverShort, PettyCashRec, ChangedPrice, CashRefund
    FROM dbo.CashReconciliations
    WHERE StoreId = @StoreId
      AND SaleDate >= @From
      AND SaleDate < @To
    ORDER BY SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashReconciliation_Save
    @StoreId INT,
    @Year    INT,
    @Month   INT,
    @Entries NVARCHAR(MAX),
    @UserId  INT,
    @Success BIT OUTPUT,
    @Message NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreId = @StoreId)
    BEGIN
        SET @Message = N'Store was not found.';
        RETURN;
    END

    DECLARE @From DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @To DATE = DATEADD(MONTH, 1, @From);

    BEGIN TRY
        BEGIN TRAN;

        DELETE FROM dbo.CashReconciliations
        WHERE StoreId = @StoreId
          AND SaleDate >= @From
          AND SaleDate < @To;

        INSERT INTO dbo.CashReconciliations
        (
            StoreId, SaleDate, TotalSalesPerPcs, Hst, VisaGiftSales, AmexSales, DrSales, McSales, DbSales,
            DineInCash, GiftCard, DoorDash, Skip, Uber, PciCredit, DebitCard, VisaMc, AmexCard,
            GiftCardDeposit, DoorDashDeposit, SkipDeposit, UberDeposit, HstPaid, Tips, GiftCardSales,
            DepositPerPcs, OverShort, PettyCashRec, ChangedPrice, CashRefund, UpdatedBy
        )
        SELECT
            @StoreId,
            j.SaleDate,
            j.TotalSalesPerPcs, j.Hst, j.VisaGiftSales, j.AmexSales, j.DrSales, j.McSales, j.DbSales,
            j.DineInCash, j.GiftCard, j.DoorDash, j.Skip, j.Uber, j.PciCredit, j.DebitCard, j.VisaMc, j.AmexCard,
            j.GiftCardDeposit, j.DoorDashDeposit, j.SkipDeposit, j.UberDeposit, j.HstPaid, j.Tips, j.GiftCardSales,
            j.DepositPerPcs, j.OverShort, j.PettyCashRec, j.ChangedPrice, j.CashRefund,
            @UserId
        FROM OPENJSON(@Entries)
        WITH
        (
            SaleDate         DATE          '$.saleDate',
            TotalSalesPerPcs DECIMAL(18,2) '$.totalSalesPerPcs',
            Hst              DECIMAL(18,2) '$.hst',
            VisaGiftSales    DECIMAL(18,2) '$.visaGiftSales',
            AmexSales        DECIMAL(18,2) '$.amexSales',
            DrSales          DECIMAL(18,2) '$.drSales',
            McSales          DECIMAL(18,2) '$.mcSales',
            DbSales          DECIMAL(18,2) '$.dbSales',
            DineInCash       DECIMAL(18,2) '$.dineInCash',
            GiftCard         DECIMAL(18,2) '$.giftCard',
            DoorDash         DECIMAL(18,2) '$.doorDash',
            Skip             DECIMAL(18,2) '$.skip',
            Uber             DECIMAL(18,2) '$.uber',
            PciCredit        DECIMAL(18,2) '$.pciCredit',
            DebitCard        DECIMAL(18,2) '$.debitCard',
            VisaMc           DECIMAL(18,2) '$.visaMc',
            AmexCard         DECIMAL(18,2) '$.amexCard',
            GiftCardDeposit  DECIMAL(18,2) '$.giftCardDeposit',
            DoorDashDeposit  DECIMAL(18,2) '$.doorDashDeposit',
            SkipDeposit      DECIMAL(18,2) '$.skipDeposit',
            UberDeposit      DECIMAL(18,2) '$.uberDeposit',
            HstPaid          DECIMAL(18,2) '$.hstPaid',
            Tips             DECIMAL(18,2) '$.tips',
            GiftCardSales    DECIMAL(18,2) '$.giftCardSales',
            DepositPerPcs    DECIMAL(18,2) '$.depositPerPcs',
            OverShort        DECIMAL(18,2) '$.overShort',
            PettyCashRec     DECIMAL(18,2) '$.pettyCashRec',
            ChangedPrice     DECIMAL(18,2) '$.changedPrice',
            CashRefund       DECIMAL(18,2) '$.cashRefund'
        ) j
        WHERE j.SaleDate >= @From
          AND j.SaleDate < @To;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Cash reconciliation saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'reports-cash')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'reports-cash', N'Cash reconciliation', N'bi-cash-coin', N'CashReconciliation', N'Index', 16);
GO

UPDATE child
SET ParentMenuId = parent.MenuId
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'reports'
WHERE child.MenuKey = N'reports-cash'
  AND ISNULL(child.ParentMenuId, 0) <> parent.MenuId;
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'reports-cash'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.MenuRoles mr WHERE mr.MenuId = m.MenuId AND mr.RoleCode = r.RoleCode
  );
GO
