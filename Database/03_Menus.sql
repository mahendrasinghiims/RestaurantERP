/* Role-based navigation. Safe to run more than once. */

IF OBJECT_ID(N'dbo.Menus', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Menus
    (
        MenuId         INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ParentMenuId   INT           NULL,
        MenuKey        NVARCHAR(40)  NOT NULL,
        Title          NVARCHAR(80)  NOT NULL,
        Icon           NVARCHAR(40)  NULL,
        ControllerName NVARCHAR(50)  NULL,
        ActionName     NVARCHAR(50)  NULL,
        SortOrder      INT           NOT NULL CONSTRAINT DF_Menus_SortOrder DEFAULT (0),
        IsActive       BIT           NOT NULL CONSTRAINT DF_Menus_IsActive DEFAULT (1),
        CONSTRAINT UQ_Menus_MenuKey UNIQUE (MenuKey),
        CONSTRAINT FK_Menus_Parent FOREIGN KEY (ParentMenuId) REFERENCES dbo.Menus (MenuId)
    );
END
GO

IF OBJECT_ID(N'dbo.MenuRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.MenuRoles
    (
        MenuId   INT          NOT NULL,
        RoleCode NVARCHAR(20) NOT NULL,
        CONSTRAINT PK_MenuRoles PRIMARY KEY (MenuId, RoleCode),
        CONSTRAINT FK_MenuRoles_Menus FOREIGN KEY (MenuId) REFERENCES dbo.Menus (MenuId),
        CONSTRAINT FK_MenuRoles_Roles FOREIGN KEY (RoleCode) REFERENCES dbo.Roles (RoleCode)
    );
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Menu_GetByRole
    @RoleCode NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Visible AS
    (
        SELECT m.MenuId, m.ParentMenuId
        FROM dbo.Menus m
        INNER JOIN dbo.MenuRoles mr ON mr.MenuId = m.MenuId
        WHERE m.IsActive = 1
          AND mr.RoleCode = @RoleCode

        UNION ALL

        SELECT parent.MenuId, parent.ParentMenuId
        FROM dbo.Menus parent
        INNER JOIN Visible child ON child.ParentMenuId = parent.MenuId
        WHERE parent.IsActive = 1
    )
    SELECT DISTINCT
        m.MenuId,
        m.ParentMenuId,
        m.MenuKey,
        m.Title,
        m.Icon,
        m.ControllerName,
        m.ActionName,
        m.SortOrder
    FROM dbo.Menus m
    INNER JOIN Visible v ON v.MenuId = m.MenuId
    ORDER BY m.SortOrder, m.Title;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus)
BEGIN
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES
        (NULL, N'dashboard', N'Dashboard', N'bi-grid-1x2', N'Dashboard', N'Index', 10),
        (NULL, N'reports', N'Daily reports', N'bi-journal-text', NULL, NULL, 20),
        (NULL, N'reports-list', N'All reports', N'bi-list-ul', N'DailyReport', N'Index', 10),
        (NULL, N'reports-new', N'New report', N'bi-plus-circle', N'DailyReport', N'Create', 20),
        (NULL, N'admin', N'Administration', N'bi-gear', NULL, NULL, 30),
        (NULL, N'admin-users', N'Employees', N'bi-people', N'Users', N'Index', 10),
        (NULL, N'admin-stores', N'Stores', N'bi-shop', N'Stores', N'Index', 20),
        (NULL, N'audit-trail', N'Audit trail', N'bi-shield-check', N'Audit', N'Index', 40);

    UPDATE child
    SET ParentMenuId = parent.MenuId
    FROM dbo.Menus child
    INNER JOIN (VALUES
        (N'reports-list', N'reports'),
        (N'reports-new', N'reports'),
        (N'admin-users', N'admin'),
        (N'admin-stores', N'admin')
    ) map (ChildKey, ParentKey) ON child.MenuKey = map.ChildKey
    INNER JOIN dbo.Menus parent ON parent.MenuKey = map.ParentKey;

    INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
    SELECT m.MenuId, grantRow.RoleCode
    FROM (VALUES
        (N'dashboard', N'DEO'),
        (N'dashboard', N'SSVR'),
        (N'dashboard', N'AUDITOR'),
        (N'dashboard', N'ADMIN'),
        (N'dashboard', N'SUPERADMIN'),
        (N'reports-list', N'DEO'),
        (N'reports-list', N'SSVR'),
        (N'reports-list', N'AUDITOR'),
        (N'reports-list', N'ADMIN'),
        (N'reports-list', N'SUPERADMIN'),
        (N'reports-new', N'DEO'),
        (N'reports-new', N'SSVR'),
        (N'reports-new', N'ADMIN'),
        (N'reports-new', N'SUPERADMIN'),
        (N'admin-users', N'ADMIN'),
        (N'admin-stores', N'ADMIN'),
        (N'audit-trail', N'AUDITOR'),
        (N'audit-trail', N'ADMIN'),
        (N'audit-trail', N'SUPERADMIN')
    ) grantRow (MenuKey, RoleCode)
    INNER JOIN dbo.Menus m ON m.MenuKey = grantRow.MenuKey
    INNER JOIN dbo.Roles r ON r.RoleCode = grantRow.RoleCode;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod', N'EOD', N'bi-moon-stars', NULL, NULL, 25);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-invoice')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-invoice', N'Invoice', N'bi-receipt', N'Eod', N'Invoice', 10);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-preparation')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-preparation', N'EOD Preparation', N'bi-clipboard-check', N'Eod', N'Preparation', 20);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'eod-discount')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'eod-discount', N'Discount summary', N'bi-percent', N'DiscountSummary', N'Index', 30);
GO

UPDATE child
SET ParentMenuId = parent.MenuId
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
WHERE child.MenuKey IN (N'eod-invoice', N'eod-preparation', N'eod-discount')
  AND ISNULL(child.ParentMenuId, 0) <> parent.MenuId;
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey IN (N'eod-invoice', N'eod-preparation', N'eod-discount')
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MenuRoles mr
      WHERE mr.MenuId = m.MenuId
        AND mr.RoleCode = r.RoleCode
  );
GO
