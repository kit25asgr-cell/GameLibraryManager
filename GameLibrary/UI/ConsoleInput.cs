using System.Globalization;

namespace GameLibrary.UI;

/// <summary>
/// Reads and validates keyboard input. Every method keeps asking until the input is valid,
/// so the rest of the program never sees a bad number. If the input stream ends
/// (e.g. Ctrl+Z / Ctrl+D) it throws <see cref="EndOfStreamException"/> and the app closes cleanly.
/// </summary>
public sealed class ConsoleInput
{
    private readonly TextReader _in;
    private readonly TextWriter _out;

    public ConsoleInput(TextReader input, TextWriter output)
    {
        _in = input;
        _out = output;
    }

    public string ReadLine(string prompt)
    {
        _out.Write(prompt);
        string? line = _in.ReadLine();
        if (line is null)
            throw new EndOfStreamException("Input ended.");
        return line.Trim();
    }

    public string ReadRequired(string prompt)
    {
        while (true)
        {
            string text = ReadLine(prompt);
            if (text.Length > 0)
                return text;
            Error("This value is required.");
        }
    }

    public int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            string text = ReadLine(prompt);
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) && value >= min && value <= max)
                return value;
            Error($"Please enter a whole number from {min} to {max}.");
        }
    }

    public double ReadDouble(string prompt, double minExclusive, double maxInclusive)
    {
        while (true)
        {
            string text = ReadLine(prompt).Replace(',', '.');
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                && value > minExclusive && value <= maxInclusive)
                return value;
            Error($"Please enter a number greater than {minExclusive} and at most {maxInclusive}.");
        }
    }

    /// <summary>Shows the enum values as a numbered list and returns the chosen one.</summary>
    public TEnum ReadEnum<TEnum>(string title) where TEnum : struct, Enum
    {
        TEnum[] values = Enum.GetValues<TEnum>();
        _out.WriteLine(title);
        for (int i = 0; i < values.Length; i++)
            _out.WriteLine($"  {i + 1}. {values[i]}");
        return values[ReadInt("Choose: ", 1, values.Length) - 1];
    }

    /// <summary>Like <see cref="ReadEnum{TEnum}"/> but 0 means "none".</summary>
    public TEnum? ReadOptionalEnum<TEnum>(string title) where TEnum : struct, Enum
    {
        TEnum[] values = Enum.GetValues<TEnum>();
        _out.WriteLine(title);
        _out.WriteLine("  0. (none)");
        for (int i = 0; i < values.Length; i++)
            _out.WriteLine($"  {i + 1}. {values[i]}");
        int choice = ReadInt("Choose: ", 0, values.Length);
        return choice == 0 ? null : values[choice - 1];
    }

    public bool Confirm(string prompt)
    {
        while (true)
        {
            string answer = ReadLine($"{prompt} (y/n): ").ToLowerInvariant();
            if (answer is "y" or "yes") return true;
            if (answer is "n" or "no") return false;
            Error("Please answer y or n.");
        }
    }

    private void Error(string message) => _out.WriteLine($"  ! {message}");
}
