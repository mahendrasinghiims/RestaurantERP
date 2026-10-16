/* FOH and HOH monthly attendance, stored like the payroll-hours sheet. */

IF COL_LENGTH(N'dbo.EmployeeProfiles', N'HouseType') IS NULL
    ALTER TABLE dbo.EmployeeProfiles ADD HouseType NVARCHAR(10) NULL;
GO

IF OBJECT_ID(N'dbo.AttendanceEntries', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AttendanceEntries
    (
        AttendanceId  INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        StoreId       INT            NOT NULL,
        UserId        INT            NOT NULL,
        HouseType     NVARCHAR(10)   NOT NULL,
        WorkDate      DATE           NOT NULL,
        PayrollHours  DECIMAL(5,2)   NULL,
        MealHours     DECIMAL(5,2)   NULL,
        UpdatedBy     INT            NOT NULL,
        UpdatedAt     DATETIME2(0)   NOT NULL CONSTRAINT DF_AttendanceEntries_UpdatedAt DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_AttendanceEntries_Day UNIQUE (StoreId, UserId, WorkDate),
        CONSTRAINT FK_AttendanceEntries_Stores FOREIGN KEY (StoreId) REFERENCES dbo.Stores (StoreId),
        CONSTRAINT FK_AttendanceEntries_Users FOREIGN KEY (UserId) REFERENCES dbo.Users (UserId),
        CONSTRAINT CK_AttendanceEntries_HouseType CHECK (HouseType IN (N'FOH', N'HOH'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AttendanceEntries_Sheet' AND object_id = OBJECT_ID(N'dbo.AttendanceEntries'))
    CREATE INDEX IX_AttendanceEntries_Sheet ON dbo.AttendanceEntries (StoreId, HouseType, WorkDate);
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
        p.IsSiteEmployee, p.IsCashOnly, p.OtHoursLimit, p.HouseType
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
    @HouseType              NVARCHAR(10) = NULL,
    @Success                BIT OUTPUT,
    @Message                NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF @HouseType IS NOT NULL AND @HouseType NOT IN (N'FOH', N'HOH')
    BEGIN
        SET @Message = N'Attendance type must be FOH or HOH.';
        RETURN;
    END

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
            HouseType = @HouseType,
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
            IsSiteEmployee, IsCashOnly, OtHoursLimit, HouseType, UpdatedAt
        )
        VALUES
        (
            @UserId, @EmployeeCode, @SiteAddress, @CountryId, @StateId, @CityId, @DepartmentId, @PostalCode,
            @ImmigrationStatus, @EmergencyContactNo, @StandardRatePerHour, @Tax, @PayrollCompanyId,
            @TerminatedDate, @VacationPayPercent, @HireDate, @ImmigrationExpiryDate, ISNULL(@PayrollStatus, N'Active'),
            @PayrollRate, @OtHoursRate, @PayrollType, @ResidentialAddress, @Sin, @EmergencyContactName,
            @HiringDesignationId, @PayrollDesignationId, @CashRate, @StatHoursRate,
            @IsSiteEmployee, @IsCashOnly, @OtHoursLimit, @HouseType, SYSUTCDATETIME()
        );
    END

    SET @Success = 1;
    SET @Message = N'Employee profile saved.';
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Attendance_Employees
    @StoreId   INT,
    @HouseType NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserId, u.FullName, p.EmployeeCode
    FROM dbo.Users u
    INNER JOIN dbo.EmployeeProfiles p ON p.UserId = u.UserId
    WHERE u.IsActive = 1
      AND u.StoreId = @StoreId
      AND p.HouseType = @HouseType
      AND ISNULL(p.PayrollStatus, N'Active') <> N'Terminated'
    ORDER BY u.FullName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Attendance_Get
    @StoreId   INT,
    @HouseType NVARCHAR(10),
    @Year      INT,
    @Month     INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @From DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @To DATE = DATEADD(MONTH, 1, @From);

    SELECT UserId, WorkDate, PayrollHours, MealHours
    FROM dbo.AttendanceEntries
    WHERE StoreId = @StoreId
      AND HouseType = @HouseType
      AND WorkDate >= @From
      AND WorkDate < @To;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Attendance_Save
    @StoreId   INT,
    @HouseType NVARCHAR(10),
    @Year      INT,
    @Month     INT,
    @Entries   NVARCHAR(MAX),
    @UserId    INT,
    @Success   BIT OUTPUT,
    @Message   NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;

    IF @HouseType NOT IN (N'FOH', N'HOH')
    BEGIN
        SET @Message = N'Attendance type must be FOH or HOH.';
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Stores WHERE StoreId = @StoreId)
    BEGIN
        SET @Message = N'Store was not found.';
        RETURN;
    END

    DECLARE @From DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @To DATE = DATEADD(MONTH, 1, @From);

    DELETE FROM dbo.AttendanceEntries
    WHERE StoreId = @StoreId
      AND HouseType = @HouseType
      AND WorkDate >= @From
      AND WorkDate < @To;

    INSERT INTO dbo.AttendanceEntries (StoreId, UserId, HouseType, WorkDate, PayrollHours, MealHours, UpdatedBy)
    SELECT
        @StoreId,
        j.UserId,
        @HouseType,
        j.WorkDate,
        j.PayrollHours,
        j.MealHours,
        @UserId
    FROM OPENJSON(@Entries)
    WITH
    (
        UserId       INT          '$.userId',
        WorkDate     DATE         '$.workDate',
        PayrollHours DECIMAL(5,2) '$.payrollHours',
        MealHours    DECIMAL(5,2) '$.mealHours'
    ) j
    INNER JOIN dbo.Users u ON u.UserId = j.UserId AND u.StoreId = @StoreId AND u.IsActive = 1
    INNER JOIN dbo.EmployeeProfiles p ON p.UserId = u.UserId AND p.HouseType = @HouseType
    WHERE j.WorkDate >= @From
      AND j.WorkDate < @To
      AND (j.PayrollHours IS NOT NULL OR j.MealHours IS NOT NULL);

    SET @Success = 1;
    SET @Message = N'Attendance saved.';
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'attendance')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'attendance', N'Attendance', N'bi-calendar3', NULL, NULL, 27);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'attendance-foh')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'attendance-foh', N'FOH Attendance', N'bi-person-workspace', N'Attendance', N'Foh', 10);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'attendance-hoh')
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    VALUES (NULL, N'attendance-hoh', N'HOH Attendance', N'bi-cup-hot', N'Attendance', N'Hoh', 20);
GO

UPDATE child
SET ParentMenuId = parent.MenuId
FROM dbo.Menus child
INNER JOIN dbo.Menus parent ON parent.MenuKey = N'attendance'
WHERE child.MenuKey IN (N'attendance-foh', N'attendance-hoh')
  AND ISNULL(child.ParentMenuId, 0) <> parent.MenuId;
GO

INSERT INTO dbo.MenuRoles (MenuId, RoleCode)
SELECT m.MenuId, r.RoleCode
FROM dbo.Menus m
INNER JOIN dbo.Roles r ON r.RoleCode IN (N'DEO', N'SSVR', N'AUDITOR', N'ADMIN', N'SUPERADMIN')
WHERE m.MenuKey IN (N'attendance-foh', N'attendance-hoh')
  AND NOT EXISTS (
      SELECT 1 FROM dbo.MenuRoles mr WHERE mr.MenuId = m.MenuId AND mr.RoleCode = r.RoleCode
  );
GO
