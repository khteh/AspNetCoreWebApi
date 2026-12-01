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

public class ForgotPasswordUseCaseUnitTests
{
    private const string Code = "UmVzZXRDb2RlRm9yVW5pdFRlc3RzT25seQ";

    private static (ForgotPasswordUseCase UseCase, Mock<IUserRepository> Repository, Mock<IEmail> Email) Create(GatewayCodeResponse repositoryResponse)
    {
        var repository = new Mock<IUserRepository>();
        repository.Setup(r => r.ForgotPassword(It.IsAny<string>())).ReturnsAsync(repositoryResponse);
        var email = new Mock<IEmail>();
        email.Setup(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);
        return (new ForgotPasswordUseCase(new Mock<ILogger<ForgotPasswordUseCase>>().Object, repository.Object, email.Object), repository, email);
    }
    private static IOutputPort<UseCaseCodeResponse> Capture(List<UseCaseCodeResponse> responses)
    {
        var port = new Mock<IOutputPort<UseCaseCodeResponse>>();
        port.Setup(p => p.Handle(It.IsAny<UseCaseCodeResponse>())).Callback<UseCaseCodeResponse>(responses.Add).Returns(Task.CompletedTask);
        return port.Object;
    }

    [Fact]
    public async Task Handle_ForgotPassword_InvalidEmail_ShouldFail()
    {
        var (useCase, repository, email) = Create(new GatewayCodeResponse(Guid.Empty, string.Empty, false));
        var responses = new List<UseCaseCodeResponse>();

        bool result = await useCase.Handle(new ForgotPasswordRequest("Hello World!!!"), Capture(responses));

        Assert.False(result);
        repository.Verify(r => r.ForgotPassword(It.IsAny<string>()), Times.Never);
        email.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        Assert.False(Assert.Single(responses).Success);
    }
    [Fact]
    public async Task Handle_ForgotPassword_ValidEmail_EmailsTheCodeAndNeverReturnsIt()
    {
        var (useCase, repository, email) = Create(new GatewayCodeResponse(Guid.NewGuid(), Code, true));
        var responses = new List<UseCaseCodeResponse>();

        bool result = await useCase.Handle(new ForgotPasswordRequest("me@email.com"), Capture(responses));

        Assert.True(result);
        email.Verify(e => e.SendEmailAsync("me@email.com", AccountEmails.ResetPasswordSubject, It.Is<string>(text => text.Contains(Code)), It.Is<string>(html => html.Contains(Code))), Times.Once);
        UseCaseCodeResponse response = Assert.Single(responses);
        Assert.True(response.Success);
        Assert.True(string.IsNullOrEmpty(response.Code));
        Assert.Equal(Guid.Empty, response.Id);
    }
    [Fact]
    public async Task Handle_ForgotPassword_UnknownOrUnconfirmedEmail_ReturnsTheSameAnswerWithoutSendingAnything()
    {
        var (useCase, repository, email) = Create(new GatewayCodeResponse(Guid.Empty, null, false, new List<Error>() { new Error("BadRequest", "Cannot reset password of invalid user") }));
        var responses = new List<UseCaseCodeResponse>();

        bool result = await useCase.Handle(new ForgotPasswordRequest("nobody@email.com"), Capture(responses));

        Assert.True(result); // no account enumeration
        email.Verify(e => e.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        UseCaseCodeResponse response = Assert.Single(responses);
        Assert.True(response.Success);
        Assert.Equal(AccountEmails.PasswordResetRequested, response.Message);
    }
}
