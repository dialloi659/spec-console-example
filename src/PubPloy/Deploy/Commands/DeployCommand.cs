using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Hosting;
using Spectre.Console.Cli;
using Spectre.Console;
using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace Deploy.Commands;

public class DeployCommand : AsyncCommand<DeployCommand.Settings>
{
    private readonly IHost _host;

    public DeployCommand(IHost host)
    {
        _host = host;
    }

    public class Settings : CommandSettings
    {
        [CommandOption("--source-path")]
        [Description("Source directory path containing files to deploy")]
        public string? SourcePath { get; set; }

        [CommandOption("--dest-path")]
        [Description("Destination directory path where files will be deployed")]
        public string? DestinationPath { get; set; }

        [CommandOption("--backup-path")]
        [Description("Backup directory path where backups will be stored")]
        public string? BackupPath { get; set; }

        [CommandOption("--retry")]
        [Description("Number of retry attempts for failed operations")]
        public int RetryCount { get; set; } = 0;

        [CommandOption("--interactive")]
        [Description("Run in interactive mode")]
        public bool Interactive { get; set; } = false;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings)
    {
        try
        {
            var deployerService = _host.Services.GetRequiredService<IDeployerService>();
            var userInteractionService = _host.Services.GetRequiredService<IUserInteractionService>();

            var options = new DeployerOptions
            {
                SourcePath = settings.SourcePath,
                DestinationPath = settings.DestinationPath,
                BackupPath = settings.BackupPath,
                RetryCount = settings.RetryCount,
                Interactive = settings.Interactive || HasMissingRequiredParameters(settings)
            };

            // If in interactive mode or missing parameters, get user input
            if (options.Interactive)
            {
                var defaultSettings = _host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<DeployerSettings>>().Value;
                options = await userInteractionService.GetInteractiveInputAsync(defaultSettings);
                options.RetryCount = settings.RetryCount > 0 ? settings.RetryCount : options.RetryCount;
            }

            var success = await deployerService.ExecuteAsync(options);
            return success ? 0 : 1;
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]💥 Command execution failed: {ex.Message}[/]");
            return 1;
        }
    }

    private static bool HasMissingRequiredParameters(Settings settings)
    {
        return string.IsNullOrEmpty(settings.SourcePath) ||
               string.IsNullOrEmpty(settings.DestinationPath) ||
               string.IsNullOrEmpty(settings.BackupPath);
    }
}
