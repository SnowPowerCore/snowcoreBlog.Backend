using FluentAssertions;
using MaybeResults;
using snowcoreBlog.Backend.ConsentManagement.Context;
using snowcoreBlog.Backend.ConsentManagement.Steps.Consent.Save;
using snowcoreBlog.PublicApi.BusinessObjects.Dto;
using snowcoreBlog.PublicApi.Constants;

namespace snowcoreBlog.Backend.ConsentManagement.Tests.Steps;

public class ValidatePolicyVersionStepTests
{
    private readonly ValidatePolicyVersionStep _step = new();

    [Fact]
    public async Task InvokeAsync_CurrentPolicyVersion_ContinuesPipeline()
    {
        // Arrange
        var continued = false;
        Task<IMaybe<CookieConsentDto>> Next(SaveCookieConsentContext context, CancellationToken token = default)
        {
            continued = true;
            return Task.FromResult(Maybe.Create(new CookieConsentDto()));
        }

        var context = new SaveCookieConsentContext(new SaveCookieConsentDto
        {
            PolicyVersion = CookieConsentConstants.CurrentPolicyVersion
        });

        // Act
        await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        continued.Should().BeTrue();
    }

    [Fact]
    public async Task InvokeAsync_OutdatedPolicyVersion_ShortCircuitsWithTypedError()
    {
        // Arrange
        static Task<IMaybe<CookieConsentDto>> Next(SaveCookieConsentContext context, CancellationToken token = default)
            => throw new InvalidOperationException("The pipeline must not continue past an outdated policy version.");

        var context = new SaveCookieConsentContext(new SaveCookieConsentDto
        {
            PolicyVersion = CookieConsentConstants.CurrentPolicyVersion - 1
        });

        // Act
        var result = await _step.InvokeAsync(context, Next, TestContext.Current.CancellationToken);

        // Assert
        result.Should().BeAssignableTo<INone<CookieConsentDto>>();
    }
}