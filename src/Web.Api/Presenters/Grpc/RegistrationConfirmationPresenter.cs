using AutoMapper;
using Web.Api.Core.DTO.UseCaseResponses;
namespace Web.Api.Presenters.Grpc;
/// <summary>
/// For RegistrationConfirmation and ForgotPassword: only success / errors are returned. The one-time code is emailed, never returned.
/// </summary>
public class RegistrationConfirmationPresenter : PresenterBase<CodeResponse>
{
    public Identity.Response Response { get => BaseResponse; }
    public RegistrationConfirmationPresenter(IMapper mapper) : base(mapper) { }
}
