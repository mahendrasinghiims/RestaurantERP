namespace RestaurantERP.Models;

public static class AttendanceTypes
{
    public const string Foh = "FOH";
    public const string Hoh = "HOH";

    public static bool IsValid(string? houseType)
        => houseType is Foh or Hoh;

    public static string Title(string houseType)
        => houseType == Hoh ? "HOH Attendance" : "FOH Attendance";

    public static string PayrollHeading(string houseType)
        => houseType == Hoh ? "HOH payroll hours" : "Front staff + management payroll hours";
}

public class AttendanceEmployee
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }

    public string SheetName
    {
        get
        {
            var name = FullName.Trim();
            if (name.Contains(','))
            {
                return name.ToUpperInvariant();
            }

            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                return name.ToUpperInvariant();
            }

            return $"{parts[^1]}, {string.Join(' ', parts[..^1])}".ToUpperInvariant();
        }
    }
}

public class AttendanceEntry
{
    public int Index { get; set; }
    public int UserId { get; set; }
    public DateTime WorkDate { get; set; }
    public decimal? PayrollHours { get; set; }
    public decimal? MealHours { get; set; }
}

public class AttendanceDayRow
{
    public DateTime WorkDate { get; set; }
    public IReadOnlyList<AttendanceEntry> Cells { get; set; } = [];
}

public class AttendanceSheetPage
{
    public string HouseType { get; set; } = AttendanceTypes.Foh;
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public IReadOnlyList<AttendanceEmployee> Employees { get; set; } = [];
    public IReadOnlyList<AttendanceDayRow> Days { get; set; } = [];

    public string Period => $"{Year:0000}-{Month:00}";

    public string ActionName => HouseType == AttendanceTypes.Hoh ? "Hoh" : "Foh";
}

public class AttendanceSaveInput
{
    public string HouseType { get; set; } = AttendanceTypes.Foh;
    public int StoreId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public List<AttendanceEntry> Cells { get; set; } = [];
}
