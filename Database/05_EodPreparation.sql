/* EOD preparation: day header and report files uploaded to OneDrive. */

IF OBJECT_ID(N'dbo.EodPreparations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EodPreparations
    (
        EodId              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId            INT            NOT NULL,
        EodDate            DATE           NOT NULL,
        TotalSale          DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EodPreparations_TotalSale DEFAULT (0),
        NoSale             BIT            NOT NULL CONSTRAINT DF_EodPreparations_NoSale DEFAULT (0),
        GeneralComment     NVARCHAR(1000) NULL,
        DocumentsDeclared  BIT            NOT NULL CONSTRAINT DF_EodPreparations_Declared DEFAULT (0),
        IsFailure          BIT            NOT NULL CONSTRAINT DF_EodPreparations_Failure DEFAULT (0),
        CreatedBy          INT            NOT NULL,
        CreatedAt          DATETIME2(0)   NOT NULL CONSTRAINT DF_EodPreparations_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedBy          INT            NULL,
        UpdatedAt          DATETIME2(0)   NULL,
        CONSTRAINT UQ_EodPreparations_StoreDate UNIQUE (StoreId, EodDate),
        CONSTRAINT FK_EodPreparations_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_EodPreparations_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId)
    );
END
GO

IF OBJECT_ID(N'dbo.EodFiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EodFiles
    (
        EodFileId     INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId       INT            NOT NULL,
        EodDate       DATE           NOT NULL,
        ReportType    NVARCHAR(120)  NOT NULL,
        SaleLink      NVARCHAR(500)  NOT NULL,
        PhysicalName  NVARCHAR(260)  NOT NULL,
        Description   NVARCHAR(500)  NULL,
        WebUrl        NVARCHAR(1000) NULL,
        CreatedBy     INT            NOT NULL,
        CreatedAt     DATETIME2(0)   NOT NULL CONSTRAINT DF_EodFiles_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_EodFiles_SaleLink UNIQUE (SaleLink),
        CONSTRAINT FK_EodFiles_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_EodFiles_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users (UserId)
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_EodFiles_StoreDate' AND object_id = OBJECT_ID(N'dbo.EodFiles'))
    CREATE INDEX IX_EodFiles_StoreDate ON dbo.EodFiles (StoreId, EodDate, ReportType);
GO

CREATE OR ALTER PROCEDURE dbo.usp_Eod_Get
    @StoreId INT,
    @EodDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        EodId, StoreId, EodDate, TotalSale, NoSale, GeneralComment,
        DocumentsDeclared, IsFailure, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt
    FROM dbo.EodPreparations
    WHERE StoreId = @StoreId
      AND EodDate = @EodDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Eod_IsLocked
    @StoreId INT,
    @EodDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (
        SELECT 1
        FROM dbo.DailyReports
        WHERE StoreId = @StoreId
          AND ReportDate = @EodDate
          AND IsLocked = 1
    ) THEN 1 ELSE 0 END AS BIT) AS IsLocked;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_List
    @StoreId INT,
    @EodDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        EodFileId, StoreId, EodDate, ReportType, SaleLink, PhysicalName,
        Description, WebUrl, CreatedBy, CreatedAt
    FROM dbo.EodFiles
    WHERE StoreId = @StoreId
      AND EodDate = @EodDate
    ORDER BY EodFileId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_Count
    @StoreId    INT,
    @EodDate    DATE,
    @ReportType NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(1)
    FROM dbo.EodFiles
    WHERE StoreId = @StoreId
      AND EodDate = @EodDate
      AND ReportType = @ReportType;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_Insert
    @StoreId      INT,
    @EodDate      DATE,
    @ReportType   NVARCHAR(120),
    @SaleLink     NVARCHAR(500),
    @PhysicalName NVARCHAR(260),
    @Description  NVARCHAR(500),
    @WebUrl       NVARCHAR(1000),
    @CreatedBy    INT,
    @EodFileId    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.EodFiles
        (StoreId, EodDate, ReportType, SaleLink, PhysicalName, Description, WebUrl, CreatedBy)
    VALUES
        (@StoreId, @EodDate, @ReportType, @SaleLink, @PhysicalName, @Description, @WebUrl, @CreatedBy);

    SET @EodFileId = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_GetById
    @EodFileId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        EodFileId, StoreId, EodDate, ReportType, SaleLink, PhysicalName,
        Description, WebUrl, CreatedBy, CreatedAt
    FROM dbo.EodFiles
    WHERE EodFileId = @EodFileId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_GetByLink
    @SaleLink NVARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        EodFileId, StoreId, EodDate, ReportType, SaleLink, PhysicalName,
        Description, WebUrl, CreatedBy, CreatedAt
    FROM dbo.EodFiles
    WHERE SaleLink = @SaleLink;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EodFile_Delete
    @EodFileId INT,
    @StoreId   INT
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.EodFiles
    WHERE EodFileId = @EodFileId
      AND StoreId = @StoreId;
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

        SET @Success = 1;
        SET @Message = N'EOD saved.';
        RETURN;
    END

    INSERT INTO dbo.EodPreparations
        (StoreId, EodDate, TotalSale, NoSale, GeneralComment, DocumentsDeclared, IsFailure, CreatedBy)
    VALUES
        (@StoreId, @EodDate, @TotalSale, @NoSale, NULLIF(LTRIM(RTRIM(@GeneralComment)), N''), @DocumentsDeclared, @IsFailure, @UserId);

    SET @EodId = SCOPE_IDENTITY();
    SET @Success = 1;
    SET @Message = N'EOD saved.';
END
GO
