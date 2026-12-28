using System.Text;
using BadCousins.Application.Accounts;

namespace BadCousins.Web.Commands;

/// <summary>
/// Sets a photographer's temporary password from a terminal. The password is only ever typed,
/// because command-line arguments are kept in the shell's history.
/// </summary>
internal static class SetPasswordCommand
{
    public const string Name = "set-password";

    public static async Task<int> RunAsync(string[] args, IServiceProvider services)
    {
        if (args.Length > 1)
        {
            return Fail($"Run {Name} with nothing after it. It asks for the email and password.");
        }

        if (Console.IsInputRedirected)
        {
            return Fail("Run this in a terminal window, so that the password can be typed unseen.");
        }

        Console.Write("Photographer's email: ");
        var email = Console.ReadLine();
        var password = ReadHidden("Temporary password: ");

        if (password != ReadHidden("Temporary password again: "))
        {
            return Fail("The two passwords don't match. Nothing was changed.");
        }

        using var scope = services.CreateScope();
        var errors = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .SetTemporaryPasswordAsync(email, password, CancellationToken.None);

        if (errors.Count > 0)
        {
            return Fail($"{string.Join(' ', errors.Select(error => error.Message))} Nothing was changed.");
        }

        Console.WriteLine("Temporary password set. The photographer must choose their own at the next sign-in.");
        return 0;
    }

    private static string ReadHidden(string prompt)
    {
        Console.Write(prompt);
        var typed = new StringBuilder();

        while (Console.ReadKey(intercept: true) is { Key: not ConsoleKey.Enter } key)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                typed.Length = Math.Max(0, typed.Length - 1);
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
            }
        }

        Console.WriteLine();
        return typed.ToString();
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
