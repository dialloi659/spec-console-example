using System.ComponentModel.DataAnnotations;

namespace Publisher.Models;

public class PublisherSettings
{
    [Required(ErrorMessage = "Environment is required")]
    [RegularExpression("^(TST|ACC|PRD)$", ErrorMessage = "Environment must be TST, ACC, or PRD")]
    public string Environment { get; set; } = string.Empty;

    [Required(ErrorMessage = "Configuration is required")]
    [MinLength(1, ErrorMessage = "Configuration cannot be empty")]
    public string Configuration { get; set; } = "Release";

    [Required(ErrorMessage = "Platform is required")]
    [MinLength(1, ErrorMessage = "Platform cannot be empty")]
    public string Platform { get; set; } = string.Empty;

    [Required(ErrorMessage = "OutputPath is required")]
    [MinLength(1, ErrorMessage = "OutputPath cannot be empty")]
    public string OutputPath { get; set; } = string.Empty;

    [Required(ErrorMessage = "ProjectPath is required")]
    [MinLength(1, ErrorMessage = "ProjectPath cannot be empty")]
    public string ProjectPath { get; set; } = string.Empty;

    public string[] CleanList { get; set; } = [];
}

public class PublisherOptions
{
    public string? Environment { get; set; }
    public string? Configuration { get; set; }
    public string? Platform { get; set; }
    public string? OutputPath { get; set; }
    public string? ProjectPath { get; set; }
    public int RetryCount { get; set; } = 0;
    public bool Interactive { get; set; } = true;
}