using Microsoft.Extensions.Logging;
using Publisher.Interfaces;
using Publisher.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publisher.Services.Steps;

public class DiagnosticStep(ILogger<DiagnosticStep> logger) : IStepExecutor
{
    public string StepName => "Environment Diagnostics";
    public int Order => 0;

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Starting {StepName}", StepName);

        try
        {
            // Check if dotnet CLI is available
            var dotnetVersion = await GetDotNetVersionAsync(cancellationToken);
            if (string.IsNullOrEmpty(dotnetVersion))
            {
                logger.LogError("dotnet CLI is not available in PATH");
                return false;
            }

            logger.LogInformation("Using .NET SDK version: {Version}", dotnetVersion);

            // Validate project file exists and is readable
            if (!File.Exists(settings.ProjectPath))
            {
                logger.LogError("Project file not found: {ProjectPath}", settings.ProjectPath);
                return false;
            }

            logger.LogDebug("Project file found: {ProjectPath}", settings.ProjectPath);

            // Check if output directory can be created/accessed
            try
            {
                var outputDir = Path.GetDirectoryName(settings.OutputPath);
                if (!string.IsNullOrEmpty(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                    logger.LogDebug("Output directory is accessible: {OutputPath}", settings.OutputPath);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Cannot access output directory: {OutputPath}", settings.OutputPath);
                return false;
            }

            // Check project dependencies (basic restore check)
            var restoreResult = await CheckProjectRestoreAsync(settings.ProjectPath, cancellationToken);
            if (!restoreResult)
            {
                logger.LogWarning("Project may have restore issues. Attempting to restore packages...");
                var restoreSuccess = await RestoreProjectAsync(settings.ProjectPath, cancellationToken);
                if (!restoreSuccess)
                {
                    logger.LogError("Failed to restore project packages");
                    return false;
                }
            }

            logger.LogInformation("{StepName} completed successfully", StepName);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "{StepName} failed", StepName);
            return false;
        }
    }

    private async Task<string?> GetDotNetVersionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "--version",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(processStartInfo);
            if (process == null) return null;

            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private async Task<bool> CheckProjectRestoreAsync(string projectPath, CancellationToken cancellationToken)
    {
        try
        {
            var projectDir = Path.GetDirectoryName(projectPath);
            if (string.IsNullOrEmpty(projectDir)) return false;

            var objDir = Path.Combine(projectDir, "obj");
            var projectAssetsFile = Path.Combine(objDir, "project.assets.json");

            // If project.assets.json exists and is recent, assume restore is good
            if (File.Exists(projectAssetsFile))
            {
                var assetsFileTime = File.GetLastWriteTime(projectAssetsFile);
                var projectFileTime = File.GetLastWriteTime(projectPath);

                if (assetsFileTime >= projectFileTime)
                {
                    return true;
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private async Task<bool> RestoreProjectAsync(string projectPath, CancellationToken cancellationToken)
    {
        try
        {
            var processStartInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"restore \"{projectPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(processStartInfo);
            if (process == null) return false;

            var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            var error = await process.StandardError.ReadToEndAsync(cancellationToken);

            await process.WaitForExitAsync(cancellationToken);

            if (process.ExitCode != 0)
            {
                logger.LogError("dotnet restore failed. Error: {Error}", error);
                return false;
            }

            logger.LogDebug("dotnet restore completed successfully");
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Exception during dotnet restore");
            return false;
        }
    }
}
