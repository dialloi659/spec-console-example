# Deployer Tool

Console application for deploying applications with automatic backup and restore capabilities.

## Features

- **Generic Host**: Uses .NET Generic Host with full dependency injection support
- **Data Annotation Validation**: Strongly-typed configuration with validation
- **Serilog Logging**: Daily rolling log files with structured logging
- **Spectre.Console**: Rich CLI interface with interactive prompts
- **SOLID Principles**: Extensible architecture following SOLID design principles
- **Automatic Backup**: Creates timestamped backups before deployment
- **Automatic Restore**: Restores from backup on deployment failure
- **Selective Preservation**: Preserves specified files/folders during deployment
- **Cross-Platform**: Works on Windows and Linux environments

## Usage

### Interactive Mode (Default)
```bash
./Deployer
```

### CLI Mode
```bash
./Deployer --source-path "C:\Publish\Output" --dest-path "C:\Deploy\Application" --backup-path "C:\Deploy\Backups" --retry 3
```

### Command Line Options

- `--source-path`: Source directory path containing files to deploy - **Required**
- `--dest-path`: Destination directory path where files will be deployed - **Required**
- `--backup-path`: Backup directory path where backups will be stored - **Required**
- `--retry`: Number of retry attempts for failed operations
- `--interactive`: Force interactive mode

## Configuration

Edit `appsettings.json` to configure default values:

```json
{
  "DeployerSettings": {
    "SourcePath": "C:\\Publish\\Output",
    "DestinationPath": "C:\\Deploy\\Application",
    "BackupPath": "C:\\Deploy\\Backups",
    "RestoreList": [
      "config",
      "data",
      "logs",
      "uploads",
      "appsettings.local.json"
    ],
    "DefaultRetryCount": 3
  }
}
```

## Deployment Process

1. **Create Backup**: Creates a timestamped backup of the current deployment
2. **Deploy Application**: 
   - Cleans destination (preserving items in RestoreList)
   - Copies all files from source to destination
   - Automatically restores from backup if deployment fails

## Backup Management

### Backup Naming Convention
Backups are named using the pattern: `backup_YYYYMMDD_HHMMSS`

Example: `backup_20250804_143022`

### Backup Contents
- Complete copy of the destination directory
- Timestamped for easy identification
- Used for automatic restore on deployment failure

## Restore List

The `RestoreList` in configuration specifies files and folders to preserve during deployment:

- **Files**: Preserve specific files (e.g., `appsettings.local.json`)
- **Folders**: Preserve entire directories (e.g., `logs`, `data`, `uploads`)
- **Paths**: Relative to the destination directory

Items in the RestoreList are:
- Not deleted during the cleanup phase
- Preserved across deployments
- Merged with new deployment content

## Extending the Application

### Adding New Steps

1. Create a new class implementing `IStepExecutor`:

```csharp
public class MyCustomStep : IStepExecutor
{
    public string StepName => "My Custom Step";
    public int Order => 3; // Execution order

    public async Task<bool> ExecuteAsync(DeployerSettings settings, BackupInfo? backupInfo = null, CancellationToken cancellationToken = default)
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

## Error Handling and Recovery

### Automatic Backup
- Backup is created before any deployment changes
- Backup includes the complete destination directory
- Backup creation failure aborts the deployment

### Automatic Restore
- If deployment fails, automatic restore from backup is attempted
- Restore replaces the entire destination with backup contents
- Restore success/failure is logged

### Retry Logic
- All critical operations include configurable retry logic
- Exponential backoff between retry attempts
- Detailed logging of retry attempts

## Logging

Logs are written to:
- Console (Information level)
- File: `logs/deployer-YYYY-MM-DD.log` (Information level with Debug details)

Log files include:
- Application startup/shutdown
- Each step execution with timing
- Backup creation and restore operations
- File copy operations (Debug level)
- Error details and retry attempts

Log files are automatically rotated daily and retained for 30 days.

## Requirements

- .NET 8.0 or later
- Sufficient disk space for backups
- Read/write permissions for source, destination, and backup directories

## Platform-Specific Notes

### Windows
- Use backslashes in paths or escape forward slashes
- Supports long path names (if enabled)
- File locks may prevent deletion - ensure applications are stopped

### Linux
- Use forward slashes in paths
- Ensure proper permissions for all directories
- Consider file permissions and ownership when copying files

## Best Practices

1. **Stop Services**: Ensure target applications are stopped before deployment
2. **Backup Storage**: Monitor backup directory size and implement cleanup if needed
3. **Permissions**: Verify read/write permissions for all paths
4. **Testing**: Test deployments in non-production environments first
5. **Monitoring**: Monitor logs for deployment success/failure patterns

## Troubleshooting

### Common Issues

**Deployment fails with "Access Denied"**
- Ensure target application is stopped
- Verify permissions on destination directory
- Check if files are locked by other processes

**Backup creation fails**
- Verify backup directory exists and is writable
- Check available disk space
- Ensure backup path is accessible

**Restore fails after deployment failure**
- Check backup integrity
- Verify destination directory permissions
- Review logs for specific error details