using System.Text.Json.Serialization;
using MobileHomes.Api;
using MobileHomes.Api.Endpoints;
using MobileHomes.Application.Lots;
using MobileHomes.Application.Residents;
using MobileHomes.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "Connection string 'Default' is missing. Set it with user secrets or the ConnectionStrings__Default environment variable.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddScoped<LotService>();
builder.Services.AddScoped<ResidentService>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

// Until login (feature 002) exists, the API is not meant to run outside development.
if (!app.Environment.IsDevelopment())
{
    throw new InvalidOperationException("MobileHomes has no login yet and may only run in Development.");
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();

app.MapLotEndpoints();
app.MapResidentEndpoints();

app.Run();
