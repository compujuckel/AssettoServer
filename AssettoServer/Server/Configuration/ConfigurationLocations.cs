using System;
using System.IO;

namespace AssettoServer.Server.Configuration;

public class ConfigurationLocations
{
    private static readonly string? EnvStateDirectory = Environment.GetEnvironmentVariable("STATE_DIRECTORY");
    private static readonly string? EnvCacheDirectory = Environment.GetEnvironmentVariable("CACHE_DIRECTORY");
    private static readonly string? EnvLogsDirectory = Environment.GetEnvironmentVariable("LOGS_DIRECTORY");
    private static readonly string? EnvConfigurationDirectory = Environment.GetEnvironmentVariable("CONFIGURATION_DIRECTORY");

    public static readonly string CrashDirectory = string.IsNullOrEmpty(EnvLogsDirectory) ? "crash" : Path.Join(EnvLogsDirectory, "crash");
    public static readonly string LogsDirectory = string.IsNullOrEmpty(EnvLogsDirectory) ? "logs" : EnvLogsDirectory;
    public static readonly string CacheDirectory = string.IsNullOrEmpty(EnvCacheDirectory) ? "cache" : EnvCacheDirectory;
    
    public required string ConfigurationDirectory { get; init; }
    public required string ServerCfgPath { get; init; }
    public required string EntryListPath { get; init; }
    public required string ExtraCfgPath { get; init; }
    public required string CSPExtraOptionsPath { get; init; }
    public required string CMContentJsonPath { get; init; }
    public required string CMWrapperParamsPath { get; init; }

    public static ConfigurationLocations FromOptions(string? preset, string? serverCfgPath, string? entryListPath)
    {
        if (!string.IsNullOrEmpty(EnvStateDirectory))
        {
            Directory.SetCurrentDirectory(EnvStateDirectory);
        }
        
        string baseFolder;
        if (!string.IsNullOrEmpty(EnvConfigurationDirectory))
        {
            baseFolder = string.IsNullOrEmpty(preset) ? EnvConfigurationDirectory : Path.Join(EnvConfigurationDirectory, preset);
        }
        else
        {
            baseFolder = string.IsNullOrEmpty(preset) ? "cfg" : Path.Join("presets", preset);
        }

        if (string.IsNullOrEmpty(entryListPath))
        {
            entryListPath = Path.Join(baseFolder, "entry_list.ini");
        }

        if (string.IsNullOrEmpty(serverCfgPath))
        {
            serverCfgPath = Path.Join(baseFolder, "server_cfg.ini");
        }
        else
        {
            baseFolder = Path.GetDirectoryName(serverCfgPath)!;
        }

        return new ConfigurationLocations
        {
            ConfigurationDirectory = baseFolder,
            ServerCfgPath = serverCfgPath,
            EntryListPath = entryListPath,
            ExtraCfgPath = Path.Join(baseFolder, "extra_cfg.yml"),
            CSPExtraOptionsPath = Path.Join(baseFolder, "csp_extra_options.ini"),
            CMContentJsonPath = Path.Join(baseFolder, "cm_content", "content.json"),
            CMWrapperParamsPath = Path.Join(baseFolder, "cm_wrapper_params.json")
        };
    }

    public string DrsZonePath(string track, string trackLayout)
    {
        return string.IsNullOrEmpty(trackLayout)
            ? Path.Join("content", "tracks", track, "data", "drs_zones.ini")
            : Path.Join("content", "tracks", track, trackLayout, "data","drs_zones.ini");
    }
}
