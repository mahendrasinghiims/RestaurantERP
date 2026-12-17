using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class FormReviewRepository
{
    private readonly SqlHelper _sql;

    public FormReviewRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<FormReviewRow?> FindAsync(int storeId, DateTime entryDate, string formKey)
    {
        var table = await _sql.QueryAsync("dbo.usp_FormReview_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@FormKey", formKey, SqlDbType.NVarChar, 40));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<bool> HasAnyAsync(int storeId, DateTime entryDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_FormReview_Exists",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date));
        return table.Rows.Count > 0 && table.Rows[0].Field<bool>("HasReview");
    }

    public async Task<IReadOnlyList<FormReviewRow>> ListAsync(int? storeId, string? ownerRole, string? status)
    {
        var table = await _sql.QueryAsync("dbo.usp_FormReview_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@OwnerRole", string.IsNullOrWhiteSpace(ownerRole) ? null : ownerRole, SqlDbType.NVarChar, 20),
            SqlHelper.P("@Status", string.IsNullOrWhiteSpace(status) ? null : status, SqlDbType.NVarChar, 30));
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<IReadOnlyList<FormReviewRow>> ForDateAsync(int storeId, DateTime entryDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_FormReview_ForDate",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date));
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<IReadOnlyList<FormReviewHistoryRow>> HistoryAsync(int storeId, DateTime entryDate, string? ownerRole)
    {
        var table = await _sql.QueryAsync("dbo.usp_FormReview_History",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@OwnerRole", string.IsNullOrWhiteSpace(ownerRole) ? null : ownerRole, SqlDbType.NVarChar, 20));
        return table.AsEnumerable().Select(row => new FormReviewHistoryRow
        {
            FormReviewHistoryId = row.Field<long>("FormReviewHistoryId"),
            StoreId = row.Field<int>("StoreId"),
            EntryDate = row.Field<DateTime>("EntryDate").Date,
            FormKey = row.Field<string>("FormKey") ?? string.Empty,
            FormName = row.Field<string>("FormName") ?? string.Empty,
            RaisedByName = row.Field<string>("RaisedByName") ?? string.Empty,
            RaisedByRole = row.Field<string>("RaisedByRole") ?? string.Empty,
            Remarks = DataConvert.Get<string?>(row["Remarks"]),
            ActionTaken = row.Field<string>("ActionTaken") ?? string.Empty,
            PreviousStatus = row.Field<string>("PreviousStatus") ?? string.Empty,
            NewStatus = row.Field<string>("NewStatus") ?? string.Empty,
            ActionAt = row.Field<DateTime>("ActionAt")
        }).ToList();
    }

    public Task<(bool Success, string Message)> OpenAsync(
        int storeId,
        DateTime entryDate,
        EntryFormRef form,
        int userId,
        string raisedByName,
        string raisedByRole)
    {
        return ExecuteAsync("dbo.usp_FormReview_Open",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@FormKey", form.Key, SqlDbType.NVarChar, 40),
            SqlHelper.P("@FormName", form.Name, SqlDbType.NVarChar, 80),
            SqlHelper.P("@OwnerRole", form.OwnerRole, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@RaisedByName", raisedByName, SqlDbType.NVarChar, 150),
            SqlHelper.P("@RaisedByRole", raisedByRole, SqlDbType.NVarChar, 20)
        ]);
    }

    public Task<(bool Success, string Message)> ActAsync(
        int storeId,
        DateTime entryDate,
        string formKey,
        int userId,
        string raisedByName,
        string raisedByRole,
        string actionTaken,
        string? remarks)
        => ExecuteAsync("dbo.usp_FormReview_Act",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@FormKey", formKey, SqlDbType.NVarChar, 40),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@RaisedByName", raisedByName, SqlDbType.NVarChar, 150),
            SqlHelper.P("@RaisedByRole", raisedByRole, SqlDbType.NVarChar, 20),
            SqlHelper.P("@ActionTaken", actionTaken, SqlDbType.NVarChar, 40),
            SqlHelper.P("@Remarks", string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(), SqlDbType.NVarChar, 1000)
        ]);

    public Task<(bool Success, string Message)> ActEntryAsync(
        int storeId,
        DateTime entryDate,
        string ownerRole,
        int userId,
        string raisedByName,
        string raisedByRole,
        string actionTaken,
        string? remarks)
        => ExecuteAsync("dbo.usp_FormReview_ActEntry",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@OwnerRole", ownerRole, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@RaisedByName", raisedByName, SqlDbType.NVarChar, 150),
            SqlHelper.P("@RaisedByRole", raisedByRole, SqlDbType.NVarChar, 20),
            SqlHelper.P("@ActionTaken", actionTaken, SqlDbType.NVarChar, 40),
            SqlHelper.P("@Remarks", string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(), SqlDbType.NVarChar, 1000)
        ]);

    private async Task<(bool Success, string Message)> ExecuteAsync(string procedure, SqlParameter[] inputs)
    {
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        var parameters = new SqlParameter[inputs.Length + 2];
        inputs.CopyTo(parameters, 0);
        parameters[^2] = success;
        parameters[^1] = message;
        await _sql.ExecuteWithOutputsAsync(procedure, parameters);
        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static FormReviewRow Map(DataRow row) => new()
    {
        StoreId = row.Field<int>("StoreId"),
        StoreName = row.Field<string>("StoreName") ?? string.Empty,
        EntryDate = row.Field<DateTime>("EntryDate").Date,
        FormKey = row.Field<string>("FormKey") ?? string.Empty,
        FormName = row.Field<string>("FormName") ?? string.Empty,
        OwnerRole = row.Field<string>("OwnerRole") ?? string.Empty,
        Status = row.Field<string>("Status") ?? string.Empty,
        Remarks = DataConvert.Get<string?>(row["LatestRemarks"]),
        UpdatedAt = row.Field<DateTime>("UpdatedAt")
    };
}
