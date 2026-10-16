using System.Data;
using Microsoft.Data.SqlClient;

namespace RestaurantERP.Data;

public class SqlHelper
{
    private readonly string _connectionString;

    public SqlHelper(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");
    }

    public SqlConnection CreateConnection() => new(_connectionString);

    public static SqlParameter P(string name, object? value, SqlDbType type, int? size = null)
    {
        var parameter = size.HasValue
            ? new SqlParameter(name, type, size.Value)
            : new SqlParameter(name, type);
        parameter.Value = value ?? DBNull.Value;
        if (type == SqlDbType.Decimal)
        {
            parameter.Precision = 18;
            parameter.Scale = 2;
        }
        return parameter;
    }

    public static SqlParameter Output(string name, SqlDbType type, int size = 0)
    {
        var parameter = size > 0
            ? new SqlParameter(name, type, size)
            : new SqlParameter(name, type);
        parameter.Direction = ParameterDirection.Output;
        return parameter;
    }

    public async Task<DataTable> QueryAsync(string procedure, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = CreateCommand(connection, procedure, parameters);
        var table = new DataTable();
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        table.Load(reader);
        return table;
    }

    public async Task<(DataTable First, DataTable Second)> QueryTwoAsync(string procedure, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = CreateCommand(connection, procedure, parameters);
        await connection.OpenAsync();
        var set = new DataSet();
        using var adapter = new Microsoft.Data.SqlClient.SqlDataAdapter(command);
        adapter.Fill(set);
        var first = set.Tables.Count > 0 ? set.Tables[0] : new DataTable();
        var second = set.Tables.Count > 1 ? set.Tables[1] : new DataTable();
        return (first, second);
    }

    public async Task<int> ExecuteAsync(string procedure, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = CreateCommand(connection, procedure, parameters);
        await connection.OpenAsync();
        return await command.ExecuteNonQueryAsync();
    }

    public async Task ExecuteWithOutputsAsync(string procedure, SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = CreateCommand(connection, procedure, parameters);
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    public async Task<DataTable> QueryTextAsync(string sql, params SqlParameter[] parameters)
    {
        await using var connection = CreateConnection();
        await using var command = new SqlCommand(sql, connection)
        {
            CommandType = CommandType.Text
        };
        if (parameters.Length > 0)
        {
            command.Parameters.AddRange(parameters);
        }

        var table = new DataTable();
        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        table.Load(reader);
        return table;
    }

    private static SqlCommand CreateCommand(SqlConnection connection, string procedure, SqlParameter[] parameters)
    {
        var command = new SqlCommand(procedure, connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        if (parameters.Length > 0)
        {
            command.Parameters.AddRange(parameters);
        }
        return command;
    }
}
