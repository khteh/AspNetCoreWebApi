using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using Web.Api.Core.DTO;
using Web.Api.Core.DTO.UseCaseRequests;
using Web.Api.Core.Helpers;
using Web.Api.Core.Interfaces;
using Web.Api.Core.Interfaces.Gateways.Repositories;
using Web.Api.Core.Interfaces.Services;
using Web.Api.Core.UseCases;
using Xunit;
using GatewayCodeResponse = Web.Api.Core.DTO.GatewayResponses.Repositories.CodeResponse;
using UseCaseCodeResponse = Web.Api.Core.DTO.UseCaseResponses.CodeResponse;
namespace Web.Api.Core.UnitTests.UseCases;

public class RegistrationConfirmationUseCaseUnitTests
{
    private const string Code = "Q2ZESjhBTTZjc2VKZm1aRWdVaFlPdkZLeUhvZXR0WF8w";
    private static readonly Guid UserId = Guid.Parse("41532945-599e-4910-9599-0e7402017fbe");

    private static (RegistrationConfirmationUseCase UseCase, Mock<IUserRepository> Repository, Mock<IEmail> Email, List<UseCaseCodeResponse> Responses) Create(GatewayCodeResponse repositoryResponse)
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.RegistrationConfirmation(It.IsAny<string>())).ReturnsAsync(repositoryResponse);
        var email = new Mock<IEmail>();
        email.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);
        var responses = new List<UseCaseCodeResponse>();
        return (new RegistrationConfirmationUseCase(new Mock<ILogger<RegistrationConfirmationUseCase>>().Object, repository.Object, email.Object), repository, email, responses);
    }
    private static IOutputPort<UseCaseCodeResponse> Capture(List<UseCaseCodeResponse> responses)
    {
        var port = new Mock<IOutputPort<UseCaseCodeResponse>>();
        port.Setup(p => p.Handle(It.IsAny<UseCaseCodeResponse>())).Callback<UseCaseCodeResponse>(responses.Add).Returns(Task.CompletedTask);
        return port.Object;
    }

    [Fact]
    public async Task Handle_RegisteredUnconfirmedEmail_EmailsTheCodeAndNeverReturnsIt()
    {
        var (useCase, repository, email, responses) = Create(new GatewayCodeResponse(UserId, Code, true));

        bool result = await useCase.Handle(new RegistrationConfirmationRequest("me@email.com"), Capture(responses));

        Assert.True(result);
        email.Verify(e => e.SendEmailAsync("me@email.com", AccountEmails.ConfirmEmailSubject,
            It.Is<string>(text => text.Contains(Code) && text.Contains(UserId.ToString())), It.Is<string>(html => html.Contains(Code))), Times.Once);
        UseCaseCodeResponse response = Assert.Single(responses);
        Assert.True(response.Success);
        Assert.True(string.IsNullOrEmpty(response.Code));
        Assert.Equal(Guid.Empty, response.Id);
    }
    [Fact]
    public async Task Handle_UnknownEmail_ReturnsTheSameAnswerWithoutSendingAnything()
    {
        var (useCase, repository, email, responses) = Create(new GatewayCodeResponse(Guid.Empty, null, false, new List<Error>() { new Error("BadRequest", "Invalid user") }));

        bool result = await useCase.Handle(new RegistrationConfirmationRequest("nobody@email.com"), Capture(responses));

        Assert.True(result); // no account enumeration
        email.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        UseCaseCodeResponse response = Assert.Single(responses);
        Assert.True(response.Success);
        Assert.Equal(AccountEmails.ConfirmationRequested, response.Message);
    }
    [Fact]
    public async Task Handle_AlreadyConfirmedEmail_SendsNothing()
    {
        var (useCase, repository, email, responses) = Create(new GatewayCodeResponse(UserId, string.Empty, true));

        Assert.True(await useCase.Handle(new RegistrationConfirmationRequest("me@email.com"), Capture(responses)));

        email.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
    [Fact]
    public async Task Handle_InvalidEmail_ShouldFail()
    {
        var (useCase, repository, email, responses) = Create(new GatewayCodeResponse(UserId, Code, true));

        bool result = await useCase.Handle(new RegistrationConfirmationRequest("email"), Capture(responses));

        Assert.False(result);
        repository.Verify(r => r.RegistrationConfirmation(It.IsAny<string>()), Times.Never);
        email.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        Assert.False(Assert.Single(responses).Success);
    }
}
