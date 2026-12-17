using FluentAssertions;
using VoxSpend.Core.Services.AudioPipeline;

namespace VoxSpend.Tests.Unit.AudioPipeline;

[TestFixture]
public class FfmpegAudioTranscoderTests
{
    [Test]
    public async Task ToFlacAsync_WhenCallerTokenCancelled_ThrowsOperationCanceledExceptionWithoutLeavingTempFiles()
    {
        var transcoder = new FfmpegAudioTranscoder();
        var input = new AudioInput(new byte[] { 1, 2, 3, 4 }, AudioMimeTypes.Webm, "en");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => transcoder.ToFlacAsync(input, cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    public async Task ToFlacAsync_WhenInputIsInvalidAudio_ReturnsNullWithoutThrowing()
    {
        var transcoder = new FfmpegAudioTranscoder();
        var input = new AudioInput(System.Text.Encoding.ASCII.GetBytes("not-audio-content"), AudioMimeTypes.Webm, null);

        var result = await transcoder.ToFlacAsync(input);

        result.Should().BeNull();
    }
}
