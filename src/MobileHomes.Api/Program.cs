using MobileHomes.Api;
using MobileHomes.Api.Auth;

var builder = WebApplication.CreateBuilder(args);
builder.AddMobileHomes();
var app = builder.Build();

// Command: create-owner <email> "<name>"
if (args is ["create-owner", var email, var name, ..])
{
    return await CreateOwnerCommand.RunAsync(app, email, name);
}

app.UseMobileHomes();
app.Run();
return 0;
