/* EOD report types used by the preparation attachment list. */

IF OBJECT_ID(N'dbo.EodReportTypes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EodReportTypes
    (
        EodReportTypeId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ReportName      NVARCHAR(120) NOT NULL,
        SortOrder       INT           NOT NULL,
        IsActive        BIT           NOT NULL CONSTRAINT DF_EodReportTypes_IsActive DEFAULT (1),
        CONSTRAINT UQ_EodReportTypes_ReportName UNIQUE (ReportName)
    );
END
GO

DECLARE @Types TABLE
(
    SortOrder  INT           NOT NULL,
    ReportName NVARCHAR(120) NOT NULL
);

INSERT INTO @Types (SortOrder, ReportName)
VALUES
    (10,  N'Daily Sales Report'),
    (20,  N'Manager Activity deletion report'),
    (30,  N'Manager Activity discount report'),
    (40,  N'Manager Activity Report'),
    (50,  N'Manager Activity overring Report'),
    (60,  N'Cashier Reconciliation report'),
    (70,  N'Sales Journal Report'),
    (80,  N'Sales Journal Report - Bar Tender'),
    (90,  N'Time report'),
    (100, N'TD Merchandise report'),
    (110, N'Skip the dishes sales report'),
    (120, N'Skip the dishes settlement report'),
    (130, N'Doordash sales report'),
    (140, N'Doordash settlement report'),
    (150, N'Uber sales Report'),
    (160, N'Uber settlement report'),
    (170, N'Purchase Invoice'),
    (180, N'Return Invoice'),
    (190, N'Credit Invoice');

INSERT INTO dbo.EodReportTypes (ReportName, SortOrder)
SELECT t.ReportName, t.SortOrder
FROM @Types t
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.EodReportTypes existing
    WHERE existing.ReportName = t.ReportName
);
GO

IF COL_LENGTH(N'dbo.EodReportTypes', N'ShowOnDailySales') IS NULL
    ALTER TABLE dbo.EodReportTypes ADD ShowOnDailySales BIT NOT NULL
        CONSTRAINT DF_EodReportTypes_ShowOnDailySales DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.EodReportTypes', N'ShowOnSettlement') IS NULL
    ALTER TABLE dbo.EodReportTypes ADD ShowOnSettlement BIT NOT NULL
        CONSTRAINT DF_EodReportTypes_ShowOnSettlement DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.EodReportTypes', N'ShowOnCashManagement') IS NULL
    ALTER TABLE dbo.EodReportTypes ADD ShowOnCashManagement BIT NOT NULL
        CONSTRAINT DF_EodReportTypes_ShowOnCashManagement DEFAULT (0);
GO

IF COL_LENGTH(N'dbo.EodReportTypes', N'ShowOnInvoice') IS NULL
    ALTER TABLE dbo.EodReportTypes ADD ShowOnInvoice BIT NOT NULL
        CONSTRAINT DF_EodReportTypes_ShowOnInvoice DEFAULT (0);
GO

;WITH numbered AS
(
    SELECT
        EodReportTypeId,
        ROW_NUMBER() OVER (ORDER BY SortOrder, ReportName) AS ReportNumber
    FROM dbo.EodReportTypes
    WHERE IsActive = 1
)
UPDATE target
SET ShowOnDailySales = CASE WHEN numbered.ReportNumber BETWEEN 1 AND 8 THEN 1 ELSE 0 END,
    ShowOnSettlement = CASE WHEN numbered.ReportNumber IN (1, 10) THEN 1 ELSE 0 END,
    ShowOnCashManagement = CASE WHEN numbered.ReportNumber = 1 THEN 1 ELSE 0 END,
    ShowOnInvoice = CASE WHEN target.ReportName = N'Daily Sales Report' THEN 1 ELSE 0 END
FROM dbo.EodReportTypes target
INNER JOIN numbered ON numbered.EodReportTypeId = target.EodReportTypeId;
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodReportType_List
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ROW_NUMBER() OVER (ORDER BY SortOrder, ReportName) AS ReportNumber,
        ReportName,
        ShowOnDailySales,
        ShowOnSettlement,
        ShowOnCashManagement,
        ShowOnInvoice
    FROM dbo.EodReportTypes
    WHERE IsActive = 1
    ORDER BY SortOrder, ReportName;
END
GO
