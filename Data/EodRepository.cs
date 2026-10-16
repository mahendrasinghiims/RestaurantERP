using System.Data;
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
            return (page, false);
        }

        var row = headerTable.Rows[0];
        page.TotalSale = row.Field<decimal>("TotalSale");
        page.NoSale = row.Field<bool>("NoSale");
        page.GeneralComment = DataConvert.Get<string?>(row["GeneralComment"]);
        page.DocumentsDeclared = row.Field<bool>("DocumentsDeclared");
        page.IsFailure = row.Field<bool>("IsFailure");
        return (page, true);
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
            eodId, success, message
        ]);

        return (
            Convert.ToBoolean(success.Value),
            Convert.ToString(message.Value) ?? string.Empty,
            eodId.Value is DBNull or null ? 0 : Convert.ToInt32(eodId.Value));
    }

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
