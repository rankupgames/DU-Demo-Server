using Microsoft.Extensions.Logging;

namespace Project_DU_Main_Console.Core;

/// <summary>
/// Static class for managing storage configuration and paths
/// </summary>
public static class StorageConfig
{
    /// <summary>
    /// Gets a path from environment variable or uses default if not set
    /// </summary>
    /// <param name="envKey">Environment variable key</param>
    /// <param name="defaultPath">Default path to use if environment variable is not set</param>
    /// <returns>Path string</returns>
    private static string GetEnvironmentPath(string envKey, string defaultPath)
    {
        var path = Environment.GetEnvironmentVariable(envKey);
        return !string.IsNullOrEmpty(path) ? path : defaultPath;
    }

    /// <summary>
    /// Gets the data storage path from environment variable or uses default
    /// </summary>
    public static string DataPath => GetEnvironmentPath("STORAGE_PATH", "/var/lib/data");

    /// <summary>
    /// Gets the media storage path from environment variable or uses default
    /// </summary>
    public static string MediaPath => GetEnvironmentPath("MEDIA_PATH", "/var/lib/data/media");

    /// <summary>
    /// Gets the config storage path from environment variable or uses default
    /// </summary>
    public static string ConfigPath => GetEnvironmentPath("CONFIG_PATH", Path.Combine(AppContext.BaseDirectory, "config"));

    /// <summary>
    /// Ensures all required storage directories exist, creating them if necessary
    /// </summary>
    /// <param name="logger">Logger instance for logging directory operations</param>
    /// <exception cref="Exception">Throws if directory creation fails</exception>
    public static void EnsureDirectoriesExist(ILogger logger)
    {
        var directories = new Dictionary<string, string>
        {
            { "Data", DataPath },
            { "Media", MediaPath },
            { "Config", ConfigPath }
        };

        foreach (var dir in directories)
        {
            try
            {
                if (!Directory.Exists(dir.Value))
                {
                    Directory.CreateDirectory(dir.Value);
                    logger.LogInformation($"Created {dir.Key} directory at: {dir.Value}");
                }
                else
                {
                    logger.LogInformation($"{dir.Key} directory exists at: {dir.Value}");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Failed to create/verify {dir.Key} directory at {dir.Value}");
                throw;
            }
        }
    }
}