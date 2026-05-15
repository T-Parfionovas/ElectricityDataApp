namespace ElectricityData.Api.Auth;

public sealed class BasicAuthenticationOptions
{
    public const string SectionName = "Authentication:Basic";

    public string UserName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
