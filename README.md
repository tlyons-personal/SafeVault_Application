# SafeVault

SafeVault is an ASP.NET Core 9 Razor Pages application that uses ASP.NET Core Identity and Entity Framework Core with MySQL.

## Prerequisites

- .NET 9 SDK
- MySQL 8.x or compatible
- EF Core CLI tools. If you do not already have them installed, run:

```powershell
dotnet tool install --global dotnet-ef
```

## Configure MySQL

The application expects a connection string named `SafeVaultDB`.

By default, the app uses a connection string like this:

```json
"server=localhost;port=3306;database=SafeVaultDB;user=safevault;password=StrongPassword;"
```

Create the database and a local user that can access it:

```sql
CREATE DATABASE IF NOT EXISTS SafeVaultDB CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'safevault'@'localhost' IDENTIFIED BY 'StrongPassword';
GRANT ALL PRIVILEGES ON SafeVaultDB.* TO 'safevault'@'localhost';
FLUSH PRIVILEGES;
```

If you use a different MySQL user or password, update the `ConnectionStrings:SafeVaultDB` value in `SafeVault.Web/appsettings.json` and `SafeVault.Web/appsettings.Development.json`.

## Apply Migrations

From the repository root, run the Entity Framework Core migrations against the `SafeVaultDB` database:

```powershell
dotnet ef database update --project .\SafeVault.Web\SafeVault.Web.csproj --startup-project .\SafeVault.Web\SafeVault.Web.csproj
```

If you want to confirm which migrations exist before applying them, run:

```powershell
dotnet ef migrations list --project .\SafeVault.Web\SafeVault.Web.csproj --startup-project .\SafeVault.Web\SafeVault.Web.csproj
```

## Run The App

```powershell
dotnet run --project .\SafeVault.Web\SafeVault.Web.csproj
```

The app seeds the `Admin`, `Analyst`, and `User` roles on startup and creates a default administrator account using the `AdminSeed` settings in configuration.

## Project Structure

- `SafeVault.Web` - ASP.NET Core web app
- `SafeVault.Tests` - automated tests

## Solution Structure

```text
SafeVault
|
|--README.md
|--SafeVault.slnx
|
|--SafeVault.Tests
|  |--AuthenticationAndAuthorizationIntegrationTests.cs
|  |--AuthenticationAndAuthorizationTests.cs
|  |--SafeVault.Tests.csproj
|  |--TestInputValidation.cs
|  |--UnitTest1.cs
|  |--bin
|  |  |--Debug
|  |  |  |--net9.0
|  |  |  |  |--appsettings.Development.json
|  |  |  |  |--appsettings.json
|  |  |  |  |--CoverletSourceRootsMapping_SafeVault.Tests
|  |  |  |  |--MvcTestingAppManifest.json
|  |  |  |  |--SafeVault.Tests.deps.json
|  |  |  |  |--SafeVault.Tests.runtimeconfig.json
|  |  |  |  |--SafeVault.Web.deps.json
|  |  |  |  |--...
|  |--obj
|  |  |--project.assets.json
|  |  |--SafeVault.Tests.csproj.nuget.dgspec.json
|  |  |--SafeVault.Tests.csproj.nuget.g.props
|  |  |--SafeVault.Tests.csproj.nuget.g.targets
|  |  |--Debug
|  |  |  |--net9.0
|  |  |  |  |--...
|
|--SafeVault.Web
|  |--appsettings.Development.json
|  |--appsettings.json
|  |--build-output.txt
|  |--Program.cs
|  |--SafeVault.Web.csproj
|  |--bin
|  |  |--Debug
|  |  |  |--net9.0
|  |  |  |  |--...
|  |--Data
|  |  |--SafeVaultContext.cs
|  |--Migrations
|  |  |--20260723035744_AddIdentityLoginSupport.cs
|  |  |--20260723035744_AddIdentityLoginSupport.Designer.cs
|  |  |--SafeVaultContextModelSnapshot.cs
|  |--Models
|  |  |--ApplicationUser.cs
|  |  |--User.cs
|  |--obj
|  |  |--project.assets.json
|  |  |--SafeVault.Web.csproj.nuget.dgspec.json
|  |  |--SafeVault.Web.csproj.nuget.g.props
|  |  |--SafeVault.Web.csproj.nuget.g.targets
|  |  |--Debug
|  |  |  |--net9.0
|  |  |  |  |--...
|  |--Pages
|  |  |--_ViewImports.cshtml
|  |  |--_ViewStart.cshtml
|  |  |--Error.cshtml
|  |  |--Error.cshtml.cs
|  |  |--Index.cshtml
|  |  |--Index.cshtml.cs
|  |  |--Privacy.cshtml
|  |  |--Privacy.cshtml.cs
|  |  |--Account
|  |  |  |--AccessDenied.cshtml
|  |  |  |--AccessDenied.cshtml.cs
|  |  |  |--Login.cshtml
|  |  |  |--Login.cshtml.cs
|  |  |  |--Logout.cshtml
|  |  |  |--Logout.cshtml.cs
|  |  |  |--Register.cshtml
|  |  |  |--Register.cshtml.cs
|  |  |--Admin
|  |  |  |--Dashboard.cshtml
|  |  |  |--Dashboard.cshtml.cs
|  |  |--Shared
|  |  |  |--_Layout.cshtml
|  |  |  |--_Layout.cshtml.css
|  |  |  |--_LoginPartial.cshtml
|  |  |  |--_ValidationScriptsPartial.cshtml
|  |  |--Users
|  |  |  |--Create.cshtml
|  |  |  |--Create.cshtml.cs
|  |  |  |--Search.cshtml
|  |  |  |--Search.cshtml.cs
|  |  |  |--UsersList.cshtml
|  |  |  |--UsersList.cshtml.cs
|  |--Properties
|  |  |--launchSettings.json
|  |--wwwroot
|  |  |--css
|  |  |  |--admin-dashboard.css
|  |  |  |--app-theme.css
|  |  |  |--site.css
|  |  |--js
|  |  |  |--site.js
|  |  |--lib
|  |  |  |--bootstrap
|  |  |  |--jquery
|  |  |  |--jquery-validation
|  |  |  |--jquery-validation-unobtrusive
|
```
