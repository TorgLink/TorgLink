namespace TorgLink.Avalonia.Services;

internal enum UserPasswordPolicyError
{
    Empty,
    TooShort,
    InvalidCharacter,
    MissingUppercase,
    MissingLetter,
    MissingDigit
}

internal static class UserPasswordPolicy
{
    private const int MinLength = 8;
    public const string AllowedSpecialCharacters = "~!@#$%^&*()\\|/,.<>";

    private static readonly HashSet<char> Specials = new(AllowedSpecialCharacters);

    public static bool TryValidate(string? password, out UserPasswordPolicyError? error)
    {
        if (string.IsNullOrEmpty(password))
        {
            error = UserPasswordPolicyError.Empty;
            return false;
        }

        if (password.Length < MinLength)
        {
            error = UserPasswordPolicyError.TooShort;
            return false;
        }

        var hasUpper = false;
        var hasLetter = false;
        var hasDigit = false;
        foreach (var c in password)
        {
            switch (c)
            {
                case >= 'A' and <= 'Z':
                    hasUpper = true;
                    hasLetter = true;
                    break;
                case >= 'a' and <= 'z':
                    hasLetter = true;
                    break;
                case >= '0' and <= '9':
                    hasDigit = true;
                    break;
                default:
                    if (!Specials.Contains(c))
                    {
                        error = UserPasswordPolicyError.InvalidCharacter;
                        return false;
                    }

                    break;
            }
        }

        if (!hasUpper)
        {
            error = UserPasswordPolicyError.MissingUppercase;
            return false;
        }

        if (!hasLetter)
        {
            error = UserPasswordPolicyError.MissingLetter;
            return false;
        }

        if (!hasDigit)
        {
            error = UserPasswordPolicyError.MissingDigit;
            return false;
        }

        error = null;
        return true;
    }

    public static string Describe(UserPasswordPolicyError error) => error switch
    {
        UserPasswordPolicyError.Empty => "Password is required.",
        UserPasswordPolicyError.TooShort => $"Password must be at least {MinLength} characters.",
        UserPasswordPolicyError.InvalidCharacter =>
            $"Password contains a character outside letters, digits, and {AllowedSpecialCharacters}.",
        UserPasswordPolicyError.MissingUppercase => "Password needs an uppercase letter.",
        UserPasswordPolicyError.MissingLetter => "Password needs a letter.",
        UserPasswordPolicyError.MissingDigit => "Password needs a digit.",
        _ => "Invalid password."
    };
}
