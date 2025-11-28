using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace VmsUi.Filters
{
    /// <summary>
    /// Custom Validation Attribute for strict security checks (NFR1).
    /// Enforces that input strings do not contain characters commonly used in XSS/Injection attacks.
    /// Disallowed characters: <, >, {, }, &, ", '
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
    public class StrictInputValidationAttribute : ValidationAttribute
    {
        // Centralized Regular Expression definition
        private const string StrictInputRegexPattern = @"^[^<>{}&""']+$";
        private static readonly Regex StrictInputRegex = new Regex(StrictInputRegexPattern, RegexOptions.Compiled);

        public StrictInputValidationAttribute()
        {
            // Centralized Error Message
            ErrorMessage = "Input contains invalid characters (<, >, {, }, &, \" or '). Please remove them.";
        }

        /// <summary>
        /// Performs the validation check.
        /// </summary>
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value == null)
            {
                // If the property is optional (not marked with [Required]) and null, it's valid.
                return ValidationResult.Success;
            }

            if (value is string input)
            {
                if (StrictInputRegex.IsMatch(input))
                {
                    return ValidationResult.Success;
                }
                else
                {
                    // Validation failed: the input contains disallowed characters.
                    return new ValidationResult(ErrorMessage, new[] { validationContext.MemberName! });
                }
            }

            // If the attribute is mistakenly applied to a non-string type, we should fail validation.
            return new ValidationResult($"The {nameof(StrictInputValidationAttribute)} can only be applied to string properties.");
        }
    }
}
