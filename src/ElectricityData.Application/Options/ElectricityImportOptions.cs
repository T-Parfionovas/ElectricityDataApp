namespace ElectricityData.Application.Options;

public sealed class ElectricityImportOptions
{
    public const string SectionName = "ElectricityImport";

    public string DatasetUrl { get; set; } = "https://data.gov.lt/datasets/1975/";

    public int LastMonths { get; set; } = 4;

    public bool RunOnStartup { get; set; } = true;

    public bool FailStartupOnImportError { get; set; }

    public int HttpTimeoutSeconds { get; set; } = 100;

    public int HttpRetryAttempts { get; set; } = 3;
}
