using FFMpegCore;

namespace VoxSpend.Core.Services.AudioPipeline;

/// <summary>Shared sandboxed FFmpeg audio transcoding and temp-file cleanup helpers.</summary>
internal static class FfmpegRunner
{
    public static Task<bool> TranscodeAsync(
        string inputPath,
        string outputPath,
        string format,
        int maxDurationSeconds,
        long maxOutputBytes,
        CancellationToken cancellationToken)
    {
        return FFMpegArguments
            .FromFileInput(inputPath, false, options => options
                .WithCustomArgument("-protocol_whitelist file"))
            .OutputToFile(outputPath, true, options => options
                .WithCustomArgument("-vn -sn -dn")
                .WithCustomArgument("-ar 16000")
                .WithCustomArgument("-ac 1")
                .WithCustomArgument($"-t {maxDurationSeconds}")
                .WithCustomArgument($"-fs {maxOutputBytes}")
                .ForceFormat(format))
            .CancellableThrough(cancellationToken)
            .ProcessAsynchronously();
    }

    public static void TryDeleteTempFile(string? path, Action<Exception>? onError = null)
    {
        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            onError?.Invoke(ex);
        }
    }
}
