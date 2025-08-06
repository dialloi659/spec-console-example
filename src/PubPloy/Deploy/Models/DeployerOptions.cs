namespace Deploy.Models;

public class DeployerOptions
{
    public string? SourcePath { get; set; }
    public string? DestinationPath { get; set; }
    public string? BackupPath { get; set; }
    public int RetryCount { get; set; } = 0;
    public bool Interactive { get; set; } = true;
}
