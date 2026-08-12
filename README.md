<div align="center">

# Double Key Press

A Windows utility that turns any key into a "double-press modifier." Hold the configured base key while pressing another key, and that key is registered twice in rapid succession.

[![License](https://img.shields.io/github/license/Wolren/DoubleKeyPress)](LICENSE)
[![Last commit](https://img.shields.io/github/last-commit/Wolren/DoubleKeyPress)](https://github.com/Wolren/DoubleKeyPress/commits)
[![Issues](https://img.shields.io/github/issues/Wolren/DoubleKeyPress)](https://github.com/Wolren/DoubleKeyPress/issues)
[![Code size](https://img.shields.io/github/languages/code-size/Wolren/DoubleKeyPress)]()
[![.NET](https://img.shields.io/badge/.NET-7.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/7.0)
[![Windows](https://img.shields.io/badge/platform-Windows-0078D6?logo=windows)](https://github.com/Wolren/DoubleKeyPress)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20Wolren-FF5E5B?logo=ko-fi&logoColor=white)](https://ko-fi.com/wolren)

</div>

## Features

- **Configurable base key**: set any virtual-key code as the modifier trigger
- **Global low-level hook**: works in any application, no focus required
- **Scan-code injection**: compatible with OEM keys that fail under virtual-key-only methods
- **Self-suppressing**: original key events are consumed; only the doubled output reaches the system
- **No tray icon, no UI**: runs minimized with a single configurable window title for verification

## How it works

The application installs a `WH_KEYBOARD_LL` hook. When the base key is pressed and held, every subsequent key-down event is intercepted: the original event is suppressed, and two synthetic key events (down + up, using scan codes) are injected in its place. The base key itself is also suppressed so it never reaches the active window.

Key up events from the doubled key are suppressed to prevent stray repeats.

## Configuration

Edit `MainForm.cs`, line 13:

```csharp
private static readonly int BaseKeyVK = 0xBA;
```

Change the hex value to any Windows virtual-key code. Common examples:

| Key          | VK Code |
|--------------|---------|
| Right Alt    | `0xA5`  |
| Right Ctrl   | `0xA3`  |
| Pause/Break  | `0x13`  |
| OEM ;        | `0xBA`  |

Rebuild after changing the value.

## Build

```
dotnet build -c Release
```

Requires the [.NET 7 SDK](https://dotnet.microsoft.com/download/dotnet/7.0) and Windows (the project targets `net7.0-windows` and uses WinForms + P/Invoke).

## Usage

1. Launch `DoubleKeyPress.exe`
2. Hold the configured base key and press any other key
3. The pressed key registers twice instead of once
4. To quit, use Task Manager - the application has no visible UI

## License

[MIT](LICENSE) - (c) 2026 Wolren
