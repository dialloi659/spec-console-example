namespace Deploy.Models;

public class BackupInfo
{
    public string BackupName { get; set; } = string.Empty;
    public string BackupPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
}