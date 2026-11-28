using System.Text;
using FluentAssertions;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: FFmpeg is missing on the server. Azure's short-audio REST API still accepts WAV and Ogg/Opus
/// as recorded, but not WebM (Chrome/Android) or MP4 (Safari), which must fail instead of being sent as WAV.
/// </summary>
[TestFixture]
public class AzureSpeechContentTypeTests
{
    private string _path = null!;

    [SetUp]
    public void SetUp() => _path = Path.GetTempFileName();

    [TearDown]
    public void TearDown() => File.Delete(_path);

    [Test]
    public void Ogg_IsSentAsOggOpus()
    {
        File.WriteAllBytes(_path, Encoding.ASCII.GetBytes("OggS\0\x02rest-of-file"));
        AzureSpeechVoiceService.DetectDirectContentType(_path).Should().Be("audio/ogg; codecs=opus");
    }

    [Test]
    public void Wav_IsSentAsPcmWav()
    {
        File.WriteAllBytes(_path, Encoding.ASCII.GetBytes("RIFF\x24\0\0\0WAVEfmt "));
        AzureSpeechVoiceService.DetectDirectContentType(_path).Should().Be("audio/wav; codecs=audio/pcm");
    }

    [Test]
    public void WebM_IsNotSentDirectly()
    {
        File.WriteAllBytes(_path, new byte[] { 0x1A, 0x45, 0xDF, 0xA3, 0x9F, 0x42, 0x86, 0x81, 0x01, 0x42, 0xF7, 0x81 });
        AzureSpeechVoiceService.DetectDirectContentType(_path).Should().BeNull();
    }

    [Test]
    public void TinyFile_IsNotSentDirectly()
    {
        File.WriteAllBytes(_path, new byte[] { 0x52 });
        AzureSpeechVoiceService.DetectDirectContentType(_path).Should().BeNull();
    }
}
