using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;
using Spectre.Console;

namespace Publisher.Services;

public class UserInteractionService(ILogger<UserInteractionService> logger) : IUserInteractionService
{
    public async Task<PublisherOptions> GetInteractiveInputAsync(PublisherSettings defaultSettings)
    {
        var options = new PublisherOptions();

        AnsiConsole.MarkupLine("[cyan]🔧 Interactive Publisher Configuration[/]");
        AnsiConsole.WriteLine();

        // Environment selection
        if (string.IsNullOrEmpty(defaultSettings.Environment))
        {
            options.Environment = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select [green]environment[/]:")
                    .AddChoices("TST", "ACC", "PRD"));
        }
        else
        {
            options.Environment = defaultSettings.Environment;
        }

        // Configuration
        if (string.IsNullOrEmpty(defaultSettings.Configuration))
        {
            options.Configuration = AnsiConsole.Ask("Enter [green]configuration[/] (default: Release):", "Release");
        }
        else
        {
            options.Configuration = defaultSettings.Configuration;
        }

        // Platform
        if (string.IsNullOrEmpty(defaultSettings.Platform))
        {
            options.Platform = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Select [green]platform[/]:")
                    .AddChoices("win-x64", "win-x86", "win-arm64", "linux-x64", "linux-arm64", "osx-x64", "osx-arm64"));
        }
        else
        {
            options.Platform = defaultSettings.Platform;
        }

        // Output Path
        if (string.IsNullOrEmpty(defaultSettings.OutputPath))
        {
            options.OutputPath = AnsiConsole.Ask<string>("Enter [green]output path[/]:");
        }
        else
        {
            options.OutputPath = defaultSettings.OutputPath;
        }

        // Project Path
        if (string.IsNullOrEmpty(defaultSettings.ProjectPath))
        {
            options.ProjectPath = AnsiConsole.Ask<string>("Enter [green]project path[/] (.csproj file):");
        }
        else
        {
            options.ProjectPath = defaultSettings.ProjectPath;
        }

        // Clean List handling
        if (defaultSettings.CleanList.Length == 0)
        {
            if (!ConfirmContinueWithoutList("CleanList"))
            {
                Environment.Exit(1);
            }
        }

        return await Task.FromResult(options);
    }

    public void DisplaySummary(PublisherOptions options)
    {
        var table = new Table();
        table.AddColumn("Parameter");
        table.AddColumn("Value");

        table.AddRow("Environment", $"[green]{options.Environment}[/]");
        table.AddRow("Configuration", $"[blue]{options.Configuration}[/]");
        table.AddRow("Platform", $"[yellow]{options.Platform}[/]");
        table.AddRow("Output Path", $"[cyan]{options.OutputPath}[/]");
        table.AddRow("Project Path", $"[magenta]{options.ProjectPath}[/]");
        table.AddRow("Retry Count", $"[orange1]{options.RetryCount}[/]");

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[bold]📋 Execution Summary:[/]");
        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
    }

    public bool ConfirmContinueWithoutList(string listName)
    {
        return AnsiConsole.Confirm($"[yellow]{listName} is not configured. Continue without it?[/]", false);
    }
}
