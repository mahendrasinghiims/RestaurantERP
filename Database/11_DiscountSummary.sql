/* EOD discount summary, one row per store and entry date. */

IF OBJECT_ID(N'dbo.DiscountSummaries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DiscountSummaries
    (
        DiscountSummaryId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId           INT            NOT NULL,
        SaleDate          DATE           NOT NULL,
        Staff25           DECIMAL(18,2)  NULL,
        Staff50           DECIMAL(18,2)  NULL,
        Staff100          DECIMAL(18,2)  NULL,
        Vip10             DECIMAL(18,2)  NULL,
        ServicePei        DECIMAL(18,2)  NULL,
        ManagerMeal       DECIMAL(18,2)  NULL,
        HouseCoupon       DECIMAL(18,2)  NULL,
        RegionalCoupon    DECIMAL(18,2)  NULL,
        FohWasteFood      DECIMAL(18,2)  NULL,
        OpenDiscount      DECIMAL(18,2)  NULL,
        RpiPizzaOnMe      DECIMAL(18,2)  NULL,
        Comp100           DECIMAL(18,2)  NULL,
        Liquor            DECIMAL(18,2)  NULL,
        WasteLiquor100    DECIMAL(18,2)  NULL,
        HohWasteFood      DECIMAL(18,2)  NULL,
        Remarks           NVARCHAR(500)  NULL,
        UpdatedBy         INT            NOT NULL,
        UpdatedAt         DATETIME2(0)   NOT NULL CONSTRAINT DF_DiscountSummaries_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_DiscountSummaries_StoreDate UNIQUE (StoreId, SaleDate),
        CONSTRAINT FK_DiscountSummaries_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DiscountSummaries_StoreDate' AND object_id = OBJECT_ID(N'dbo.DiscountSummaries'))
    CREATE INDEX IX_DiscountSummaries_StoreDate ON dbo.DiscountSummaries (StoreId, SaleDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_DiscountSummary_Get
    @StoreId  INT,
    @SaleDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        SaleDate, Staff25, Staff50, Staff100, Vip10, ServicePei, ManagerMeal, HouseCoupon, RegionalCoupon,
        FohWasteFood, OpenDiscount, RpiPizzaOnMe, Comp100, Liquor, WasteLiquor100, HohWasteFood, Remarks
    FROM dbo.DiscountSummaries
    WHERE StoreId = @StoreId
      AND SaleDate = @SaleDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DiscountSummary_SaveDay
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

        DELETE FROM dbo.DiscountSummaries
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.DiscountSummaries
        (
            StoreId, SaleDate, Staff25, Staff50, Staff100, Vip10, ServicePei, ManagerMeal, HouseCoupon, RegionalCoupon,
            FohWasteFood, OpenDiscount, RpiPizzaOnMe, Comp100, Liquor, WasteLiquor100, HohWasteFood, Remarks, UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.Staff25, j.Staff50, j.Staff100, j.Vip10, j.ServicePei, j.ManagerMeal, j.HouseCoupon, j.RegionalCoupon,
            j.FohWasteFood, j.OpenDiscount, j.RpiPizzaOnMe, j.Comp100, j.Liquor, j.WasteLiquor100, j.HohWasteFood,
            NULLIF(LTRIM(RTRIM(j.Remarks)), N''),
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            Staff25        DECIMAL(18,2) '$.staff25',
            Staff50        DECIMAL(18,2) '$.staff50',
            Staff100       DECIMAL(18,2) '$.staff100',
            Vip10          DECIMAL(18,2) '$.vip10',
            ServicePei     DECIMAL(18,2) '$.servicePei',
            ManagerMeal    DECIMAL(18,2) '$.managerMeal',
            HouseCoupon    DECIMAL(18,2) '$.houseCoupon',
            RegionalCoupon DECIMAL(18,2) '$.regionalCoupon',
            FohWasteFood   DECIMAL(18,2) '$.fohWasteFood',
            OpenDiscount   DECIMAL(18,2) '$.openDiscount',
            RpiPizzaOnMe   DECIMAL(18,2) '$.rpiPizzaOnMe',
            Comp100        DECIMAL(18,2) '$.comp100',
            Liquor         DECIMAL(18,2) '$.liquor',
            WasteLiquor100 DECIMAL(18,2) '$.wasteLiquor100',
            HohWasteFood   DECIMAL(18,2) '$.hohWasteFood',
            Remarks        NVARCHAR(500) '$.remarks'
        ) j
        WHERE COALESCE(
            j.Staff25, j.Staff50, j.Staff100, j.Vip10, j.ServicePei, j.ManagerMeal, j.HouseCoupon, j.RegionalCoupon,
            j.FohWasteFood, j.OpenDiscount, j.RpiPizzaOnMe, j.Comp100, j.Liquor, j.WasteLiquor100, j.HohWasteFood
        ) IS NOT NULL
           OR NULLIF(LTRIM(RTRIM(j.Remarks)), N'') IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Discount summary saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO
