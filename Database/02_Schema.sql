/* Restaurant ERP - tables, indexes, and stored procedures */

IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        LogId        BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId       INT            NULL,
        Username     NVARCHAR(50)   NOT NULL,
        RoleCode     NVARCHAR(20)   NULL,
        ActionName   NVARCHAR(50)   NOT NULL,
        EntityName   NVARCHAR(50)   NULL,
        EntityId     INT            NULL,
        StoreId      INT            NULL,
        Details      NVARCHAR(MAX)  NULL,
        IpAddress    NVARCHAR(50)   NULL,
        CreatedAt    DATETIME2(0)   NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
END
GO

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        RoleId      INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        RoleCode    NVARCHAR(20)  NOT NULL,
        RoleName    NVARCHAR(80)  NOT NULL,
        Description NVARCHAR(250) NULL,
        CONSTRAINT UQ_Roles_RoleCode UNIQUE (RoleCode)
    );
END
GO

IF OBJECT_ID(N'dbo.Stores', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Stores
    (
        StoreId    INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreCode  NVARCHAR(20)  NOT NULL,
        StoreName  NVARCHAR(120) NOT NULL,
        Address    NVARCHAR(250) NULL,
        City       NVARCHAR(80)  NULL,
        IsActive   BIT           NOT NULL CONSTRAINT DF_Stores_IsActive DEFAULT (1),
        CreatedAt  DATETIME2(0)  NOT NULL CONSTRAINT DF_Stores_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Stores_StoreCode UNIQUE (StoreCode)
    );
END
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        UserId        INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        Username      NVARCHAR(50)  NOT NULL,
        PasswordHash  NVARCHAR(256) NOT NULL,
        FullName      NVARCHAR(120) NOT NULL,
        Email         NVARCHAR(120) NULL,
        Mobile        NVARCHAR(20)  NULL,
        RoleId        INT           NOT NULL,
        StoreId       INT           NULL,
        IsActive      BIT           NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
        LastLoginAt   DATETIME2(0)  NULL,
        CreatedBy     INT           NULL,
        CreatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt     DATETIME2(0)  NULL,
        CONSTRAINT UQ_Users_Username UNIQUE (Username),
        CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles (RoleId),
        CONSTRAINT FK_Users_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId)
    );
END
GO

IF OBJECT_ID(N'dbo.DailyReports', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DailyReports
    (
        ReportId              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId               INT           NOT NULL,
        ReportDate            DATE          NOT NULL,
        Status                NVARCHAR(20)  NOT NULL CONSTRAINT DF_DailyReports_Status DEFAULT (N'Draft'),
        OpeningCash           DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_OpeningCash DEFAULT (0),
        GuestCount            INT           NOT NULL CONSTRAINT DF_DailyReports_GuestCount DEFAULT (0),
        DineInSales           DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_DineIn DEFAULT (0),
        TakeawaySales         DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Takeaway DEFAULT (0),
        DeliverySales         DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Delivery DEFAULT (0),
        OtherSales            DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_OtherSales DEFAULT (0),
        CashCollected         DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Cash DEFAULT (0),
        CardCollected         DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Card DEFAULT (0),
        UpiCollected          DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Upi DEFAULT (0),
        OtherCollected        DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_OtherPay DEFAULT (0),
        DiscountAmount        DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Discount DEFAULT (0),
        ComplimentaryAmount   DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Comp DEFAULT (0),
        PettyExpenses         DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Expenses DEFAULT (0),
        ClosingCash           DECIMAL(18,2) NOT NULL CONSTRAINT DF_DailyReports_Closing DEFAULT (0),
        Remarks               NVARCHAR(500) NULL,
        DeoRemarks            NVARCHAR(500) NULL,
        AuditorRemarks        NVARCHAR(500) NULL,
        EnteredBy             INT           NOT NULL,
        EnteredAt             DATETIME2(0)  NOT NULL CONSTRAINT DF_DailyReports_EnteredAt DEFAULT (SYSUTCDATETIME()),
        VerifiedBy            INT           NULL,
        VerifiedAt            DATETIME2(0)  NULL,
        AuditedBy             INT           NULL,
        AuditedAt             DATETIME2(0)  NULL,
        ConsolidatedBy        INT           NULL,
        ConsolidatedAt        DATETIME2(0)  NULL,
        IsLocked              BIT           NOT NULL CONSTRAINT DF_DailyReports_IsLocked DEFAULT (0),
        UpdatedBy             INT           NULL,
        UpdatedAt             DATETIME2(0)  NULL,
        CONSTRAINT UQ_DailyReports_StoreDate UNIQUE (StoreId, ReportDate),
        CONSTRAINT FK_DailyReports_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_DailyReports_EnteredBy FOREIGN KEY (EnteredBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_DailyReports_Status CHECK (Status IN (N'Draft', N'Submitted', N'Verified', N'Audited', N'Consolidated'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_CreatedAt' AND object_id = OBJECT_ID(N'dbo.AuditLogs'))
    CREATE INDEX IX_AuditLogs_CreatedAt ON dbo.AuditLogs (CreatedAt DESC);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DailyReports_Status' AND object_id = OBJECT_ID(N'dbo.DailyReports'))
    CREATE INDEX IX_DailyReports_Status ON dbo.DailyReports (Status, ReportDate DESC);
GO

CREATE OR ALTER VIEW dbo.vw_DailyReportDetails
AS
    SELECT
        r.ReportId, r.StoreId, s.StoreCode, s.StoreName, r.ReportDate, r.Status,
        r.OpeningCash, r.GuestCount,
        r.DineInSales, r.TakeawaySales, r.DeliverySales, r.OtherSales,
        (r.DineInSales + r.TakeawaySales + r.DeliverySales + r.OtherSales) AS TotalSales,
        r.CashCollected, r.CardCollected, r.UpiCollected, r.OtherCollected,
        (r.CashCollected + r.CardCollected + r.UpiCollected + r.OtherCollected) AS TotalCollected,
        r.DiscountAmount, r.ComplimentaryAmount, r.PettyExpenses, r.ClosingCash,
        (r.OpeningCash + r.CashCollected - r.PettyExpenses) AS ExpectedClosingCash,
        r.Remarks, r.DeoRemarks, r.AuditorRemarks,
        r.EnteredBy, e.FullName AS EnteredByName, r.EnteredAt,
        r.VerifiedBy, v.FullName AS VerifiedByName, r.VerifiedAt,
        r.AuditedBy, a.FullName AS AuditedByName, r.AuditedAt,
        r.ConsolidatedBy, c.FullName AS ConsolidatedByName, r.ConsolidatedAt,
        r.IsLocked, r.UpdatedBy, r.UpdatedAt
    FROM dbo.DailyReports r
    INNER JOIN dbo.Stores s ON s.StoreId = r.StoreId
    INNER JOIN dbo.Users e ON e.UserId = r.EnteredBy
    LEFT JOIN dbo.Users v ON v.UserId = r.VerifiedBy
    LEFT JOIN dbo.Users a ON a.UserId = r.AuditedBy
    LEFT JOIN dbo.Users c ON c.UserId = r.ConsolidatedBy;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Role_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT RoleId, RoleCode, RoleName, Description
    FROM dbo.Roles
    ORDER BY RoleId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Store_GetAll
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SELECT StoreId, StoreCode, StoreName, Address, City, IsActive, CreatedAt
    FROM dbo.Stores
    WHERE @ActiveOnly = 0 OR IsActive = 1
    ORDER BY StoreName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Store_GetById
    @StoreId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT StoreId, StoreCode, StoreName, Address, City, IsActive, CreatedAt
    FROM dbo.Stores
    WHERE StoreId = @StoreId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Store_Save
    @StoreId    INT,
    @StoreCode  NVARCHAR(20),
    @StoreName  NVARCHAR(120),
    @Address    NVARCHAR(250),
    @City       NVARCHAR(80),
    @IsActive   BIT,
    @NewStoreId INT OUTPUT,
    @Success    BIT OUTPUT,
    @Message    NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewStoreId = @StoreId;

    IF EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreCode = @StoreCode AND StoreId <> ISNULL(@StoreId, 0))
    BEGIN
        SET @Message = N'Store code already exists.';
        RETURN;
    END

    IF @StoreId IS NULL OR @StoreId = 0
    BEGIN
        INSERT INTO dbo.Stores (StoreCode, StoreName, Address, City, IsActive)
        VALUES (@StoreCode, @StoreName, @Address, @City, @IsActive);
        SET @NewStoreId = SCOPE_IDENTITY();
        SET @Message = N'Store created.';
    END
    ELSE
    BEGIN
        UPDATE dbo.Stores
        SET StoreCode = @StoreCode,
            StoreName = @StoreName,
            Address = @Address,
            City = @City,
            IsActive = @IsActive
        WHERE StoreId = @StoreId;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Message = N'Store not found.';
            RETURN;
        END
        SET @Message = N'Store updated.';
    END

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetByUsername
    @Username NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        u.UserId, u.Username, u.PasswordHash, u.FullName, u.Email, u.Mobile,
        u.RoleId, r.RoleCode, r.RoleName, u.StoreId, s.StoreName, u.IsActive, u.LastLoginAt
    FROM dbo.Users u
    INNER JOIN dbo.Roles r ON r.RoleId = u.RoleId
    LEFT JOIN dbo.Stores s ON s.StoreId = u.StoreId
    WHERE u.Username = @Username;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        u.UserId, u.Username, u.PasswordHash, u.FullName, u.Email, u.Mobile,
        u.RoleId, r.RoleCode, r.RoleName, u.StoreId, s.StoreName, u.IsActive, u.LastLoginAt, u.CreatedAt
    FROM dbo.Users u
    INNER JOIN dbo.Roles r ON r.RoleId = u.RoleId
    LEFT JOIN dbo.Stores s ON s.StoreId = u.StoreId
    WHERE u.UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        u.UserId, u.Username, u.FullName, u.Email, u.Mobile,
        u.RoleId, r.RoleCode, r.RoleName, u.StoreId, s.StoreName, u.IsActive, u.LastLoginAt, u.CreatedAt,
        p.EmployeeCode
    FROM dbo.Users u
    INNER JOIN dbo.Roles r ON r.RoleId = u.RoleId
    LEFT JOIN dbo.Stores s ON s.StoreId = u.StoreId
    LEFT JOIN dbo.EmployeeProfiles p ON p.UserId = u.UserId
    ORDER BY u.FullName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_UpdateLastLogin
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET LastLoginAt = SYSUTCDATETIME() WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_Save
    @UserId       INT,
    @Username     NVARCHAR(50),
    @PasswordHash NVARCHAR(256),
    @FullName     NVARCHAR(120),
    @Email        NVARCHAR(120),
    @Mobile       NVARCHAR(20),
    @RoleId       INT,
    @StoreId      INT,
    @IsActive     BIT,
    @CreatedBy    INT,
    @NewUserId    INT OUTPUT,
    @Success      BIT OUTPUT,
    @Message      NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewUserId = @UserId;

    IF EXISTS (SELECT 1 FROM dbo.Users WHERE Username = @Username AND UserId <> ISNULL(@UserId, 0))
    BEGIN
        SET @Message = N'Username already exists.';
        RETURN;
    END

    DECLARE @RoleCode NVARCHAR(20);
    SELECT @RoleCode = RoleCode FROM dbo.Roles WHERE RoleId = @RoleId;
    IF @RoleCode IS NULL
    BEGIN
        SET @Message = N'Invalid role.';
        RETURN;
    END

    IF @RoleCode IN (N'SSVR', N'DEO') AND @StoreId IS NULL
    BEGIN
        SET @Message = N'Store Supervisor and DEO must be assigned to a store.';
        RETURN;
    END

    IF @UserId IS NULL OR @UserId = 0
    BEGIN
        IF @PasswordHash IS NULL OR LEN(@PasswordHash) = 0
        BEGIN
            SET @Message = N'Password is required for a new user.';
            RETURN;
        END

        INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, Mobile, RoleId, StoreId, IsActive, CreatedBy)
        VALUES (@Username, @PasswordHash, @FullName, @Email, @Mobile, @RoleId, @StoreId, @IsActive, @CreatedBy);

        SET @NewUserId = SCOPE_IDENTITY();
        SET @Message = N'User created.';
    END
    ELSE
    BEGIN
        UPDATE dbo.Users
        SET Username = @Username,
            PasswordHash = CASE WHEN @PasswordHash IS NULL OR LEN(@PasswordHash) = 0 THEN PasswordHash ELSE @PasswordHash END,
            FullName = @FullName,
            Email = @Email,
            Mobile = @Mobile,
            RoleId = @RoleId,
            StoreId = @StoreId,
            IsActive = @IsActive,
            UpdatedAt = SYSUTCDATETIME()
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Message = N'User not found.';
            RETURN;
        END
        SET @Message = N'User updated.';
    END

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_Insert
    @UserId     INT,
    @Username   NVARCHAR(50),
    @RoleCode   NVARCHAR(20),
    @ActionName NVARCHAR(50),
    @EntityName NVARCHAR(50),
    @EntityId   INT,
    @StoreId    INT,
    @Details    NVARCHAR(MAX),
    @IpAddress  NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AuditLogs (UserId, Username, RoleCode, ActionName, EntityName, EntityId, StoreId, Details, IpAddress)
    VALUES (@UserId, @Username, @RoleCode, @ActionName, @EntityName, @EntityId, @StoreId, @Details, @IpAddress);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AuditLog_List
    @FromDate DATETIME2(0) = NULL,
    @ToDate   DATETIME2(0) = NULL,
    @Username NVARCHAR(50) = NULL,
    @ActionName NVARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (500)
        LogId, UserId, Username, RoleCode, ActionName, EntityName, EntityId, StoreId, Details, IpAddress, CreatedAt
    FROM dbo.AuditLogs
    WHERE (@FromDate IS NULL OR CreatedAt >= @FromDate)
      AND (@ToDate IS NULL OR CreatedAt < DATEADD(DAY, 1, CAST(@ToDate AS DATE)))
      AND (@Username IS NULL OR Username LIKE N'%' + @Username + N'%')
      AND (@ActionName IS NULL OR ActionName = @ActionName)
    ORDER BY CreatedAt DESC, LogId DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailyReport_GetById
    @ReportId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_DailyReportDetails WHERE ReportId = @ReportId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailyReport_GetByStoreDate
    @StoreId     INT,
    @ReportDate  DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM dbo.vw_DailyReportDetails WHERE StoreId = @StoreId AND ReportDate = @ReportDate;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailyReport_List
    @StoreId      INT = NULL,
    @FromDate     DATE = NULL,
    @ToDate       DATE = NULL,
    @Status       NVARCHAR(20) = NULL,
    @RoleCode     NVARCHAR(20),
    @UserStoreId  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @RoleCode IN (N'SSVR', N'DEO')
        SET @StoreId = @UserStoreId;

    SELECT *
    FROM dbo.vw_DailyReportDetails
    WHERE (@StoreId IS NULL OR StoreId = @StoreId)
      AND (@FromDate IS NULL OR ReportDate >= @FromDate)
      AND (@ToDate IS NULL OR ReportDate <= @ToDate)
      AND (@Status IS NULL OR Status = @Status)
    ORDER BY ReportDate DESC, StoreName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailyReport_Save
    @ReportId             INT,
    @StoreId              INT,
    @ReportDate           DATE,
    @OpeningCash          DECIMAL(18,2),
    @GuestCount           INT,
    @DineInSales          DECIMAL(18,2),
    @TakeawaySales        DECIMAL(18,2),
    @DeliverySales        DECIMAL(18,2),
    @OtherSales           DECIMAL(18,2),
    @CashCollected        DECIMAL(18,2),
    @CardCollected        DECIMAL(18,2),
    @UpiCollected         DECIMAL(18,2),
    @OtherCollected       DECIMAL(18,2),
    @DiscountAmount       DECIMAL(18,2),
    @ComplimentaryAmount  DECIMAL(18,2),
    @PettyExpenses        DECIMAL(18,2),
    @ClosingCash          DECIMAL(18,2),
    @Remarks              NVARCHAR(500),
    @DeoRemarks           NVARCHAR(500),
    @UserId               INT,
    @RoleCode             NVARCHAR(20),
    @UserStoreId          INT,
    @NewReportId          INT OUTPUT,
    @Success              BIT OUTPUT,
    @Message              NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewReportId = @ReportId;

    IF @RoleCode IN (N'SSVR', N'DEO')
    BEGIN
        IF @UserStoreId IS NULL OR @StoreId <> @UserStoreId
        BEGIN
            SET @Message = N'You can only enter data for your assigned store.';
            RETURN;
        END
    END

    IF @RoleCode = N'AUDITOR'
    BEGIN
        SET @Message = N'Auditor cannot create or edit daily figures. Use the audit action.';
        RETURN;
    END

    DECLARE @ExistingId INT, @ExistingStatus NVARCHAR(20), @ExistingLocked BIT;
    SELECT @ExistingId = ReportId, @ExistingStatus = Status, @ExistingLocked = IsLocked
    FROM dbo.DailyReports
    WHERE StoreId = @StoreId AND ReportDate = @ReportDate;

    IF @ReportId IS NOT NULL AND @ReportId > 0 AND @ExistingId IS NOT NULL AND @ExistingId <> @ReportId
    BEGIN
        SET @Message = N'A report already exists for this store and date.';
        RETURN;
    END

    IF @ExistingId IS NOT NULL
        SET @ReportId = @ExistingId;

    IF @ExistingLocked = 1 AND @RoleCode <> N'SUPERADMIN'
    BEGIN
        SET @Message = N'This report is consolidated and locked. Only Super Admin can change historical data.';
        RETURN;
    END

    IF @ExistingId IS NOT NULL AND @RoleCode IN (N'SSVR', N'DEO')
    BEGIN
        IF @ExistingStatus NOT IN (N'Draft', N'Submitted', N'Verified')
        BEGIN
            SET @Message = N'You cannot modify a report after it has been audited or consolidated.';
            RETURN;
        END
        IF @RoleCode = N'SSVR' AND @ExistingStatus NOT IN (N'Draft', N'Submitted')
        BEGIN
            SET @Message = N'Store Supervisor cannot change a report after DEO verification.';
            RETURN;
        END
    END

    IF @ReportId IS NULL OR @ReportId = 0
    BEGIN
        INSERT INTO dbo.DailyReports
        (
            StoreId, ReportDate, Status,
            OpeningCash, GuestCount,
            DineInSales, TakeawaySales, DeliverySales, OtherSales,
            CashCollected, CardCollected, UpiCollected, OtherCollected,
            DiscountAmount, ComplimentaryAmount, PettyExpenses, ClosingCash,
            Remarks, DeoRemarks, EnteredBy, UpdatedBy, UpdatedAt
        )
        VALUES
        (
            @StoreId, @ReportDate, N'Draft',
            @OpeningCash, @GuestCount,
            @DineInSales, @TakeawaySales, @DeliverySales, @OtherSales,
            @CashCollected, @CardCollected, @UpiCollected, @OtherCollected,
            @DiscountAmount, @ComplimentaryAmount, @PettyExpenses, @ClosingCash,
            @Remarks,
            CASE WHEN @RoleCode = N'DEO' THEN @DeoRemarks ELSE NULL END,
            @UserId, @UserId, SYSUTCDATETIME()
        );

        SET @NewReportId = SCOPE_IDENTITY();
        SET @Message = N'Daily report saved as Draft.';
    END
    ELSE
    BEGIN
        UPDATE dbo.DailyReports
        SET OpeningCash = @OpeningCash,
            GuestCount = @GuestCount,
            DineInSales = @DineInSales,
            TakeawaySales = @TakeawaySales,
            DeliverySales = @DeliverySales,
            OtherSales = @OtherSales,
            CashCollected = @CashCollected,
            CardCollected = @CardCollected,
            UpiCollected = @UpiCollected,
            OtherCollected = @OtherCollected,
            DiscountAmount = @DiscountAmount,
            ComplimentaryAmount = @ComplimentaryAmount,
            PettyExpenses = @PettyExpenses,
            ClosingCash = @ClosingCash,
            Remarks = @Remarks,
            DeoRemarks = CASE WHEN @RoleCode IN (N'DEO', N'ADMIN', N'SUPERADMIN') THEN @DeoRemarks ELSE DeoRemarks END,
            UpdatedBy = @UserId,
            UpdatedAt = SYSUTCDATETIME(),
            IsLocked = CASE WHEN @RoleCode = N'SUPERADMIN' THEN IsLocked ELSE IsLocked END,
            Status = CASE
                WHEN @RoleCode = N'SUPERADMIN' THEN Status
                WHEN Status IN (N'Verified', N'Audited') AND @RoleCode IN (N'DEO', N'ADMIN') THEN Status
                ELSE Status
            END
        WHERE ReportId = @ReportId;

        SET @NewReportId = @ReportId;
        SET @Message = CASE WHEN @ExistingLocked = 1 THEN N'Locked historical report updated by Super Admin.' ELSE N'Daily report updated.' END;
    END

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_DailyReport_ChangeStatus
    @ReportId     INT,
    @ActionName   NVARCHAR(20),
    @Remarks      NVARCHAR(500),
    @UserId       INT,
    @RoleCode     NVARCHAR(20),
    @Success      BIT OUTPUT,
    @Message      NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    DECLARE @Status NVARCHAR(20), @Locked BIT, @StoreId INT, @ReportDate DATE;
    SELECT @Status = Status, @Locked = IsLocked, @StoreId = StoreId, @ReportDate = ReportDate
    FROM dbo.DailyReports
    WHERE ReportId = @ReportId;

    IF @Status IS NULL
    BEGIN
        SET @Message = N'Report not found.';
        RETURN;
    END

    IF @Locked = 1 AND @ActionName <> N'UNLOCK'
    BEGIN
        SET @Message = N'Report is locked.';
        RETURN;
    END

    IF @ActionName = N'SUBMIT'
    BEGIN
        IF @RoleCode NOT IN (N'SSVR', N'DEO', N'ADMIN', N'SUPERADMIN')
        BEGIN SET @Message = N'You are not allowed to submit this report.'; RETURN; END
        IF @Status <> N'Draft'
        BEGIN SET @Message = N'Only draft reports can be submitted.'; RETURN; END

        UPDATE dbo.DailyReports
        SET Status = N'Submitted', UpdatedBy = @UserId, UpdatedAt = SYSUTCDATETIME()
        WHERE ReportId = @ReportId;

        SET @Message = N'Report submitted for DEO verification.';
    END
    ELSE IF @ActionName = N'VERIFY'
    BEGIN
        IF @RoleCode NOT IN (N'DEO', N'ADMIN', N'SUPERADMIN')
        BEGIN SET @Message = N'Only DEO, Admin, or Super Admin can verify.'; RETURN; END
        IF @Status NOT IN (N'Draft', N'Submitted')
        BEGIN SET @Message = N'Report must be Draft or Submitted before verification.'; RETURN; END

        UPDATE dbo.DailyReports
        SET Status = N'Verified',
            VerifiedBy = @UserId,
            VerifiedAt = SYSUTCDATETIME(),
            DeoRemarks = ISNULL(@Remarks, DeoRemarks),
            UpdatedBy = @UserId,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ReportId = @ReportId;

        SET @Message = N'Report verified by DEO.';
    END
    ELSE IF @ActionName = N'AUDIT'
    BEGIN
        IF @RoleCode NOT IN (N'AUDITOR', N'ADMIN', N'SUPERADMIN')
        BEGIN SET @Message = N'Only Auditor, Admin, or Super Admin can audit.'; RETURN; END
        IF @Status <> N'Verified'
        BEGIN SET @Message = N'Report must be verified before audit.'; RETURN; END

        UPDATE dbo.DailyReports
        SET Status = N'Audited',
            AuditedBy = @UserId,
            AuditedAt = SYSUTCDATETIME(),
            AuditorRemarks = ISNULL(@Remarks, AuditorRemarks),
            UpdatedBy = @UserId,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ReportId = @ReportId;

        SET @Message = N'Report audited.';
    END
    ELSE IF @ActionName = N'CONSOLIDATE'
    BEGIN
        IF @RoleCode NOT IN (N'ADMIN', N'SUPERADMIN')
        BEGIN SET @Message = N'Only Admin or Super Admin can consolidate.'; RETURN; END
        IF @Status <> N'Audited'
        BEGIN SET @Message = N'Report must be audited before consolidation.'; RETURN; END

        UPDATE dbo.DailyReports
        SET Status = N'Consolidated',
            IsLocked = 1,
            ConsolidatedBy = @UserId,
            ConsolidatedAt = SYSUTCDATETIME(),
            UpdatedBy = @UserId,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ReportId = @ReportId;

        SET @Message = N'Report consolidated and locked. DEO and SSVR can no longer modify this date.';
    END
    ELSE IF @ActionName = N'REOPEN'
    BEGIN
        IF @RoleCode <> N'SUPERADMIN'
        BEGIN SET @Message = N'Only Super Admin can reopen a consolidated report.'; RETURN; END

        UPDATE dbo.DailyReports
        SET Status = N'Audited',
            IsLocked = 0,
            UpdatedBy = @UserId,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ReportId = @ReportId;

        SET @Message = N'Report reopened by Super Admin.';
    END
    ELSE
    BEGIN
        SET @Message = N'Unknown workflow action.';
        RETURN;
    END

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Dashboard_GetStats
    @RoleCode    NVARCHAR(20),
    @UserStoreId INT = NULL,
    @Today       DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @StoreFilter INT = NULL;
    IF @RoleCode IN (N'SSVR', N'DEO')
        SET @StoreFilter = @UserStoreId;

    SELECT
        ISNULL(SUM(CASE WHEN ReportDate = @Today THEN 1 ELSE 0 END), 0) AS TodayReports,
        ISNULL(SUM(CASE WHEN Status = N'Draft' THEN 1 ELSE 0 END), 0) AS DraftCount,
        ISNULL(SUM(CASE WHEN Status = N'Submitted' THEN 1 ELSE 0 END), 0) AS SubmittedCount,
        ISNULL(SUM(CASE WHEN Status = N'Verified' THEN 1 ELSE 0 END), 0) AS VerifiedCount,
        ISNULL(SUM(CASE WHEN Status = N'Audited' THEN 1 ELSE 0 END), 0) AS AuditedCount,
        ISNULL(SUM(CASE WHEN Status = N'Consolidated' THEN 1 ELSE 0 END), 0) AS ConsolidatedCount,
        ISNULL(SUM(CASE WHEN ReportDate = @Today THEN DineInSales + TakeawaySales + DeliverySales + OtherSales ELSE 0 END), 0) AS TodaySales,
        ISNULL(SUM(CASE WHEN ReportDate = @Today THEN CashCollected + CardCollected + UpiCollected + OtherCollected ELSE 0 END), 0) AS TodayCollections,
        ISNULL(SUM(CASE WHEN ReportDate >= DATEADD(DAY, 1 - DATEPART(WEEKDAY, @Today), @Today)
                         THEN DineInSales + TakeawaySales + DeliverySales + OtherSales ELSE 0 END), 0) AS WeekSales
    FROM dbo.DailyReports
    WHERE @StoreFilter IS NULL OR StoreId = @StoreFilter;

    SELECT TOP (8) *
    FROM dbo.vw_DailyReportDetails
    WHERE @StoreFilter IS NULL OR StoreId = @StoreFilter
    ORDER BY ReportDate DESC, UpdatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Seed_LookupData
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Roles)
    BEGIN
        INSERT INTO dbo.Roles (RoleCode, RoleName, Description) VALUES
        (N'DEO', N'Data Entry Operator', N'Verifies SSVR data and corrects missing or incorrect records.'),
        (N'SSVR', N'Store Supervisor', N'Enters daily store data.'),
        (N'AUDITOR', N'Auditor', N'Reviews and audits DEO and SSVR data.'),
        (N'ADMIN', N'Admin', N'Manages users, stores, settings, and consolidation.'),
        (N'SUPERADMIN', N'Super Admin', N'Full access including edits to consolidated historical data.');
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores) AND OBJECT_ID(N'dbo.tbl_Site', N'U') IS NOT NULL
    BEGIN
        INSERT INTO dbo.Stores (StoreCode, StoreName, Address, City, IsActive)
        SELECT
            LEFT(ISNULL(NULLIF(LTRIM(RTRIM(s.SiteId)), N''), N'SITE'), 20),
            LEFT(ISNULL(NULLIF(LTRIM(RTRIM(s.SiteName)), N''), s.SiteId), 120),
            LEFT(CAST(s.SiteAdd AS NVARCHAR(250)), 250),
            LEFT(CAST(s.SiteCity AS NVARCHAR(80)), 80),
            ISNULL(s.Active, 1)
        FROM (
            SELECT *, ROW_NUMBER() OVER (PARTITION BY LEFT(ISNULL(SiteId, N''), 20) ORDER BY SNo) AS RowNum
            FROM dbo.tbl_Site
            WHERE SiteId IS NOT NULL
        ) s
        WHERE s.RowNum = 1;
    END
END
GO

IF OBJECT_ID(N'dbo.EmployeeProfiles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EmployeeProfiles
    (
        UserId                  INT            NOT NULL PRIMARY KEY,
        EmployeeCode            NVARCHAR(20)   NOT NULL,
        SiteAddress             NVARCHAR(250)  NULL,
        CountryId               INT            NULL,
        StateId                 INT            NULL,
        CityId                  INT            NULL,
        DepartmentId            INT            NULL,
        PostalCode              NVARCHAR(20)   NULL,
        ImmigrationStatus       NVARCHAR(50)   NULL,
        EmergencyContactNo      NVARCHAR(50)   NULL,
        StandardRatePerHour     DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_StdRate DEFAULT (0),
        Tax                     DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_Tax DEFAULT (0),
        PayrollCompanyId        NVARCHAR(20)   NULL,
        TerminatedDate          DATE           NULL,
        VacationPayPercent      DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_VacPay DEFAULT (0),
        HireDate                DATE           NULL,
        ImmigrationExpiryDate   DATE           NULL,
        PayrollStatus           NVARCHAR(30)   NOT NULL CONSTRAINT DF_EmpProfile_PayStatus DEFAULT (N'Active'),
        PayrollRate             DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_PayRate DEFAULT (0),
        OtHoursRate             DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_OtRate DEFAULT (0),
        PayrollType             NVARCHAR(50)   NULL,
        ResidentialAddress      NVARCHAR(250)  NULL,
        Sin                     NVARCHAR(20)   NULL,
        EmergencyContactName    NVARCHAR(120)  NULL,
        HiringDesignationId     NVARCHAR(20)   NULL,
        PayrollDesignationId    NVARCHAR(20)   NULL,
        CashRate                DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_CashRate DEFAULT (0),
        StatHoursRate           DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_StatRate DEFAULT (0),
        IsSiteEmployee          BIT            NOT NULL CONSTRAINT DF_EmpProfile_SiteEmp DEFAULT (1),
        IsCashOnly              BIT            NOT NULL CONSTRAINT DF_EmpProfile_CashOnly DEFAULT (0),
        OtHoursLimit            DECIMAL(18,2)  NOT NULL CONSTRAINT DF_EmpProfile_OtLimit DEFAULT (0),
        UpdatedAt               DATETIME2(0)   NULL,
        CONSTRAINT UQ_EmployeeProfiles_EmployeeCode UNIQUE (EmployeeCode),
        CONSTRAINT FK_EmployeeProfiles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId)
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        u.UserId, u.Username, u.PasswordHash, u.FullName, u.Email, u.Mobile,
        u.RoleId, r.RoleCode, r.RoleName, u.StoreId, s.StoreName, u.IsActive, u.LastLoginAt, u.CreatedAt,
        p.EmployeeCode, p.SiteAddress, p.CountryId, p.StateId, p.CityId, p.DepartmentId, p.PostalCode,
        p.ImmigrationStatus, p.EmergencyContactNo, p.StandardRatePerHour, p.Tax, p.PayrollCompanyId,
        p.TerminatedDate, p.VacationPayPercent, p.HireDate, p.ImmigrationExpiryDate, p.PayrollStatus,
        p.PayrollRate, p.OtHoursRate, p.PayrollType, p.ResidentialAddress, p.Sin, p.EmergencyContactName,
        p.HiringDesignationId, p.PayrollDesignationId, p.CashRate, p.StatHoursRate,
        p.IsSiteEmployee, p.IsCashOnly, p.OtHoursLimit
    FROM dbo.Users u
    INNER JOIN dbo.Roles r ON r.RoleId = u.RoleId
    LEFT JOIN dbo.Stores s ON s.StoreId = u.StoreId
    LEFT JOIN dbo.EmployeeProfiles p ON p.UserId = u.UserId
    WHERE u.UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EmployeeProfile_Save
    @UserId                 INT,
    @EmployeeCode           NVARCHAR(20),
    @SiteAddress            NVARCHAR(250),
    @CountryId              INT,
    @StateId                INT,
    @CityId                 INT,
    @DepartmentId           INT,
    @PostalCode             NVARCHAR(20),
    @ImmigrationStatus      NVARCHAR(50),
    @EmergencyContactNo     NVARCHAR(50),
    @StandardRatePerHour    DECIMAL(18,2),
    @Tax                    DECIMAL(18,2),
    @PayrollCompanyId       NVARCHAR(20),
    @TerminatedDate         DATE,
    @VacationPayPercent     DECIMAL(18,2),
    @HireDate               DATE,
    @ImmigrationExpiryDate  DATE,
    @PayrollStatus          NVARCHAR(30),
    @PayrollRate            DECIMAL(18,2),
    @OtHoursRate            DECIMAL(18,2),
    @PayrollType            NVARCHAR(50),
    @ResidentialAddress     NVARCHAR(250),
    @Sin                    NVARCHAR(20),
    @EmergencyContactName   NVARCHAR(120),
    @HiringDesignationId    NVARCHAR(20),
    @PayrollDesignationId   NVARCHAR(20),
    @CashRate               DECIMAL(18,2),
    @StatHoursRate          DECIMAL(18,2),
    @IsSiteEmployee         BIT,
    @IsCashOnly             BIT,
    @OtHoursLimit           DECIMAL(18,2),
    @Success                BIT OUTPUT,
    @Message                NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF EXISTS (SELECT 1 FROM dbo.EmployeeProfiles WHERE EmployeeCode = @EmployeeCode AND UserId <> @UserId)
    BEGIN
        SET @Message = N'Employee ID already exists.';
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.EmployeeProfiles WHERE UserId = @UserId)
    BEGIN
        UPDATE dbo.EmployeeProfiles
        SET EmployeeCode = @EmployeeCode,
            SiteAddress = @SiteAddress,
            CountryId = @CountryId,
            StateId = @StateId,
            CityId = @CityId,
            DepartmentId = @DepartmentId,
            PostalCode = @PostalCode,
            ImmigrationStatus = @ImmigrationStatus,
            EmergencyContactNo = @EmergencyContactNo,
            StandardRatePerHour = @StandardRatePerHour,
            Tax = @Tax,
            PayrollCompanyId = @PayrollCompanyId,
            TerminatedDate = @TerminatedDate,
            VacationPayPercent = @VacationPayPercent,
            HireDate = @HireDate,
            ImmigrationExpiryDate = @ImmigrationExpiryDate,
            PayrollStatus = ISNULL(@PayrollStatus, N'Active'),
            PayrollRate = @PayrollRate,
            OtHoursRate = @OtHoursRate,
            PayrollType = @PayrollType,
            ResidentialAddress = @ResidentialAddress,
            Sin = @Sin,
            EmergencyContactName = @EmergencyContactName,
            HiringDesignationId = @HiringDesignationId,
            PayrollDesignationId = @PayrollDesignationId,
            CashRate = @CashRate,
            StatHoursRate = @StatHoursRate,
            IsSiteEmployee = @IsSiteEmployee,
            IsCashOnly = @IsCashOnly,
            OtHoursLimit = @OtHoursLimit,
            UpdatedAt = SYSUTCDATETIME()
        WHERE UserId = @UserId;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.EmployeeProfiles
        (
            UserId, EmployeeCode, SiteAddress, CountryId, StateId, CityId, DepartmentId, PostalCode,
            ImmigrationStatus, EmergencyContactNo, StandardRatePerHour, Tax, PayrollCompanyId,
            TerminatedDate, VacationPayPercent, HireDate, ImmigrationExpiryDate, PayrollStatus,
            PayrollRate, OtHoursRate, PayrollType, ResidentialAddress, Sin, EmergencyContactName,
            HiringDesignationId, PayrollDesignationId, CashRate, StatHoursRate,
            IsSiteEmployee, IsCashOnly, OtHoursLimit, UpdatedAt
        )
        VALUES
        (
            @UserId, @EmployeeCode, @SiteAddress, @CountryId, @StateId, @CityId, @DepartmentId, @PostalCode,
            @ImmigrationStatus, @EmergencyContactNo, @StandardRatePerHour, @Tax, @PayrollCompanyId,
            @TerminatedDate, @VacationPayPercent, @HireDate, @ImmigrationExpiryDate, ISNULL(@PayrollStatus, N'Active'),
            @PayrollRate, @OtHoursRate, @PayrollType, @ResidentialAddress, @Sin, @EmergencyContactName,
            @HiringDesignationId, @PayrollDesignationId, @CashRate, @StatHoursRate,
            @IsSiteEmployee, @IsCashOnly, @OtHoursLimit, SYSUTCDATETIME()
        );
    END

    SET @Success = 1;
    SET @Message = N'Employee profile saved.';
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EmployeeProfile_NextCode
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Next INT = 1;
    SELECT @Next = ISNULL(MAX(TRY_CAST(REPLACE(EmployeeCode, N'EMP', N'') AS INT)), 0) + 1
    FROM dbo.EmployeeProfiles
    WHERE EmployeeCode LIKE N'EMP%';

    SELECT N'EMP' + RIGHT(N'00000' + CAST(@Next AS NVARCHAR(10)), 5) AS EmployeeCode;
END
GO
