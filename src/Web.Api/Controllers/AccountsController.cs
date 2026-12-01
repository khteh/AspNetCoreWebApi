using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Text.Json;
using Web.Api.Commands;
using Web.Api.Core.DTO.UseCaseRequests;
using Web.Api.Core.Interfaces.UseCases;
using Web.Api.Helpers;
using Web.Api.Models.Response;
using Web.Api.Presenters;
using static System.Net.Mime.MediaTypeNames;
namespace Web.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[EnableRateLimiting(RateLimitPolicies.IPAddress)]
[HttpLogging(SensitiveHttpLogging.Fields)]
[Authorize(Policy = "ApiUser")]
public class AccountsController : ControllerBase
{
    private readonly ILogger<AccountsController> _logger;
    private readonly IMediator _mediator;
    private readonly IMapper _mapper;
    private readonly IFindUserUseCase _findUserUseCase;
    private readonly FindUserPresenter _findUserPresenter;
    public AccountsController(ILogger<AccountsController> logger, IMediator mediator, IMapper mapper,
            IFindUserUseCase findUserUseCase, FindUserPresenter findUserPresenter)
    {
        _logger = logger;
        _mediator = mediator;
        _mapper = mapper;
        _findUserUseCase = findUserUseCase;
        _findUserPresenter = findUserPresenter;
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
    // POST api/accounts
    [HttpPost("changepassword")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries passwords
    [Consumes(Application.Json)]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] Models.Request.ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        ChangePasswordResponse response = await _mediator.Send(new ChangePasswordCommand(request.Id, request.Password, request.NewPassword));
        return _mapper.Map<JsonContentResult>(response);
    }
    [HttpPost("resetpassword")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // request body carries passwords
    [Consumes(Application.Json)]
    public async Task<IActionResult> ResetPassword([FromBody] Models.Request.ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);
        ResetPasswordResponse response = await _mediator.Send(new ResetPasswordCommand(request.Id, request.Email, request.NewPassword, request.Code));
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/accounts
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        DeleteUserResponse response = await _mediator.Send(new DeleteUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
    // POST api/accounts/id/{id}
    [HttpGet("id/{id}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindById(string id)
    {
        await _findUserUseCase.Handle(new FindUserRequest(string.Empty, string.Empty, id), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    // POST api/accounts/username/{username}
    [HttpGet("username/{username}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindByUserName(string username)
    {
        await _findUserUseCase.Handle(new FindUserRequest(string.Empty, username, string.Empty), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    // POST api/accounts/FindByEmail
    [HttpGet("email/{email}")]
    [HttpLogging(SensitiveHttpLogging.Fields)] // response body carries user PII (email, names, phone)
    public async Task<IActionResult> FindByEmail(string email)
    {
        await _findUserUseCase.Handle(new FindUserRequest(email, string.Empty, string.Empty), _findUserPresenter);
        return _findUserPresenter.ContentResult;
    }
    [HttpGet("lock/{id}")]
    public async Task<IActionResult> Lock(string id)
    {
        //=> _service.Lock(id);
        LockUserResponse response = await _mediator.Send(new LockUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
    [HttpGet("unlock/{id}")]
    public async Task<IActionResult> Unlock(string id)
    {
        //_service.Unlock(id);
        LockUserResponse response = await _mediator.Send(new UnlockUserCommand(id));
        return _mapper.Map<JsonContentResult>(response);
    }
}