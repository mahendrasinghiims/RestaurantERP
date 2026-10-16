/* Common master for employee-profile role, department, and payroll designation. */

CREATE OR ALTER PROCEDURE dbo.usp_CommonMaster_GetAll
    @MasterType NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    IF @MasterType = N'ROLE'
    BEGIN
        SELECT
            RoleId AS Id,
            RoleCode AS Code,
            RoleName AS Name,
            Description,
            CAST(NULL AS INT) AS DepartmentId,
            CAST(NULL AS NVARCHAR(100)) AS DepartmentName
        FROM dbo.Roles
        ORDER BY RoleName;
        RETURN;
    END

    IF @MasterType = N'DEPARTMENT'
    BEGIN
        SELECT
            DepartmentId AS Id,
            CAST(ShortName AS NVARCHAR(50)) AS Code,
            CAST(DepartmentName AS NVARCHAR(100)) AS Name,
            CAST(NULL AS NVARCHAR(250)) AS Description,
            CAST(NULL AS INT) AS DepartmentId,
            CAST(NULL AS NVARCHAR(100)) AS DepartmentName
        FROM dbo.tbl_Department
        ORDER BY DepartmentName;
        RETURN;
    END

    SELECT
        d.DesignationId AS Id,
        CAST(d.ShortName AS NVARCHAR(50)) AS Code,
        CAST(d.DesignationName AS NVARCHAR(100)) AS Name,
        CAST(NULL AS NVARCHAR(250)) AS Description,
        d.DepartmentId,
        CAST(dept.DepartmentName AS NVARCHAR(100)) AS DepartmentName
    FROM dbo.tbl_Designation d
    LEFT JOIN dbo.tbl_Department dept ON dept.DepartmentId = d.DepartmentId
    ORDER BY d.DesignationName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CommonMaster_GetById
    @MasterType NVARCHAR(30),
    @Id         INT
AS
BEGIN
    SET NOCOUNT ON;

    IF @MasterType = N'ROLE'
    BEGIN
        SELECT
            RoleId AS Id,
            RoleCode AS Code,
            RoleName AS Name,
            Description,
            CAST(NULL AS INT) AS DepartmentId,
            CAST(NULL AS NVARCHAR(100)) AS DepartmentName
        FROM dbo.Roles
        WHERE RoleId = @Id;
        RETURN;
    END

    IF @MasterType = N'DEPARTMENT'
    BEGIN
        SELECT
            DepartmentId AS Id,
            CAST(ShortName AS NVARCHAR(50)) AS Code,
            CAST(DepartmentName AS NVARCHAR(100)) AS Name,
            CAST(NULL AS NVARCHAR(250)) AS Description,
            CAST(NULL AS INT) AS DepartmentId,
            CAST(NULL AS NVARCHAR(100)) AS DepartmentName
        FROM dbo.tbl_Department
        WHERE DepartmentId = @Id;
        RETURN;
    END

    SELECT
        d.DesignationId AS Id,
        CAST(d.ShortName AS NVARCHAR(50)) AS Code,
        CAST(d.DesignationName AS NVARCHAR(100)) AS Name,
        CAST(NULL AS NVARCHAR(250)) AS Description,
        d.DepartmentId,
        CAST(dept.DepartmentName AS NVARCHAR(100)) AS DepartmentName
    FROM dbo.tbl_Designation d
    LEFT JOIN dbo.tbl_Department dept ON dept.DepartmentId = d.DepartmentId
    WHERE d.DesignationId = @Id;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CommonMaster_Save
    @MasterType   NVARCHAR(30),
    @Id           INT,
    @Code         NVARCHAR(50),
    @Name         NVARCHAR(120),
    @Description  NVARCHAR(250),
    @DepartmentId INT,
    @NewId        INT OUTPUT,
    @Success      BIT OUTPUT,
    @Message      NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewId = ISNULL(@Id, 0);
    SET @Name = LTRIM(RTRIM(ISNULL(@Name, N'')));
    SET @Code = NULLIF(LTRIM(RTRIM(ISNULL(@Code, N''))), N'');
    SET @Description = NULLIF(LTRIM(RTRIM(ISNULL(@Description, N''))), N'');

    IF @Name = N''
    BEGIN
        SET @Message = N'Name is required.';
        RETURN;
    END

    BEGIN TRY
        IF @MasterType = N'ROLE'
        BEGIN
            IF LEN(@Name) > 80
            BEGIN
                SET @Message = N'Role name cannot exceed 80 characters.';
                RETURN;
            END

            IF @Id IS NULL OR @Id = 0
            BEGIN
                SET @Code = UPPER(@Code);
                IF @Code IS NULL OR LEN(@Code) < 2 OR LEN(@Code) > 20 OR @Code LIKE N'%[^A-Z0-9]%'
                BEGIN
                    SET @Message = N'Role code must be 2 to 20 letters or numbers.';
                    RETURN;
                END

                IF EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleCode = @Code)
                BEGIN
                    SET @Message = N'Role code already exists.';
                    RETURN;
                END

                INSERT INTO dbo.Roles (RoleCode, RoleName, Description)
                VALUES (@Code, @Name, @Description);
                SET @NewId = SCOPE_IDENTITY();
                SET @Message = N'Role created.';
            END
            ELSE
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleId = @Id)
                BEGIN
                    SET @Message = N'Role not found.';
                    RETURN;
                END

                UPDATE dbo.Roles
                SET RoleName = @Name,
                    Description = @Description
                WHERE RoleId = @Id;
                SET @Message = N'Role updated.';
            END
        END
        ELSE IF @MasterType = N'DEPARTMENT'
        BEGIN
            IF LEN(@Name) > 100
            BEGIN
                SET @Message = N'Department name cannot exceed 100 characters.';
                RETURN;
            END

            IF @Code IS NOT NULL AND LEN(@Code) > 50
            BEGIN
                SET @Message = N'Short name cannot exceed 50 characters.';
                RETURN;
            END

            IF EXISTS (
                SELECT 1
                FROM dbo.tbl_Department
                WHERE DepartmentName = @Name
                  AND DepartmentId <> ISNULL(@Id, 0)
            )
            BEGIN
                SET @Message = N'Department name already exists.';
                RETURN;
            END

            IF @Id IS NULL OR @Id = 0
            BEGIN
                BEGIN TRAN;
                SELECT @NewId = ISNULL(MAX(DepartmentId), 0) + 1
                FROM dbo.tbl_Department WITH (UPDLOCK, HOLDLOCK);

                INSERT INTO dbo.tbl_Department (DepartmentId, DepartmentName, ShortName)
                VALUES (@NewId, @Name, @Code);
                COMMIT;
                SET @Message = N'Department created.';
            END
            ELSE
            BEGIN
                UPDATE dbo.tbl_Department
                SET DepartmentName = @Name,
                    ShortName = @Code
                WHERE DepartmentId = @Id;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @Message = N'Department not found.';
                    RETURN;
                END
                SET @Message = N'Department updated.';
            END
        END
        ELSE IF @MasterType = N'PAYROLL_DESIGNATION'
        BEGIN
            IF @DepartmentId IS NULL OR @DepartmentId = 0
               OR NOT EXISTS (SELECT 1 FROM dbo.tbl_Department WHERE DepartmentId = @DepartmentId)
            BEGIN
                SET @Message = N'Select a department from the department master.';
                RETURN;
            END

            IF LEN(@Name) > 100
            BEGIN
                SET @Message = N'Payroll designation cannot exceed 100 characters.';
                RETURN;
            END

            IF @Code IS NOT NULL AND LEN(@Code) > 50
            BEGIN
                SET @Message = N'Short name cannot exceed 50 characters.';
                RETURN;
            END

            IF EXISTS (
                SELECT 1
                FROM dbo.tbl_Designation
                WHERE DepartmentId = @DepartmentId
                  AND DesignationName = @Name
                  AND DesignationId <> ISNULL(@Id, 0)
            )
            BEGIN
                SET @Message = N'This payroll designation already exists for the department.';
                RETURN;
            END

            IF @Id IS NULL OR @Id = 0
            BEGIN
                BEGIN TRAN;
                SELECT @NewId = ISNULL(MAX(DesignationId), 0) + 1
                FROM dbo.tbl_Designation WITH (UPDLOCK, HOLDLOCK);

                INSERT INTO dbo.tbl_Designation (DesignationId, DesignationName, ShortName, DepartmentId)
                VALUES (@NewId, @Name, @Code, @DepartmentId);
                COMMIT;
                SET @Message = N'Payroll designation created.';
            END
            ELSE
            BEGIN
                UPDATE dbo.tbl_Designation
                SET DesignationName = @Name,
                    ShortName = @Code,
                    DepartmentId = @DepartmentId
                WHERE DesignationId = @Id;

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @Message = N'Payroll designation not found.';
                    RETURN;
                END
                SET @Message = N'Payroll designation updated.';
            END
        END
        ELSE
        BEGIN
            SET @Message = N'Unknown master type.';
            RETURN;
        END

        SET @Success = 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Success = 0;
        SET @NewId = ISNULL(@Id, 0);
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CommonMaster_Delete
    @MasterType NVARCHAR(30),
    @Id         INT,
    @Success    BIT OUTPUT,
    @Message    NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF @MasterType = N'ROLE'
    BEGIN
        DECLARE @RoleCode NVARCHAR(20);
        SELECT @RoleCode = RoleCode FROM dbo.Roles WHERE RoleId = @Id;

        IF @RoleCode IS NULL
        BEGIN
            SET @Message = N'Role not found.';
            RETURN;
        END

        IF UPPER(@RoleCode) IN (N'DEO', N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
        BEGIN
            SET @Message = N'System roles cannot be deleted.';
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.Users WHERE RoleId = @Id)
        BEGIN
            SET @Message = N'This role is assigned to an employee and cannot be deleted.';
            RETURN;
        END

        DELETE FROM dbo.MenuRoles WHERE RoleCode = @RoleCode;
        DELETE FROM dbo.Roles WHERE RoleId = @Id;
        SET @Message = N'Role deleted.';
    END
    ELSE IF @MasterType = N'DEPARTMENT'
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.tbl_Department WHERE DepartmentId = @Id)
        BEGIN
            SET @Message = N'Department not found.';
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.tbl_Designation WHERE DepartmentId = @Id)
        BEGIN
            SET @Message = N'This department has payroll designations and cannot be deleted.';
            RETURN;
        END

        IF OBJECT_ID(N'dbo.EmployeeProfiles', N'U') IS NOT NULL
           AND EXISTS (SELECT 1 FROM dbo.EmployeeProfiles WHERE DepartmentId = @Id)
        BEGIN
            SET @Message = N'This department is used on an employee profile and cannot be deleted.';
            RETURN;
        END

        DELETE FROM dbo.tbl_Department WHERE DepartmentId = @Id;
        SET @Message = N'Department deleted.';
    END
    ELSE IF @MasterType = N'PAYROLL_DESIGNATION'
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.tbl_Designation WHERE DesignationId = @Id)
        BEGIN
            SET @Message = N'Payroll designation not found.';
            RETURN;
        END

        DECLARE @DesignationKey NVARCHAR(20) = CAST(@Id AS NVARCHAR(20));
        IF OBJECT_ID(N'dbo.EmployeeProfiles', N'U') IS NOT NULL
           AND EXISTS (
                SELECT 1
                FROM dbo.EmployeeProfiles
                WHERE HiringDesignationId = @DesignationKey
                   OR PayrollDesignationId = @DesignationKey
           )
        BEGIN
            SET @Message = N'This payroll designation is used on an employee profile and cannot be deleted.';
            RETURN;
        END

        DELETE FROM dbo.tbl_Designation WHERE DesignationId = @Id;
        SET @Message = N'Payroll designation deleted.';
    END
    ELSE
    BEGIN
        SET @Message = N'Unknown master type.';
        RETURN;
    END

    SET @Success = 1;
END
GO

IF OBJECT_ID(N'dbo.Menus', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'admin-common')
BEGIN
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    SELECT p.MenuId, N'admin-common', N'Common masters', N'bi-collection', N'CommonMasters', N'Index', 40
    FROM dbo.Menus p
    WHERE p.MenuKey = N'admin';
END
GO

IF OBJECT_ID(N'dbo.MenuRoles', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
    SELECT m.MenuId, N'ADMIN'
    FROM dbo.Menus m
    INNER JOIN dbo.Roles r ON r.RoleCode = N'ADMIN'
    WHERE m.MenuKey = N'admin-common'
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.MenuRoles mr
          WHERE mr.MenuId = m.MenuId
            AND mr.RoleCode = N'ADMIN'
      );
END
GO
