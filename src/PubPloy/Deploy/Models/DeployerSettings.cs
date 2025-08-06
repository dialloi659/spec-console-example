using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Deploy.Models;

public class DeployerSettings
{
    [Required(ErrorMessage = "SourcePath is required")]
    [MinLength(1, ErrorMessage = "SourcePath cannot be empty")]
    public string SourcePath { get; set; } = string.Empty;

    [Required(ErrorMessage = "DestinationPath is required")]
    [MinLength(1, ErrorMessage = "DestinationPath cannot be empty")]
    public string DestinationPath { get; set; } = string.Empty;

    [Required(ErrorMessage = "BackupPath is required")]
    [MinLength(1, ErrorMessage = "BackupPath cannot be empty")]
    public string BackupPath { get; set; } = string.Empty;

    public string[] RestoreList { get; set; } = Array.Empty<string>();

    [Range(0, 10, ErrorMessage = "DefaultRetryCount must be between 0 and 10")]
    public int DefaultRetryCount { get; set; } = 3;
}