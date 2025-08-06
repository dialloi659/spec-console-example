// Configure Serilog early
using Deploy.Commands;
using Deploy.Infrastructure;
using Deploy.Interfaces;
using Deploy.Models;
using Deploy.Services;
using Deploy.Services.Steps;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;
using Spectre.Console;
using Spectre.Console.Cli;
using System.ComponentModel.DataAnnotations;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;

// Configure Serilog early
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    // Build host
    var host = CreateHostBuilder(args).Build();

    // Validate configuration
    var deployerSettings = host.Services.GetRequiredService<IOptions<DeployerSettings>>().Value;
    var validationResults = new List<ValidationResult>();
    var validationContext = new ValidationContext(deployerSettings);

    if (!Validator.TryValidateObject(deployerSettings, validationContext, validationResults, true))
    {
        AnsiConsole.MarkupLine("[red]Configuration validation failed:[/]");
        foreach (var error in validationResults)
        {
            AnsiConsole.MarkupLine($"[red]  - {error.ErrorMessage}[/]");
        }
        return 1;
    }

    // Configure CLI application with proper DI integration
    var app = new CommandApp(new TypeRegistrar(host.Services));
    app.Configure(config =>
    {
        config.AddCommand<DeployCommand>("deploy")
            .WithDescription("Deploy application with backup and restore capabilities");

        config.SetApplicationName("Deployer");
        config.SetApplicationVersion("1.0.0");
    });

    // If no arguments provided, run in interactive mode
    if (args.Length == 0)
    {
        args = ["deploy", "--interactive"];
    }
    // If args don't start with a command, prepend "deploy"
    else if (!args[0].Equals("deploy", StringComparison.OrdinalIgnoreCase))
    {
        args = [.. args.Prepend("deploy")];
    }

    // Execute command
    return await app.RunAsync(args);
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    AnsiConsole.MarkupLine($"[red]💥 Fatal error: {ex.Message}[/]");
    return 1;
}
finally
{
    Log.CloseAndFlush();
}

static IHostBuilder CreateHostBuilder(string[] args) =>
    Host.CreateDefaultBuilder(args)
        .UseSerilog((context, services, configuration) =>
        {
            configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    path: "logs/deployer-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
        })
        .ConfigureServices((context, services) =>
        {
            // Configuration
            services.Configure<DeployerSettings>(context.Configuration.GetSection("DeployerSettings"));
            services.AddOptions<DeployerSettings>()
                .BindConfiguration("DeployerSettings")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Services
            services.AddSingleton<IDeployerService, DeployerService>();
            services.AddSingleton<IRetryService, RetryService>();
            services.AddSingleton<IUserInteractionService, UserInteractionService>();
            services.AddSingleton<IBackupService, BackupService>();

            // Steps (ordered execution)
            services.AddSingleton<IStepExecutor, BackupStep>();
            services.AddSingleton<IStepExecutor, DeployStep>();

            // Commands
            services.AddTransient<DeployCommand>();
        });