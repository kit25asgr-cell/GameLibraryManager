using GameLibrary.Exceptions;
using GameLibrary.Interfaces;

namespace GameLibrary.UI;

/// <summary>One menu option: the key the user types, its label and what it does.</summary>
public sealed record MenuOption(string Key, string Label, Action Execute);

/// <summary>
/// Shows the options, runs the chosen one and catches its errors, so a mistake in one
/// option returns to the menu instead of ending the program.
/// </summary>
public sealed class ConsoleMenu
{
    public const string ExitKey = "0";

    private readonly string _title;
    private readonly IReadOnlyList<MenuOption> _options;
    private readonly ConsoleInput _input;
    private readonly TextWriter _out;
    private readonly IAppLogger _logger;

    public ConsoleMenu(string title, IReadOnlyList<MenuOption> options, ConsoleInput input, TextWriter output, IAppLogger logger)
    {
        _title = title;
        _options = options;
        _input = input;
        _out = output;
        _logger = logger;
    }

    /// <summary>Runs until the user chooses 0.</summary>
    public void Run()
    {
        while (true)
        {
            Show();
            string choice = _input.ReadLine("Select an option: ");
            if (choice == ExitKey)
                return;

            MenuOption? option = _options.FirstOrDefault(o => o.Key == choice);
            if (option is null)
            {
                _out.WriteLine($"  ! '{choice}' is not an option. Enter a number from the menu.");
                continue;
            }

            _out.WriteLine();
            _out.WriteLine($"--- {option.Label} ---");
            try
            {
                option.Execute();
            }
            catch (OperationCancelledByUserException)
            {
                _out.WriteLine("Cancelled. Nothing was changed.");
            }
            catch (GameLibraryException ex)
            {
                // Expected problems: bad input, unknown ID, file error. Show and carry on.
                _out.WriteLine($"  ! {ex.Message}");
                if (ex is DataFileException)
                    _logger.Error(ex.Message, ex.InnerException);
            }
            catch (EndOfStreamException)
            {
                throw; // input closed: let the app shut down
            }
            catch (Exception ex)
            {
                // A bug we did not expect: log the details, keep the app running.
                _logger.Error($"Unexpected error in '{option.Label}'.", ex);
                _out.WriteLine("  ! Something went wrong. The details were written to the log file.");
            }
        }
    }

    private void Show()
    {
        _out.WriteLine();
        _out.WriteLine(new string('=', 50));
        _out.WriteLine($"  {_title}");
        _out.WriteLine(new string('=', 50));
        foreach (MenuOption option in _options)
            _out.WriteLine($"  {option.Key,2}. {option.Label}");
        _out.WriteLine($"  {ExitKey,2}. Save and exit");
    }
}
