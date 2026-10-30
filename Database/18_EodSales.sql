/* Sales by type for EOD preparation. Total sale is the sum of these lines. */

IF OBJECT_ID(N'dbo.EodSaleLines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EodSaleLines
    (
        EodSaleLineId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId       INT            NOT NULL,
        EodDate       DATE           NOT NULL,
        SaleType      NVARCHAR(40)   NOT NULL,
        SortOrder     INT            NOT NULL,
        NetSale       DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EodSaleLines_NetSale DEFAULT (0),
        Gst           DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EodSaleLines_Gst DEFAULT (0),
        Pst           DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EodSaleLines_Pst DEFAULT (0),
        CONSTRAINT UQ_EodSaleLines_StoreDateType UNIQUE (StoreId, EodDate, SaleType),
        CONSTRAINT FK_EodSaleLines_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT CK_EodSaleLines_Amounts CHECK (
            NetSale >= 0 AND NetSale <= 99999999.99
            AND Gst >= 0 AND Gst <= 99999999.99
            AND Pst >= 0 AND Pst <= 99999999.99)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EodSaleLines_StoreDate' AND object_id = OBJECT_ID(N'dbo.EodSaleLines'))
    CREATE INDEX IX_EodSaleLines_StoreDate ON dbo.EodSaleLines (StoreId, EodDate);
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodSale_List
    @StoreId INT,
    @EodDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT SaleType, SortOrder, NetSale, Gst, Pst
    FROM dbo.EodSaleLines
    WHERE StoreId = @StoreId
      AND EodDate = @EodDate
    ORDER BY SortOrder, SaleType;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Eod_Save
    @StoreId           INT,
    @EodDate           DATE,
    @TotalSale         DECIMAL(18,2),
    @NoSale            BIT,
    @GeneralComment    NVARCHAR(1000),
    @DocumentsDeclared BIT,
    @IsFailure         BIT,
    @UserId            INT,
    @Sales             NVARCHAR(MAX) = NULL,
    @EodId             INT OUTPUT,
    @Success           BIT OUTPUT,
    @Message           NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @EodId = 0;
    SET @Message = N'';

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreId = @StoreId)
    BEGIN
        SET @Message = N'Store was not found.';
        RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        IF EXISTS (
            SELECT 1
            FROM dbo.EodPreparations
            WHERE StoreId = @StoreId AND EodDate = @EodDate
        )
        BEGIN
            UPDATE dbo.EodPreparations
            SET TotalSale = @TotalSale,
                NoSale = @NoSale,
                GeneralComment = NULLIF(LTRIM(RTRIM(@GeneralComment)), N''),
                DocumentsDeclared = @DocumentsDeclared,
                IsFailure = @IsFailure,
                UpdatedBy = @UserId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE StoreId = @StoreId
              AND EodDate = @EodDate;

            SELECT @EodId = EodId
            FROM dbo.EodPreparations
            WHERE StoreId = @StoreId AND EodDate = @EodDate;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.EodPreparations
                (StoreId, EodDate, TotalSale, NoSale, GeneralComment, DocumentsDeclared, IsFailure, CreatedBy)
            VALUES
                (@StoreId, @EodDate, @TotalSale, @NoSale, NULLIF(LTRIM(RTRIM(@GeneralComment)), N''), @DocumentsDeclared, @IsFailure, @UserId);

            SET @EodId = SCOPE_IDENTITY();
        END

        IF @Sales IS NOT NULL
        BEGIN
            DELETE FROM dbo.EodSaleLines
            WHERE StoreId = @StoreId AND EodDate = @EodDate;

            INSERT INTO dbo.EodSaleLines (StoreId, EodDate, SaleType, SortOrder, NetSale, Gst, Pst)
            SELECT @StoreId, @EodDate, j.SaleType, j.SortOrder, j.NetSale, j.Gst, j.Pst
            FROM OPENJSON(@Sales)
            WITH
            (
                SaleType  NVARCHAR(40)  '$.SaleType',
                SortOrder INT           '$.SortOrder',
                NetSale   DECIMAL(18,2) '$.NetSale',
                Gst       DECIMAL(18,2) '$.Gst',
                Pst       DECIMAL(18,2) '$.Pst'
            ) j
            WHERE j.SaleType IN (N'Restaurant', N'Skip', N'Doordash', N'Uber');

            SELECT @TotalSale = ISNULL(SUM(NetSale + Gst + Pst), 0)
            FROM dbo.EodSaleLines
            WHERE StoreId = @StoreId AND EodDate = @EodDate;

            UPDATE dbo.EodPreparations
            SET TotalSale = @TotalSale
            WHERE EodId = @EodId;
        END

        COMMIT TRAN;
        SET @Success = 1;
        SET @Message = N'EOD saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRAN;

        SET @Success = 0;
        SET @EodId = 0;
        SET @Message = N'Sales could not be saved.';
    END CATCH
END
GO
