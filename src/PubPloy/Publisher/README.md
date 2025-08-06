# Publisher Tool

A console application for publishing .NET applications with environment-specific configuration management.

## Features

- **Generic Host**: Uses .NET Generic Host with full dependency injection support
- **Data Annotation Validation**: Strongly-typed configuration with validation
- **Serilog Logging**: Daily rolling log files with structured logging
- **Spectre.Console**: Rich CLI interface with interactive prompts
- **SOLID Principles**: Extensible architecture following SOLID design principles
- **Cross-Platform**: Works on Windows and Linux environments

## Quick Testing

### Create a Test Project
```bash
# Create a simple test project
mkdir TestApp
cd TestApp
dotnet new console
echo "Console.WriteLine(\"Hello from Published App!\");" > Program.cs

# Update the Publisher appsettings.json to point to this project
```

### Update Configuration
```json
{
  "PublisherSettings": {
    "Environment": "TST",
    "Configuration": "Release",
    "Platform": "win-x64",
    "OutputPath": "./publish-output",
    "ProjectPath": "./TestApp/TestApp.csproj",
    "CleanList": ["*.pdb"]
  }
}
```

## Usage

### Interactive Mode (Default)
```bash
./Publisher
```

### CLI Mode
```bash
./Publisher --env TST --configuration Release --platform win-x64 --output-path "C:\Publish\Output" --project-path "C:\Source\MyProject\MyProject.csproj"
```

### Command Line Options

- `--env`: Target environment (TST|ACC|PRD) - **Required**
- `--configuration`: Build configuration (default: Release)
- `--platform`: Target platform (e.g., win-x64, linux-x64) - **Required**
- `--output-path`: Output directory path - **Required**
- `--project-path`: Path to the .csproj file - **Required**
- `--retry`: Number of retry attempts for failed operations
- `--interactive`: Force interactive mode

## Configuration

Edit `appsettings.json` to configure default values:

```json
{
  "PublisherSettings": {
    "Environment": "TST",
    "Configuration": "Release",
    "Platform": "win-x64",
    "OutputPath": "C:\\Publish\\Output",
    "ProjectPath": "C:\\Source\\MyProject\\MyProject.csproj",
    "CleanList": [
      "*.pdb",
      "*.xml",
      "temp",
      "logs"
    ]
  }
}
```

## Publishing Process

1. **Clean Output**: Removes all existing content from the output directory
2. **Publish**: Executes `dotnet publish` with specified parameters
3. **Configuration Swap**: Replaces `appsettings.json` with environment-specific configuration
4. **Selective Cleanup**: Removes files/folders specified in the CleanList

## Extending the Application

### Adding New Steps

1. Create a new class implementing `IStepExecutor`:

```csharp
public class MyCustomStep : IStepExecutor
{
    public string StepName => "My Custom Step";
    public int Order => 5; // Execution order

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        // Your implementation here
        return true;
    }
}
```

2. Register in `Program.cs`:

```csharp
services.AddSingleton<IStepExecutor, MyCustomStep>();
```

### Removing Steps

Simply remove the service registration from `Program.cs`. The remaining steps will continue to work.

## Logging

Logs are written to:
- Console (Information level)
- File: `logs/publisher-YYYY-MM-DD.log` (Information level with Debug details)

Log files are automatically rotated daily and retained for 30 days.

## Requirements

- .NET 8.0 or later
- dotnet CLI available in PATH (for publishing)

## Platform-Specific Notes

### Windows
- Use backslashes in paths or escape forward slashes
- Supports all .NET runtime identifiers

### Linux
- Use forward slashes in paths
- Ensure proper permissions for output directories
- Common runtime identifiers: `linux-x64`, `linux-arm64`

## Error Handling

- All operations include retry logic with exponential backoff
- Configuration validation prevents execution with invalid settings
- Detailed logging for troubleshooting
- Graceful error messages with actionable information