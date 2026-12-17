/* SSVR starts a store date. DEO enters the other forms only after that start. */

IF OBJECT_ID(N'dbo.EntryStarts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EntryStarts
    (
        EntryStartId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId      INT           NOT NULL,
        EntryDate    DATE          NOT NULL,
        StartedBy    INT           NOT NULL,
        StartedAt    DATETIME2(0)  NOT NULL CONSTRAINT DF_EntryStarts_StartedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_EntryStarts_StoreDate UNIQUE (StoreId, EntryDate),
        CONSTRAINT FK_EntryStarts_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_EntryStarts_Users FOREIGN KEY (StartedBy) REFERENCES dbo.Users (UserId)
    );
END
GO

IF COL_LENGTH(N'dbo.EntryStarts', N'SsvrConsolidatedAt') IS NULL
    ALTER TABLE dbo.EntryStarts ADD
        SsvrConsolidatedBy INT NULL,
        SsvrConsolidatedAt DATETIME2(0) NULL,
        DeoConsolidatedBy  INT NULL,
        DeoConsolidatedAt  DATETIME2(0) NULL;
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryStart_Save
    @StoreId   INT,
    @EntryDate DATE,
    @UserId    INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.EntryStarts WHERE StoreId = @StoreId AND EntryDate = @EntryDate)
    BEGIN
        INSERT INTO dbo.EntryStarts (StoreId, EntryDate, StartedBy)
        VALUES (@StoreId, @EntryDate, @UserId);
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryStart_Exists
    @StoreId   INT,
    @EntryDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.EntryStarts
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
    ) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsStarted;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryStart_List
    @StoreId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT EntryDate
    FROM dbo.EntryStarts
    WHERE StoreId = @StoreId
    ORDER BY EntryDate DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryStart_ListOpen
    @StoreId  INT,
    @RoleCode NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT EntryDate
    FROM dbo.EntryStarts
    WHERE StoreId = @StoreId
      AND (
            (@RoleCode = N'SSVR' AND SsvrConsolidatedAt IS NULL)
         OR (@RoleCode = N'DEO' AND DeoConsolidatedAt IS NULL)
          )
    ORDER BY EntryDate;
END
GO

IF OBJECT_ID(N'dbo.EntrySequences', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EntrySequences
    (
        StoreId          INT          NOT NULL PRIMARY KEY,
        InitialEntryDate DATE         NOT NULL,
        SetBy            INT          NOT NULL,
        SetAt            DATETIME2(0) NOT NULL CONSTRAINT DF_EntrySequences_SetAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_EntrySequences_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_EntrySequences_Users FOREIGN KEY (SetBy) REFERENCES dbo.Users (UserId)
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntrySequence_Get
    @StoreId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT InitialEntryDate
    FROM dbo.EntrySequences
    WHERE StoreId = @StoreId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntrySequence_Save
    @StoreId          INT,
    @InitialEntryDate DATE,
    @UserId           INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.EntrySequences WHERE StoreId = @StoreId)
    BEGIN
        INSERT INTO dbo.EntrySequences (StoreId, InitialEntryDate, SetBy)
        VALUES (@StoreId, @InitialEntryDate, @UserId);
    END
END
GO

INSERT INTO dbo.EntrySequences (StoreId, InitialEntryDate, SetBy)
SELECT firstStart.StoreId, firstStart.EntryDate, firstStart.StartedBy
FROM dbo.EntryStarts firstStart
INNER JOIN
(
    SELECT StoreId, MIN(EntryDate) AS EntryDate
    FROM dbo.EntryStarts
    GROUP BY StoreId
) earliest
    ON earliest.StoreId = firstStart.StoreId
   AND earliest.EntryDate = firstStart.EntryDate
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.EntrySequences sequenceRow
    WHERE sequenceRow.StoreId = firstStart.StoreId
);
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryConsolidate_Get
    @StoreId   INT,
    @EntryDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CAST(CASE WHEN s.EntryStartId IS NULL THEN 0 ELSE 1 END AS BIT) AS IsStarted,
        CAST(CASE WHEN s.SsvrConsolidatedAt IS NULL THEN 0 ELSE 1 END AS BIT) AS SsvrConsolidated,
        CAST(CASE WHEN s.DeoConsolidatedAt IS NULL THEN 0 ELSE 1 END AS BIT) AS DeoConsolidated,
        s.SsvrConsolidatedBy,
        ssvrUser.FullName AS SsvrConsolidatedByName,
        s.DeoConsolidatedBy,
        deoUser.FullName AS DeoConsolidatedByName
    FROM (SELECT 1 AS Anchor) d
    LEFT JOIN dbo.EntryStarts s
        ON s.StoreId = @StoreId
       AND s.EntryDate = @EntryDate
    LEFT JOIN dbo.Users ssvrUser ON ssvrUser.UserId = s.SsvrConsolidatedBy
    LEFT JOIN dbo.Users deoUser ON deoUser.UserId = s.DeoConsolidatedBy;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_EntryConsolidate_Save
    @StoreId   INT,
    @EntryDate DATE,
    @RoleCode  NVARCHAR(20),
    @UserId    INT,
    @Success   BIT OUTPUT,
    @Message   NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.EntryStarts WHERE StoreId = @StoreId AND EntryDate = @EntryDate)
    BEGIN
        SET @Message = N'SSVR must start this date before it can be consolidated.';
        RETURN;
    END

    IF @RoleCode = N'SSVR'
    BEGIN
        UPDATE dbo.EntryStarts
        SET SsvrConsolidatedBy = @UserId,
            SsvrConsolidatedAt = SYSUTCDATETIME()
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND SsvrConsolidatedAt IS NULL;
    END
    ELSE IF @RoleCode = N'DEO'
    BEGIN
        UPDATE dbo.EntryStarts
        SET DeoConsolidatedBy = @UserId,
            DeoConsolidatedAt = SYSUTCDATETIME()
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND DeoConsolidatedAt IS NULL;
    END
    ELSE
    BEGIN
        SET @Message = N'Only DEO and SSVR can consolidate a date.';
        RETURN;
    END

    IF @@ROWCOUNT = 0
    BEGIN
        SET @Message = N'You already consolidated this date.';
        RETURN;
    END

    IF @RoleCode = N'SSVR'
        SET @Message = N'SSVR consolidated this date and sent it to the auditor. SSVR cannot change it unless a form is returned.';
    ELSE
        SET @Message = N'DEO consolidated this date and sent it to the auditor. DEO cannot change it unless a form is returned.';

    SET @Success = 1;
END
GO

DECLARE @Grants TABLE
(
    MenuKey  NVARCHAR(40) NOT NULL,
    RoleCode NVARCHAR(20) NOT NULL,
    PRIMARY KEY (MenuKey, RoleCode)
);

INSERT INTO @Grants (MenuKey, RoleCode)
VALUES
    (N'dashboard', N'SSVR'),
    (N'dashboard', N'DEO'),
    (N'dashboard', N'AUDITOR'),
    (N'dashboard', N'ADMIN'),
    (N'dashboard', N'SUPERADMIN'),
    (N'attendance-foh', N'SSVR'),
    (N'attendance-foh', N'AUDITOR'),
    (N'attendance-foh', N'ADMIN'),
    (N'attendance-foh', N'SUPERADMIN'),
    (N'attendance-hoh', N'SSVR'),
    (N'attendance-hoh', N'AUDITOR'),
    (N'attendance-hoh', N'ADMIN'),
    (N'attendance-hoh', N'SUPERADMIN'),
    (N'eod-preparation', N'SSVR'),
    (N'eod-preparation', N'AUDITOR'),
    (N'eod-preparation', N'ADMIN'),
    (N'eod-preparation', N'SUPERADMIN'),
    (N'eod-uber', N'DEO'),
    (N'eod-uber', N'AUDITOR'),
    (N'eod-uber', N'ADMIN'),
    (N'eod-uber', N'SUPERADMIN'),
    (N'eod-skip', N'DEO'),
    (N'eod-skip', N'AUDITOR'),
    (N'eod-skip', N'ADMIN'),
    (N'eod-skip', N'SUPERADMIN'),
    (N'eod-doordash', N'DEO'),
    (N'eod-doordash', N'AUDITOR'),
    (N'eod-doordash', N'ADMIN'),
    (N'eod-doordash', N'SUPERADMIN'),
    (N'reports-list', N'DEO'),
    (N'reports-list', N'AUDITOR'),
    (N'reports-list', N'ADMIN'),
    (N'reports-list', N'SUPERADMIN'),
    (N'reports-new', N'DEO'),
    (N'reports-new', N'ADMIN'),
    (N'reports-new', N'SUPERADMIN'),
    (N'eod-invoice', N'DEO'),
    (N'eod-invoice', N'AUDITOR'),
    (N'eod-invoice', N'ADMIN'),
    (N'eod-invoice', N'SUPERADMIN'),
    (N'reports-sales', N'DEO'),
    (N'reports-sales', N'AUDITOR'),
    (N'reports-sales', N'ADMIN'),
    (N'reports-sales', N'SUPERADMIN'),
    (N'reports-cash', N'DEO'),
    (N'reports-cash', N'AUDITOR'),
    (N'reports-cash', N'ADMIN'),
    (N'reports-cash', N'SUPERADMIN'),
    (N'eod-cash-management', N'SSVR'),
    (N'eod-cash-management', N'AUDITOR'),
    (N'eod-cash-management', N'ADMIN'),
    (N'eod-cash-management', N'SUPERADMIN'),
    (N'eod-discount', N'DEO'),
    (N'eod-discount', N'AUDITOR'),
    (N'eod-discount', N'ADMIN'),
    (N'eod-discount', N'SUPERADMIN'),
    (N'eod-settlement', N'DEO'),
    (N'eod-settlement', N'AUDITOR'),
    (N'eod-settlement', N'ADMIN'),
    (N'eod-settlement', N'SUPERADMIN'),
    (N'audit-trail', N'AUDITOR'),
    (N'audit-trail', N'ADMIN'),
    (N'audit-trail', N'SUPERADMIN');

DELETE mr
FROM dbo.MenuRoles mr
INNER JOIN dbo.Menus m ON m.MenuId = mr.MenuId
WHERE m.MenuKey IN (SELECT MenuKey FROM @Grants)
  AND NOT EXISTS
  (
      SELECT 1
      FROM @Grants g
      WHERE g.MenuKey = m.MenuKey
        AND g.RoleCode = mr.RoleCode
  );

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, g.RoleCode
FROM @Grants g
INNER JOIN dbo.Menus m ON m.MenuKey = g.MenuKey
INNER JOIN dbo.Roles r ON r.RoleCode = g.RoleCode
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.MenuRoles mr
    WHERE mr.MenuId = m.MenuId
      AND mr.RoleCode = g.RoleCode
);
GO
