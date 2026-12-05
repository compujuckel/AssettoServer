using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using AssettoServer.Server.Configuration;
using IniParser.Exceptions;
using Scriban;
using Serilog;
using YamlDotNet.Core;

namespace AssettoServer;

public static partial class CrashReportHelper
{
    private class Attachment
    {
        public required string Name { get; init; }
        public string? Type { get; init; }
        public required string Content { get; init; }
    }

    public static void HandleFatalException(Exception ex)
    {
        Log.Fatal(ex, "Fatal exception occurred");
        string? crashReportPath = null;

        if (IsConfigurationError(ex))
        {
            Program.ExitCode = Program.ConfigurationErrorExitCode;
        }

        var configLocations = Program.ConfigurationLocations;
        if (configLocations != null)
        {
            try
            {
                crashReportPath = GenerateCrashReport(configLocations, ex);
            }
            catch (Exception ex2)
            {
                Log.Error(ex2, "Error writing crash report");
            }
        }

        Log.CloseAndFlush();
        ExceptionHelper.PrintExceptionHelp(ex, Program.IsContentManager, crashReportPath);
    }
    
    private static bool IsConfigurationError(Exception ex)
    {
        return ex switch
        {
            ConfigurationException or ConfigurationParsingException or ParsingException or YamlException or JsonException => true,
            AggregateException aggregateException => aggregateException.InnerExceptions.Any(IsConfigurationError),
            _ => ex.InnerException != null && IsConfigurationError(ex.InnerException)
        };
    }

    public static string GenerateCrashReport(ConfigurationLocations locations, Exception exception)
    {
        Template template;
        using (var streamReader = EmbeddedResources.Crash_report.Md.Tpl.GetReader())
        {
            template = Template.Parse(streamReader.ReadToEnd());
        }

        var pluginConfigFiles = new List<Attachment>();
        foreach (var file in Directory.EnumerateFiles(locations.ConfigurationDirectory, "plugin_*.yml"))
        {
            pluginConfigFiles.Add(new Attachment
            {
                Name = Path.GetFileName(file),
                Type = "yml",
                Content = RedactFile(File.ReadAllText(file))
            });
        }
        
        Directory.CreateDirectory(ConfigurationLocations.CrashDirectory);
        var filename = $"crash_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
        var result = template.Render(new
        {
            Timestamp = DateTime.Now.ToString("g", CultureInfo.InvariantCulture),
            ServerVersion = ThisAssembly.AssemblyInformationalVersion,
            OsVersion = Environment.OSVersion.VersionString,
            CpuArchitecture = RuntimeInformation.ProcessArchitecture,
            ContentManager = Program.IsContentManager,
            Attachments = new List<Attachment>
            {
                new()
                {
                    Name = "Exception",
                    Content = $"{exception}\n{exception.StackTrace}"
                },
                new()
                {
                    Name = "extra_cfg.yml",
                    Type = "yml",
                    Content = RedactFile(File.ReadAllText(locations.ExtraCfgPath))
                },
                new()
                {
                    Name = "server_cfg.ini",
                    Type = "ini",
                    Content = RedactFile(File.ReadAllText(locations.ServerCfgPath))
                },
                new()
                {
                    Name = "entry_list.ini",
                    Type = "ini",
                    Content = RedactFile(File.ReadAllText(locations.EntryListPath))
                }
            }.Concat(pluginConfigFiles)
        });

        var path = Path.Join(ConfigurationLocations.CrashDirectory, filename);
        File.WriteAllText(path, result);
        return Path.GetFullPath(path);
    }

    [GeneratedRegex(@"((?:password|key|token|url)\s*[=:][ \t]*)(.*)$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SensitiveDataRegex(); 

    private static string RedactFile(string text)
    {
        return SensitiveDataRegex().Replace(text, "$1redacted");
    }
}
