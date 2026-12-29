# Avalonia86

**Avalonia86** is a configuration manager for the [86Box emulator](https://github.com/86Box/86Box) and [PCBox emulator](https://github.com/PCBox/PCBox).

![Desktop](/images/UI-white_and_dark.png?raw=true)

## What's New

### .NET 10 and Avalonia 12 on all platforms

- Windows and macOS now use .NET 10 and Avalonia 12, same as Linux
- Needs Windows 10 version 1607 or newer, same as 86Box 7.0
- For older versions of Windows and macOS, use [Avalonia86 v1.5.5](https://github.com/notBald/Avalonia86/releases/tag/v1.5.5)

## Features

- Create/Delete Virtual Machines
- Sort them into categories
- Display machine information and images
- A tray icon so that the Manager window doesn't get in your way
- Supports both 86Box and PCBox executables

## Localization

Avalonia86 supports the following languages:

| Language | Status |
|----------|--------|
| English | Complete |
| 简体中文 (Simplified Chinese) | Complete |
| 繁體中文 (Traditional Chinese) | Complete |

The UI language is automatically selected based on your system settings. To add a new language, edit `Avalonia86/Localization/L.cs`.

## System requirements

System requirements are the same as for 86Box / PCBox. Additionally, the following is required:

- [86Box 2.0](https://github.com/86Box/86Box/releases) or later (earlier builds are untested)

### Platforms

All platforms use .NET 10 and Avalonia 12.

| Platform | Requirements | .NET 10 runtime |
|----------|--------------|-----------------|
| **Windows** | Windows 10 version 1607 or newer (Windows 11 on ARM) | Must be installed |
| **Linux** | X11, or Wayland via XWayland | Included in the AppImage |
| **macOS** | macOS 15 or newer is what .NET 10 supports. Older versions are untested. | Must be installed |

For older versions of Windows and macOS, use [Avalonia86 v1.5.5](https://github.com/notBald/Avalonia86/releases/tag/v1.5.5).

### Linux Display Server Support

Avalonia86 uses the X11 backend on Linux. On Wayland compositors, it runs through **XWayland** automatically.

| Display Server | Support | Notes |
|---------------|---------|-------|
| **X11** | ✅ Native | Full support |
| **XWayland** | ✅ Automatic | X11 apps run transparently on Wayland via XWayland |

> **Note**: Avalonia does not yet have a native Wayland backend (planned for ~12.1). If you experience issues on Wayland, the application is running through XWayland which is included by default on most Wayland compositors.

## How to use

1. Download the desired build [here](https://github.com/notBald/Avalonia86/releases).
2. Run `Avalonia86.exe`.
3. Go to Settings, choose the folder where `86Box.exe` or `PCBox.exe` is located (along with the roms folder) and a folder where your virtual machines will be located (for configs, nvr folders, etc.).
4. Start creating new virtual machines and enjoy.

## Using on Windows

![Install .Net](/images/win_1.png?raw=true)

You may have to install .NET 10. In that case, you will get a message like the one above. If the link in the message doesn't work, you can get it [here](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). You only need the runtime, not the SDK.

Avalonia86 needs Windows 10 version 1607 or newer. If you have an older version of Windows, use [Avalonia86 v1.5.5](https://github.com/notBald/Avalonia86/releases/tag/v1.5.5).

## Using on Linux

### AppImage (Recommended)

Newer builds are AppImages, same as 86Box. Just remember to set the AppImage executable before running.

```bash
# Make the AppImage executable
chmod +x Avalonia-86-for-Linux-x64.AppImage

# Run
./Avalonia-86-for-Linux-x64.AppImage
```

### Display Server Compatibility

The application uses the X11 backend and works on both X11 and Wayland (via XWayland) desktops. No additional configuration is needed — XWayland is included by default on most Wayland compositors (Fedora, Ubuntu 22.04+, etc.).

For older builds, see the [Linux Guide](Linux.md).

## How to build

1. Clone the repo
2. Open `Avalonia86.sln` solution file in Visual Studio 2022
3. Make your changes
4. Choose the `Release` or `Debug` configuration
5. Build the solution

### Building releases

The .NET 10 SDK is needed for all platforms. In Visual Studio, use "Publish" and pick a profile.

On Linux, use `build.sh` to make the release packages. It builds for Linux, and asks if you want to build for Windows and Mac too. See [Building.md](Building.md) for how to set up Linux Mint for this.

### Building AppImage

```sh
# Build Linux release first
dotnet publish Avalonia86 -r linux-x64 -f net10.0 -c Release --self-contained true -o dist/linux-x64

# Create AppImage (requires appimagetool)
chmod +x /path/to/appimagetool-x86_64.AppImage
/path/to/appimagetool-x86_64.AppImage --no-appstream dist/Avalonia86-x64.AppDir pub/Avalonia-86-for-Linux-x64.AppImage
```

## License

It's released under the MIT license, so it can be freely distributed with 86Box. See the `LICENSE` file for license information and `AUTHORS` for a complete list of contributors and authors.

Libraries and pictures made by others have their own licenses, see `THIRD-PARTY-NOTICES.txt`.
