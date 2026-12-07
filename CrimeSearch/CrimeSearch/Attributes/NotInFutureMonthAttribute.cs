using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace CrimeSearch.Attributes
{
    [AttributeUsage(AttributeTargets.Property)]
    public class NotInFutureMonthAttribute : ValidationAttribute
    {
        public NotInFutureMonthAttribute()
            : base("The month cannot be in the future.") { }

        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            // Let [Required] handle empty values
            if (value is null or "")
                return ValidationResult.Success;

            if (!DateTime.TryParseExact(value.ToString(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
                return new ValidationResult("Please enter a valid month.");

            var currentMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

            return month > currentMonth
                ? new ValidationResult(ErrorMessage)
                : ValidationResult.Success;
        }
    }
}
