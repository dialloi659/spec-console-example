# .NET Deployment Tools

Professional .NET Core console applications for publishing and deploying .NET applications with advanced configuration management, backup capabilities, and robust error handling.

## Applications

### Publisher
A comprehensive tool for publishing .NET applications with environment-specific configuration management.

**Key Features:**
- Environment-specific configuration swapping (TST/ACC/PRD)
- Selective cleanup with configurable clean lists
- Retry logic with exponential backoff
- Cross-platform support (Windows/Linux/macOS)

### Deployer
An enterprise-grade deployment tool with automatic backup and restore capabilities.

**Key Features:**
- Automatic backup creation before deployment
- Selective file/folder preservation during deployment
- Automatic restore on deployment failure
- Timestamped backup management

## Architecture

Both applications follow **SOLID principles** and use:

- **Generic Host** (.NET Host with full DI support)
- **Data Annotation Validation** (Strongly-typed configuration)
- **Serilog** (Structured logging with daily file rotation)
- **Spectre.Console** (Rich CLI interface with interactive prompts)
- **Step-based Execution** (Easily extensible pipeline architecture)

## Project Structure

```
DeploymentTools/
├── Publisher/                  # Publisher application
│   ├── Commands/              # CLI command definitions
│   ├── Interfaces/            # Service contracts
│   ├── Models/               # Data models and settings
│   ├── Services/             # Business logic services
│   │   └── Steps/           # Individual execution steps
│   ├── Program.cs           # Application entry point
│   ├── Publisher.csproj     # Project file
│   └── appsettings.json     # Configuration
├── Deployer/                 # Deployer application
│   ├── Commands/            # CLI command definitions
│   ├── Interfaces/          # Service contracts
│   ├── Models/             # Data models and settings
│   ├── Services/           # Business logic services
│   │   └── Steps/         # Individual execution steps
│   ├── Program.cs         # Application entry point
│   ├── Deployer.csproj    # Project file
│   └── appsettings.json   # Configuration
├── build.sh               # Cross-platform build script
├── build.bat             # Windows build script
└── DeploymentTools.sln   # Visual Studio solution
```

## Building

### Prerequisites
- .NET 8.0 SDK or later
- Git (for cloning)

### Quick Start

1. **Clone the repository:**
   ```bash
   git clone <repository-url>
   cd DeploymentTools
   ```

2. **Build all applications:**
   ```bash
   # Linux/macOS
   chmod +x build.sh
   ./build.sh
   
   # Windows
   build.bat
   ```

3. **Or build individually:**
   ```bash
   # Publisher
   dotnet build Publisher/Publisher.csproj -c Release
   
   # Deployer
   dotnet build Deployer/Deployer.csproj -c Release
   ```

### Build Output
Built applications will be available in the `dist/` directory:
```
dist/
├── Publisher/
│   ├── win-x64/
│   ├── linux-x64/
│   └── osx-x64/
└── Deployer/
    ├── win-x64/
    ├── linux-x64/
    └── osx-x64/
```

## Usage Examples

### Complete Workflow Example

```bash
# 1. Publish your .NET application
./Publisher --env PRD --platform linux-x64 --output-path "/var/publish/myapp" --project-path "/src/MyApp/MyApp.csproj"

# 2. Deploy the published application
./Deployer --source-path "/var/publish/myapp" --dest-path "/var/www/myapp" --backup-path "/var/backups/myapp"
```

### Interactive Mode (Recommended for first-time setup)

```bash
# Run without arguments for interactive configuration
./Publisher
./Deployer
```

### CI/CD Pipeline Integration

```yaml
# Azure DevOps / GitHub Actions example
- name: Publish Application
  run: |
    ./Publisher --env ${{ parameters.environment }} \
                --platform linux-x64 \
                --output-path "$(Build.ArtifactStagingDirectory)/publish" \
                --project-path "src/MyApp/MyApp.csproj"

- name: Deploy Application
  run: |
    ./Deployer --source-path "$(Build.ArtifactStagingDirectory)/publish" \
               --dest-path "/var/www/myapp" \
               --backup-path "/var/backups/myapp" \
               --retry 3
```

## ⚙️ Configuration

### Publisher Configuration (`appsettings.json`)

```json
{
  "PublisherSettings": {
    "Environment": "TST",
    "Configuration": "Release", 
    "Platform": "linux-x64",
    "OutputPath": "/var/publish/output",
    "ProjectPath": "/src/MyProject/MyProject.csproj",
    "CleanList": [
      "*.pdb",
      "*.xml", 
      "temp",
      "logs",
      "wwwroot/uploads"
    ]
  }
}
```

### Deployer Configuration (`appsettings.json`)

```json
{
  "DeployerSettings": {
    "SourcePath": "/var/publish/output",
    "DestinationPath": "/var/www/myapp",
    "BackupPath": "/var/backups/myapp", 
    "RestoreList": [
      "appsettings.local.json",
      "wwwroot/uploads",
      "data",
      "logs",
      "certificates"
    ],
    "DefaultRetryCount": 3
  }
}
```

## Logging

Both applications use **Serilog** for comprehensive logging:

### Log Locations
- **Console**: Real-time colored output during execution
- **Files**: Daily rotating logs in `logs/` directory
  - `logs/publisher-YYYY-MM-DD.log`
  - `logs/deployer-YYYY-MM-DD.log`

### Log Levels
- **Information**: Key operations and status updates
- **Debug**: Detailed step-by-step execution details
- **Warning**: Non-fatal issues and retry attempts
- **Error**: Failures and exceptions with full stack traces

### Log Retention
- **30 days** automatic retention
- **Daily rotation** at midnight
- **Structured logging** with timestamps and context

## Error Handling & Recovery

### Retry Logic
- **Exponential backoff** between retry attempts
- **Configurable retry counts** per operation
- **Operation-specific timeouts** and cancellation support

### Publisher Recovery
- **Validation failures**: Early detection of configuration issues
- **Build failures**: Detailed dotnet CLI error reporting  
- **File operation failures**: Automatic retry with detailed logging

### Deployer Recovery  
- **Automatic backup**: Created before any deployment changes
- **Rollback on failure**: Automatic restore from backup
- **Partial failure recovery**: Granular step-by-step recovery
- **Backup integrity**: Verification before deployment

## Extending the Applications

### Adding New Steps

Both applications use a **step-based architecture** that makes adding new functionality simple:

```csharp
// Example: Add a custom validation step to Publisher
public class CustomValidationStep : IStepExecutor
{
    public string StepName => "Custom Validation";
    public int Order => 0; // Runs first

    public async Task<bool> ExecuteAsync(PublisherSettings settings, CancellationToken cancellationToken = default)
    {
        // Your custom logic here
        return true;
    }
}

// Register in Program.cs
services.AddSingleton<IStepExecutor, CustomValidationStep>();
```

### Removing Steps

Simply remove the service registration from `Program.cs` - no other changes needed.

### Custom Services

Add your own services following the same DI pattern:

```csharp
// Define interface
public interface IMyCustomService
{
    Task DoSomethingAsync();
}

// Implement service  
public class MyCustomService : IMyCustomService
{
    public async Task DoSomethingAsync() { /* implementation */ }
}

// Register in Program.cs
services.AddSingleton<IMyCustomService, MyCustomService>();
```

## 🌐 Platform Support

### Windows
- **Runtime**: `win-x64`, `win-x86`, `win-arm64`
- **Paths**: Supports both forward and backslashes
- **Services**: Integration with Windows Services
- **Permissions**: Handles Windows file permissions and locks

### Linux  
- **Runtime**: `linux-x64`, `linux-arm64`, `linux-musl-x64`
- **Paths**: Unix-style forward slashes
- **Permissions**: Respects Unix file permissions and ownership
- **Systemd**: Compatible with systemd service management

### macOS
- **Runtime**: `osx-x64`, `osx-arm64` (Apple Silicon)
- **Paths**: Unix-style forward slashes  
- **Permissions**: Handles macOS file permissions and quarantine

## Performance & Scalability

### Resource Usage
- **Memory**: Minimal memory footprint (~20-50MB)
- **CPU**: Efficient async/await patterns
- **Disk I/O**: Optimized file copy operations with progress tracking
- **Network**: No network dependencies (local operations only)

### Scalability Features
- **Parallel Operations**: Where safely possible (file operations)
- **Streaming**: Large file handling without memory exhaustion
- **Cancellation**: Proper cancellation token support throughout
- **Progress Reporting**: Real-time progress for long operations

## Security Considerations

### File System Security
- **Path validation**: Prevents directory traversal attacks
- **Permission checks**: Validates read/write access before operations
- **Backup isolation**: Backups stored in separate directory trees

### Configuration Security  
- **Validation**: All inputs validated before execution
- **Secrets**: Support for environment variables and secure configuration
- **Logging**: Sensitive data filtering in log outputs

## Testing

### Unit Testing Setup
```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Integration Testing
- **File system operations**: Tested with temporary directories
- **Configuration validation**: Comprehensive validation scenarios  
- **Error scenarios**: Simulated failures and recovery testing

## Contributing

1. **Fork** the repository
2. **Create** a feature branch (`git checkout -b feature/amazing-feature`)
3. **Commit** your changes (`git commit -m 'Add amazing feature'`)
4. **Push** to the branch (`git push origin feature/amazing-feature`) 
5. **Open** a Pull Request

### Development Guidelines
- Follow **SOLID principles**
- Maintain **high test coverage**
- Use **async/await** patterns consistently
- Include **comprehensive logging**
- Update **documentation** for new features

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

### Documentation
- See individual README files in `Publisher/` and `Deployer/` directories
- Check the `examples/` directory for common usage patterns

### Issues
- Report bugs via GitHub Issues
- Include log files and configuration when reporting issues
- Provide steps to reproduce the problem

### Community
- Join our Discord server for real-time support
- Check Stack Overflow with the `deployment-tools` tag
- Follow us on Twitter for updates and tips

---

## Roadmap

### Upcoming Features
- **Web UI**: Browser-based management interface
- **Database Integration**: Support for database migrations during deployment
- **Docker Support**: Container-aware deployment strategies  
- **Kubernetes Integration**: Native K8s deployment capabilities
- **Metrics Collection**: Deployment metrics and reporting

### Performance Improvements
- **Incremental Deployments**: Only deploy changed files
- **Compression**: Backup and transfer compression
- **Parallel Processing**: Multi-threaded file operations
- **Delta Sync**: Rsync-style efficient transfers

---

*Built with ❤️ using .NET 8, Serilog, and Spectre.Console*