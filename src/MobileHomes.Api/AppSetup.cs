using System.Text.Json.Serialization;
using MobileHomes.Api.Auth;
using MobileHomes.Api.Demo;
using MobileHomes.Api.Endpoints;
using MobileHomes.Application.Demo;
using MobileHomes.Application.Documents;
using MobileHomes.Application.Import;
using MobileHomes.Application.Lots;
using MobileHomes.Application.Notes;
using MobileHomes.Application.Residents;
using MobileHomes.Application.Users;
using MobileHomes.Infrastructure;

namespace MobileHomes.Api;

/// <summary>Service registration and endpoint mapping, shared by Program and the tests.</summary>
public static class AppSetup
{
    public static WebApplicationBuilder AddMobileHomes(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException(
                "Connection string 'Default' is missing. Set it with user secrets or the ConnectionStrings__Default environment variable.");

        var demo = DemoSettings.From(builder.Configuration);

        // Uploaded files: outside the database, in a folder that is never served statically.
        var fileRoot = demo.Enabled
            ? DemoSettings.FilesPath
            : Path.GetFullPath(
                builder.Configuration["FileStorage:RootPath"] ?? Path.Combine("App_Data", "files"),
                builder.Environment.ContentRootPath);
        var maxFileSizeMb = demo.Enabled
            ? DemoSettings.MaxFileSizeMb
            : builder.Configuration.GetValue("Documents:MaxFileSizeMb", DocumentSettings.DefaultMaxFileSizeMb);

        builder.Services.AddInfrastructure(connectionString, fileRoot);
        builder.Services.AddSingleton(demo);
        builder.Services.AddScoped<DemoSeeder>();
        builder.Services.AddSingleton(DocumentSettings.FromMegabytes(maxFileSizeMb));
        builder.Services.AddMobileHomesAuth(builder.Environment);
        builder.Services.AddScoped<LotService>();
        builder.Services.AddScoped<ResidentService>();
        builder.Services.AddScoped<UserService>();
        builder.Services.AddScoped<NoteService>();
        builder.Services.AddScoped<NoteCategoryService>();
        builder.Services.AddScoped<DocumentService>();
        builder.Services.AddScoped<DocumentTypeService>();
        builder.Services.AddScoped<ResidentImportService>();

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddOpenApi();
        return builder;
    }

    public static WebApplication UseMobileHomes(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseAuthentication();
        app.UseAuthorization();

        if (app.Services.GetRequiredService<DemoSettings>().Enabled)
        {
            app.UseDemoRules();
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        // For monitoring, and for the demo's waiting screen. Says nothing about the app.
        app.MapGet("/api/health", () => "ok").AllowAnonymous();

        app.MapAuthEndpoints();
        app.MapUserEndpoints();
        app.MapLotEndpoints();
        app.MapResidentEndpoints();
        app.MapNoteEndpoints();
        app.MapDocumentEndpoints();
        app.MapImportEndpoints();
        return app;
    }
}
