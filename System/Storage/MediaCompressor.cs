using FFMpegCore;
using FFMpegCore.Pipes;
using Microsoft.Extensions.Logging;
using System.Drawing;

namespace Project_DU_Main_Console.Core;

public static class MediaCompressor
{
    private static readonly string FFmpegPath = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
    
    /// <summary>
    /// Compression settings for different media types
    /// </summary>
    private static class CompressionSettings
    {
        public static class Video
        {
            public const string Codec = "libx264";
            public const int Crf = 23; // 0-51: lower means better quality, 23 is default
            public const string AudioCodec = "aac";
            public const int AudioBitrate = 128; // kbps
        }

        public static class Audio
        {
            public const string Codec = "libmp3lame";
            public const int Bitrate = 192; // kbps
        }

        public static class Image
        {
            public const int JpegQuality = 85; // 0-100
            public const int MaxWidth = 1920;
            public const int MaxHeight = 1080;
        }
    }

    /// <summary>
    /// Initialize FFmpeg with required binaries
    /// </summary>
    public static void Initialize()
    {
        try
        {
            GlobalFFOptions.Configure(new FFOptions { BinaryFolder = FFmpegPath });
            Program.TriggerLog("FFmpeg initialized successfully", LogLevel.Information);
        }
        catch (Exception ex)
        {
            Program.TriggerLog($"Failed to initialize FFmpeg: {ex.Message}", LogLevel.Error);
            throw;
        }
    }

    /// <summary>
    /// Compress media based on its type
    /// </summary>
    public static async Task<byte[]> CompressMedia(byte[] inputData, string mediaType, string fileName)
    {
        try
        {
            if (string.IsNullOrEmpty(mediaType))
                throw new ArgumentException("Media type cannot be empty");

            return mediaType.ToLower() switch
            {
                var t when t.StartsWith("video/") => await CompressVideo(inputData, fileName),
                var t when t.StartsWith("audio/") => await CompressAudio(inputData, fileName),
                var t when t.StartsWith("image/") => await CompressImage(inputData, fileName),
                _ => throw new ArgumentException($"Unsupported media type: {mediaType}")
            };
        }
        catch (Exception ex)
        {
            Program.TriggerLog($"Media compression failed: {ex.Message}", LogLevel.Error);
            return inputData; // Return original if compression fails
        }
    }

    /// <summary>
    /// Compress video using FFmpeg
    /// </summary>
    private static async Task<byte[]> CompressVideo(byte[] inputData, string fileName)
    {
        var tempInputPath = Path.Combine(Path.GetTempPath(), $"input_{fileName}");
        var tempOutputPath = Path.Combine(Path.GetTempPath(), $"output_{fileName}");

        try
        {
            await File.WriteAllBytesAsync(tempInputPath, inputData);

            await FFMpegArguments
                .FromFileInput(tempInputPath)
                .OutputToFile(tempOutputPath, true, options => options
                    .WithVideoCodec(CompressionSettings.Video.Codec)
                    .WithConstantRateFactor(CompressionSettings.Video.Crf)
                    .WithAudioCodec(CompressionSettings.Video.AudioCodec)
                    .WithAudioBitrate(CompressionSettings.Video.AudioBitrate))
                .ProcessAsynchronously();

            return await File.ReadAllBytesAsync(tempOutputPath);
        }
        finally
        {
            // Cleanup temp files
            if (File.Exists(tempInputPath)) File.Delete(tempInputPath);
            if (File.Exists(tempOutputPath)) File.Delete(tempOutputPath);
        }
    }

    /// <summary>
    /// Compress audio using FFmpeg
    /// </summary>
    private static async Task<byte[]> CompressAudio(byte[] inputData, string fileName)
    {
        var tempInputPath = Path.Combine(Path.GetTempPath(), $"input_{fileName}");
        var tempOutputPath = Path.Combine(Path.GetTempPath(), $"output_{fileName}");

        try
        {
            await File.WriteAllBytesAsync(tempInputPath, inputData);

            await FFMpegArguments
                .FromFileInput(tempInputPath)
                .OutputToFile(tempOutputPath, true, options => options
                    .WithAudioCodec(CompressionSettings.Audio.Codec)
                    .WithAudioBitrate(CompressionSettings.Audio.Bitrate))
                .ProcessAsynchronously();

            return await File.ReadAllBytesAsync(tempOutputPath);
        }
        finally
        {
            // Cleanup temp files
            if (File.Exists(tempInputPath)) File.Delete(tempInputPath);
            if (File.Exists(tempOutputPath)) File.Delete(tempOutputPath);
        }
    }

    /// <summary>
    /// Compress image using FFmpeg
    /// </summary>
    private static async Task<byte[]> CompressImage(byte[] inputData, string fileName)
    {
        var tempInputPath = Path.Combine(Path.GetTempPath(), $"input_{fileName}");
        var tempOutputPath = Path.Combine(Path.GetTempPath(), $"output_{fileName}");

        try
        {
            await File.WriteAllBytesAsync(tempInputPath, inputData);

            await FFMpegArguments
                .FromFileInput(tempInputPath)
                .OutputToFile(tempOutputPath, true, options => options
                    .WithVideoFilters(filterOptions => filterOptions
                        .Scale(width: CompressionSettings.Image.MaxWidth, height: CompressionSettings.Image.MaxHeight))
                    .WithConstantRateFactor(CompressionSettings.Image.JpegQuality))
                .ProcessAsynchronously();

            return await File.ReadAllBytesAsync(tempOutputPath);
        }
        finally
        {
            // Cleanup temp files
            if (File.Exists(tempInputPath)) File.Delete(tempInputPath);
            if (File.Exists(tempOutputPath)) File.Delete(tempOutputPath);
        }
    }
} 