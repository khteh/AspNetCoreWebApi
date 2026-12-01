using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Web.Api.Core.DTO;
using Web.Api.Core.DTO.UseCaseRequests;
using Web.Api.Core.DTO.UseCaseResponses;
using Web.Api.Core.Helpers;
using Web.Api.Core.Interfaces;
using Web.Api.Core.Interfaces.Gateways.Repositories;
using Web.Api.Core.Interfaces.UseCases;
using Microsoft.Extensions.Logging;
using Web.Api.Core.Interfaces.Services;
namespace Web.Api.Core.UseCases;

/// <summary>
/// Sends a password reset code to the account's email address (confirmed addresses only). The code is never returned to the caller or logged.
/// Anonymous callers get the same answer whether or not the email is registered.
/// </summary>
public sealed class ForgotPasswordUseCase : IForgotPasswordUseCase
{
    private readonly ILogger<ForgotPasswordUseCase> _logger;
    private readonly IUserRepository _userRepository;
    private readonly IEmail _email;
    public ForgotPasswordUseCase(ILogger<ForgotPasswordUseCase> logger, IUserRepository userRepository, IEmail email) => (_logger, _userRepository, _email) = (logger, userRepository, email);
    public async Task<bool> Handle(ForgotPasswordRequest message, IOutputPort<CodeResponse> outputPort)
    {
        if (string.IsNullOrEmpty(message.Email) || !EmailValidation.IsValidEmail(message.Email))
        {
            await outputPort.Handle(new CodeResponse(Guid.Empty, null, false, "Invalid email!", new List<Error>() { new Error(HttpStatusCode.BadRequest.ToString(), "Invalid email!") }));
            return false;
        }
        DTO.GatewayResponses.Repositories.CodeResponse response = await _userRepository.ForgotPassword(message.Email);
        if (response.Success && !string.IsNullOrEmpty(response.Code))
        {
            (string text, string html) = AccountEmails.ResetPassword(message.Email, response.Code);
            if (!await _email.SendEmailAsync(message.Email, AccountEmails.ResetPasswordSubject, text, html))
                _logger.LogError($"{nameof(ForgotPasswordUseCase)} Failed to send the password reset email of user Id: {response.Id}");
        }
        else if (!response.Success)
            _logger.LogInformation($"{nameof(ForgotPasswordUseCase)} No password reset email sent: {response.Errors?.FirstOrDefault()?.Description}");
        await outputPort.Handle(new CodeResponse(Guid.Empty, null, true, AccountEmails.PasswordResetRequested));
        return true;
    }
}
