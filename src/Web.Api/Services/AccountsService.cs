using Grpc.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.RateLimiting;
using Web.Api.Core.Interfaces;
using Web.Api.Core.Interfaces.UseCases;
using Web.Api.Helpers;
using Web.Api.Identity.Accounts;
using Web.Api.Presenters.Grpc;
using Web.Api.Authorization;
using Web.Api.Core.Policies;
namespace Web.Api.Services;

// Access rules: see accounts.proto (same as the REST AccountsController).
[Authorize(Policy = AuthorizationPolicies.ApiUser)]
[HttpLogging(SensitiveHttpLogging.Fields)]
[EnableRateLimiting(RateLimitPolicies.UserIdentity)] // per signed-in user; anonymous endpoints (register, confirm email, forgot / reset password) per client IP
public class AccountsService : Accounts.AccountsBase
{
    private readonly ILogger<AccountsService> _logger;
    private readonly IRegisterUserUseCase _registerUserUseCase;
    private readonly UserPresenter _userPresenter;
    private readonly IFindUserUseCase _findUserUseCase;
    private readonly FindUserPresenter _findUserPresenter;
    private readonly IDeleteUserUseCase _deleteUserUseCase;
    private readonly UserPresenter _deleteUserPresenter;
    private readonly IChangePasswordUseCase _changePasswordUseCase;
    private readonly IResetPasswordUseCase _resetPasswordUseCase;
    private readonly ChangePasswordPresenter _changePasswordPresenter;
    private readonly ResetPasswordPresenter _resetPasswordPresenter;
    private readonly ILockUserUseCase _lockUserUseCase;
    private readonly IRegistrationConfirmationUseCase _registrationConfirmationUseCase;
    private readonly IConfirmEmailUseCase _confirmEmailUseCase;
    private readonly LockUserPresenter _lockUserPresenter;
    private readonly RegistrationConfirmationPresenter _registrationConfirmationPresenter;
    private readonly EmailConfirmationPresenter _emailConfirmationPresenter;
    private readonly IForgotPasswordUseCase _forgotPasswordUseCase;
    private readonly AccountAccess _access;
    public AccountsService(ILogger<AccountsService> logger, IRegisterUserUseCase registerUserUseCase, UserPresenter userPresenter,
            IDeleteUserUseCase deleteUserUseCase, UserPresenter deleteUserPresenter,
            IFindUserUseCase findUserUseCase, FindUserPresenter findUserPresenter,
            IChangePasswordUseCase changePasswordUseCase, ChangePasswordPresenter changePasswordPresenter,
            IResetPasswordUseCase resetPasswordUseCase, ResetPasswordPresenter resetPasswordPresenter,
            ILockUserUseCase lockUserUseCase, IRegistrationConfirmationUseCase registrationConfirmationUseCase,
            IConfirmEmailUseCase confirmEmailUseCase,
            LockUserPresenter lockUserPresenter, RegistrationConfirmationPresenter registrationConfirmationPresenter, EmailConfirmationPresenter emailConfirmationPresenter,
            IForgotPasswordUseCase forgotPasswordUseCase, AccountAccess access)
    {
        _forgotPasswordUseCase = forgotPasswordUseCase;
        _access = access;
        _logger = logger;
        _registerUserUseCase = registerUserUseCase;
        _userPresenter = userPresenter;
        _deleteUserUseCase = deleteUserUseCase;
        _deleteUserPresenter = deleteUserPresenter;
        _findUserUseCase = findUserUseCase;
        _findUserPresenter = findUserPresenter;
        _changePasswordUseCase = changePasswordUseCase;
        _changePasswordPresenter = changePasswordPresenter;
        _resetPasswordUseCase = resetPasswordUseCase;
        _resetPasswordPresenter = resetPasswordPresenter;
        _lockUserUseCase = lockUserUseCase;
        _registrationConfirmationUseCase = registrationConfirmationUseCase;
        _confirmEmailUseCase = confirmEmailUseCase;
        _lockUserPresenter = lockUserPresenter;
        _registrationConfirmationPresenter = registrationConfirmationPresenter;
        _emailConfirmationPresenter = emailConfirmationPresenter;
    }
    [AllowAnonymous]
    public async override Task<UserResponse> Register(RegisterUserRequest request, ServerCallContext context)
    {
        await _registerUserUseCase.Handle(new Core.DTO.UseCaseRequests.RegisterUserRequest(request.FirstName, request.LastName, request.Email, request.UserName, request.Password), _userPresenter);
        return _userPresenter.Response;
    }
    private static RpcException PermissionDenied() => new RpcException(new Status(StatusCode.PermissionDenied, "Permission denied"));
    [AllowAnonymous]
    public async override Task<Identity.Response> RegistrationConfirmation(StringInputParameter email, ServerCallContext context)
    {
        await _registrationConfirmationUseCase.Handle(new Core.DTO.UseCaseRequests.RegistrationConfirmationRequest(email.Value), _registrationConfirmationPresenter);
        return _registrationConfirmationPresenter.Response;
    }
    [AllowAnonymous] // the emailed code proves ownership of the address
    public async override Task<Identity.Response> ConfirmEmail(ConfirmEmailRequest request, ServerCallContext context)
    {
        await _confirmEmailUseCase.Handle(new Core.DTO.UseCaseRequests.ConfirmEmailRequest(request.Id, request.Code), _emailConfirmationPresenter);
        return _emailConfirmationPresenter.Response;
    }
    [AllowAnonymous]
    public async override Task<Identity.Response> ForgotPassword(StringInputParameter email, ServerCallContext context)
    {
        await _forgotPasswordUseCase.Handle(new Core.DTO.UseCaseRequests.ForgotPasswordRequest(email.Value), _registrationConfirmationPresenter);
        return _registrationConfirmationPresenter.Response;
    }
    // POST api/accounts
    public async override Task<Identity.Response> ChangePassword(ChangePasswordRequest request, ServerCallContext context)
    {
        if (!await _access.IsSelfAsync(context.GetHttpContext().User, request.Id)) // own account only: an admin resets instead
            throw PermissionDenied();
        await _changePasswordUseCase.Handle(new Core.DTO.UseCaseRequests.ChangePasswordRequest(request.Id, request.Password, request.NewPassword), _changePasswordPresenter);
        return _changePasswordPresenter.Response;
    }
    [AllowAnonymous] // email + code (forgot password) is anonymous; reset by id is checked below
    public async override Task<Identity.Response> ResetPassword(ResetPasswordRequest request, ServerCallContext context)
    {
        if (!string.IsNullOrEmpty(request.Id))
        {
            // Reset by id needs no old password and no code: admins only.
            System.Security.Claims.ClaimsPrincipal user = context.GetHttpContext().User;
            if (AccountAccess.CallerId(user) == null)
                throw new RpcException(new Status(StatusCode.Unauthenticated, "Authentication required"));
            if (!await _access.IsAdminAsync(user))
                throw PermissionDenied();
        }
        await _resetPasswordUseCase.Handle(new Core.DTO.UseCaseRequests.ResetPasswordRequest(request.Id, request.Email, request.NewPassword, request.Code), _resetPasswordPresenter);
        return _resetPasswordPresenter.Response;
    }
    // POST api/accounts
    public async override Task<UserResponse> Delete(StringInputParameter id, ServerCallContext context) // id: the username of the account
    {
        if (!await _access.IsSelfOrAdminAsync(context.GetHttpContext().User, userName: id.Value))
            throw PermissionDenied();
        await _deleteUserUseCase.Handle(new Core.DTO.UseCaseRequests.DeleteUserRequest(id.Value), _deleteUserPresenter);
        return _deleteUserPresenter.Response;
    }
    // POST api/accounts/FindById
    public async override Task<FindUserResponse> FindById(StringInputParameter id, ServerCallContext context)
    {
        if (!await _access.IsSelfOrAdminAsync(context.GetHttpContext().User, id: id.Value))
            throw PermissionDenied();
        await _findUserUseCase.Handle(new Core.DTO.UseCaseRequests.FindUserRequest(string.Empty, string.Empty, id.Value), _findUserPresenter);
        return _findUserPresenter.Response;
    }
    // POST api/accounts/FindByUserName
    public async override Task<FindUserResponse> FindByUserName(StringInputParameter username, ServerCallContext context)
    {
        if (!await _access.IsSelfOrAdminAsync(context.GetHttpContext().User, userName: username.Value))
            throw PermissionDenied();
        await _findUserUseCase.Handle(new Core.DTO.UseCaseRequests.FindUserRequest(string.Empty, username.Value, string.Empty), _findUserPresenter);
        return _findUserPresenter.Response;
    }
    // POST api/accounts/FindByEmail
    public async override Task<FindUserResponse> FindByEmail(StringInputParameter email, ServerCallContext context)
    {
        if (!await _access.IsSelfOrAdminAsync(context.GetHttpContext().User, email: email.Value))
            throw PermissionDenied();
        await _findUserUseCase.Handle(new Core.DTO.UseCaseRequests.FindUserRequest(email.Value, string.Empty, string.Empty), _findUserPresenter);
        return _findUserPresenter.Response;
    }
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    public async override Task<Identity.Response> Lock(StringInputParameter id, ServerCallContext context)
    {
        if (Guid.TryParse(id.Value, out Guid guid))
        {
            await _lockUserUseCase.Lock(guid, _lockUserPresenter);
            return _lockUserPresenter.Response;
        }
        else
        {
            await _lockUserPresenter.Handle(new UseCaseResponseMessage(Guid.Empty, false, $"Failed to lock user! Invalid id {id.Value}!", new List<Core.DTO.Error>() { new Core.DTO.Error("Failed to lock user!", $"Invalid id {id.Value}!") }));
            return _lockUserPresenter.Response;
        }
    }
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    public async override Task<Identity.Response> UnLock(StringInputParameter id, ServerCallContext context)
    {
        if (Guid.TryParse(id.Value, out Guid guid))
        {
            await _lockUserUseCase.UnLock(guid, _lockUserPresenter);
            return _lockUserPresenter.Response;
        }
        else
        {
            await _lockUserPresenter.Handle(new UseCaseResponseMessage(Guid.Empty, false, $"Failed to unlock user! Invalid id {id.Value}!", new List<Core.DTO.Error>() { new Core.DTO.Error("Failed to unlock user!", $"Invalid id {id.Value}!") }));
            return _lockUserPresenter.Response;
        }
    }
}