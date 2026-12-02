using Microsoft.AspNetCore.Authentication.JwtBearer;
using Nasiba.Api;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(services => NpgsqlDataSource.Create(
    services.GetRequiredService<IConfiguration>().GetConnectionString("Nasiba")
    ?? throw new InvalidOperationException("ConnectionStrings:Nasiba is required.")));
builder.Services.AddSingleton<InventoryDatabase>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IConfiguration>((options, configuration) =>
    {
        options.Authority = configuration["Authentication:Authority"];
        options.Audience = configuration["Authentication:Audience"];
        options.MapInboundClaims = false;
        options.IncludeErrorDetails = false;
        options.TokenValidationParameters.RoleClaimType = "role";
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var subjects = context.Principal!.FindAll("sub").ToArray();
                if (subjects.Length != 1 || !Guid.TryParse(subjects[0].Value, out var subject) || subject == Guid.Empty)
                {
                    context.Fail("A single non-empty UUID subject is required.");
                }

                return Task.CompletedTask;
            }
        };
    })
    .Validate(options => Uri.TryCreate(options.Authority, UriKind.Absolute, out var authority) &&
        authority.Scheme == Uri.UriSchemeHttps && !string.IsNullOrWhiteSpace(options.Audience),
        "Authentication requires an HTTPS authority and an audience.")
    .ValidateOnStart();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AssignedStaff", policy => policy.RequireRole("staff"))
    .AddPolicy("PilotOperator", policy => policy.RequireRole("operator"));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.MapInventory();
app.MapReservations();
app.MapClickShop();

await app.Services.GetRequiredService<InventoryDatabase>().Migrate(app.Lifetime.ApplicationStopping);
await app.RunAsync();

public partial class Program;
