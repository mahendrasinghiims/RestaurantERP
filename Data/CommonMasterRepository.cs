using System.Data;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class CommonMasterRepository
{
    private readonly SqlHelper _sql;

    public CommonMasterRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<CommonMasterEntry>> GetAllAsync(string masterType)
    {
        var table = await _sql.QueryAsync("dbo.usp_CommonMaster_GetAll",
            SqlHelper.P("@MasterType", masterType, SqlDbType.NVarChar, 30));
        return table.AsEnumerable().Select(row => Map(row, masterType)).ToList();
    }

    public async Task<CommonMasterEntry?> GetByIdAsync(string masterType, int id)
    {
        var table = await _sql.QueryAsync("dbo.usp_CommonMaster_GetById",
            SqlHelper.P("@MasterType", masterType, SqlDbType.NVarChar, 30),
            SqlHelper.P("@Id", id, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0], masterType);
    }

    public async Task<(bool Success, string Message, int Id)> SaveAsync(CommonMasterEntry entry)
    {
        var newId = SqlHelper.Output("@NewId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_CommonMaster_Save",
        [
            SqlHelper.P("@MasterType", entry.MasterType, SqlDbType.NVarChar, 30),
            SqlHelper.P("@Id", entry.Id, SqlDbType.Int),
            SqlHelper.P("@Code", entry.Code, SqlDbType.NVarChar, 50),
            SqlHelper.P("@Name", entry.Name, SqlDbType.NVarChar, 120),
            SqlHelper.P("@Description", entry.Description, SqlDbType.NVarChar, 250),
            SqlHelper.P("@DepartmentId", entry.DepartmentId, SqlDbType.Int),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value ?? 0));
    }

    public async Task<(bool Success, string Message)> DeleteAsync(string masterType, int id)
    {
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_CommonMaster_Delete",
        [
            SqlHelper.P("@MasterType", masterType, SqlDbType.NVarChar, 30),
            SqlHelper.P("@Id", id, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static CommonMasterEntry Map(DataRow row, string masterType)
    {
        return new CommonMasterEntry
        {
            MasterType = masterType,
            Id = row.Field<int>("Id"),
            Code = BlankToNull(row.Field<string?>("Code")),
            Name = row.Field<string>("Name") ?? string.Empty,
            Description = BlankToNull(row.Field<string?>("Description")),
            DepartmentId = row.Field<int?>("DepartmentId"),
            DepartmentName = BlankToNull(row.Field<string?>("DepartmentName"))
        };
    }

    private static string? BlankToNull(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
