using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MultiMediaRoomReservationSystem.Controllers;
using MultiMediaRoomReservationSystem.Models;
using MultiMediaRoomReservationSystem.Services;

namespace MediSpace.Tests;

[TestClass]
public sealed class AuthenticationTests
{
    [TestMethod]
    public async Task TC01_ValidCredentialsAuthenticateRegisteredUser()
    {
        await using var database = await TestDatabase.CreateAsync();
        var users = new UserService(database.Context);
        var (registered, error) = await users.RegisterAsync(new RegisterViewModel
        {
            FirstName = "Riley", LastName = "Santos", Email = "riley@example.test",
            Password = "ValidPass123!", ConfirmPassword = "ValidPass123!"
        });
        var authenticated = await users.ValidateCredentialsAsync(" RILEY@example.test ", "ValidPass123!");

        Assert.IsNull(error);
        Assert.IsNotNull(registered);
        Assert.IsNotNull(authenticated);
        Assert.AreEqual(registered.Id, authenticated.Id);
        Assert.AreEqual(Roles.User, authenticated.Role);
    }

    [TestMethod]
    public async Task TC02_IncorrectPasswordIsRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var users = new UserService(database.Context);
        await users.RegisterAsync(new RegisterViewModel
        {
            FirstName = "Riley", LastName = "Santos", Email = "riley@example.test",
            Password = "ValidPass123!", ConfirmPassword = "ValidPass123!"
        });

        var authenticated = await users.ValidateCredentialsAsync("riley@example.test", "wrong-password");

        Assert.IsNull(authenticated);
    }

    [TestMethod]
    public async Task TC03_AdministratorAccountRetainsAdministratorRole()
    {
        await using var database = await TestDatabase.CreateAsync();
        var users = new UserService(database.Context);
        await users.EnsureAdminAsync("Site Admin", "admin@example.test", "AdminPass123!");

        var authenticated = await users.ValidateCredentialsAsync("admin@example.test", "AdminPass123!");

        Assert.IsNotNull(authenticated);
        Assert.AreEqual(Roles.Admin, authenticated.Role);
    }

    [TestMethod]
    public async Task TC04_RegularUserDoesNotSatisfyAdministratorRoleRequirement()
    {
        var authorization = typeof(AdminController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true)
            .Cast<AuthorizeAttribute>().Single();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, Roles.User)], "Test"));
        var policy = new AuthorizationPolicyBuilder().RequireRole(authorization.Roles!).Build();
        var services = new ServiceCollection().AddLogging().AddAuthorization().BuildServiceProvider();

        var result = await services.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy);

        Assert.IsFalse(result.Succeeded);
        Assert.AreEqual(Roles.Admin, authorization.Roles);
    }

    [TestMethod]
    public async Task TC05_LogoutSignsOutCookieAuthenticationScheme()
    {
        var authentication = new RecordingAuthenticationService();
        var services = new ServiceCollection().AddLogging().AddMvcCore().Services
            .AddSingleton<IAuthenticationService>(authentication).BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        var actionContext = new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor());
        var controller = new AccountController(new StubUserService())
        {
            ControllerContext = new ControllerContext(actionContext)
        };

        var result = await controller.Logout();

        Assert.AreEqual(CookieAuthenticationDefaults.AuthenticationScheme, authentication.SignedOutScheme);
        var redirect = result as RedirectToActionResult;
        Assert.IsNotNull(redirect);
        Assert.AreEqual(nameof(AccountController.Login), redirect.ActionName);
    }
}

internal sealed class RecordingAuthenticationService : IAuthenticationService
{
    public string? SignedOutScheme { get; private set; }

    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
        Task.FromResult(AuthenticateResult.NoResult());
    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties)
    {
        SignedOutScheme = scheme;
        return Task.CompletedTask;
    }
}
