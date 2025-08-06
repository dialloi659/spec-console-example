using Deploy.Interfaces;
using Deploy.Models;
using Microsoft.Extensions.Logging;
using Spectre.Console;

namespace Deploy.Services;

public class UserInteractionService : IUserInteractionService
{
    private readonly ILogger<UserInteractionService> _logger;

    public UserInteractionService(ILogger<UserInteractionService> logger)
    {
        _logger = logger;
    }

    public async Task<DeployerOptions> GetInteractiveInputAsync(DeployerSettings defaultSettings)
    {
        var options = new DeployerOptions();

        AnsiConsole.MarkupLine("[cyan]🚀 Interactive Deployer Configuration[/]");
        AnsiConsole.WriteLine();

        // Source Path
        if (string.IsNullOrEmpty(defaultSettings.SourcePath))
        {
            options.SourcePath = AnsiConsole.Ask<string>("Enter [green]source path[/] (where published files are located):");
        }
        else
        {
            options.SourcePath = defaultSettings.SourcePath;
        }

        // Destination Path
        if (string.IsNullOrEmpty(defaultSettings.DestinationPath))
        {
            options.DestinationPath = AnsiConsole.Ask<string>("Enter [green]destination path[/] (where to deploy the application):");
        }
        else
        {
            options.DestinationPath = defaultSettings.DestinationPath;
        }

        // Backup Path
        if (string.IsNullOrEmpty(defaultSettings.BackupPath))
        {
            options.BackupPath = AnsiConsole.Ask<string>("Enter [green]backup path[/] (where to store backups):");
        }
        else
        {
            options.BackupPath = defaultSettings.BackupPath;
        }

        // Retry Count
        options.RetryCount = AnsiConsole.Ask("Enter [green]retry count[/] (default: 3):", defaultSettings.DefaultRetryCount);

        // Restore List handling
        if (defaultSettings.RestoreList.Length == 0)
        {
            if (!ConfirmContinueWithoutList("RestoreList"))
            {
                Environment.Exit(1);
            }
        }

        return await Task.FromResult(options);
    }

    public void DisplaySummary(DeployerOptions options)
    {
        var table = new Table();
        table.AddColumn("Parameter");
        table.AddColumn("Value");

        table.AddRow("Source Path", $"[green]{options.SourcePath}[/]");
        table.AddRow("Destination Path", $"[blue]{options.DestinationPath}[/]");
        table.AddRow("Backup Path", $"[yellow]{options.BackupPath}[/]");
        table.AddRow("Retry Count", $"[orange1]{options.RetryCount}[/]");

        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[bold]📋 Deployment Summary:[/]");
        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();
    }

    public bool ConfirmContinueWithoutList(string listName)
    {
        return AnsiConsole.Confirm($"[yellow]{listName} is not configured. Continue without it?[/]", false);
    }
}
