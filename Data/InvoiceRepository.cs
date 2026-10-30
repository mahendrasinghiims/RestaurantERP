using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class InvoiceRepository
{
    private readonly SqlHelper _sql;

    public InvoiceRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<EodInvoiceListItem>> ListAsync(int storeId, DateTime receiptDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodInvoice_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@ReceiptDate", receiptDate.Date, SqlDbType.Date));

        return table.AsEnumerable().Select(row => new EodInvoiceListItem
        {
            EodInvoiceId = row.Field<int>("EodInvoiceId"),
            ReceiptNo = row.Field<string>("ReceiptNo") ?? string.Empty,
            InvoiceNo = DataConvert.Get<string?>(row["InvoiceNo"]),
            EodFileId = DataConvert.Get<int?>(row["EodFileId"]),
            VendorName = DataConvert.Get<string?>(row["VendorName"]),
            InvoiceAmount = row.IsNull("InvoiceAmount") ? null : row.Field<decimal>("InvoiceAmount"),
            InvoiceGstAmount = row.IsNull("InvoiceGstAmount") ? null : row.Field<decimal>("InvoiceGstAmount")
        }).ToList();
    }

    public async Task<(EodInvoiceEntry Entry, int StoreId)?> GetAsync(int invoiceId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodInvoice_Get",
            SqlHelper.P("@EodInvoiceId", invoiceId, SqlDbType.Int));
        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return (new EodInvoiceEntry
        {
            EodInvoiceId = row.Field<int>("EodInvoiceId"),
            ReceiptNo = row.Field<string>("ReceiptNo") ?? string.Empty,
            ReceiptDate = row.Field<DateTime>("ReceiptDate"),
            InvoiceNo = DataConvert.Get<string?>(row["InvoiceNo"]),
            InvoiceDate = DataConvert.Get<DateTime?>(row["InvoiceDate"]),
            DeliveryDocumentNo = DataConvert.Get<string?>(row["DeliveryDocumentNo"]),
            DeliveryDate = DataConvert.Get<DateTime?>(row["DeliveryDate"]),
            VendorId = DataConvert.Get<int?>(row["VendorId"]),
            EodFileId = DataConvert.Get<int?>(row["EodFileId"]),
            Address = DataConvert.Get<string?>(row["Address"]),
            InvoiceAmount = Money(row, "InvoiceAmount"),
            InvoiceGstAmount = Money(row, "InvoiceGstAmount"),
            CheckedByUserId = DataConvert.Get<int?>(row["CheckedByUserId"]),
            VerifiedByUserId = DataConvert.Get<int?>(row["VerifiedByUserId"])
        }, row.Field<int>("StoreId"));
    }

    public async Task<string> NextReceiptNoAsync(int storeId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EodInvoice_NextReceiptNo",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));
        return table.Rows.Count == 0 ? string.Empty : Convert.ToString(table.Rows[0]["ReceiptNo"]) ?? string.Empty;
    }

    public async Task<(bool Success, string Message, int InvoiceId)> SaveAsync(int storeId, EodInvoiceEntry entry, int userId)
    {
        var newId = SqlHelper.Output("@NewInvoiceId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_EodInvoice_Save",
        [
            SqlHelper.P("@EodInvoiceId", entry.EodInvoiceId, SqlDbType.Int),
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@ReceiptDate", entry.ReceiptDate.Date, SqlDbType.Date),
            SqlHelper.P("@InvoiceNo", entry.InvoiceNo, SqlDbType.NVarChar, 40),
            SqlHelper.P("@InvoiceDate", entry.InvoiceDate?.Date, SqlDbType.Date),
            SqlHelper.P("@DeliveryDocumentNo", entry.DeliveryDocumentNo, SqlDbType.NVarChar, 40),
            SqlHelper.P("@DeliveryDate", entry.DeliveryDate?.Date, SqlDbType.Date),
            SqlHelper.P("@VendorId", entry.VendorId, SqlDbType.Int),
            SqlHelper.P("@Address", entry.Address, SqlDbType.NVarChar, 250),
            SqlHelper.P("@EodFileId", entry.EodFileId, SqlDbType.Int),
            SqlHelper.P("@InvoiceAmount", entry.InvoiceAmount, SqlDbType.Decimal),
            SqlHelper.P("@InvoiceGstAmount", entry.InvoiceGstAmount, SqlDbType.Decimal),
            SqlHelper.P("@CheckedByUserId", entry.CheckedByUserId, SqlDbType.Int),
            SqlHelper.P("@VerifiedByUserId", entry.VerifiedByUserId, SqlDbType.Int),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value));
    }

    private static decimal? Money(DataRow row, string column)
        => row.IsNull(column) ? null : row.Field<decimal>(column);
}
