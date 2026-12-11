namespace LinkSpace.Api.Auth;

internal static class EmailAddressValidator
{
    public static bool IsValid(string? email)
    {
        if (string.IsNullOrEmpty(email) || email.Length > 254 || email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var atIndex = email.IndexOf('@');
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
        {
            return false;
        }

        var domain = email[(atIndex + 1)..];
        var domainParts = domain.Split('.');
        return domainParts.Length >= 2 && domainParts.All(part => part.Length > 0);
    }
}
