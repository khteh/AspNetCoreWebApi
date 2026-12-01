using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;
using Web.Api.Authorization;
using Web.Api.Commands;
using Web.Api.Core.Policies;
using Web.Api.Core.DTO.UseCaseRequests;
using Web.Api.Core.Interfaces.UseCases;
using Web.Api.Helpers;
using Web.Api.Models.Response;
using Web.Api.Presenters;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting(RateLimitPolicies.UserIdentity)] // per signed-in user; anonymous endpoints (register, confirm email, forgot / reset password) per client IP
[HttpLogging(SensitiveHttpLogging.Fields)]
/*
 * Access rules (same as the gRPC AccountsService):
 * - Anonymous: register, registrationconfirmation, confirmemail, forgotpassword, resetpassword with email + code.
 *   One-time codes are only ever emailed to the account's address, never returned.
 * - Own account (or Admin): changepassword (own account only), delete, find by id / username / email.
 * - Admin only: resetpassword by id, lock, unlock.
 */
[Authorize(Policy = AuthorizationPolicies.ApiUser)]
public class AccountsController : ControllerBase
{
    private readonly ILogger<AccountsController> _logger;
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;
    private readonly IFindUserUseCase _findUserUseCase;
    private readonly FindUserPresenter _findUserPresenter;
    private readonly IRegistrationConfirmationUseCase _registrationConfirmationUseCase;
    private readonly IConfirmEmailUseCase _confirmEmailUseCase;
    private readonly IForgotPasswordUseCase _forgotPasswordUseCase;
    private readonly SimplePresenter _simplePresenter;
    private readonly AccountAccess _access;
    public AccountsController(ILogger<AccountsController> logger, IMediator mediator, IMapper mapper,
            IFindUserUseCase findUserUseCase, FindUserPresenter findUserPresenter,
            IRegistrationConfirmationUseCase registrationConfirmationUseCase, IConfirmEmailUseCase confirmEmailUseCase,
            IForgotPasswordUseCase forgotPasswordUseCase, SimplePresenter simplePresenter, AccountAccess access)
    {
        _logger = logger;
        _mediator = mediator;
        _mapper = mapper;
        _findUserUseCase = findUserUseCase;
        _findUserPresenter = findUserPresenter;
        _registrationConfirmationUseCase = registrationConfirmationUseCase;
        _confirmEmailUseCase = confirmEmailUseCase;
        _forgotPasswordUseCase = forgotPasswordUseCase;
        _simplePresenter = simplePresenter;
        _access = access;
    }

    // POST api/accounts/register
    [HttpPost("register")]
    [AllowAnonymous]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries passwords
    [Consumes(Application.Json)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] Models.Request.RegisterUserRequest request)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogError($"{nameof(Register)} invalid model state!");
            return BadRequest(ModelState);
        }
        _logger.LogDebug($"{nameof(Register)}");
        RegisterUserResponse response = await _mediator.Send(new RegisterUserCommand(request.FirstName, request.LastName, request.Email, request.UserName, request.Password));
        _logger.LogDebug($"{nameof(Register)} response: {JsonSerializer.Serialize(response)}");
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/accounts/registrationconfirmation: (re)send the email confirmation code to the address. Never returns the code.
    [HttpPost("registrationconfirmation")]
    [AllowAnonymous]
    [Consumes(Application.Json)]
    public async Task<IActionResult> RegistrationConfirmation([FromBody] Models.Request.EmailRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        await _registrationConfirmationUseCase.Handle(new RegistrationConfirmationRequest(request.Email), _simplePresenter);
        return _simplePresenter.ContentResult;
    }
    // POST api/accounts/confirmemail: the emailed code proves ownership of the address, so no sign-in is needed.
    [HttpPost("confirmemail")]
    [AllowAnonymous]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries the one-time code
    [Consumes(Application.Json)]
    public async Task<IActionResult> ConfirmEmail([FromBody] Models.Request.ConfirmEmailRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        await _confirmEmailUseCase.Handle(new ConfirmEmailRequest(request.Id, request.Code), _simplePresenter);
        return _simplePresenter.ContentResult;
    }
    // POST api/accounts/forgotpassword: email a password reset code (confirmed addresses only). Never returns the code.
    [HttpPost("forgotpassword")]
    [AllowAnonymous]
    [Consumes(Application.Json)]
    public async Task<IActionResult> ForgotPassword([FromBody] Models.Request.EmailRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        await _forgotPasswordUseCase.Handle(new ForgotPasswordRequest(request.Email), _simplePresenter);
        return _simplePresenter.ContentResult;
    }
    // POST api/accounts
    [HttpPost("changepassword")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries passwords
    [Consumes(Application.Json)]
    public async Task<IActionResult> ChangePassword([FromBody] Models.Request.ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        if (!await _access.IsSelfAsync(User, request.Id)) // own account only: an admin resets instead
            return Forbid();
        ChangePasswordResponse response = await _mediator.Send(new ChangePasswordCommand(request.Id, request.Password, request.NewPassword));
        return _mapper.Map<JsonContentResult>(response);
    }
    [HttpPost("resetpassword")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries passwords
    [Consumes(Application.Json)]
    [AllowAnonymous] // email + code (forgot password) is anonymous; reset by id is checked below
    public async Task<IActionResult> ResetPassword([FromBody] Models.Request.ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        if (!string.IsNullOrEmpty(request.Id))
        {
            // Reset by id needs no old password and no code: admins only.
            if (AccountAccess.CallerId(User) == null)
                return Challenge();
            if (!await _access.IsAdminAsync(User))
                return Forbid();
        }
        ResetPasswordResponse response = await _mediator.Send(new ResetPasswordCommand(request.Id ?? string.Empty, request.Email ?? string.Empty, request.NewPassword, request.Code ?? string.Empty));
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/accounts
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id) // id: the username of the account
    {
        if (!await _access.IsSelfOrAdminAsync(User, userName: id))
            return Forbid();
        DeleteUserResponse response = await _mediator.Send(new DeleteUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/accounts/id/{id}
    [HttpGet("id/{id}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindById(string id)
    {
        if (!await _access.IsSelfOrAdminAsync(User, id: id))
            return Forbid();
        await _findUserUseCase.Handle(new FindUserRequest(string.Empty, string.Empty, id), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    // POST api/accounts/username/{username}
    [HttpGet("username/{username}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindByUserName(string username)
    {
        if (!await _access.IsSelfOrAdminAsync(User, userName: username))
            return Forbid();
        await _findUserUseCase.Handle(new FindUserRequest(string.Empty, username, string.Empty), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    // POST api/accounts/FindByEmail
    [HttpGet("email/{email}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindByEmail(string email)
    {
        if (!await _access.IsSelfOrAdminAsync(User, email: email))
            return Forbid();
        await _findUserUseCase.Handle(new FindUserRequest(email, string.Empty, string.Empty), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    [HttpGet("lock/{id}")]
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    public async Task<IActionResult> Lock(string id)
    {
        //=> _service.Lock(id);
        LockUserResponse response = await _mediator.Send(new LockUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
    [HttpGet("unlock/{id}")]
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    public async Task<IActionResult> Unlock(string id)
    {
        //_service.Unlock(id);
        LockUserResponse response = await _mediator.Send(new UnlockUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
}