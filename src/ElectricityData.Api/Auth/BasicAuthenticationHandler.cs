using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace ElectricityData.Api.Auth;

public sealed class BasicAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    IOptionsMonitor<BasicAuthenticationOptions> basicAuthenticationOptions,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderNames.Authorization, out var headerValues))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        if (!AuthenticationHeaderValue.TryParse(headerValues, out var header) ||
            !string.Equals("Basic", header.Scheme, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(header.Parameter))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid Authorization header."));
        }

        var credentials = DecodeCredentials(header.Parameter);
        var configuredCredentials = basicAuthenticationOptions.CurrentValue;
        if (credentials is null ||
            !string.Equals(credentials.Value.UserName, configuredCredentials.UserName, StringComparison.Ordinal) ||
            !string.Equals(credentials.Value.Password, configuredCredentials.Password, StringComparison.Ordinal))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid username or password."));
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.Name, credentials.Value.UserName)
        };
        var identity = new ClaimsIdentity(claims, "Basic");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "Basic");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private static (string UserName, string Password)? DecodeCredentials(string parameter)
    {
        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(parameter));
            var separatorIndex = decoded.IndexOf(':', StringComparison.Ordinal);

            return separatorIndex <= 0
                ? null
                : (decoded[..separatorIndex], decoded[(separatorIndex + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
