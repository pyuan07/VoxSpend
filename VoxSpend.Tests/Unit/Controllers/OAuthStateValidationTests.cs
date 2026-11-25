using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using VoxSpend.Core.Services;
using VoxSpend.WebApi.Controllers;

namespace VoxSpend.Tests.Unit.Controllers;

[TestFixture]
public class OAuthStateValidationTests
{
    private sealed class TestAuthController : BaseAuthController
    {
        public TestAuthController() : base(new Mock<IUriValidationService>().Object) { }
        public IActionResult? Validate(string? state) => ValidateOAuthState(state);
    }

    [TestCase("google.0123456789abcdef0123456789abcdef")]
    [TestCase("microsoft.ABCDEFGHIJKLMNOP")]
    public void ValidateOAuthState_WellFormed_ReturnsNull(string state)
    {
        new TestAuthController().Validate(state).Should().BeNull();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("too-short")]
    [TestCase("google.abc<script>alert(1)</script>xyz")]
    [TestCase("google.abc&redirect_uri=https://evil.com")]
    public void ValidateOAuthState_MissingOrMalformed_ReturnsBadRequest(string? state)
    {
        new TestAuthController().Validate(state).Should().BeOfType<BadRequestObjectResult>();
    }
}
