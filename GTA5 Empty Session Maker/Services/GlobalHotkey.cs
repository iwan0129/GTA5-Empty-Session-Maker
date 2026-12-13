using System.Windows.Input;

namespace GTA5_Empty_Session_Maker.Services;

/// <summary>A parsed Windows global-hotkey modifier and virtual-key combination.</summary>
internal readonly record struct GlobalHotkey(uint Modifiers, uint VirtualKey)
{
    public const uint Alt = 0x0001;
    public const uint Control = 0x0002;
    public const uint Shift = 0x0004;
    public const uint Windows = 0x0008;
    public const uint NoRepeat = 0x4000;

    /// <summary>Parses a user shortcut such as <c>Ctrl+Alt+E</c> into Win32 hotkey values.</summary>
    public static bool TryParse(string? value, out GlobalHotkey hotkey)
    {
        hotkey = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        uint modifiers = NoRepeat;
        Key? key = null;
        foreach (string part in value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= Control;
                    break;
                case "alt":
                    modifiers |= Alt;
                    break;
                case "shift":
                    modifiers |= Shift;
                    break;
                case "win":
                case "windows":
                    modifiers |= Windows;
                    break;
                default:
                    string keyName = part.Length == 1 && char.IsDigit(part[0])
                        ? $"D{part}"
                        : part;
                    if (key is not null
                        || !Enum.TryParse(keyName, ignoreCase: true, out Key parsedKey)
                        || parsedKey is Key.None or Key.System)
                    {
                        return false;
                    }

                    key = parsedKey;
                    break;
            }
        }

        if (key is null)
        {
            return false;
        }

        int virtualKey = KeyInterop.VirtualKeyFromKey(key.Value);
        if (virtualKey is <= 0 or > ushort.MaxValue)
        {
            return false;
        }

        hotkey = new GlobalHotkey(modifiers, (uint)virtualKey);
        return true;
    }

    /// <summary>Formats a browser keyboard event as a persistable global shortcut.</summary>
    public static bool TryFormat(
        string? code,
        string? key,
        bool control,
        bool alt,
        bool shift,
        bool windows,
        out string shortcut)
    {
        shortcut = string.Empty;
        string? keyName;
        if (code is not null
            && code.StartsWith("Numpad", StringComparison.Ordinal)
            && key is "End" or "Insert" or "Home" or "Delete"
                or "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight"
                or "PageUp" or "PageDown")
        {
            keyName = NormalizeKey(key);
        }
        else
        {
            keyName = code switch
            {
                // Use the physical code, not the character, so the shortcut is
                // independent of the keyboard layout (e.g. Bulgarian Cyrillic).
                { Length: 4 } when code.StartsWith("Key", StringComparison.Ordinal) => code[3..],
                { Length: 6 } when code.StartsWith("Digit", StringComparison.Ordinal) => code[5..],
                { Length: 7 } when code.StartsWith("Numpad", StringComparison.Ordinal) =>
                    $"NumPad{code[6..]}",
                "ArrowLeft" => "Left",
                "ArrowUp" => "Up",
                "ArrowRight" => "Right",
                "ArrowDown" => "Down",
                "Space" => "Space",
                "Enter" or "NumpadEnter" => "Return",
                "Backspace" => "Back",
                "PageUp" => "Prior",
                "PageDown" => "Next",
                "Minus" => "OemMinus",
                "Equal" => "OemPlus",
                "BracketLeft" => "Oem4",
                "BracketRight" => "Oem6",
                "Backslash" => "Oem5",
                "Semicolon" => "Oem1",
                "Quote" => "Oem7",
                "Backquote" => "Oem3",
                "Comma" => "OemComma",
                "Period" => "OemPeriod",
                "Slash" => "Oem2",
                "IntlBackslash" => "Oem102",
                "NumpadAdd" => "Add",
                "NumpadSubtract" => "Subtract",
                "NumpadMultiply" => "Multiply",
                "NumpadDivide" => "Divide",
                "NumpadDecimal" => "Decimal",
                _ => NormalizeKey(key)
            };
        }

        if (string.IsNullOrWhiteSpace(keyName))
        {
            return false;
        }

        List<string> parts = [];
        if (control)
        {
            parts.Add("Ctrl");
        }

        if (alt)
        {
            parts.Add("Alt");
        }

        if (shift)
        {
            parts.Add("Shift");
        }

        if (windows)
        {
            parts.Add("Win");
        }

        parts.Add(keyName);
        string candidate = string.Join('+', parts);
        if (!TryParse(candidate, out _))
        {
            return false;
        }

        shortcut = candidate;
        return true;
    }

    private static string? NormalizeKey(string? key) =>
        key switch
        {
            " " => "Space",
            "ArrowLeft" => "Left",
            "ArrowUp" => "Up",
            "ArrowRight" => "Right",
            "ArrowDown" => "Down",
            "Enter" => "Return",
            "Backspace" => "Back",
            "PageUp" => "Prior",
            "PageDown" => "Next",
            _ when key?.Length == 1 && char.IsLetter(key[0]) => char.ToUpperInvariant(key[0]).ToString(),
            _ when key?.Length == 1 && char.IsDigit(key[0]) => $"D{key}",
            _ => key
        };
}