using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: the user says or types one or more transactions; the AI output is post-processed
/// with the user's currency and only accounts and categories that belong to them.
/// </summary>
[TestFixture]
public class TransactionProcessingServiceTests : TestBase
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IAiService> _ai = null!;
    private Mock<IVoiceService> _voice = null!;
    private Mock<IAccountService> _accounts = null!;
    private Mock<ICategoryService> _categories = null!;
    private TransactionProcessingService _service = null!;
    private VoxSpend.Data.Entities.User _user = null!;
    private Mock<IUserAiService> _userAi = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _ai = new Mock<IAiService>();
        _voice = new Mock<IVoiceService>();
        _accounts = new Mock<IAccountService>();
        _categories = new Mock<ICategoryService>();

        var users = TestMockFactory.CreateUserServiceMock();
        _user = DataBuilder.CreateUser(u => { u.Id = _userId; u.DefaultCurrency = CurrencyCode.MYR; });
        users.Setup(u => u.GetUserByIdAsync(_userId)).ReturnsAsync(_user);

        _accounts.Setup(a => a.GetUserAccountsAsync(_userId))
            .ReturnsAsync(new[] { Account(7, isDefault: false), Account(42, isDefault: true) });
        _categories.Setup(c => c.GetCategoriesAsync(_userId))
            .ReturnsAsync(new[] { new CategoryDto { Id = 1, Name = "Food", Type = TransactionType.Expense } });

        _userAi = new Mock<IUserAiService>();
        _userAi.Setup(p => p.GetAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>())).ReturnsAsync(_ai.Object);
        _userAi.Setup(p => p.ReserveAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>())).Returns(Task.CompletedTask);

        _service = new TransactionProcessingService(
            _userAi.Object, _voice.Object, users.Object, _accounts.Object, _categories.Object);
    }

    private void AiReturns(params ExtractedTransaction[] extracted) =>
        _ai.Setup(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExtractionResponse { Transactions = extracted.ToList() });

    /// <summary>No request went to the model (reading its Name/Model for telemetry is not a call).</summary>
    private void AiWasNeverAsked() =>
        _ai.Verify(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

    private static AccountDto Account(int id, bool isDefault) => new()
    {
        Id = id, Name = $"Account {id}", Currency = "MYR", Icon = "wallet", Color = "#000000", IsActive = true, IsDefault = isDefault
    };

    private static ExtractedTransaction Lunch(int? accountId = null) => new()
    {
        Description = "Lunch", Amount = 12m, Type = "expense", CategoryId = 1, AccountId = accountId
    };

    [Test]
    public async Task UsesDefaultAccountAndUserCurrency()
    {
        AiReturns(Lunch(), Lunch());

        var result = await _service.ExtractFromTextAsync("lunch 12 and gas 40", _userId);

        result.Should().HaveCount(2).And.OnlyContain(t => t.AccountId == 42 && t.Currency == CurrencyCode.MYR);
    }

    [Test]
    public async Task KeepsAnAccountTheUserNamed()
    {
        AiReturns(Lunch(accountId: 7));

        var result = (await _service.ExtractFromTextAsync("lunch 12 with account 7", _userId)).Single();

        result.AccountId.Should().Be(7);
    }

    [Test]
    public async Task AccountIdNotOwnedByUser_IsReplacedWithTheirDefault()
    {
        AiReturns(Lunch(accountId: 1)); // regression: id 1 may belong to another user

        var result = (await _service.ExtractFromTextAsync("lunch 12", _userId)).Single();

        result.AccountId.Should().Be(42);
    }

    [Test]
    public async Task OnlyAsksForTheUsersOwnCategories()
    {
        AiReturns(Lunch());

        await _service.ExtractFromTextAsync("lunch 12", _userId);

        _categories.Verify(c => c.GetCategoriesAsync(_userId), Times.Once);
        _categories.VerifyNoOtherCalls();
    }

    [Test]
    public async Task AiReturnsNothing_ReturnsEmpty()
    {
        _ai.Setup(a => a.ProcessAsync<ExtractionResponse>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ExtractionResponse?)null);

        var result = await _service.ExtractFromTextAsync("mumble", _userId);

        result.Should().BeEmpty();
    }

    [Test]
    public async Task EmptyText_Throws()
    {
        var act = () => _service.ExtractFromTextAsync("   ", _userId);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task ExtractFromSpeech_NoSpeech_ThrowsWithoutCallingAi()
    {
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync(SpeechTranscriptionResult.NoSpeechDetected());

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        var act = () => _service.ExtractFromSpeechAsync(audio, _userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage(SpeechTranscriptionResult.NoSpeechMessage);
        AiWasNeverAsked();
    }

    [Test]
    public async Task ExtractFromSpeech_ErrorResult_ThrowsErrorWithoutCallingAi()
    {
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync(SpeechTranscriptionResult.Failed("STT service unavailable"));

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        var act = () => _service.ExtractFromSpeechAsync(audio, _userId);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("STT service unavailable");
        AiWasNeverAsked();
    }

    [Test]
    public async Task ExtractFromSpeech_FailureAfterTranscribing_StillCountsTheRequest()
    {
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync(SpeechTranscriptionResult.NoSpeechDetected());

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        var act = () => _service.ExtractFromSpeechAsync(audio, _userId);

        await act.Should().ThrowAsync<InvalidOperationException>();
        _userAi.Verify(p => p.ReserveAsync(_userId, It.IsAny<AiSelection?>()), Times.Once);
    }

    [Test]
    public async Task ExtractFromSpeech_DailyLimitReached_NeverTranscribes()
    {
        _userAi.Setup(p => p.ReserveAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>()))
            .ThrowsAsync(new AiDailyLimitExceededException("limit"));

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        var act = () => _service.ExtractFromSpeechAsync(audio, _userId);

        await act.Should().ThrowAsync<AiDailyLimitExceededException>();
        _voice.Verify(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task ExtractFromText_NoAccounts_DoesNotCountTheRequest()
    {
        _accounts.Setup(a => a.GetUserAccountsAsync(_userId)).ReturnsAsync(Array.Empty<AccountDto>());

        var act = () => _service.ExtractFromTextAsync("lunch 12", _userId);

        await act.Should().ThrowAsync<ValidationException>();
        _userAi.Verify(p => p.ReserveAsync(It.IsAny<Guid>(), It.IsAny<AiSelection?>()), Times.Never);
        AiWasNeverAsked();
    }

    [Test]
    public async Task ExtractFromText_Success_CountsOneAiRequest()
    {
        AiReturns(Lunch());

        await _service.ExtractFromTextAsync("lunch 12", _userId);

        _userAi.Verify(p => p.ReserveAsync(_userId, It.IsAny<AiSelection?>()), Times.Once);
    }

    [Test]
    public async Task ExtractFromSpeech_Success_SetsOriginalVoiceText()
    {
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync(SpeechTranscriptionResult.Succeeded("lunch 12"));
        AiReturns(Lunch());

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        var result = (await _service.ExtractFromSpeechAsync(audio, _userId)).Single();

        result.OriginalVoiceText.Should().Be("lunch 12");
    }

    [TestCase(null, "tw", "tw")]
    [TestCase("en", "tw", "en")]
    [TestCase(null, null, null)]
    public async Task ExtractFromSpeech_NoRequestedLanguage_UsesTheUsersVoiceLanguage(
        string? requested, string? userVoiceLanguage, string? expected)
    {
        _user.VoiceLanguage = userVoiceLanguage;
        _voice.Setup(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), It.IsAny<string>()))
            .ReturnsAsync(SpeechTranscriptionResult.Succeeded("lunch 12"));
        AiReturns(Lunch());

        using var audio = new MemoryStream(new byte[] { 1, 2, 3 });
        await _service.ExtractFromSpeechAsync(audio, _userId, requested);

        _voice.Verify(v => v.ConvertSpeechToTextAsync(It.IsAny<Stream>(), expected), Times.Once);
    }
}
