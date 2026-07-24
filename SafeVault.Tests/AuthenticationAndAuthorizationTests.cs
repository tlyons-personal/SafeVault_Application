using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using SafeVault.Web.Models;
using SafeVault.Web.Pages.Account;
using SafeVault.Web.Pages.Admin;
using SafeVault.Web.Pages.Users;

namespace SafeVault.Tests;

[TestFixture]
public class AuthenticationAndAuthorizationTests
{
    [Test]
    public async Task Login_WithInvalidCredentials_ShouldReturnPageAndShowInvalidAttempt()
    {
        var model = CreateLoginModel(Microsoft.AspNetCore.Identity.SignInResult.Failed, "user@safevault.local");

        var result = await model.OnPostAsync();

        Assert.That(result, Is.InstanceOf<PageResult>());
        Assert.That(model.ModelState[string.Empty]!.Errors.Any(e => e.ErrorMessage == "Invalid login attempt."), Is.True);
    }

    [Test]
    public async Task Login_WhenAccountLockedOut_ShouldReturnPageAndShowLockoutMessage()
    {
        var model = CreateLoginModel(Microsoft.AspNetCore.Identity.SignInResult.LockedOut, "locked@safevault.local");

        var result = await model.OnPostAsync();

        Assert.That(result, Is.InstanceOf<PageResult>());
        Assert.That(model.ModelState[string.Empty]!.Errors.Any(e => e.ErrorMessage == "This account is locked. Try again later."), Is.True);
    }

    [Test]
    public void AdminDashboard_ShouldDenyAnonymousUser()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        var authorized = IsAuthorizedForPage(typeof(DashboardModel), anonymous);

        Assert.That(authorized, Is.False);
    }

    [Test]
    public void AdminDashboard_ShouldDenyAnalystRole()
    {
        var analyst = BuildPrincipal("Analyst");

        var authorized = IsAuthorizedForPage(typeof(DashboardModel), analyst);

        Assert.That(authorized, Is.False);
    }

    [Test]
    public void AdminDashboard_ShouldAllowAdminRole()
    {
        var admin = BuildPrincipal("Admin");

        var authorized = IsAuthorizedForPage(typeof(DashboardModel), admin);

        Assert.That(authorized, Is.True);
    }

    [TestCase("Admin", true)]
    [TestCase("Analyst", true)]
    [TestCase("User", true)]
    [TestCase("Guest", false)]
    public void UsersList_ShouldEnforceRoleAccess(string role, bool expectedAccess)
    {
        var principal = BuildPrincipal(role);

        var authorized = IsAuthorizedForPage(typeof(UsersListModel), principal);

        Assert.That(authorized, Is.EqualTo(expectedAccess));
    }

    [TestCase("Admin", true)]
    [TestCase("Analyst", true)]
    [TestCase("User", true)]
    [TestCase("Guest", false)]
    public void Search_ShouldEnforceRoleAccess(string role, bool expectedAccess)
    {
        var principal = BuildPrincipal(role);

        var authorized = IsAuthorizedForPage(typeof(SearchModel), principal);

        Assert.That(authorized, Is.EqualTo(expectedAccess));
    }

    [TestCase("Admin", true)]
    [TestCase("Analyst", false)]
    [TestCase("User", false)]
    public void Create_ShouldOnlyAllowAdminRole(string role, bool expectedAccess)
    {
        var principal = BuildPrincipal(role);

        var authorized = IsAuthorizedForPage(typeof(CreateModel), principal);

        Assert.That(authorized, Is.EqualTo(expectedAccess));
    }

    private static ClaimsPrincipal BuildPrincipal(params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "test-user") };
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
    }

    private static bool IsAuthorizedForPage(Type pageModelType, ClaimsPrincipal principal)
    {
        var authorizeAttributes = pageModelType
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>()
            .ToList();

        if (authorizeAttributes.Count == 0)
        {
            return true;
        }

        if (principal.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        foreach (var attribute in authorizeAttributes)
        {
            if (string.IsNullOrWhiteSpace(attribute.Roles))
            {
                continue;
            }

            var allowedRoles = attribute.Roles
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            if (!allowedRoles.Any(principal.IsInRole))
            {
                return false;
            }
        }

        return true;
    }

    private static Mock<SignInManager<ApplicationUser>> CreateSignInManagerMock(Microsoft.AspNetCore.Identity.SignInResult signInResult)
    {
        var userStore = new Mock<IUserStore<ApplicationUser>>();
        var userManager = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            Mock.Of<IOptions<IdentityOptions>>(),
            Mock.Of<IPasswordHasher<ApplicationUser>>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            Mock.Of<ILookupNormalizer>(),
            new IdentityErrorDescriber(),
            Mock.Of<IServiceProvider>(),
            Mock.Of<ILogger<UserManager<ApplicationUser>>>());

        var contextAccessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var optionsAccessor = new Mock<IOptions<IdentityOptions>>();
        optionsAccessor.Setup(x => x.Value).Returns(new IdentityOptions());

        var logger = new Mock<ILogger<SignInManager<ApplicationUser>>>();
        var schemeProvider = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();
        var confirmation = new Mock<IUserConfirmation<ApplicationUser>>();

        var signInManager = new Mock<SignInManager<ApplicationUser>>(
            userManager.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            optionsAccessor.Object,
            logger.Object,
            schemeProvider.Object,
            confirmation.Object);

        signInManager
            .Setup(x => x.PasswordSignInAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                true))
            .ReturnsAsync(signInResult);

        return signInManager;
    }

    private static LoginModel CreateLoginModel(Microsoft.AspNetCore.Identity.SignInResult signInResult, string email)
    {
        var signInManager = CreateSignInManagerMock(signInResult);
        var logger = new Mock<ILogger<LoginModel>>();
        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(x => x.Content(It.IsAny<string>())).Returns("/");

        var model = new LoginModel(signInManager.Object, logger.Object)
        {
            Url = urlHelper.Object,
            Input = new LoginModel.LoginInput
            {
                Email = email,
                Password = "ValidPass#123",
                RememberMe = false
            }
        };

        return model;
    }
}