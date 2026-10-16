/* Daily sales entry, one row per store and date, matching the Excel sheet. */

IF OBJECT_ID(N'dbo.DailySales', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DailySales
    (
        DailySaleId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId     INT            NOT NULL,
        SaleDate    DATE           NOT NULL,
        Foc         DECIMAL(18,2)  NULL,
        Dra         DECIMAL(18,2)  NULL,
        Be          DECIMAL(18,2)  NULL,
        Wii         DECIMAL(18,2)  NULL,
        Liqu        DECIMAL(18,2)  NULL,
        Reta        DECIMAL(18,2)  NULL,
        NonFee      DECIMAL(18,2)  NULL,
        AprvProm    DECIMAL(18,2)  NULL,
        Delive      DECIMAL(18,2)  NULL,
        Unassign    DECIMAL(18,2)  NULL,
        G           DECIMAL(18,2)  NULL,
        L           DECIMAL(18,2)  NULL,
        P           DECIMAL(18,2)  NULL,
        UpdatedBy   INT            NOT NULL,
        UpdatedAt   DATETIME2(0)   NOT NULL CONSTRAINT DF_DailySales_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_DailySales_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_DailySales_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DailySales_StoreDate' AND object_id = OBJECT_ID(N'dbo.DailySales'))
    CREATE INDEX IX_DailySales_StoreDate ON dbo.DailySales (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailySales_Get
    @StoreId INT,
    @Year    INT,
    @Month   INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @From DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @To DATE = DATEADD(MONTH, 1, @From);

    SELECT
        SaleDate, Foc, Dra, Be, Wii, Liqu, Reta, NonFee, AprvProm, Delive, Unassign, G, L, P
    FROM dbo.DailySales
    WHERE StoreId = @StoreId
      AND SaleDate >= @From
      AND SaleDate < @To
    ORDER BY SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailySales_Save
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

        DELETE FROM dbo.DailySales
        WHERE StoreId = @StoreId
          AND SaleDate >= @From
          AND SaleDate < @To;

        INSERT INTO dbo.DailySales
        (
            StoreId, SaleDate, Foc, Dra, Be, Wii, Liqu, Reta, NonFee, AprvProm, Delive, Unassign, G, L, P, UpdatedBy
        )
        SELECT
            @StoreId,
            j.SaleDate,
            j.Foc, j.Dra, j.Be, j.Wii, j.Liqu, j.Reta, j.NonFee, j.AprvProm, j.Delive, j.Unassign, j.G, j.L, j.P,
            @UserId
        FROM OPENJSON(@Entries)
        WITH
        (
            SaleDate DATE          '$.saleDate',
            Foc      DECIMAL(18,2) '$.foc',
            Dra      DECIMAL(18,2) '$.dra',
            Be       DECIMAL(18,2) '$.be',
            Wii      DECIMAL(18,2) '$.wii',
            Liqu     DECIMAL(18,2) '$.liqu',
            Reta     DECIMAL(18,2) '$.reta',
            NonFee   DECIMAL(18,2) '$.nonFee',
            AprvProm DECIMAL(18,2) '$.aprvProm',
            Delive   DECIMAL(18,2) '$.delive',
            Unassign DECIMAL(18,2) '$.unassign',
            G        DECIMAL(18,2) '$.g',
            L        DECIMAL(18,2) '$.l',
            P        DECIMAL(18,2) '$.p'
        ) j
        WHERE j.SaleDate >= @From
          AND j.SaleDate < @To;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Daily sales saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'reports-sales')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'reports-sales', N'Daily sales', N'bi-table', N'DailySales', N'Index', 15);
GO

UPDATE child
SET ParentMenuId = parent.MenuId
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'reports'
WHERE child.MenuKey = N'reports-sales'
  AND ISNULL(child.ParentMenuId, 0) <> parent.MenuId;
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'reports-sales'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.MenuRoles mr WHERE mr.MenuId = m.MenuId AND mr.RoleCode = r.RoleCode
  );
GO
