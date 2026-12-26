using Aegis.Review.Rules;

namespace Aegis.Review.Tests;

public class LoginRulesTests
{
    private static readonly LoginUser[] Users =
    [
        new() { Name = "Anna Berger", Password = "right" },
        new() { Name = "Jonas Keller", Password = null },   // no password in the settings
    ];

    [Theory]
    [InlineData("Anna Berger", "right", true)]
    [InlineData(" anna berger ", "right", true)]
    [InlineData("Anna Berger", "wrong", false)]
    [InlineData("Anna Berger", "Right", false)]
    [InlineData("Anna Berger", "", false)]
    [InlineData("Anna Berger", null, false)]
    [InlineData("Nobody", "right", false)]
    [InlineData(null, null, false)]
    [InlineData("Jonas Keller", "", false)]
    [InlineData("Jonas Keller", null, false)]
    public void Only_the_right_name_and_password_find_the_user(string? name, string? password, bool found) =>
        Assert.Equal(found, LoginRules.Find(Users, name, password) is not null);

    [Theory]
    [InlineData("/review/123", "/review/123")]
    [InlineData("/", "/")]
    [InlineData(null, "/review")]
    [InlineData("", "/review")]
    [InlineData("https://evil.example", "/review")]
    [InlineData("//evil.example", "/review")]
    [InlineData("/\\evil.example", "/review")]
    [InlineData("/\t/evil.example", "/review")]
    public void After_the_login_only_pages_of_this_app(string? url, string expected) =>
        Assert.Equal(expected, LoginRules.SafeReturnUrl(url));
}
