using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class PayrollCompanyRepository
{
    private readonly SqlHelper _sql;

    public PayrollCompanyRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<PayrollCompany>> GetAllAsync()
    {
        var table = await _sql.QueryAsync("dbo.usp_PayrollCompany_GetAll");
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<PayrollCompany?> GetByIdAsync(int companyId)
    {
        var table = await _sql.QueryAsync("dbo.usp_PayrollCompany_GetById",
            SqlHelper.P("@CompanyId", companyId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<(bool Success, string Message, int CompanyId)> SaveAsync(PayrollCompany company)
    {
        var newId = SqlHelper.Output("@NewCompanyId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_PayrollCompany_Save",
        [
            SqlHelper.P("@CompanyId", company.CompanyId, SqlDbType.Int),
            SqlHelper.P("@CompanyCode", company.CompanyCode, SqlDbType.VarChar, 20),
            SqlHelper.P("@CompanyName", company.CompanyName, SqlDbType.VarChar, 100),
            SqlHelper.P("@GstNumber", company.GstNumber, SqlDbType.VarChar, 50),
            SqlHelper.P("@PstNumber", company.PstNumber, SqlDbType.VarChar, 50),
            SqlHelper.P("@Address", company.Address, SqlDbType.VarChar, 200),
            SqlHelper.P("@City", company.City, SqlDbType.VarChar, 50),
            SqlHelper.P("@Province", company.Province, SqlDbType.VarChar, 50),
            SqlHelper.P("@PostalCode", company.PostalCode, SqlDbType.VarChar, 50),
            SqlHelper.P("@Phone", company.Phone, SqlDbType.VarChar, 50),
            SqlHelper.P("@Email", company.Email, SqlDbType.VarChar, 50),
            SqlHelper.P("@PayrollNumber", company.PayrollNumber, SqlDbType.VarChar, 50),
            SqlHelper.P("@CompanyType", company.CompanyType, SqlDbType.VarChar, 50),
            SqlHelper.P("@CorporateBusinessNumber", company.CorporateBusinessNumber, SqlDbType.VarChar, 50),
            SqlHelper.P("@RegistrationDate", company.RegistrationDate, SqlDbType.Date),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value));
    }

    private static PayrollCompany Map(DataRow row)
    {
        var registered = row.Field<DateTime?>("RegistrationDate");
        if (registered is { Year: <= 1900 })
        {
            registered = null;
        }

        return new PayrollCompany
        {
            CompanyId = row.Field<int>("CompanyId"),
            CompanyCode = row.Field<string>("CompanyCode") ?? string.Empty,
            CompanyName = row.Field<string>("CompanyName") ?? string.Empty,
            GstNumber = BlankToNull(DataConvert.Get<string?>(row["GstNumber"])),
            PstNumber = BlankToNull(DataConvert.Get<string?>(row["PstNumber"])),
            Address = BlankToNull(DataConvert.Get<string?>(row["Address"])),
            City = BlankToNull(DataConvert.Get<string?>(row["City"])),
            Province = BlankToNull(DataConvert.Get<string?>(row["Province"])),
            PostalCode = BlankToNull(DataConvert.Get<string?>(row["PostalCode"])),
            Phone = BlankToNull(DataConvert.Get<string?>(row["Phone"])),
            Email = BlankToNull(DataConvert.Get<string?>(row["Email"])),
            PayrollNumber = BlankToNull(DataConvert.Get<string?>(row["PayrollNumber"])),
            CompanyType = BlankToNull(DataConvert.Get<string?>(row["CompanyType"])),
            CorporateBusinessNumber = BlankToNull(DataConvert.Get<string?>(row["CorporateBusinessNumber"])),
            RegistrationDate = registered
        };
    }

    private static string? BlankToNull(string? value)
        => string.IsNullOrWhiteSpace(value) || value == "0" ? null : value.Trim();
}
