using FFMpegCore;
using NLog;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>Converts a recording Gemini doesn't list as supported (WebM, MP4) into one it does.</summary>
    public interface IAudioTranscoder
    {
        /// <summary>The audio as 16 kHz mono FLAC, or null when conversion isn't possible (FFmpeg missing or failed).</summary>
        Task<AudioInput?> ToFlacAsync(AudioInput audio, CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// FFmpeg, as for Azure Speech (<c>FFMpeg:BinaryFolder</c>, else ffmpeg on PATH). 16 kHz mono is what speech models
    /// use anyway, and FLAC keeps it lossless at roughly 0.5 MB per minute.
    /// </summary>
    public sealed class FfmpegAudioTranscoder : IAudioTranscoder
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static readonly TimeSpan TranscodeTimeout = TimeSpan.FromSeconds(45);

        public async Task<AudioInput?> ToFlacAsync(AudioInput audio, CancellationToken cancellationToken = default)
        {
            var tempBase = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            var input = tempBase + ".audio";
            var output = tempBase + ".flac";
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TranscodeTimeout);
            var ct = timeoutCts.Token;

            try
            {
                await using (var fs = new FileStream(input, FileMode.CreateNew))
                    await fs.WriteAsync(audio.Data, ct);

                await FFMpegArguments
                    .FromFileInput(input, false, options => options
                        .WithCustomArgument("-protocol_whitelist file"))
                    .OutputToFile(output, true, options => options
                        .WithCustomArgument("-vn -sn -dn")
                        .WithCustomArgument("-ar 16000")
                        .WithCustomArgument("-ac 1")
                        .WithCustomArgument("-t 180")
                        .WithCustomArgument("-fs 20971520")
                        .ForceFormat("flac"))
                    .CancellableThrough(ct)
                    .ProcessAsynchronously();

                if (!File.Exists(output) || new FileInfo(output).Length == 0)
                    return null;
                return audio with { Data = await File.ReadAllBytesAsync(output, ct), MimeType = AudioMimeTypes.Flac };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                Log.Warn("FFmpeg did not convert {MimeType} audio to FLAC within {Timeout}s; sending it as recorded",
                    LogText.Safe(audio.MimeType), TranscodeTimeout.TotalSeconds);
                return null;
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "FFmpeg could not convert {MimeType} audio to FLAC (is ffmpeg installed, or FFMpeg:BinaryFolder set?)",
                    LogText.Safe(audio.MimeType));
                return null;
            }
            finally
            {
                TryDelete(input);
                TryDelete(output);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (IOException ex)
            {
                Log.Warn(ex, "Failed to delete a temporary audio file");
            }
        }
    }
}
