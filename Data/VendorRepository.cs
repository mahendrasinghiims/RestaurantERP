using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class VendorRepository
{
    private readonly SqlHelper _sql;

    public VendorRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<Vendor>> GetAllAsync(bool activeOnly = true)
    {
        var table = await _sql.QueryAsync("dbo.usp_Vendor_GetAll",
            SqlHelper.P("@ActiveOnly", activeOnly, SqlDbType.Bit));
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<Vendor?> GetByIdAsync(int vendorId)
    {
        var table = await _sql.QueryAsync("dbo.usp_Vendor_GetById",
            SqlHelper.P("@VendorId", vendorId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<(bool Success, string Message, int VendorId)> SaveAsync(Vendor vendor)
    {
        var newId = SqlHelper.Output("@NewVendorId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_Vendor_Save",
        [
            SqlHelper.P("@VendorId", vendor.VendorId, SqlDbType.Int),
            SqlHelper.P("@VendorCode", vendor.VendorCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@VendorName", vendor.VendorName, SqlDbType.NVarChar, 120),
            SqlHelper.P("@Address", vendor.Address, SqlDbType.NVarChar, 250),
            SqlHelper.P("@IsActive", vendor.IsActive, SqlDbType.Bit),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value));
    }

    private static Vendor Map(DataRow row) => new()
    {
        VendorId = row.Field<int>("VendorId"),
        VendorCode = row.Field<string>("VendorCode")!,
        VendorName = row.Field<string>("VendorName")!,
        Address = DataConvert.Get<string?>(row["Address"]),
        IsActive = row.Field<bool>("IsActive")
    };
}
