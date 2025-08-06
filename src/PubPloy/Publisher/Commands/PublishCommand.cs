using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Publisher.Models;
using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel;

namespace Publisher.Commands;

public class PublishCommand : AsyncCommand<PublishCommand.Settings>
{
    private readonly IHost _host;

    public PublishCommand(IHost host)
    {
        _host = host;
    }

    public class Settings : CommandSettings
    {
        [CommandOption("--env")]
        [Description("Target environment (TST|ACC|PRD)")]
        public string? Environment { get; set; }

        [CommandOption("--configuration")]
        [Description("Build configuration (default: Release)")]
        public string? Configuration { get; set; }

        [CommandOption("--platform")]
        [Description("Target platform (e.g., win-x64, linux-x64)")]
        public string? Platform { get; set; }

        [CommandOption("--output-path")]
        [Description("Output directory path")]
        public string? OutputPath { get; set; }

        [CommandOption("--project-path")]
        [Description("Path to the .csproj file")]
        public string? ProjectPath { get; set; }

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
            var publisherService = _host.Services.GetRequiredService<Publisher.Interfaces.IPublisherService>();
            var userInteractionService = _host.Services.GetRequiredService<Publisher.Interfaces.IUserInteractionService>();

            var options = new PublisherOptions
            {
                Environment = settings.Environment,
                Configuration = settings.Configuration ?? "Release",
                Platform = settings.Platform,
                OutputPath = settings.OutputPath,
                ProjectPath = settings.ProjectPath,
                RetryCount = settings.RetryCount,
                Interactive = settings.Interactive || HasMissingRequiredParameters(settings)
            };

            // If in interactive mode or missing parameters, get user input
            if (options.Interactive)
            {
                var defaultSettings = _host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<PublisherSettings>>().Value;
                options = await userInteractionService.GetInteractiveInputAsync(defaultSettings);
                options.RetryCount = settings.RetryCount;
            }

            var success = await publisherService.ExecuteAsync(options);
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
        return string.IsNullOrEmpty(settings.Environment) ||
               string.IsNullOrEmpty(settings.Platform) ||
               string.IsNullOrEmpty(settings.OutputPath) ||
               string.IsNullOrEmpty(settings.ProjectPath);
    }
}