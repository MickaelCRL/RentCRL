using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RentCRL.Infrastructure.Database;
using RentCRL.Presentation.BankTransfers;
using RentCRL.Presentation.Contracts;
using RentCRL.Presentation.Invitations;
using RentCRL.Presentation.PaymentAccounts;
using RentCRL.Presentation.Properties;
using RentCRL.Presentation.Rents;
using RentCRL.Presentation.Users;
using RentCRL.Web.DependencyInjection;
using Scalar.AspNetCore;
using Serilog;
using System.Security.Claims;

const string MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);
var domain = builder.Configuration["Auth0:Domain"];
var audience = builder.Configuration["Auth0:Audience"];

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
                      policy =>
                      {
                          policy.WithOrigins(builder.Configuration["AppBaseUrl"])
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                      });
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.Authority = $"https://{domain}/";
    options.Audience = audience;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = ClaimTypes.NameIdentifier
    };
});

builder.Services.AddAuthorization();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddOpenApi();

builder.RegisterInfrastructureServices();
builder.RegisterApplicationServices();
builder.RegisterPresentationServices();

var app = builder.Build();

var cosmosDbService = app.Services.GetService<CosmosDbCreator>();
cosmosDbService.EnsureDatabaseAndContainerExistAsync()
    .GetAwaiter()
    .GetResult();

app.MapGet("/", () => Results.Ok("OK"));

if (app.Environment.IsDevelopment() || app.Environment.IsStaging())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors(MyAllowSpecificOrigins);

app.UseAuthentication();
app.UseAuthorization();

app.MapUserEndpoint();
app.MapOwnerEndpoint();
app.MapTenantEndpoint();
app.MapPropertyEndpoint();
app.MapContractEndpoint();
app.MapInvitationEndpoint();
app.MapRentEndpoint();
app.MapPaymentAccountEndpoint();
app.MapBankTransferEndpoint();

app.Run();
