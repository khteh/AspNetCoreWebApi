using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Web.Api.Core.DTO;
using Web.Api.Core.DTO.UseCaseRequests;
using Web.Api.Core.DTO.UseCaseResponses;
using Web.Api.Core.Helpers;
using Web.Api.Core.Interfaces;
using Web.Api.Core.Interfaces.Gateways.Repositories;
using Web.Api.Core.Interfaces.UseCases;
using Web.Api.Core.Interfaces.Services;
namespace Web.Api.Core.UseCases;

/// <summary>
/// (Re)sends the email confirmation code to the account's email address. The code is never returned to the caller or logged:
/// receiving it is what proves ownership of the mailbox. Anonymous callers get the same answer whether or not the email is registered.
/// </summary>
public sealed class RegistrationConfirmationUseCase : IRegistrationConfirmationUseCase
{
    private readonly ILogger<RegistrationConfirmationUseCase> _logger;
    private readonly IUserRepository _userRepository;
    private readonly IEmail _email;
    public RegistrationConfirmationUseCase(ILogger<RegistrationConfirmationUseCase> logger, IUserRepository userRepository, IEmail email) => (_logger, _userRepository, _email) = (logger, userRepository, email);
    public async Task<bool> Handle(RegistrationConfirmationRequest message, IOutputPort<CodeResponse> outputPort)
    {
        if (string.IsNullOrEmpty(message.Email) || !EmailValidation.IsValidEmail(message.Email))
        {
            await outputPort.Handle(new CodeResponse(Guid.Empty, null, false, "Invalid email!", new List<Error>() { new Error(HttpStatusCode.BadRequest.ToString(), "Invalid email!") }));
            return false;
        }
        DTO.GatewayResponses.Repositories.CodeResponse response = await _userRepository.RegistrationConfirmation(message.Email);
        if (response.Success && !string.IsNullOrEmpty(response.Code))
        {
            (string text, string html) = AccountEmails.ConfirmEmail(response.Id.ToString(), response.Code);
            if (!await _email.SendEmailAsync(message.Email, AccountEmails.ConfirmEmailSubject, text, html))
                _logger.LogError($"{nameof(RegistrationConfirmationUseCase)} Failed to send the confirmation email of user Id: {response.Id}");
        }
        else if (!response.Success)
            _logger.LogInformation($"{nameof(RegistrationConfirmationUseCase)} No confirmation email sent: {response.Errors?.FirstOrDefault()?.Description}");
        await outputPort.Handle(new CodeResponse(Guid.Empty, null, true, AccountEmails.ConfirmationRequested));
        return true;
    }
}
