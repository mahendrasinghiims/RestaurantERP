/* Save one daily sales or cash reconciliation date without removing the rest of the month. */

CREATE OR ALTER PROCEDURE dbo.usp_DailySales_SaveDay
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

        DELETE FROM dbo.DailySales
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.DailySales
        (
            StoreId, SaleDate, Foc, Dra, Be, Wii, Liqu, Reta, NonFee, AprvProm, Delive, Unassign, G, L, P, UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.Foc, j.Dra, j.Be, j.Wii, j.Liqu, j.Reta, j.NonFee, j.AprvProm, j.Delive, j.Unassign, j.G, j.L, j.P,
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            Foc      DECIMAL(18,2) '$.foc',
            Dra      DECIMAL(18,2) '$.dra',
            Be       DECIMAL(18,2) '$.be',
            Wii      DECIMAL(18,2) '$.wii',
            Liqu     DECIMAL(18,2) '$.liqu',
            Reta     DECIMAL(18,2) '$.reta',
            NonFee   DECIMAL(18,2) '$.nonFee',
            AprvProm DECIMAL(18,2) '$.aprvProm',
            Delive   DECIMAL(18,2) '$.delive',
            Unassign DECIMAL(18,2) '$.unassign',
            G        DECIMAL(18,2) '$.g',
            L        DECIMAL(18,2) '$.l',
            P        DECIMAL(18,2) '$.p'
        ) j
        WHERE COALESCE(j.Foc, j.Dra, j.Be, j.Wii, j.Liqu, j.Reta, j.NonFee, j.AprvProm, j.Delive, j.Unassign, j.G, j.L, j.P) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Daily sales saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_CashReconciliation_SaveDay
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

        DELETE FROM dbo.CashReconciliations
        WHERE StoreId = @StoreId
          AND SaleDate = @SaleDate;

        INSERT INTO dbo.CashReconciliations
        (
            StoreId, SaleDate, TotalSalesPerPcs, Hst, VisaGiftSales, AmexSales, DrSales, McSales, DbSales,
            DineInCash, GiftCard, DoorDash, Skip, Uber, PciCredit, DebitCard, VisaMc, AmexCard,
            GiftCardDeposit, DoorDashDeposit, SkipDeposit, UberDeposit, HstPaid, Tips, GiftCardSales,
            DepositPerPcs, OverShort, PettyCashRec, ChangedPrice, CashRefund, UpdatedBy
        )
        SELECT
            @StoreId,
            @SaleDate,
            j.TotalSalesPerPcs, j.Hst, j.VisaGiftSales, j.AmexSales, j.DrSales, j.McSales, j.DbSales,
            j.DineInCash, j.GiftCard, j.DoorDash, j.Skip, j.Uber, j.PciCredit, j.DebitCard, j.VisaMc, j.AmexCard,
            j.GiftCardDeposit, j.DoorDashDeposit, j.SkipDeposit, j.UberDeposit, j.HstPaid, j.Tips, j.GiftCardSales,
            j.DepositPerPcs, j.OverShort, j.PettyCashRec, j.ChangedPrice, j.CashRefund,
            @UserId
        FROM OPENJSON(@Entry)
        WITH
        (
            TotalSalesPerPcs DECIMAL(18,2) '$.totalSalesPerPcs',
            Hst              DECIMAL(18,2) '$.hst',
            VisaGiftSales    DECIMAL(18,2) '$.visaGiftSales',
            AmexSales        DECIMAL(18,2) '$.amexSales',
            DrSales          DECIMAL(18,2) '$.drSales',
            McSales          DECIMAL(18,2) '$.mcSales',
            DbSales          DECIMAL(18,2) '$.dbSales',
            DineInCash       DECIMAL(18,2) '$.dineInCash',
            GiftCard         DECIMAL(18,2) '$.giftCard',
            DoorDash         DECIMAL(18,2) '$.doorDash',
            Skip             DECIMAL(18,2) '$.skip',
            Uber             DECIMAL(18,2) '$.uber',
            PciCredit        DECIMAL(18,2) '$.pciCredit',
            DebitCard        DECIMAL(18,2) '$.debitCard',
            VisaMc           DECIMAL(18,2) '$.visaMc',
            AmexCard         DECIMAL(18,2) '$.amexCard',
            GiftCardDeposit  DECIMAL(18,2) '$.giftCardDeposit',
            DoorDashDeposit  DECIMAL(18,2) '$.doorDashDeposit',
            SkipDeposit      DECIMAL(18,2) '$.skipDeposit',
            UberDeposit      DECIMAL(18,2) '$.uberDeposit',
            HstPaid          DECIMAL(18,2) '$.hstPaid',
            Tips             DECIMAL(18,2) '$.tips',
            GiftCardSales    DECIMAL(18,2) '$.giftCardSales',
            DepositPerPcs    DECIMAL(18,2) '$.depositPerPcs',
            OverShort        DECIMAL(18,2) '$.overShort',
            PettyCashRec     DECIMAL(18,2) '$.pettyCashRec',
            ChangedPrice     DECIMAL(18,2) '$.changedPrice',
            CashRefund       DECIMAL(18,2) '$.cashRefund'
        ) j
        WHERE COALESCE(
            j.TotalSalesPerPcs, j.Hst, j.VisaGiftSales, j.AmexSales, j.DrSales, j.McSales, j.DbSales,
            j.DineInCash, j.GiftCard, j.DoorDash, j.Skip, j.Uber, j.PciCredit, j.DebitCard, j.VisaMc, j.AmexCard,
            j.GiftCardDeposit, j.DoorDashDeposit, j.SkipDeposit, j.UberDeposit, j.HstPaid, j.Tips, j.GiftCardSales,
            j.DepositPerPcs, j.OverShort, j.PettyCashRec, j.ChangedPrice, j.CashRefund
        ) IS NOT NULL;

        COMMIT;
        SET @Success = 1;
        SET @Message = N'Cash reconciliation saved.';
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Message = ERROR_MESSAGE();
    END CATCH
END
GO
