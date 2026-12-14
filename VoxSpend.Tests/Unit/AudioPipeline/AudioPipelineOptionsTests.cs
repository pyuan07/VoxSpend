using FluentAssertions;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Services.AudioPipeline;

namespace VoxSpend.Tests.Unit.AudioPipeline;

/// <summary>Scenario: the operator switches the voice pipeline with settings or environment variables only.</summary>
[TestFixture]
public class AudioPipelineOptionsTests
{
    private static AudioPipelineOptions Read(params (string Key, string? Value)[] values) =>
        AudioPipelineOptions.FromConfiguration(new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => v.Key, v => v.Value))
            .Build());

    [Test]
    public void NothingSet_IsLegacyWithDefaults()
    {
        var options = Read();

        options.Provider.Should().Be(AudioPipelineOptions.Legacy);
        options.UsesDirectAudio.Should().BeFalse();
        options.FallbackToLegacy.Should().BeTrue();
        options.Vertex.Model.Should().Be("gemini-2.5-flash");
        options.Vertex.Location.Should().Be("us-central1");
        options.Validate().Should().BeEmpty();
    }

    [Test]
    public void ReadsTheFlatEnvironmentVariables()
    {
        var options = Read(
            ("AUDIO_PIPELINE_PROVIDER", "vertex_ai"),
            ("VERTEX_AI_PROJECT_ID", "my-project"),
            ("VERTEX_AI_LOCATION", "asia-southeast1"),
            ("VERTEX_AI_MODEL", "gemini-2.5-flash-lite"),
            ("VERTEX_AI_FALLBACK_TO_LEGACY", "false"),
            ("VERTEX_AI_THINKING_BUDGET", "0"));

        options.UsesDirectAudio.Should().BeTrue();
        options.FallbackToLegacy.Should().BeFalse();
        options.Vertex.ProjectId.Should().Be("my-project");
        options.Vertex.Location.Should().Be("asia-southeast1");
        options.Vertex.Model.Should().Be("gemini-2.5-flash-lite");
        options.Vertex.ThinkingBudget.Should().Be(0);
        options.Validate().Should().BeEmpty();
    }

    [Test]
    public void SectionSettingWinsOverTheFlatVariable_AndPlaceholdersCountAsUnset()
    {
        Read(("AudioPipeline:Provider", "legacy"), ("AUDIO_PIPELINE_PROVIDER", "vertex_ai"))
            .Provider.Should().Be("legacy");
        Read(("AudioPipeline:Provider", "${AUDIO_PIPELINE_PROVIDER}"), ("AUDIO_PIPELINE_PROVIDER", "vertex_ai"))
            .Provider.Should().Be("vertex_ai");
        Read(("AudioPipeline:Vertex:ProjectId", "PLACEHOLDER_PROJECT")).Vertex.ProjectId.Should().BeNull();
    }

    [TestCase("Vertex-AI")]
    [TestCase(" VERTEX_AI ")]
    public void ProviderNameIsForgiving(string value) =>
        Read(("AudioPipeline:Provider", value), ("AudioPipeline:Vertex:ProjectId", "p")).UsesDirectAudio.Should().BeTrue();

    [Test]
    public void VertexWithoutProject_IsAStartupError() =>
        Read(("AudioPipeline:Provider", "vertex_ai")).Validate()
            .Should().ContainSingle().Which.Should().Contain("VERTEX_AI_PROJECT_ID");

    [Test]
    public void UnknownProvider_IsAStartupError() =>
        Read(("AudioPipeline:Provider", "whisper")).Validate()
            .Should().ContainSingle().Which.Should().Contain("legacy, vertex_ai");

    [TestCase("audio/webm; codecs=opus", "audio/webm")]
    [TestCase("video/webm", "audio/webm")]
    [TestCase("audio/x-m4a", "audio/mp4")]
    [TestCase("audio/mpeg", "audio/mp3")]
    [TestCase("AUDIO/WAV", "audio/wav")]
    [TestCase(null, "audio/webm")]
    [TestCase("application/octet-stream", "audio/webm")]
    public void NormalizesMimeTypes(string? given, string expected) =>
        AudioMimeTypes.Normalize(given).Should().Be(expected);

    [Test]
    public void LoggedTextCannotStartANewLogLine()
    {
        LogText.Safe("audio/webm\r\nFAKE LOG LINE").Should().Be("audio/webm__FAKE LOG LINE");
        LogText.Safe(new string('x', 500)).Should().HaveLength(100);
        LogText.Safe(null).Should().BeEmpty();
    }
}
