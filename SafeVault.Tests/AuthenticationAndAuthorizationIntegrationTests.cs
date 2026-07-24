using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SafeVault.Web.Data;
using SafeVault.Web.Models;

namespace SafeVault.Tests;

[TestFixture]
public class AuthenticationAndAuthorizationIntegrationTests
{
    private TestApplicationFactory _factory = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new TestApplicationFactory();
    }

    [TearDown]
    public void TearDown()
    {
        _factory.Dispose();
    }

    [Test]
    public async Task AnonymousUser_RequestingAdminDashboard_ShouldRedirectToLogin()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        var response = await client.GetAsync("/Admin/Dashboard");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        AssertRedirectPathStartsWith(response, "/Account/Login");
    }

    [Test]
    public async Task InvalidLoginAttempt_ShouldReturnLoginPageWithError()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        var token = await GetAntiforgeryTokenAsync(client);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Email"] = "missing-user@safevault.local",
            ["Input.Password"] = "WrongPassword#123",
            ["Input.RememberMe"] = "false"
        });

        var response = await client.PostAsync("/Account/Login", form);
        var body = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Does.Contain("Invalid login attempt."));
    }

    [Test]
    public async Task AnalystUser_RequestingAdminDashboard_ShouldRedirectToAccessDenied()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        const string email = "analyst@safevault.local";
        const string password = "AnalystPass#123";
        await _factory.CreateUserAsync(email, password, "Analyst");
        await SignInAsync(client, email, password);

        var response = await client.GetAsync("/Admin/Dashboard");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        AssertRedirectPathStartsWith(response, "/Account/AccessDenied");
    }

    [Test]
    public async Task AdminUser_RequestingAdminDashboard_ShouldSucceed()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        const string email = "admin.integration@safevault.local";
        const string password = "AdminPass#12345";
        await _factory.CreateUserAsync(email, password, "Admin");
        await SignInAsync(client, email, password);

        var response = await client.GetAsync("/Admin/Dashboard");
        var body = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Does.Contain("Admin Dashboard"));
    }

    [Test]
    public async Task AnalystUser_RequestingCreateUserPage_ShouldRedirectToAccessDenied()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        const string email = "analyst.create@safevault.local";
        const string password = "AnalystPass#456";
        await _factory.CreateUserAsync(email, password, "Analyst");
        await SignInAsync(client, email, password);

        var response = await client.GetAsync("/create-user");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
        AssertRedirectPathStartsWith(response, "/Account/AccessDenied");
    }

    [Test]
    public async Task AdminUser_RequestingCreateUserPage_ShouldSucceed()
    {
        using var client = CreateHttpsClient(allowAutoRedirect: false);

        const string email = "admin.create@safevault.local";
        const string password = "AdminPass#67890";
        await _factory.CreateUserAsync(email, password, "Admin");
        await SignInAsync(client, email, password);

        var response = await client.GetAsync("/create-user");
        var body = await response.Content.ReadAsStringAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(body, Does.Contain("Create User"));
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client)
    {
        var response = await client.GetAsync("/Account/Login");
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(
            html,
            "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            throw new InvalidOperationException("Unable to find anti-forgery token on login page.");
        }

        return match.Groups[1].Value;
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var token = await GetAntiforgeryTokenAsync(client);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["Input.RememberMe"] = "false"
        });

        var response = await client.PostAsync("/Account/Login", form);

        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException("Login did not redirect as expected. Response body: " + body);
        }
    }

    private HttpClient CreateHttpsClient(bool allowAutoRedirect)
    {
        return _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = allowAutoRedirect,
            BaseAddress = new Uri("https://localhost")
        });
    }

    private static void AssertRedirectPathStartsWith(HttpResponseMessage response, string expectedPathPrefix)
    {
        Assert.That(response.Headers.Location, Is.Not.Null);

        var location = response.Headers.Location!;
        var path = location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString;

        Assert.That(path, Does.StartWith(expectedPathPrefix));
    }

    private sealed class TestApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbName = "SafeVaultTests_" + Guid.NewGuid();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureServices(services =>
            {
                var descriptorsToRemove = services
                    .Where(d =>
                        d.ServiceType == typeof(DbContextOptions<SafeVaultContext>) ||
                        (d.ServiceType.IsGenericType &&
                         d.ServiceType.GetGenericTypeDefinition().Name == "IDbContextOptionsConfiguration`1" &&
                         d.ServiceType.GenericTypeArguments[0] == typeof(SafeVaultContext)))
                    .ToList();

                foreach (var descriptor in descriptorsToRemove)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<SafeVaultContext>(options =>
                {
                    options.UseInMemoryDatabase(_dbName);
                });

                var serviceProvider = services.BuildServiceProvider();

                using var scope = serviceProvider.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<SafeVaultContext>();
                db.Database.EnsureCreated();
            });
        }

        public async Task CreateUserAsync(string email, string password, string role)
        {
            using var scope = Services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            if (!await roleManager.RoleExistsAsync(role))
            {
                var createRoleResult = await roleManager.CreateAsync(new IdentityRole(role));
                if (!createRoleResult.Succeeded)
                {
                    throw new InvalidOperationException("Failed to create role '" + role + "'.");
                }
            }

            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createUserResult = await userManager.CreateAsync(user, password);
                if (!createUserResult.Succeeded)
                {
                    var errorText = string.Join(", ", createUserResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException("Failed to create user: " + errorText);
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                var addRoleResult = await userManager.AddToRoleAsync(user, role);
                if (!addRoleResult.Succeeded)
                {
                    var errorText = string.Join(", ", addRoleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException("Failed to assign role: " + errorText);
                }
            }
        }
    }
}