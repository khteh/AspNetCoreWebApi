using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Web.Api.Core.Policies;
using Web.Api.Core.Interfaces.UseCases;
using Web.Api.Helpers;
using Web.Api.Identity.Auth;
using Web.Api.Infrastructure.Auth;
using Web.Api.Presenters.Grpc;
namespace Web.Api.Services;

[AllowAnonymous] // Login and refresh token exchange are the credential endpoints. The refresh token is the credential; the access token may already be expired.
[EnableRateLimiting(RateLimitPolicies.IPAddress)] // login / refresh are anonymous: limit per client IP
[HttpLogging(SensitiveHttpLogging.Fields)] // login / refreshtoken bodies carry passwords and tokens
public class AuthService : Auth.AuthBase
{
    private readonly ILogger<AuthService> _logger;
    private readonly ILogInUseCase _loginUseCase;
    private readonly LogInPresenter _loginPresenter;
    private readonly IExchangeRefreshTokenUseCase _exchangeRefreshTokenUseCase;
    private readonly ExchangeRefreshTokenPresenter _exchangeRefreshTokenPresenter;
    private readonly AuthSettings _authSettings;
    public AuthService(ILogger<AuthService> logger, ILogInUseCase loginUseCase, LogInPresenter loginPresenter, IExchangeRefreshTokenUseCase exchangeRefreshTokenUseCase, ExchangeRefreshTokenPresenter exchangeRefreshTokenPresenter, IOptions<AuthSettings> authSettings)
    {
        _logger = logger;
        _loginUseCase = loginUseCase;
        _loginPresenter = loginPresenter;
        _exchangeRefreshTokenUseCase = exchangeRefreshTokenUseCase;
        _exchangeRefreshTokenPresenter = exchangeRefreshTokenPresenter;
        _authSettings = authSettings.Value;
    }
    public async override Task<LogInResponse> LogIn(LogInRequest request, ServerCallContext context)
    {
        await _loginUseCase.Handle(new Core.DTO.UseCaseRequests.LogInRequest(request.UserName, request.Password, context.GetHttpContext().Request.HttpContext.Connection.RemoteIpAddress?.ToString()), _loginPresenter);
        return _loginPresenter.Response;
    }
    // POST api/auth/refreshtoken
    public async override Task<ExchangeRefreshTokenResponse> RefreshToken(ExchangeRefreshTokenRequest request, ServerCallContext context)
    {
        await _exchangeRefreshTokenUseCase.Handle(new Core.DTO.UseCaseRequests.ExchangeRefreshTokenRequest(request.AccessToken, request.RefreshToken, _authSettings.SecretKey), _exchangeRefreshTokenPresenter);
        return _exchangeRefreshTokenPresenter.Response;
    }
}