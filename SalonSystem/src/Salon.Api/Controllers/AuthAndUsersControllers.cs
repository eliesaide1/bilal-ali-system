using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.Application.Services;
using Salon.Contracts;

namespace Salon.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Tells the desktop app whether the first admin still has to be created.</summary>
    [HttpGet("status")]
    public Task<AuthStatusDto> Status(CancellationToken ct) => auth.StatusAsync(ct);

    [HttpPost("setup")]
    public Task<AuthResultDto> Setup(SetupRequest request, CancellationToken ct) => auth.SetupAsync(request, ct);

    [HttpPost("login")]
    public Task<AuthResultDto> Login(LoginRequest request, CancellationToken ct) => auth.LoginAsync(request, ct);
}

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(UsersService users) : ControllerBase
{
    [HttpGet]
    public Task<List<UserDto>> List(CancellationToken ct) => users.ListAsync(ct);

    [HttpPost]
    public Task<UserDto> Create(SaveUserRequest request, CancellationToken ct) => users.CreateAsync(request, ct);

    [HttpPut("{id:int}")]
    public Task<UserDto> Update(int id, SaveUserRequest request, CancellationToken ct) => users.UpdateAsync(id, request, ct);
}

public static class Roles
{
    public const string Admin = "Admin";
}
