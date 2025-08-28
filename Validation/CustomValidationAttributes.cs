using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace UserManagementAPI.Validation;

/// <summary>
/// Custom validation attribute to ensure names don't contain numbers or special characters
/// </summary>
public class ValidNameAttribute : ValidationAttribute
{
    private static readonly Regex NameRegex = new(@"^[a-zA-ZÀ-ÿ\s\-'\.]+$", RegexOptions.Compiled);
    
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string name || string.IsNullOrWhiteSpace(name))
        {
            return new ValidationResult("Name is required.");
        }

        name = name.Trim();
        
        if (name.Length < 2)
        {
            return new ValidationResult("Name must be at least 2 characters long.");
        }
        
        if (name.Length > 100)
        {
            return new ValidationResult("Name cannot exceed 100 characters.");
        }

        if (!NameRegex.IsMatch(name))
        {
            return new ValidationResult("Name can only contain letters, spaces, hyphens, apostrophes, and periods.");
        }

        // Check for consecutive special characters
        if (name.Contains("--") || name.Contains("''") || name.Contains("..") || name.Contains("  "))
        {
            return new ValidationResult("Name cannot contain consecutive special characters or spaces.");
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Custom validation attribute for enhanced email validation
/// </summary>
public class ValidEmailAttribute : ValidationAttribute
{
    private static readonly Regex EmailRegex = new(
        @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", 
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    // List of disposable/temporary email domains to reject
    private static readonly HashSet<string> DisposableEmailDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "10minutemail.com", "tempmail.org", "guerrillamail.com", "mailinator.com",
        "throwaway.email", "temp-mail.org", "fakemailgenerator.com"
    };

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string email || string.IsNullOrWhiteSpace(email))
        {
            return new ValidationResult("Email is required.");
        }

        email = email.Trim().ToLowerInvariant();

        if (email.Length > 255)
        {
            return new ValidationResult("Email cannot exceed 255 characters.");
        }

        if (!EmailRegex.IsMatch(email))
        {
            return new ValidationResult("Please enter a valid email address.");
        }

        // Check for disposable email domains
        var domain = email.Split('@')[1];
        if (DisposableEmailDomains.Contains(domain))
        {
            return new ValidationResult("Temporary or disposable email addresses are not allowed.");
        }

        // Additional checks
        if (email.StartsWith('.') || email.EndsWith('.') || email.Contains(".."))
        {
            return new ValidationResult("Email format is invalid.");
        }

        return ValidationResult.Success;
    }
}

/// <summary>
/// Custom validation attribute to check for profanity in text fields
/// </summary>
public class NoProfanityAttribute : ValidationAttribute
{
    // Simple profanity list (in real applications, use a more comprehensive service)
    private static readonly HashSet<string> ProfanityWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "spam", "fake", "test123", "admin", "root", "null", "undefined"
        // Add more words as needed
    };

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is string text && !string.IsNullOrWhiteSpace(text))
        {
            var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            
            foreach (var word in words)
            {
                if (ProfanityWords.Contains(word.Trim()))
                {
                    return new ValidationResult($"The text contains inappropriate content: '{word}'");
                }
            }
        }

        return ValidationResult.Success;
    }
}
