using LinkSpace.Api.Auth;

namespace LinkSpace.Api.Tests;

public sealed class AuthLogicTests
{
    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("first.last+tag@sub.example.com", true)]
    [InlineData("", false)]
    [InlineData("user @example.com", false)]
    [InlineData("user@@example.com", false)]
    [InlineData("user@example", false)]
    [InlineData("user@example..com", false)]
    public void EmailAddressValidator_ValidatesEmailFormat(string email, bool expected)
    {
        Assert.Equal(expected, EmailAddressValidator.IsValid(email));
    }

    [Fact]
    public void PasswordHasher_VerifiesOnlyTheOriginalPassword()
    {
        var (hash, salt) = PasswordHasher.Hash("correct horse battery staple");

        Assert.True(PasswordHasher.Verify("correct horse battery staple", hash, salt));
        Assert.False(PasswordHasher.Verify("wrong password", hash, salt));
    }

    [Fact]
    public void PasswordHasher_RejectsMalformedEncodedValues()
    {
        Assert.False(PasswordHasher.Verify("password", "not-base64", "also-not-base64"));
    }
}
