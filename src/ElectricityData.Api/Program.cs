using ElectricityData.Api.Auth;
using ElectricityData.Api.Swagger;
using ElectricityData.Application;
using ElectricityData.Application.Options;
using ElectricityData.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<ElectricityImportOptions>()
    .Bind(builder.Configuration.GetSection(ElectricityImportOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.DatasetUrl, UriKind.Absolute, out _), "DatasetUrl must be an absolute URL.")
    .Validate(options => options.LastMonths > 0, "LastMonths must be greater than zero.")
    .Validate(options => options.HttpTimeoutSeconds > 0, "HttpTimeoutSeconds must be greater than zero.")
    .Validate(options => options.HttpRetryAttempts is >= 0 and <= 10, "HttpRetryAttempts must be between 0 and 10.")
    .ValidateOnStart();

builder.Services.AddOptions<BasicAuthenticationOptions>()
    .Bind(builder.Configuration.GetSection(BasicAuthenticationOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.UserName), "Basic authentication user name must be configured.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Password), "Basic authentication password must be configured.")
    .ValidateOnStart();

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Basic", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "basic",
        Description = "Basic authentication. Use the credentials configured for this environment."
    });
    options.AddSecurityRequirement(document =>
    {
        var basicScheme = new OpenApiSecuritySchemeReference(
            "Basic",
            document,
            null);

        return new OpenApiSecurityRequirement
        {
            [basicScheme] = []
        };
    });
    options.OperationFilter<BasicAuthOperationFilter>();
});
builder.Services.AddAuthentication("Basic")
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(
        "Basic",
        options => { });
builder.Services.AddAuthorization();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();

await app.Services.ApplyInfrastructureMigrationsAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
