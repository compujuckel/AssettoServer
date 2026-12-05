using System.IO;
using AssettoServer.Server.Configuration;
using AssettoServer.Server.Configuration.Extra;
using AssettoServer.Utils;
using Serilog;
using Serilog.Enrichers.Sensitive;
using Serilog.Events;
using Serilog.Sinks.Grafana.Loki;
using Serilog.Sinks.Journald;
using Serilog.Templates;

namespace AssettoServer;

internal static class Logging
{
    internal static void CreateLogger(bool isContentManager, string? preset, bool useVerboseLogging, bool redactIpAddresses = false, LokiSettings? lokiSettings = null)
    {
        Log.CloseAndFlush();
        
        if (lokiSettings?.IsValid() == true)
        {
            CreateLokiLogger(isContentManager, preset, lokiSettings, useVerboseLogging, redactIpAddresses);
        }
        else
        {
            Log.Logger = BaseLoggerConfiguration(isContentManager, preset, useVerboseLogging, redactIpAddresses).CreateLogger();
        }
    }

    internal static void CreateCliLogger()
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .CreateLogger();
    }

    private static void CreateLokiLogger(bool isContentManager, string? preset, LokiSettings lokiSettings, bool useVerboseLogging, bool redactIpAddresses)
    {
        Log.Logger = BaseLoggerConfiguration(isContentManager, preset, useVerboseLogging, redactIpAddresses)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithProperty("Preset", preset ?? "")
            .WriteTo.GrafanaLoki(lokiSettings.Url!,
                credentials: new LokiCredentials
                {
                    Login = lokiSettings.Login!,
                    Password = lokiSettings.Password!
                },
                textFormatter: new LokiJsonTextFormatter(),
                propertiesAsLabels: ["MachineName", "Preset"])
            .CreateLogger();
    }

    private static LoggerConfiguration BaseLoggerConfiguration(bool isContentManager, string? preset, bool useVerboseLogging, bool redactIpAddresses)
    {
        var logPrefix = string.IsNullOrEmpty(preset) ? "log" : preset;
        var loggerConfiguration = new LoggerConfiguration()
            .MinimumLevel.Override("AssettoServer.Network.Http.Authentication.ACClientAuthenticationHandler",
                LogEventLevel.Warning)
            .MinimumLevel.Override("AspNetCore.Authentication.ApiKey.ApiKeyInHeaderHandler", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Grpc", LogEventLevel.Warning)
            // We do our own logging for these exceptions. The default Microsoft log statements are a bit too confusing for users
            .Filter.ByExcluding("EventId.Name = 'HostedServiceStartupFaulted' or EventId.Name = 'BackgroundServiceFaulted' or EventId.Name = 'BackgroundServiceStoppingHost'");

        if (redactIpAddresses)
        {
            loggerConfiguration.Enrich.WithSensitiveDataMasking(o =>
            {
                o.ExcludeProperties.Add("ServerInviteLink");
                o.ExcludeProperties.Add("RouterPage");
                o.ExcludeProperties.Add("LocalIp");
                o.MaskingOperators = [new IpAddressMaskingOperator()];
            });
        }

        if (SerilogJournaldSink.IsStderrConnectedToJournal())
        {
            loggerConfiguration.WriteTo.Journald();
        }
        else
        {
            loggerConfiguration.WriteTo.Async(a =>
            {
                if (isContentManager)
                {
                    a.Console(new ExpressionTemplate(
                        "{#if @l = 'Debug'}…{#else if @l = 'Warning'}‽{#else if @l = 'Error' or @l = 'Fatal'}▲{#else} {#end} {@m}\n{@x}"));
                }
                else
                {
                    a.Console();
                }
            });
        }
        
        loggerConfiguration.WriteTo.File(Path.Join(ConfigurationLocations.LogsDirectory, $"{logPrefix}-.txt"), rollingInterval: RollingInterval.Day);

        if (useVerboseLogging)
            loggerConfiguration.MinimumLevel.Verbose();
        else
            loggerConfiguration.MinimumLevel.Debug();

        return loggerConfiguration;
    }
}
