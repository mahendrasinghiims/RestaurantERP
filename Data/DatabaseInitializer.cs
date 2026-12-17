using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class DatabaseInitializer
{
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<DatabaseInitializer> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        var app = _configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is not configured.");

        //await ExecuteScriptAsync(app, Path.Combine(_environment.ContentRootPath, "Database", "02_Schema.sql"));
        await SeedLookupsAsync(app);
        await SeedAdminAsync(app);
        await EnsureMenusAsync(app);
        await EnsurePayrollCompaniesAsync(app);
        await EnsureCommonMastersAsync(app);
        await EnsureEodPreparationAsync(app);
        await EnsureEodSalesAsync(app);
        await EnsureEodReportTypesAsync(app);
        await EnsureAttendanceAsync(app);
        await EnsureDailySalesAsync(app);
        await EnsureCashReconciliationAsync(app);
        await EnsureEntryDayAsync(app);
        await EnsureDiscountSummaryAsync(app);
        await EnsureSettlementAsync(app);
        await EnsureCashManagementAsync(app);
        await EnsureInvoicesAsync(app);
        await MoveDailyEntryMenusUnderEodAsync(app);
        await EnsureRoleWorkflowAsync(app);
        await EnsureFormReviewAsync(app);
        await EnsureUberAsync(app);
        await EnsureSkipAsync(app);
        await EnsureDoorDashAsync(app);
    }

    private async Task SeedLookupsAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand("dbo.usp_Seed_LookupData", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }

    private async Task SeedAdminAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using (var check = new SqlCommand(@"
            SELECT COUNT(1)
            FROM dbo.Users u
            INNER JOIN dbo.Roles r ON r.RoleId = u.RoleId
            WHERE r.RoleCode = N'ADMIN';", connection))
        {
            var count = Convert.ToInt32(await check.ExecuteScalarAsync());
            if (count > 0)
            {
                return;
            }
        }

        int adminRoleId;
        await using (var roleCmd = new SqlCommand("SELECT RoleId FROM dbo.Roles WHERE RoleCode = N'ADMIN'", connection))
        {
            adminRoleId = Convert.ToInt32(await roleCmd.ExecuteScalarAsync());
        }

        await using var insert = new SqlCommand(@"
            INSERT INTO dbo.Users (Username, PasswordHash, FullName, Email, RoleId, StoreId, IsActive)
            VALUES (@Username, @PasswordHash, @FullName, @Email, @RoleId, NULL, 1);", connection);
        insert.Parameters.AddWithValue("@Username", "admin");
        insert.Parameters.AddWithValue("@PasswordHash", PasswordHelper.Hash("Admin@123"));
        insert.Parameters.AddWithValue("@FullName", "System Admin");
        insert.Parameters.AddWithValue("@Email", "admin@restauranterp.local");
        insert.Parameters.AddWithValue("@RoleId", adminRoleId);
        await insert.ExecuteNonQueryAsync();

        _logger.LogInformation("Seeded the Admin login account.");
    }

    private async Task EnsureMenusAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "03_Menus.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Menu script was not found at {ScriptPath}. The sidebar will use the built-in menu.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Menu schema was not applied. The sidebar will use the built-in menu.");
        }
    }

    private async Task EnsurePayrollCompaniesAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "04_PayrollCompany.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Payroll company script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Payroll company master was not applied.");
        }
    }

    private async Task EnsureCommonMastersAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "07_CommonMaster.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Common master script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Common master was not applied.");
        }
    }

    private async Task EnsureEodPreparationAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "05_EodPreparation.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("EOD preparation script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "EOD preparation schema was not applied.");
        }
    }

    private async Task EnsureEodSalesAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "18_EodSales.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("EOD sales script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "EOD sales were not applied.");
        }
    }

    private async Task EnsureEodReportTypesAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "13_EodReportTypes.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("EOD report type script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "EOD report types were not applied.");
        }
    }

    private async Task EnsureAttendanceAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "06_Attendance.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Attendance script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Attendance schema was not applied.");
        }
    }

    private async Task EnsureDailySalesAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "08_DailySales.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Daily sales script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Daily sales schema was not applied.");
        }
    }

    private async Task EnsureCashReconciliationAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "09_CashReconciliation.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Cash reconciliation script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cash reconciliation schema was not applied.");
        }
    }

    private async Task EnsureEntryDayAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "10_EntryDay.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Entry day script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Entry day save procedures were not applied.");
        }
    }

    private async Task EnsureDiscountSummaryAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "11_DiscountSummary.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Discount summary script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Discount summary schema was not applied.");
        }
    }

    private async Task EnsureSettlementAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "12_Settlement.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Settlement script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Settlement schema was not applied.");
        }
    }

    private async Task EnsureCashManagementAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "14_CashManagement.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Cash management script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cash management schema was not applied.");
        }
    }

    private async Task EnsureInvoicesAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "15_Invoice.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Invoice script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
            await ExecuteScriptAsync(connectionString, Path.Combine(_environment.ContentRootPath, "Database", "17_VendorMaster.sql"));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Invoice schema was not applied.");
        }
    }

    private async Task EnsureRoleWorkflowAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "16_RoleWorkflow.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Role workflow script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Role workflow was not applied.");
        }
    }

    private async Task EnsureFormReviewAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "19_FormReview.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Form review script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Form review workflow was not applied.");
        }
    }

    private async Task EnsureUberAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "20_Uber.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Uber script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Uber schema was not applied.");
        }
    }

    private async Task EnsureSkipAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "21_Skip.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("Skip script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Skip schema was not applied.");
        }
    }

    private async Task EnsureDoorDashAsync(string connectionString)
    {
        var scriptPath = Path.Combine(_environment.ContentRootPath, "Database", "22_DoorDash.sql");
        if (!File.Exists(scriptPath))
        {
            _logger.LogWarning("DoorDash script was not found at {ScriptPath}.", scriptPath);
            return;
        }

        try
        {
            await ExecuteScriptAsync(connectionString, scriptPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "DoorDash schema was not applied.");
        }
    }

    private async Task MoveDailyEntryMenusUnderEodAsync(string connectionString)
    {
        const string sql = """
            UPDATE child
            SET ParentMenuId = parent.MenuId,
                SortOrder = CASE child.MenuKey WHEN N'reports-sales' THEN 12 ELSE 14 END
            FROM dbo.Menus child
            INNER JOIN dbo.Menus parent ON parent.MenuKey = N'eod'
            WHERE child.MenuKey IN (N'reports-sales', N'reports-cash');
            """;

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await using var command = new SqlCommand(sql, connection);
            await connection.OpenAsync();
            await command.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Daily sales and cash reconciliation were not moved under EOD.");
        }
    }

    private async Task ExecuteScriptAsync(string connectionString, string scriptPath)
    {
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException("SQL script not found.", scriptPath);
        }

        var script = await File.ReadAllTextAsync(scriptPath);
        var batches = SplitBatches(script);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        foreach (var batch in batches)
        {
            if (string.IsNullOrWhiteSpace(batch))
            {
                continue;
            }

            await using var command = new SqlCommand(batch, connection)
            {
                CommandTimeout = 120
            };
            await command.ExecuteNonQueryAsync();
        }
    }

    private static IEnumerable<string> SplitBatches(string script)
    {
        var batches = new List<string>();
        using var reader = new StringReader(script);
        var current = new System.Text.StringBuilder();
        while (reader.ReadLine() is { } line)
        {
            if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
            {
                batches.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.AppendLine(line);
        }

        if (current.Length > 0)
        {
            batches.Add(current.ToString());
        }

        return batches;
    }
}
