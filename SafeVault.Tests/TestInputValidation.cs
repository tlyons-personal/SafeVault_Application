using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using SafeVault.Web.Models;

namespace SafeVault.Tests;

[TestFixture]
public class TestInputValidation
{
    [Test]
    public void Username_Should_Reject_SQLInjection()
    {
        var user = new User
        {
            Username = "admin';DROP TABLE Users--",
            Email = "test@test.com"
        };

        var regex =
            System.Text.RegularExpressions.Regex.IsMatch(
                user.Username,
                @"^[a-zA-Z0-9_-]+$");

        regex.Should().BeFalse();
    }

    [Test]
    public void Username_Should_Reject_XSS()
    {
        var user = new User
        {
            Username = "<script>alert('hack')</script>",
            Email = "test@test.com"
        };

        var regex =
            System.Text.RegularExpressions.Regex.IsMatch(
                user.Username,
                @"^[a-zA-Z0-9_-]+$");

        regex.Should().BeFalse();
    }

    [Test]
    public void Email_Should_Reject_Invalid_Address()
    {
        var user = new User
        {
            Username = "ToddAdmin",
            Email = "bad-email"
        };

        var validator = 
            new System.ComponentModel.DataAnnotations.EmailAddressAttribute();

        validator.IsValid(user.Email)
            .Should()
            .BeFalse();
    }
}
