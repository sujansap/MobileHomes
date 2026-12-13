using MobileHomes.Api;
using MobileHomes.Api.Auth;
using MobileHomes.Api.Demo;

var builder = WebApplication.CreateBuilder(args);
builder.AddMobileHomes();
var app = builder.Build();

// Command: create-owner <email> "<name>"
if (args is ["create-owner", var email, var name, ..])
{
    return await CreateOwnerCommand.RunAsync(app, email, name);
}

if (app.Services.GetRequiredService<DemoSettings>() is { Enabled: true } demo)
{
    await DemoMode.PrepareAsync(app, demo); // deletes all data; see DemoReset
}

app.UseMobileHomes();
app.Run();
return 0;
