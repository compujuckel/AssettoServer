using System.CommandLine;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AssettoServer.Server.Configuration;
using AssettoServer.Server.Configuration.Extra;
using Serilog;

namespace AssettoServer.CliCommands;

public static class NewPresetCommand
{
    public static Command CreateCommand()
    {
        var nameArgument = new Argument<string>("name") { Description = "Name of the new preset", Arity = ArgumentArity.ExactlyOne };
        var pathOption = new Option<string?>("--path") { Description = "Directory to create the preset in (default: presets)" };
        var schemaPathOption = new Option<string?>("--schema-path") { Description = "Directory containing the configuration schemas (default: cfg/schemas)" };

        var command = new Command("new-preset", "Create a new configuration preset with the default server configuration");
        command.Arguments.Add(nameArgument);
        command.Options.Add(pathOption);
        command.Options.Add(schemaPathOption);

        command.SetAction((parseResult, _) =>
        {
            var result = CreatePreset(
                parseResult.GetRequiredValue(nameArgument),
                parseResult.GetValue(pathOption) ?? "presets",
                parseResult.GetValue(schemaPathOption) ?? Path.GetFullPath("cfg/schemas"));
            return Task.FromResult(result);
        });

        return command;
    }

    private static int CreatePreset(string name, string path, string schemaPath)
    {
        Logging.CreateCliLogger();

        var presetDirectory = Path.Join(path, name);
        if (Directory.Exists(presetDirectory) && Directory.EnumerateFileSystemEntries(presetDirectory).Any())
        {
            Log.Error("Preset directory {Path} already exists and is not empty", presetDirectory);
            return 1;
        }

        Directory.CreateDirectory(presetDirectory);

        var serverCfgPath = Path.Join(presetDirectory, "server_cfg.ini");
        using (var serverCfg = EmbeddedResources.Configuration.Server_cfg.Ini.GetStream())
        using (var outFile = File.Create(serverCfgPath))
        {
            serverCfg.CopyTo(outFile);
        }

        var entryListPath = Path.Join(presetDirectory, "entry_list.ini");
        using (var entryList = EmbeddedResources.Configuration.Entry_list.Ini.GetStream())
        using (var outFile = File.Create(entryListPath))
        {
            entryList.CopyTo(outFile);
        }

        var extraCfgPath = Path.Join(presetDirectory, "extra_cfg.yml");
        using (var extraCfg = File.CreateText(extraCfgPath))
        {
            ConfigurationSchemaGenerator.WriteModeLine(extraCfg, Path.Join(schemaPath, "extra_cfg.schema.json"));
            new ACExtraConfiguration().ToStream(extraCfg);
        }

        Log.Information("Preset {Name} created in {Path}", name, presetDirectory);
        return 0;
    }
}
