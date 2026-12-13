using GTA5_Empty_Session_Maker.Services;

namespace GTA5_Empty_Session_Maker.Tests;

[TestClass]
public sealed class GlobalHotkeyTests
{
    [TestMethod]
    public void TryParse_CombinesModifierAliasesAndVirtualKey()
    {
        bool parsed = GlobalHotkey.TryParse("Control + Alt + R", out GlobalHotkey hotkey);

        Assert.IsTrue(parsed);
        Assert.AreEqual(GlobalHotkey.NoRepeat | GlobalHotkey.Control | GlobalHotkey.Alt, hotkey.Modifiers);
        Assert.AreEqual(0x52u, hotkey.VirtualKey);
    }

    [TestMethod]
    public void TryParse_AcceptsWindowsModifierAndFunctionKeys()
    {
        bool parsed = GlobalHotkey.TryParse("Win+F12", out GlobalHotkey hotkey);

        Assert.IsTrue(parsed);
        Assert.AreEqual(GlobalHotkey.NoRepeat | GlobalHotkey.Windows, hotkey.Modifiers);
        Assert.AreEqual(0x7Bu, hotkey.VirtualKey);
    }

    [TestMethod]
    public void TryParse_AcceptsDigitShortcut()
    {
        bool parsed = GlobalHotkey.TryParse("Ctrl+1", out GlobalHotkey hotkey);

        Assert.IsTrue(parsed);
        Assert.AreEqual(0x31u, hotkey.VirtualKey);
    }

    [TestMethod]
    [DataRow("KeyR", "r", "Ctrl+Alt+R", true, true, false)]
    [DataRow("KeyY", "z", "Ctrl+Y", true, false, false)]
    [DataRow("Digit1", "1", "Ctrl+1", true, false, false)]
    [DataRow("ArrowLeft", "ArrowLeft", "Shift+Left", false, false, true)]
    [DataRow("Space", " ", "Alt+Space", false, true, false)]
    public void TryFormat_MapsBrowserKeyNames(
        string code,
        string key,
        string expected,
        bool control,
        bool alt,
        bool shift)
    {
        bool formatted = GlobalHotkey.TryFormat(
            code,
            key,
            control,
            alt,
            shift,
            windows: false,
            out string shortcut);

        Assert.IsTrue(formatted);
        Assert.AreEqual(expected, shortcut);
    }

    [TestMethod]
    public void TryParse_AcceptsSingleKeyWithoutModifier()
    {
        bool parsed = GlobalHotkey.TryParse("E", out GlobalHotkey hotkey);

        Assert.IsTrue(parsed);
        Assert.AreEqual(GlobalHotkey.NoRepeat, hotkey.Modifiers);
        Assert.AreEqual(0x45u, hotkey.VirtualKey);
    }

    [TestMethod]
    public void TryFormat_AcceptsSingleKeyWithoutModifier()
    {
        bool formatted = GlobalHotkey.TryFormat("KeyE", "e", false, false, false, false, out string shortcut);

        Assert.IsTrue(formatted);
        Assert.AreEqual("E", shortcut);
    }

    [TestMethod]
    public void TryFormat_UsesPhysicalCodeSoNonLatinLayoutsStillProduceLatinShortcut()
    {
        // A Bulgarian keyboard reports the Cyrillic character as the event key,
        // but the shortcut must be derived from the physical code.
        bool formatted = GlobalHotkey.TryFormat("KeyE", "\u0435", true, false, true, false, out string shortcut);

        Assert.IsTrue(formatted);
        Assert.AreEqual("Ctrl+Shift+E", shortcut);
    }

    [TestMethod]
    public void TryParse_RejectsNullOrWhitespace()
    {
        Assert.IsFalse(GlobalHotkey.TryParse(null, out _));
        Assert.IsFalse(GlobalHotkey.TryParse("   ", out _));
    }

    [TestMethod]
    [DataRow("Ctrl")]
    [DataRow("Ctrl+R+F")]
    [DataRow("Ctrl+NotAKey")]
    [DataRow("Ctrl+None")]
    [DataRow("Ctrl+System")]
    public void TryParse_RejectsIncompleteOrAmbiguousShortcuts(string value)
    {
        Assert.IsFalse(GlobalHotkey.TryParse(value, out _));
    }
}