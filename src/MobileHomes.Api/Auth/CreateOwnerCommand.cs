using System.Text;
using MobileHomes.Application.Common;
using MobileHomes.Application.Users;

namespace MobileHomes.Api.Auth;

/// <summary>
/// <c>dotnet run --project src/MobileHomes.Api -- create-owner &lt;email&gt; "&lt;name&gt;"</c>:
/// creates the first Owner (or a new one when no active Owner is left).
/// </summary>
internal static class CreateOwnerCommand
{
    public static async Task<int> RunAsync(WebApplication app, string email, string name)
    {
        var password = ReadPassword("Wachtwoord (min. 12 tekens): ");
        if (ReadPassword("Herhaal wachtwoord: ") != password)
        {
            Console.Error.WriteLine("De wachtwoorden zijn niet gelijk.");
            return 1;
        }

        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserService>();
        try
        {
            var owner = await users.CreateFirstOwnerAsync(email, name, password, CancellationToken.None);
            Console.WriteLine($"Owner aangemaakt: {owner.DisplayName} <{owner.Email}>");
            return 0;
        }
        catch (AppException ex)
        {
            Console.Error.WriteLine($"{ex.Code}: {ex.Message}");
            return 1;
        }
    }

    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var line = Console.ReadLine() ?? "";
            Console.WriteLine();
            return line;
        }

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
    }
}
