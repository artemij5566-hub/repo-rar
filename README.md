<p align="center">
  <img src="showcase.jpg" alt="Repo RAR" width="700">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet" alt=".NET 10">
  <img src="https://img.shields.io/badge/WPF-Material%20Design-6200EE?logo=materialdesign" alt="Material Design">
  <img src="https://img.shields.io/badge/license-Custom-00d4aa" alt="License">
  <img src="https://img.shields.io/github/stars/artemij5566-hub/repo-rar?style=flat&logo=github" alt="Stars">
  <img src="https://img.shields.io/badge/Windows-10%2B-0078D4?logo=windows" alt="Windows">
  <img src="https://img.shields.io/badge/archives-ZIP%20RAR%207z%20Tar%20GZip-FF6600" alt="Archives">
</p>

# Repo RAR

**The most modern WinRAR alternative for Windows.** Built with .NET 10 WPF and Material Design. Opens and creates ZIP, RAR, 7z, Tar, GZip archives. Faster than WinRAR, better looking, and completely free. No ads, no nag screens, no trial period.

A next-generation archive manager for Windows with dark Material Design UI, Windows shell context menu integration, dual-panel file browser, VirusTotal and Windows Defender scanning, and 23 file type icon recognition.

## Why Repo RAR?

WinRAR is stuck in 2003. 7-Zip looks like a Windows 95 dialog. Repo RAR is what archive software should look like when built with modern technology:

- **Dark Material Design** theme with green neon glitch accents
- Built on **.NET 10 WPF** with hardware acceleration
- **Dual panel** layout: archive contents + folder tree
- **23 file type icons** with color-coded recognition
- **Shell integration** without admin rights (HKCU registration)
- **VirusTotal + Defender** scanning built in

## Features

**Archive support** - Open ZIP, RAR, 7z, Tar, GZip. Create ZIP (deflate, AES256) and 7z (LZMA2, AES256) archives. Test archives for corruption. Extract single files or full directories.

**Modern UI** - Material Design dark theme with green glitch animated tagline. Color-coded file type icons. Dual panel with file tree + file list. Column sorting and detail view.

**Shell integration** - Register as default archive handler. Right-click "Extract here", "Extract to folder", "Add to archive" context menu items. File association for all supported formats. No admin required.

**Security** - Built-in Windows Defender scan on open. Cloud reputation lookup via VirusTotal API (set `REPORAR_VT_API_KEY` env variable). Path traversal protection. Safe temp extraction with cleanup.

## Quick Start

**Option 1: User install (no admin)**
```powershell
powershell -ExecutionPolicy Bypass -File "installer\Install-RepoRar.ps1"
```

**Option 2: Machine-wide install**
Run `Release/RepoRar_Setup.exe` as Administrator.

**Option 3: Portable**
Run `Release/RepoRar.exe` directly.

## Build from source

Requirements: .NET 10 SDK, PowerShell 7+

```powershell
.\tools\Build-Release.ps1
```

Or open `RepoRar.sln` in Visual Studio 2022+.

## Requirements

- Windows 10+ (64-bit)
- .NET 10 runtime (included in Windows Update or at dotnet.microsoft.com)

## Tech Stack

- **.NET 10 WPF** - Desktop framework
- **MaterialDesignThemes** - Modern UI toolkit
- **CommunityToolkit.Mvvm** - MVVM architecture
- **SharpCompress** - Archive engine
- **WindowsAPICodePack** - Shell integration

## License

Custom license. Free to use, modify, and share. You cannot rebrand it as your own product. See [LICENSE](LICENSE) for details.
