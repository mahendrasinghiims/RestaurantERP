using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class StoreRepository
{
    private readonly SqlHelper _sql;

    public StoreRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<Store>> GetAllAsync(bool activeOnly = true)
    {
        var table = await _sql.QueryAsync("dbo.usp_Store_GetAll",
            SqlHelper.P("@ActiveOnly", activeOnly, SqlDbType.Bit));
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<Store?> GetByIdAsync(int storeId)
    {
        var table = await _sql.QueryAsync("dbo.usp_Store_GetById",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<(bool Success, string Message, int StoreId)> SaveAsync(Store store)
    {
        var newId = SqlHelper.Output("@NewStoreId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_Store_Save",
        [
            SqlHelper.P("@StoreId", store.StoreId, SqlDbType.Int),
            SqlHelper.P("@StoreCode", store.StoreCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@StoreName", store.StoreName, SqlDbType.NVarChar, 120),
            SqlHelper.P("@Address", store.Address, SqlDbType.NVarChar, 250),
            SqlHelper.P("@City", store.City, SqlDbType.NVarChar, 80),
            SqlHelper.P("@IsActive", store.IsActive, SqlDbType.Bit),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value));
    }

    private static Store Map(DataRow row) => new()
    {
        StoreId = row.Field<int>("StoreId"),
        StoreCode = row.Field<string>("StoreCode")!,
        StoreName = row.Field<string>("StoreName")!,
        Address = DataConvert.Get<string?>(row["Address"]),
        City = DataConvert.Get<string?>(row["City"]),
        IsActive = row.Field<bool>("IsActive")
    };
}
