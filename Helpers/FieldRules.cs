using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace RestaurantERP.Helpers;

public static class FieldRules
{
    public const decimal MaxMoney = 99999999.99m;

    public const string MoneyMessage = "Enter a number from -99,999,999.99 to 99,999,999.99 with up to 2 decimal places.";

    public const string PositiveMoneyMessage = "Enter a number from 0 to 99,999,999.99 with up to 2 decimal places.";

    public const string HoursMessage = "Hours must be from 0 to 24 with up to 2 decimal places.";

    public const string DateMessage = "Enter a date between 1 Jan 2000 and 31 Dec 2100.";

    public static bool IsMoney(decimal? amount, bool allowNegative = true)
        => amount is null || IsMoney(amount.Value, allowNegative);

    public static bool IsMoney(decimal amount, bool allowNegative = true)
    {
        if (decimal.Round(amount, 2, MidpointRounding.AwayFromZero) != amount)
        {
            return false;
        }

        var min = allowNegative ? -MaxMoney : 0m;
        return amount >= min && amount <= MaxMoney;
    }

    public static bool IsHours(decimal? hours)
    {
        if (hours is null)
        {
            return true;
        }

        if (decimal.Round(hours.Value, 2, MidpointRounding.AwayFromZero) != hours.Value)
        {
            return false;
        }

        return hours.Value >= 0 && hours.Value <= 24;
    }

    public static bool IsDate(DateTime? date)
        => date is null || (date.Value.Year >= 2000 && date.Value.Year <= 2100);

    public static string BindingMessage(ModelStateDictionary model)
    {
        var text = string.Join(" ", model.Values
            .SelectMany(value => value.Errors)
            .Select(error => error.ErrorMessage)
            .Where(message => !string.IsNullOrWhiteSpace(message))
            .Distinct()
            .Take(3));

        return string.IsNullOrWhiteSpace(text)
            ? "Check the form. Amounts must be numbers with up to 2 decimal places, and dates must be real dates."
            : text;
    }
}

public sealed class MoneyAttribute : ValidationAttribute
{
    public bool AllowNegative { get; set; } = true;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is decimal amount && FieldRules.IsMoney(amount, AllowNegative))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(AllowNegative ? FieldRules.MoneyMessage : FieldRules.PositiveMoneyMessage);
    }
}

public sealed class OptionalDateAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null)
        {
            return ValidationResult.Success;
        }

        if (value is DateTime date && FieldRules.IsDate(date))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult(FieldRules.DateMessage);
    }
}
