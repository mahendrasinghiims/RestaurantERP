using System.Data;
using System.Text.Json;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class EodRepository
{
    private readonly SqlHelper _sql;

    public EodRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<(EodPreparationPage Header, bool Found)> GetAsync(int storeId, DateTime eodDate)
    {
        var headerTable = await _sql.QueryAsync("dbo.usp_Eod_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));

        var filesTable = await _sql.QueryAsync("dbo.usp_EodFile_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));

        var salesTable = await _sql.QueryAsync("dbo.usp_EodSale_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));
        var savedSales = salesTable.AsEnumerable().Select(MapSale).ToList();

        var lockedTable = await _sql.QueryAsync("dbo.usp_Eod_IsLocked",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));

        var page = new EodPreparationPage
        {
            StoreId = storeId,
            EodDate = eodDate.Date,
            IsLocked = lockedTable.Rows.Count > 0 && lockedTable.Rows[0].Field<bool>("IsLocked"),
            Files = filesTable.AsEnumerable().Select(MapFile).ToList()
        };

        if (headerTable.Rows.Count == 0)
        {
            page.Sales = EodSaleTypes.Normalize(savedSales);
            return (page, false);
        }

        var row = headerTable.Rows[0];
        page.TotalSale = row.Field<decimal>("TotalSale");
        page.NoSale = row.Field<bool>("NoSale");
        page.GeneralComment = DataConvert.Get<string?>(row["GeneralComment"]);
        page.DocumentsDeclared = row.Field<bool>("DocumentsDeclared");
        page.IsFailure = row.Field<bool>("IsFailure");
        page.Sales = EodSaleTypes.Normalize(savedSales, page.TotalSale, useLegacyTotal: savedSales.Count == 0 && page.TotalSale != 0);
        return (page, true);
    }

    public async Task<IReadOnlyList<string>> GetReportTypesAsync()
    {
        var table = await _sql.QueryAsync("dbo.usp_EodReportType_List");
        return table.AsEnumerable()
            .Select(row => row.Field<string>("ReportName") ?? string.Empty)
            .Where(name => name.Length > 0)
            .ToList();
    }

    public Task<IReadOnlyList<EodAttachmentGroup>> GetAttachmentsAsync(int storeId, DateTime eodDate, bool forSettlement)
        => LoadAttachmentsAsync(storeId, eodDate, forSettlement ? "ShowOnSettlement" : "ShowOnDailySales");

    public Task<IReadOnlyList<EodAttachmentGroup>> GetCashManagementAttachmentsAsync(int storeId, DateTime eodDate)
        => LoadAttachmentsAsync(storeId, eodDate, "ShowOnCashManagement");

    public Task<IReadOnlyList<EodAttachmentGroup>> GetInvoiceAttachmentsAsync(int storeId, DateTime eodDate)
        => LoadNamedAttachmentsAsync(storeId, eodDate, "Purchase Invoice");

    public async Task<IReadOnlyList<DateTime>> ListEnteredDatesAsync(int storeId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntryDate_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));
        return table.AsEnumerable()
            .Select(row => row.Field<DateTime>("EntryDate").Date)
            .Distinct()
            .OrderByDescending(date => date)
            .ToList();
    }

    private async Task<IReadOnlyList<EodAttachmentGroup>> LoadAttachmentsAsync(int storeId, DateTime eodDate, string flag)
    {
        var types = await _sql.QueryAsync("dbo.usp_EodReportType_List");
        var filesTable = await _sql.QueryAsync("dbo.usp_EodFile_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));
        var files = filesTable.AsEnumerable().Select(MapFile).ToList();

        return types.AsEnumerable()
            .Where(row => row.Field<bool>(flag))
            .Select(row =>
            {
                var name = row.Field<string>("ReportName") ?? string.Empty;
                return new EodAttachmentGroup
                {
                    Number = Convert.ToInt32(row["ReportNumber"]),
                    ReportName = name,
                    Files = files.Where(file => string.Equals(file.ReportType, name, StringComparison.OrdinalIgnoreCase)).ToList()
                };
            })
            .ToList();
    }

    private async Task<IReadOnlyList<EodAttachmentGroup>> LoadNamedAttachmentsAsync(int storeId, DateTime eodDate, string reportName)
    {
        var types = await _sql.QueryAsync("dbo.usp_EodReportType_List");
        var filesTable = await _sql.QueryAsync("dbo.usp_EodFile_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date));
        var files = filesTable.AsEnumerable().Select(MapFile).ToList();

        return types.AsEnumerable()
            .Where(row => string.Equals((row.Field<string>("ReportName") ?? string.Empty).Trim(), reportName, StringComparison.OrdinalIgnoreCase))
            .Select(row =>
            {
                var name = row.Field<string>("ReportName") ?? string.Empty;
                return new EodAttachmentGroup
                {
                    Number = Convert.ToInt32(row["ReportNumber"]),
                    ReportName = name,
                    Files = files.Where(file => string.Equals(file.ReportType, name, StringComparison.OrdinalIgnoreCase)).ToList()
                };
            })
            .ToList();
    }

    public async Task<int> CountFilesAsync(int storeId, DateTime eodDate, string reportType)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodFile_Count",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EodDate", eodDate.Date, SqlDbType.Date),
            SqlHelper.P("@ReportType", reportType, SqlDbType.NVarChar, 120));
        return table.Rows.Count == 0 ? 0 : Convert.ToInt32(table.Rows[0][0]);
    }

    public async Task<int> InsertFileAsync(EodFileItem file)
    {
        var id = SqlHelper.Output("@EodFileId", SqlDbType.Int);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_EodFile_Insert",
        [
            SqlHelper.P("@StoreId", file.StoreId, SqlDbType.Int),
            SqlHelper.P("@EodDate", file.EodDate.Date, SqlDbType.Date),
            SqlHelper.P("@ReportType", file.ReportType, SqlDbType.NVarChar, 120),
            SqlHelper.P("@SaleLink", file.SaleLink, SqlDbType.NVarChar, 500),
            SqlHelper.P("@PhysicalName", file.PhysicalName, SqlDbType.NVarChar, 260),
            SqlHelper.P("@Description", file.Description, SqlDbType.NVarChar, 500),
            SqlHelper.P("@WebUrl", file.WebUrl, SqlDbType.NVarChar, 1000),
            SqlHelper.P("@CreatedBy", file.CreatedBy, SqlDbType.Int),
            id
        ]);
        return Convert.ToInt32(id.Value);
    }

    public async Task<EodFileItem?> GetFileAsync(int eodFileId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodFile_GetById",
            SqlHelper.P("@EodFileId", eodFileId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : MapFile(table.Rows[0]);
    }

    public async Task<EodFileItem?> GetBySaleLinkAsync(string saleLink)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodFile_GetByLink",
            SqlHelper.P("@SaleLink", saleLink, SqlDbType.NVarChar, 500));
        return table.Rows.Count == 0 ? null : MapFile(table.Rows[0]);
    }

    public Task<int> DeleteFileAsync(int eodFileId, int storeId)
        => _sql.ExecuteAsync("dbo.usp_EodFile_Delete",
            SqlHelper.P("@EodFileId", eodFileId, SqlDbType.Int),
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));

    public async Task<(bool Success, string Message, int EodId)> SaveAsync(EodSaveInput input, int userId)
    {
        var eodId = SqlHelper.Output("@EodId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        var sales = JsonSerializer.Serialize(input.Sales.Select(line => new
        {
            line.SaleType,
            line.SortOrder,
            line.NetSale,
            line.Gst,
            line.Pst
        }));
        await _sql.ExecuteWithOutputsAsync("dbo.usp_Eod_Save",
        [
            SqlHelper.P("@StoreId", input.StoreId, SqlDbType.Int),
            SqlHelper.P("@EodDate", input.EodDate.Date, SqlDbType.Date),
            SqlHelper.P("@TotalSale", input.TotalSale, SqlDbType.Decimal),
            SqlHelper.P("@NoSale", input.NoSale, SqlDbType.Bit),
            SqlHelper.P("@GeneralComment", input.GeneralComment, SqlDbType.NVarChar, 1000),
            SqlHelper.P("@DocumentsDeclared", input.DocumentsDeclared, SqlDbType.Bit),
            SqlHelper.P("@IsFailure", input.IsFailure, SqlDbType.Bit),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@Sales", sales, SqlDbType.NVarChar, -1),
            eodId, success, message
        ]);

        return (
            Convert.ToBoolean(success.Value),
            Convert.ToString(message.Value) ?? string.Empty,
            eodId.Value is DBNull or null ? 0 : Convert.ToInt32(eodId.Value));
    }

    private static EodSaleLine MapSale(DataRow row) => new()
    {
        SaleType = row.Field<string>("SaleType") ?? string.Empty,
        SortOrder = row.Field<int>("SortOrder"),
        NetSale = row.Field<decimal>("NetSale"),
        Gst = row.Field<decimal>("Gst"),
        Pst = row.Field<decimal>("Pst")
    };

    private static EodFileItem MapFile(DataRow row) => new()
    {
        EodFileId = row.Field<int>("EodFileId"),
        StoreId = row.Field<int>("StoreId"),
        EodDate = row.Field<DateTime>("EodDate"),
        ReportType = row.Field<string>("ReportType")!,
        SaleLink = row.Field<string>("SaleLink")!,
        PhysicalName = row.Field<string>("PhysicalName")!,
        Description = DataConvert.Get<string?>(row["Description"]),
        WebUrl = DataConvert.Get<string?>(row["WebUrl"]),
        CreatedBy = row.Field<int>("CreatedBy"),
        CreatedAt = row.Field<DateTime>("CreatedAt")
    };
}
