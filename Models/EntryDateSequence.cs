namespace RestaurantERP.Models;

public sealed class EntryDateSequence
{
    public static EntryDateSequence Unset { get; } = new(null, null);

    public EntryDateSequence(DateTime? initialDate, DateTime? nextDate)
    {
        InitialDate = initialDate?.Date;
        NextDate = nextDate?.Date;
    }

    public DateTime? InitialDate { get; }

    public DateTime? NextDate { get; }

    public bool HasStart => InitialDate is not null && NextDate is not null;

    public bool Allows(DateTime entryDate)
        => HasStart
           && entryDate.Date >= InitialDate!.Value
           && entryDate.Date <= NextDate!.Value;

    public bool CanView(DateTime entryDate)
        => HasStart && entryDate.Date <= NextDate!.Value;

    public string ViewOnlyNote
        => $"Previously saved data is shown and cannot be changed. Data entry continues from {NextDate:dd MMM yyyy}.";

    public string Guidance
    {
        get
        {
            if (!HasStart)
            {
                return "Choose the initial data entry date. After that, DEO and SSVR complete each following day in order and cannot skip a date.";
            }

            var initial = InitialDate!.Value.ToString("dd MMM yyyy");
            var next = NextDate!.Value.ToString("dd MMM yyyy");
            var viewing = " Earlier saved dates can be opened to view the data already entered.";
            return InitialDate == NextDate
                ? $"Initial data entry date is {initial}. Finish this date before opening the next day.{viewing}"
                : $"Initial data entry date is {initial}. Complete each day in order. The next date is {next}.{viewing}";
        }
    }

    public string BlockMessage(DateTime requested)
    {
        var initial = InitialDate!.Value.ToString("dd MMM yyyy");
        var next = NextDate!.Value.ToString("dd MMM yyyy");
        return requested.Date < InitialDate
            ? $"Data entry starts on {initial}. Open {next} next."
            : $"Complete each date in order from {initial}. Finish {next} before opening {requested:dd MMM yyyy}.";
    }
}
