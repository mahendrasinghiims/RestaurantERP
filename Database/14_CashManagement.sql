/* Cash management, one row per store and entry date. */

IF OBJECT_ID(N'dbo.CashManagement', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CashManagement
    (
        CashManagementId   INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId            INT            NOT NULL,
        SaleDate           DATE           NOT NULL,
        CashSales          DECIMAL(18,2)  NULL,
        TipsPool4          DECIMAL(18,2)  NULL,
        TipsPool2Kitchen   DECIMAL(18,2)  NULL,
        TipsPool25Host     DECIMAL(18,2)  NULL,
        SkipTipDiscount    DECIMAL(18,2)  NULL,
        UberTipDiscount    DECIMAL(18,2)  NULL,
        StoreSupplies      DECIMAL(18,2)  NULL,
        RefundBillIssues   DECIMAL(18,2)  NULL,
        SalaryToEmployee   DECIMAL(18,2)  NULL,
        CashPaymentToMgt   DECIMAL(18,2)  NULL,
        TipsPaidToEmployee DECIMAL(18,2)  NULL,
        OtherCashExpenses  DECIMAL(18,2)  NULL,
        CashAddedByMgt     DECIMAL(18,2)  NULL,
        Uss                DECIMAL(18,2)  NULL,
        UpdatedBy          INT            NOT NULL,
        UpdatedAt          DATETIME2(0)   NOT NULL CONSTRAINT DF_CashManagement_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_CashManagement_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_CashManagement_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CashManagement_StoreDate' AND object_id = OBJECT_ID(N'dbo.CashManagement'))
    CREATE INDEX IX_CashManagement_StoreDate ON dbo.CashManagement (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashManagement_Get
    @StoreId  INT,
    @SaleDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        @SaleDate AS SaleDate,
        d.CashSales,
        d.TipsPool4,
        d.TipsPool2Kitchen,
        d.TipsPool25Host,
        d.SkipTipDiscount,
        d.UberTipDiscount,
        d.StoreSupplies,
        d.RefundBillIssues,
        d.SalaryToEmployee,
        d.CashPaymentToMgt,
        d.TipsPaidToEmployee,
        d.OtherCashExpenses,
        d.CashAddedByMgt,
        d.Uss,
        ISNULL(prior.PriorFinal, 0) AS PriorFinal
    FROM (SELECT 1 AS Anchor) anchor
    LEFT JOIN dbo.CashManagement d
        ON d.StoreId = @StoreId
       AND d.SaleDate = @SaleDate
    CROSS APPLY
    (
        SELECT SUM(
            ISNULL(p.TipsPool4, 0) + ISNULL(p.TipsPool2Kitchen, 0) + ISNULL(p.TipsPool25Host, 0)
            + ISNULL(p.SkipTipDiscount, 0) + ISNULL(p.UberTipDiscount, 0)
            - ISNULL(p.StoreSupplies, 0) - ISNULL(p.RefundBillIssues, 0) - ISNULL(p.SalaryToEmployee, 0)
            - ISNULL(p.CashPaymentToMgt, 0) - ISNULL(p.TipsPaidToEmployee, 0) - ISNULL(p.OtherCashExpenses, 0)
            + ISNULL(p.CashAddedByMgt, 0)
        ) AS PriorFinal
        FROM dbo.CashManagement p
        WHERE p.StoreId = @StoreId
          AND p.SaleDate < @SaleDate
    ) prior;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashManagement_ListRecent
    @StoreId  INT,
    @FromDate DATE,
    @ToDate   DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        d.SaleDate,
        d.CashSales,
        d.TipsPool4,
        d.TipsPool2Kitchen,
        d.TipsPool25Host,
        d.SkipTipDiscount,
        d.UberTipDiscount,
        d.StoreSupplies,
        d.RefundBillIssues,
        d.SalaryToEmployee,
        d.CashPaymentToMgt,
        d.TipsPaidToEmployee,
        d.OtherCashExpenses,
        d.CashAddedByMgt,
        d.Uss,
        ISNULL((
            SELECT SUM(
                ISNULL(p.TipsPool4, 0) + ISNULL(p.TipsPool2Kitchen, 0) + ISNULL(p.TipsPool25Host, 0)
                + ISNULL(p.SkipTipDiscount, 0) + ISNULL(p.UberTipDiscount, 0)
                - ISNULL(p.StoreSupplies, 0) - ISNULL(p.RefundBillIssues, 0) - ISNULL(p.SalaryToEmployee, 0)
                - ISNULL(p.CashPaymentToMgt, 0) - ISNULL(p.TipsPaidToEmployee, 0) - ISNULL(p.OtherCashExpenses, 0)
                + ISNULL(p.CashAddedByMgt, 0)
            )
            FROM dbo.CashManagement p
            WHERE p.StoreId = d.StoreId
              AND p.SaleDate < d.SaleDate
        ), 0) AS PriorFinal
    FROM dbo.CashManagement d
    WHERE d.StoreId = @StoreId
      AND d.SaleDate >= @FromDate
      AND d.SaleDate <= @ToDate
    ORDER BY d.SaleDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashManagement_SaveDay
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

        DELETE FROM dbo.CashManagement
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.CashManagement
        (
            StoreId, SaleDate, CashSales, TipsPool4, TipsPool2Kitchen, TipsPool25Host,
            SkipTipDiscount, UberTipDiscount, StoreSupplies, RefundBillIssues, SalaryToEmployee,
            CashPaymentToMgt, TipsPaidToEmployee, OtherCashExpenses, CashAddedByMgt, Uss, UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.CashSales, j.TipsPool4, j.TipsPool2Kitchen, j.TipsPool25Host,
            j.SkipTipDiscount, j.UberTipDiscount, j.StoreSupplies, j.RefundBillIssues, j.SalaryToEmployee,
            j.CashPaymentToMgt, j.TipsPaidToEmployee, j.OtherCashExpenses, j.CashAddedByMgt, j.Uss,
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            CashSales          DECIMAL(18,2) '$.cashSales',
            TipsPool4          DECIMAL(18,2) '$.tipsPool4',
            TipsPool2Kitchen   DECIMAL(18,2) '$.tipsPool2Kitchen',
            TipsPool25Host     DECIMAL(18,2) '$.tipsPool25Host',
            SkipTipDiscount    DECIMAL(18,2) '$.skipTipDiscount',
            UberTipDiscount    DECIMAL(18,2) '$.uberTipDiscount',
            StoreSupplies      DECIMAL(18,2) '$.storeSupplies',
            RefundBillIssues   DECIMAL(18,2) '$.refundBillIssues',
            SalaryToEmployee   DECIMAL(18,2) '$.salaryToEmployee',
            CashPaymentToMgt   DECIMAL(18,2) '$.cashPaymentToMgt',
            TipsPaidToEmployee DECIMAL(18,2) '$.tipsPaidToEmployee',
            OtherCashExpenses  DECIMAL(18,2) '$.otherCashExpenses',
            CashAddedByMgt     DECIMAL(18,2) '$.cashAddedByMgt',
            Uss                DECIMAL(18,2) '$.uss'
        ) j
        WHERE COALESCE(
            j.CashSales, j.TipsPool4, j.TipsPool2Kitchen, j.TipsPool25Host,
            j.SkipTipDiscount, j.UberTipDiscount, j.StoreSupplies, j.RefundBillIssues, j.SalaryToEmployee,
            j.CashPaymentToMgt, j.TipsPaidToEmployee, j.OtherCashExpenses, j.CashAddedByMgt, j.Uss
        ) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Cash management saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-cash-management')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-cash-management', N'Cash management', N'bi-wallet2', N'CashManagement', N'Index', 16);
GO

UPDATE child
SET ParentMenuId = parent.MenuId,
    SortOrder = 16
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
WHERE child.MenuKey = N'eod-cash-management'
  AND (ISNULL(child.ParentMenuId, 0) <> parent.MenuId OR child.SortOrder <> 16);
GO

DELETE mr
FROM dbo.MenuRoles mr
INNER JOIN dbo.Menus m ON m.MenuId = mr.MenuId
WHERE m.MenuKey = N'eod-cash-management'
  AND mr.RoleCode = N'DEO';
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'eod-cash-management'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MenuRoles mr
      WHERE mr.MenuId = m.MenuId
        AND mr.RoleCode = r.RoleCode
  );
GO
