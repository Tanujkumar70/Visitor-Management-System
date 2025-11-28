using System;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Vms.Models.Filters
{
    // === 1. WHITELISTED INPUT ATTRIBUTE (For general text fields) ===
    // Implements a strict whitelist approach for standard text, excluding the apostrophe (').
    public class WhitelistedInputAttribute : ValidationAttribute
    {
        // WHITEMARK: This regex defines the set of allowed characters.
        // The apostrophe (') has been REMOVED from the allowed set.
        // Allowed characters:
        // a-z, A-Z (Letters)
        // 0-9 (Numbers)
        // Space (\s), Period (.), Comma (,), Hyphen (-), Underscore (_), Hash (#)
        private static readonly Regex InvalidCharRegex = new Regex(@"[^a-zA-Z0-9\s\.,\-_#]", RegexOptions.Compiled);

        private const string DefaultErrorMessage =
            "The {0} field contains invalid characters. Only letters, numbers, spaces, and the following symbols are allowed: ., -, _, #";

        public WhitelistedInputAttribute()
        {
            // Use the standard .NET placeholder {0} for the property name.
            ErrorMessage = DefaultErrorMessage;
        }

        // This method is called by the framework to perform validation.
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return ValidationResult.Success; // Allow null; let [Required] handle null check
            }

            if (value is string input)
            {
                if (InvalidCharRegex.IsMatch(input))
                {
                    // Validation failed, format the error message with the property name.
                    string errorMessage = FormatErrorMessage(validationContext.DisplayName);
                    return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
                }
            }

            return ValidationResult.Success;
        }

        // Overrides the base method to insert the property name (name) into the error message template.
        public override string FormatErrorMessage(string name)
        {
            return string.Format(ErrorMessage, name);
        }
    }

    // === 2. STRICT EMAIL VALIDATION ATTRIBUTE (For email address fields) ===
    // No changes here, as emails require specific structure validation.
    public class StrictEmailValidationAttribute : ValidationAttribute
    {
        // A simplified but robust pattern for common email formats.
        private static readonly Regex EmailRegex = new Regex(
            @"^[\w!#$%&'*+\/=?`{|}~^-]+(?:\.[\w!#$%&'*+\/=?`{|}~^-]+)*@(?:[a-zA-Z0-9-]+\.)+[a-zA-Z]{2,6}$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private const string DefaultErrorMessage =
            "The {0} field is not a valid email address. It must be in the format: user@domain.com";

        public StrictEmailValidationAttribute()
        {
            ErrorMessage = DefaultErrorMessage;
        }

        // This method is called by the framework to perform validation.
        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return ValidationResult.Success; // Allow null; let [Required] handle null check
            }

            if (value is string input)
            {
                if (!EmailRegex.IsMatch(input))
                {
                    // Validation failed, format the error message with the property name.
                    string errorMessage = FormatErrorMessage(validationContext.DisplayName);
                    return new ValidationResult(errorMessage, new[] { validationContext.MemberName });
                }
            }

            return ValidationResult.Success;
        }

        // Overrides the base method to insert the property name (name) into the error message template.
        public override string FormatErrorMessage(string name)
        {
            return string.Format(ErrorMessage, name);
        }
    }


    // ----------------------------------------------------------------------
    // 2. LocalPathWhitelistAttribute (NEW, for internal file paths)
    // ----------------------------------------------------------------------
    public class LocalPathWhitelistAttribute : ValidationAttribute
    {
        // Allows letters, numbers, periods, hyphens, underscores, forward slashes (/), and backslashes (\).
        // This supports internal paths like 'assets/photos/user-123.jpg'.
        private static readonly Regex InvalidCharRegex = new Regex(@"[^a-zA-Z0-9\.\-_\/\\\s]", RegexOptions.Compiled);

        protected override ValidationResult IsValid(object value, ValidationContext validationContext)
        {
            if (value == null)
            {
                return ValidationResult.Success; // Allow null for optional fields
            }

            string input = value.ToString() ?? string.Empty;

            // Block attempts at path traversal (e.g., ../../etc)
            if (input.Contains(".."))
            {
                return new ValidationResult(ErrorMessage ??
                    $"The {validationContext.DisplayName} field is invalid. Path traversal sequences (..) are not allowed.");
            }

            if (InvalidCharRegex.IsMatch(input))
            {
                return new ValidationResult(ErrorMessage ??
                    $"The {validationContext.DisplayName} field contains invalid characters for a file path. Only letters, numbers, periods (.), hyphens (-), underscores (_), slashes (/) and backslashes (\\) are allowed.");
            }

            return ValidationResult.Success;
        }
    }
}
