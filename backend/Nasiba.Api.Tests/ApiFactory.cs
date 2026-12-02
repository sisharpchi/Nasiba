using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Nasiba.Api.Tests;

internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string Issuer = "https://identity.example.test";
    private const string Audience = "nasiba-integration";
    private static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    private readonly string connectionString;

    private readonly TimeProvider fixtureClock;
    private readonly bool reservationTests;
    private readonly bool clickTests;

    public ApiFactory(string connectionString, TimeProvider? clock = null, bool click = false)
    {
        this.connectionString = connectionString;
        fixtureClock = clock ?? new FixtureClock();
        reservationTests = clock is not null;
        clickTests = click;
        UseKestrel(0);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(reservationTests ? "Testing" : "Production");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Nasiba"] = connectionString,
                ["Authentication:Authority"] = Issuer,
                ["Authentication:Audience"] = Audience,
                ["Reservations:HoldMinutes"] = reservationTests ? "10" : null,
                ["Reservations:RefundPaidCancellation"] = reservationTests ? "true" : null,
                ["Click:ServiceId"] = clickTests ? "1234" : null,
                ["Click:MerchantId"] = clickTests ? "2345" : null,
                ["Click:MerchantUserId"] = clickTests ? "3456" : null,
                ["Click:Secret"] = clickTests ? "synthetic-click-key" : null
            }));
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(fixtureClock);
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var metadata = new OpenIdConnectConfiguration { Issuer = Issuer };
                metadata.SigningKeys.Add(SigningKey);
                options.Configuration = metadata;
            });
        });
    }

    public HttpClient SignedClient(Guid subject, params string[] roles)
    {
        var client = CreateClient();
        var token = new JwtSecurityToken(Issuer, Audience,
            [new Claim("sub", subject.ToString()), .. roles.Select(role => new Claim("role", role))],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        return client;
    }

    private sealed class FixtureClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2030, 12, 2, 10, 0, 0, TimeSpan.Zero);
    }
}
