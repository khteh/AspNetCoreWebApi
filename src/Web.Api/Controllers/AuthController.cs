using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Web.Api.Commands;
using Web.Api.Helpers;
using Web.Api.Infrastructure.Auth;
using Web.Api.Models.Response;
using Web.Api.Presenters;
using Web.Api.Core.Policies;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[AllowAnonymous] // Login and refresh token exchange are the credential endpoints. The refresh token is the credential; the access token may already be expired.
[EnableRateLimiting(RateLimitPolicies.IPAddress)] // login / refresh are anonymous: limit per client IP
[HttpLogging(SensitiveHttpLogging.Fields)] // login / refreshtoken bodies carry passwords and tokens
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;
    private readonly AuthSettings _authSettings;
    public AuthController(IMediator mediator, IOptions<AuthSettings> authSettings, IMapper mapper)
    {
        _mediator = mediator;
        _mapper = mapper;
        _authSettings = authSettings.Value;
    }
    // POST api/auth/login
    [HttpPost("login")]
    [Consumes(Application.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    //[ValidateAntiForgeryToken]
    public async Task<IActionResult> Login([FromBody] Models.Request.LogInRequest request)
    {
        if (!ModelState.IsValid) { return BadRequest(ModelState); }
        LogInResponse response = await _mediator.Send(new LogInCommand(request.UserName, request.Password, Request.HttpContext.Connection.RemoteIpAddress?.ToString()));
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/auth/refreshtoken
    [HttpPost("refreshtoken")]
    [Consumes(Application.Json)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RefreshToken([FromBody] Models.Request.ExchangeRefreshTokenRequest request)
    {
        if (!ModelState.IsValid) { return BadRequest(ModelState); }
        ExchangeRefreshTokenResponse response = await _mediator.Send(new ExchangeRefreshTokenCommand(request.AccessToken, request.RefreshToken));
        return _mapper.Map<JsonContentResult>(response);
    }
}