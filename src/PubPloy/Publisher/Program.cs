using Microsoft.Extensions.Options;
using Publisher.Models;
using Serilog;
using Spectre.Console.Cli;
using Spectre.Console;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Publisher.Commands;
using Publisher.Interfaces;
using Publisher.Services.Steps;
using Publisher.Services;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;
using Publisher.Infrastructure;
// Configure Serilog early
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    // Build host
    var host = CreateHostBuilder(args).Build();

    // Validate configuration
    var publisherSettings = host.Services.GetRequiredService<IOptions<PublisherSettings>>().Value;
    var validationResults = new List<ValidationResult>();
    var validationContext = new ValidationContext(publisherSettings);

    if (!Validator.TryValidateObject(publisherSettings, validationContext, validationResults, true))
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
        config.AddCommand<PublishCommand>("publish")
            .WithDescription("Publish .NET application with environment-specific configuration");

        config.SetApplicationName("Publisher");
        config.SetApplicationVersion("1.0.0");
    });

    // If no arguments provided, run in interactive mode
    if (args.Length == 0)
    {
        args = ["publish", "--interactive"];
    }
    // If args don't start with a command, prepend "publish"
    else if (!args[0].Equals("publish", StringComparison.OrdinalIgnoreCase))
    {
        args = [.. args.Prepend("publish")];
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
                    path: "logs/publisher-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
        })
        .ConfigureServices((context, services) =>
        {
            // Configuration
            services.Configure<PublisherSettings>(context.Configuration.GetSection("PublisherSettings"));
            services.AddOptions<PublisherSettings>()
                .BindConfiguration("PublisherSettings")
                .ValidateDataAnnotations()
                .ValidateOnStart();

            // Services
            services.AddSingleton<IPublisherService, PublisherService>();
            services.AddSingleton<IRetryService, RetryService>();
            services.AddSingleton<IUserInteractionService, UserInteractionService>();

            // Steps (ordered execution)
            services.AddSingleton<IStepExecutor, DiagnosticStep>();
            services.AddSingleton<IStepExecutor, CleanOutputStep>();
            services.AddSingleton<IStepExecutor, PublishStep>();
            services.AddSingleton<IStepExecutor, ConfigurationSwapStep>();
            services.AddSingleton<IStepExecutor, SelectiveCleanupStep>();

            // Commands
            services.AddTransient<PublishCommand>();
        });