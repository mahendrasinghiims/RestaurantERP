/* Payroll company master procedures for the existing dbo.tbl_PayrollCompany table. */

CREATE OR ALTER PROCEDURE dbo.usp_PayrollCompany_GetAll
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        PayrollCompany AS CompanyId,
        PayrollCompanyId AS CompanyCode,
        PayrollCompanyName AS CompanyName,
        GSTNumber AS GstNumber,
        PSTNumber AS PstNumber,
        Address,
        City,
        ProvinceName AS Province,
        PostalCode,
        PhoneNo AS Phone,
        EMail AS Email,
        PayrollNumber,
        TypeOfCompany AS CompanyType,
        CorporateBusinessNumber,
        RegistrationDate
    FROM dbo.tbl_PayrollCompany
    ORDER BY PayrollCompanyName;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_PayrollCompany_GetById
    @CompanyId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        PayrollCompany AS CompanyId,
        PayrollCompanyId AS CompanyCode,
        PayrollCompanyName AS CompanyName,
        GSTNumber AS GstNumber,
        PSTNumber AS PstNumber,
        Address,
        City,
        ProvinceName AS Province,
        PostalCode,
        PhoneNo AS Phone,
        EMail AS Email,
        PayrollNumber,
        TypeOfCompany AS CompanyType,
        CorporateBusinessNumber,
        RegistrationDate
    FROM dbo.tbl_PayrollCompany
    WHERE PayrollCompany = @CompanyId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_PayrollCompany_Save
    @CompanyId               INT,
    @CompanyCode             VARCHAR(20),
    @CompanyName             VARCHAR(100),
    @GstNumber               VARCHAR(50),
    @PstNumber               VARCHAR(50),
    @Address                 VARCHAR(200),
    @City                    VARCHAR(50),
    @Province                VARCHAR(50),
    @PostalCode              VARCHAR(50),
    @Phone                   VARCHAR(50),
    @Email                   VARCHAR(50),
    @PayrollNumber           VARCHAR(50),
    @CompanyType             VARCHAR(50),
    @CorporateBusinessNumber VARCHAR(50),
    @RegistrationDate        DATE,
    @NewCompanyId            INT OUTPUT,
    @Success                 BIT OUTPUT,
    @Message                 NVARCHAR(250) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Success = 0;
    SET @NewCompanyId = @CompanyId;

    IF EXISTS (
        SELECT 1
        FROM dbo.tbl_PayrollCompany
        WHERE PayrollCompanyId = @CompanyCode
          AND PayrollCompany <> ISNULL(@CompanyId, 0)
    )
    BEGIN
        SET @Message = N'Company code already exists.';
        RETURN;
    END

    IF @CompanyId IS NULL OR @CompanyId = 0
    BEGIN
        INSERT INTO dbo.tbl_PayrollCompany
        (
            PayrollCompanyId, PayrollCompanyName, GSTNumber, PSTNumber, Address, City,
            ProvinceName, PostalCode, PhoneNo, EMail, PayrollNumber, TypeOfCompany,
            CorporateBusinessNumber, RegistrationDate
        )
        VALUES
        (
            @CompanyCode, @CompanyName, @GstNumber, @PstNumber, @Address, @City,
            @Province, @PostalCode, @Phone, @Email, @PayrollNumber, @CompanyType,
            @CorporateBusinessNumber, @RegistrationDate
        );
        SET @NewCompanyId = SCOPE_IDENTITY();
        SET @Message = N'Payroll company created.';
    END
    ELSE
    BEGIN
        UPDATE dbo.tbl_PayrollCompany
        SET PayrollCompanyId = @CompanyCode,
            PayrollCompanyName = @CompanyName,
            GSTNumber = @GstNumber,
            PSTNumber = @PstNumber,
            Address = @Address,
            City = @City,
            ProvinceName = @Province,
            PostalCode = @PostalCode,
            PhoneNo = @Phone,
            EMail = @Email,
            PayrollNumber = @PayrollNumber,
            TypeOfCompany = @CompanyType,
            CorporateBusinessNumber = @CorporateBusinessNumber,
            RegistrationDate = @RegistrationDate
        WHERE PayrollCompany = @CompanyId;

        IF @@ROWCOUNT = 0
        BEGIN
            SET @Message = N'Payroll company not found.';
            RETURN;
        END
        SET @Message = N'Payroll company updated.';
    END

    SET @Success = 1;
END
GO

IF OBJECT_ID(N'dbo.Menus', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Menus WHERE MenuKey = N'admin-payroll')
BEGIN
    INSERT INTO dbo.Menus (ParentMenuId, MenuKey, Title, Icon, ControllerName, ActionName, SortOrder)
    SELECT p.MenuId, N'admin-payroll', N'Payroll companies', N'bi-building', N'PayrollCompanies', N'Index', 30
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
    WHERE m.MenuKey = N'admin-payroll'
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.MenuRoles mr
          WHERE mr.MenuId = m.MenuId
            AND mr.RoleCode = N'ADMIN'
      );
END
GO
