/* Auditor review of consolidated daily forms.
   FormReviewHistory is append-only: the guard trigger rejects updates and deletes. */

IF OBJECT_ID(N'dbo.FormReviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FormReviews
    (
        FormReviewId  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId       INT           NOT NULL,
        EntryDate     DATE          NOT NULL,
        FormKey       NVARCHAR(40)  NOT NULL,
        FormName      NVARCHAR(80)  NOT NULL,
        OwnerRole     NVARCHAR(20)  NOT NULL,
        Status        NVARCHAR(30)  NOT NULL,
        LatestRemarks NVARCHAR(1000) NULL,
        UpdatedBy     INT           NOT NULL,
        UpdatedAt     DATETIME2(0)  NOT NULL CONSTRAINT DF_FormReviews_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_FormReviews_StoreDateForm UNIQUE (StoreId, EntryDate, FormKey),
        CONSTRAINT FK_FormReviews_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_FormReviews_Users FOREIGN KEY (UpdatedBy) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_FormReviews_Status CHECK (Status IN (N'Under Review', N'Returned', N'Approved')),
        CONSTRAINT CK_FormReviews_Owner CHECK (OwnerRole IN (N'DEO', N'SSVR'))
    );

    CREATE INDEX IX_FormReviews_Status ON dbo.FormReviews (Status, StoreId, EntryDate);
END
GO

IF OBJECT_ID(N'dbo.FormReviewHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FormReviewHistory
    (
        FormReviewHistoryId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId             INT            NOT NULL,
        EntryDate           DATE           NOT NULL,
        FormKey             NVARCHAR(40)   NOT NULL,
        FormName            NVARCHAR(80)   NOT NULL,
        RaisedByUserId      INT            NOT NULL,
        RaisedByName        NVARCHAR(150)  NOT NULL,
        RaisedByRole        NVARCHAR(20)   NOT NULL,
        Remarks             NVARCHAR(1000) NULL,
        ActionTaken         NVARCHAR(40)   NOT NULL,
        PreviousStatus      NVARCHAR(30)   NOT NULL,
        NewStatus           NVARCHAR(30)   NOT NULL,
        ActionAt            DATETIME2(0)   NOT NULL CONSTRAINT DF_FormReviewHistory_ActionAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_FormReviewHistory_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_FormReviewHistory_Users FOREIGN KEY (RaisedByUserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_FormReviewHistory_Action CHECK (ActionTaken IN (N'Consolidated', N'Returned', N'Resubmitted', N'Approved', N'Reopened'))
    );

    CREATE INDEX IX_FormReviewHistory_Lookup ON dbo.FormReviewHistory (StoreId, EntryDate, FormReviewHistoryId);
END
GO

CREATE OR ALTER TRIGGER dbo.tr_FormReviewHistory_Guard
ON dbo.FormReviewHistory
AFTER UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51000, N'Form review history cannot be changed or deleted.', 1;
END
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
        SET @Message = N'SSVR consolidated this date and sent FOH attendance, HOH attendance, and cash management to the auditor. EOD preparation is not included. A form cannot be changed unless the auditor returns that form.';
    ELSE
        SET @Message = N'DEO consolidated this date and sent each form to the auditor. A form cannot be changed unless the auditor returns that form.';

    SET @Success = 1;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_Get
    @StoreId   INT,
    @EntryDate DATE,
    @FormKey   NVARCHAR(40)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.StoreId,
        st.StoreName,
        r.EntryDate,
        r.FormKey,
        r.FormName,
        r.OwnerRole,
        r.Status,
        r.LatestRemarks,
        r.UpdatedAt
    FROM dbo.FormReviews r
    INNER JOIN dbo.Stores st ON st.StoreId = r.StoreId
    WHERE r.StoreId = @StoreId
      AND r.EntryDate = @EntryDate
      AND r.FormKey = @FormKey;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_Exists
    @StoreId   INT,
    @EntryDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CASE WHEN EXISTS
    (
        SELECT 1
        FROM dbo.FormReviews
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND FormKey <> N'eod-preparation'
    ) THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasReview;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_List
    @StoreId   INT = NULL,
    @OwnerRole NVARCHAR(20) = NULL,
    @Status    NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.StoreId,
        st.StoreName,
        r.EntryDate,
        r.FormKey,
        r.FormName,
        r.OwnerRole,
        r.Status,
        r.LatestRemarks,
        r.UpdatedAt
    FROM dbo.FormReviews r
    INNER JOIN dbo.Stores st ON st.StoreId = r.StoreId
    WHERE (@StoreId IS NULL OR r.StoreId = @StoreId)
      AND (@OwnerRole IS NULL OR r.OwnerRole = @OwnerRole)
      AND (@Status IS NULL OR r.Status = @Status)
      AND r.FormKey <> N'eod-preparation'
    ORDER BY r.EntryDate DESC, st.StoreName, r.FormName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_ForDate
    @StoreId   INT,
    @EntryDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.StoreId,
        st.StoreName,
        r.EntryDate,
        r.FormKey,
        r.FormName,
        r.OwnerRole,
        r.Status,
        r.LatestRemarks,
        r.UpdatedAt
    FROM dbo.FormReviews r
    INNER JOIN dbo.Stores st ON st.StoreId = r.StoreId
    WHERE r.StoreId = @StoreId
      AND r.EntryDate = @EntryDate
      AND r.FormKey <> N'eod-preparation'
    ORDER BY CASE r.OwnerRole WHEN N'SSVR' THEN 0 ELSE 1 END, r.FormName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_History
    @StoreId   INT,
    @EntryDate DATE,
    @OwnerRole NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.FormReviewHistoryId,
        h.StoreId,
        h.EntryDate,
        h.FormKey,
        h.FormName,
        h.RaisedByName,
        h.RaisedByRole,
        h.Remarks,
        h.ActionTaken,
        h.PreviousStatus,
        h.NewStatus,
        h.ActionAt
    FROM dbo.FormReviewHistory h
    WHERE h.StoreId = @StoreId
      AND h.EntryDate = @EntryDate
      AND h.FormKey <> N'eod-preparation'
      AND
      (
          @OwnerRole IS NULL
          OR EXISTS
          (
              SELECT 1
              FROM dbo.FormReviews r
              WHERE r.StoreId = h.StoreId
                AND r.EntryDate = h.EntryDate
                AND r.FormKey = h.FormKey
                AND r.OwnerRole = @OwnerRole
          )
      )
    ORDER BY h.ActionAt, h.FormReviewHistoryId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_Open
    @StoreId       INT,
    @EntryDate     DATE,
    @FormKey       NVARCHAR(40),
    @FormName      NVARCHAR(80),
    @OwnerRole     NVARCHAR(20),
    @UserId        INT,
    @RaisedByName  NVARCHAR(150),
    @RaisedByRole  NVARCHAR(20),
    @Success       BIT OUTPUT,
    @Message       NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF @FormKey NOT IN
    (
        N'foh-attendance', N'hoh-attendance', N'uber', N'skip', N'doordash',
        N'invoice', N'daily-sales', N'cash-reconciliation',
        N'cash-management', N'discount-summary', N'settlement'
    )
    BEGIN
        SET @Message = N'That form is not part of the daily entry.';
        RETURN;
    END

    IF @OwnerRole NOT IN (N'DEO', N'SSVR')
    BEGIN
        SET @Message = N'Only DEO and SSVR forms can be sent to the auditor.';
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @UserId)
    BEGIN
        SET @Message = N'The consolidating user was not found.';
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM dbo.FormReviews
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND FormKey = @FormKey
    )
    BEGIN
        SET @Success = 1;
        SET @Message = N'Already with the auditor.';
        RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        INSERT INTO dbo.FormReviews
        (
            StoreId, EntryDate, FormKey, FormName, OwnerRole, Status, LatestRemarks, UpdatedBy, UpdatedAt
        )
        VALUES
        (
            @StoreId, @EntryDate, @FormKey, @FormName, @OwnerRole, N'Under Review',
            CASE
                WHEN @OwnerRole = N'SSVR' THEN N'SSVR forms were consolidated and sent to the auditor. EOD preparation is not included.'
                ELSE N'The DEO entry was consolidated and sent to the auditor.'
            END,
            @UserId, SYSUTCDATETIME()
        );

        INSERT INTO dbo.FormReviewHistory
        (
            StoreId, EntryDate, FormKey, FormName, RaisedByUserId, RaisedByName, RaisedByRole,
            Remarks, ActionTaken, PreviousStatus, NewStatus, ActionAt
        )
        VALUES
        (
            @StoreId, @EntryDate, @FormKey, @FormName, @UserId, @RaisedByName, @RaisedByRole,
            CASE
                WHEN @OwnerRole = N'SSVR' THEN N'SSVR forms were consolidated and sent to the auditor. EOD preparation is not included.'
                ELSE N'The DEO entry was consolidated and sent to the auditor.'
            END,
            N'Consolidated', N'Submitted', N'Under Review', SYSUTCDATETIME()
        );

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Sent to the auditor.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SET @Success = 1;
            SET @Message = N'Already with the auditor.';
            RETURN;
        END

        SET @Message = LEFT(ERROR_MESSAGE(), 250);
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_Act
    @StoreId      INT,
    @EntryDate    DATE,
    @FormKey      NVARCHAR(40),
    @UserId       INT,
    @RaisedByName NVARCHAR(150),
    @RaisedByRole NVARCHAR(20),
    @ActionTaken  NVARCHAR(40),
    @Remarks      NVARCHAR(1000),
    @Success      BIT OUTPUT,
    @Message      NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    DECLARE @Clean NVARCHAR(1000) = NULLIF(LTRIM(RTRIM(@Remarks)), N'');
    DECLARE @Previous NVARCHAR(30);
    DECLARE @FormName NVARCHAR(80);
    DECLARE @OwnerRole NVARCHAR(20);
    DECLARE @NewStatus NVARCHAR(30);
    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();

    IF @ActionTaken NOT IN (N'Returned', N'Approved', N'Resubmitted', N'Reopened')
    BEGIN
        SET @Message = N'That action is not available.';
        RETURN;
    END

    IF @ActionTaken IN (N'Returned', N'Resubmitted', N'Reopened') AND @Clean IS NULL
    BEGIN
        SET @Message = N'Enter remarks before continuing.';
        RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        SELECT
            @Previous = Status,
            @FormName = FormName,
            @OwnerRole = OwnerRole
        FROM dbo.FormReviews WITH (UPDLOCK, HOLDLOCK)
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND FormKey = @FormKey;

        IF @Previous IS NULL
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'That form is not with the auditor yet.';
            RETURN;
        END

        IF @ActionTaken IN (N'Returned', N'Approved')
        BEGIN
            IF @RaisedByRole NOT IN (N'AUDITOR', N'SUPERADMIN')
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'Only the auditor can review this form.';
                RETURN;
            END

            IF @Previous <> N'Under Review'
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'This form is not waiting for auditor review.';
                RETURN;
            END

            SET @NewStatus = CASE WHEN @ActionTaken = N'Approved' THEN N'Approved' ELSE N'Returned' END;
        END
        ELSE IF @ActionTaken = N'Resubmitted'
        BEGIN
            IF @RaisedByRole NOT IN (@OwnerRole, N'ADMIN', N'SUPERADMIN')
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'Only the form owner or Management can resubmit this form.';
                RETURN;
            END

            IF @Previous <> N'Returned'
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'This form is not waiting for a correction.';
                RETURN;
            END

            SET @NewStatus = N'Under Review';
        END
        ELSE
        BEGIN
            IF @RaisedByRole <> N'SUPERADMIN'
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'Only Super Admin can reopen an approved form.';
                RETURN;
            END

            IF @Previous <> N'Approved'
            BEGIN
                ROLLBACK TRAN;
                SET @Message = N'Only an approved form can be reopened.';
                RETURN;
            END

            SET @NewStatus = N'Returned';
        END

        INSERT INTO dbo.FormReviewHistory
        (
            StoreId, EntryDate, FormKey, FormName, RaisedByUserId, RaisedByName, RaisedByRole,
            Remarks, ActionTaken, PreviousStatus, NewStatus, ActionAt
        )
        VALUES
        (
            @StoreId, @EntryDate, @FormKey, @FormName, @UserId, @RaisedByName, @RaisedByRole,
            @Clean, @ActionTaken, @Previous, @NewStatus, @Now
        );

        UPDATE dbo.FormReviews
        SET Status = @NewStatus,
            LatestRemarks = COALESCE(@Clean, LatestRemarks),
            UpdatedBy = @UserId,
            UpdatedAt = @Now
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND FormKey = @FormKey;

        COMMIT;

        SET @Success = 1;
        SET @Message = CASE @ActionTaken
            WHEN N'Returned' THEN N'Returned ' + @FormName + N' for correction.'
            WHEN N'Approved' THEN @FormName + N' is approved and completed.'
            WHEN N'Resubmitted' THEN @FormName + N' was resubmitted to the auditor.'
            ELSE @FormName + N' was reopened for correction.'
        END;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        SET @Message = LEFT(ERROR_MESSAGE(), 250);
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_FormReview_ActEntry
    @StoreId      INT,
    @EntryDate    DATE,
    @OwnerRole    NVARCHAR(20),
    @UserId       INT,
    @RaisedByName NVARCHAR(150),
    @RaisedByRole NVARCHAR(20),
    @ActionTaken  NVARCHAR(40),
    @Remarks      NVARCHAR(1000),
    @Success      BIT OUTPUT,
    @Message      NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    DECLARE @Clean NVARCHAR(1000) = NULLIF(LTRIM(RTRIM(@Remarks)), N'');
    DECLARE @NewStatus NVARCHAR(30);
    DECLARE @Expected NVARCHAR(30);
    DECLARE @Now DATETIME2(0) = SYSUTCDATETIME();
    DECLARE @EntryName NVARCHAR(40) = CASE @OwnerRole WHEN N'SSVR' THEN N'SSVR entry' ELSE N'DEO entry' END;

    IF @OwnerRole NOT IN (N'DEO', N'SSVR')
    BEGIN
        SET @Message = N'Choose the DEO or SSVR entry.';
        RETURN;
    END

    IF @ActionTaken NOT IN (N'Returned', N'Approved', N'Resubmitted', N'Reopened')
    BEGIN
        SET @Message = N'That action is not available.';
        RETURN;
    END

    IF @ActionTaken IN (N'Returned', N'Resubmitted', N'Reopened') AND @Clean IS NULL
    BEGIN
        SET @Message = N'Enter remarks before continuing.';
        RETURN;
    END

    SET @Expected = CASE @ActionTaken
        WHEN N'Resubmitted' THEN N'Returned'
        WHEN N'Reopened' THEN N'Approved'
        ELSE N'Under Review'
    END;
    SET @NewStatus = CASE @ActionTaken
        WHEN N'Approved' THEN N'Approved'
        WHEN N'Resubmitted' THEN N'Under Review'
        ELSE N'Returned'
    END;

    BEGIN TRY
        BEGIN TRAN;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.FormReviews WITH (UPDLOCK, HOLDLOCK)
            WHERE StoreId = @StoreId
              AND EntryDate = @EntryDate
              AND OwnerRole = @OwnerRole
              AND FormKey <> N'eod-preparation'
        )
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'That entry is not with the auditor yet.';
            RETURN;
        END

        IF EXISTS
        (
            SELECT 1
            FROM dbo.FormReviews
            WHERE StoreId = @StoreId
              AND EntryDate = @EntryDate
              AND OwnerRole = @OwnerRole
              AND FormKey <> N'eod-preparation'
              AND Status <> @Expected
        )
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'This entry is not waiting for that action.';
            RETURN;
        END

        IF @ActionTaken IN (N'Returned', N'Approved') AND @RaisedByRole NOT IN (N'AUDITOR', N'SUPERADMIN')
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'Only the auditor can review this entry.';
            RETURN;
        END

        IF @ActionTaken = N'Resubmitted' AND @RaisedByRole NOT IN (@OwnerRole, N'ADMIN', N'SUPERADMIN')
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'Only the initiator or Management can resubmit this entry.';
            RETURN;
        END

        IF @ActionTaken = N'Reopened' AND @RaisedByRole <> N'SUPERADMIN'
        BEGIN
            ROLLBACK TRAN;
            SET @Message = N'Only Super Admin can reopen an approved entry.';
            RETURN;
        END

        INSERT INTO dbo.FormReviewHistory
        (
            StoreId, EntryDate, FormKey, FormName, RaisedByUserId, RaisedByName, RaisedByRole,
            Remarks, ActionTaken, PreviousStatus, NewStatus, ActionAt
        )
        SELECT
            StoreId, EntryDate, FormKey, FormName, @UserId, @RaisedByName, @RaisedByRole,
            @Clean, @ActionTaken, Status, @NewStatus, @Now
        FROM dbo.FormReviews
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND OwnerRole = @OwnerRole
          AND FormKey <> N'eod-preparation';

        UPDATE dbo.FormReviews
        SET Status = @NewStatus,
            LatestRemarks = COALESCE(@Clean, LatestRemarks),
            UpdatedBy = @UserId,
            UpdatedAt = @Now
        WHERE StoreId = @StoreId
          AND EntryDate = @EntryDate
          AND OwnerRole = @OwnerRole
          AND FormKey <> N'eod-preparation';

        COMMIT;

        SET @Success = 1;
        SET @Message = CASE @ActionTaken
            WHEN N'Returned' THEN N'Returned the ' + @EntryName + N' to the initiator.'
            WHEN N'Approved' THEN N'The ' + @EntryName + N' is approved and completed.'
            WHEN N'Resubmitted' THEN N'The ' + @EntryName + N' was resubmitted to the auditor.'
            ELSE N'The ' + @EntryName + N' was reopened for correction.'
        END;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        SET @Message = LEFT(ERROR_MESSAGE(), 250);
    END CATCH
END
GO

DELETE FROM dbo.FormReviews
WHERE FormKey = N'eod-preparation';
GO

UPDATE dbo.FormReviews
SET OwnerRole = N'DEO'
WHERE FormKey IN (N'uber', N'skip', N'doordash')
  AND OwnerRole <> N'DEO';
GO

UPDATE dbo.FormReviews
SET OwnerRole = N'SSVR'
WHERE FormKey = N'cash-management'
  AND OwnerRole <> N'SSVR';
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'auditor-review')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'auditor-review', N'Auditor review', N'bi-clipboard-data', N'Auditor', N'Index', 15);
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey = N'auditor-review'
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.MenuRoles mr
      WHERE mr.MenuId = m.MenuId
        AND mr.RoleCode = r.RoleCode
  );
GO
