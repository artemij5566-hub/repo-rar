<p align="center">
  <img src="showcase.jpg" alt="Repo RAR" width="700">
</p>

# Repo RAR

**Modern WinRAR alternative for Windows.** Faster. Better looking. More features.

Built with .NET 10 WPF and Material Design. Opens and creates ZIP, 7z, RAR, Tar, GZip archives. Integrates into Windows shell context menu. Scans archives with Windows Defender and VirusTotal.

## Why Repo RAR?

WinRAR is old. The UI is stuck in 2003. Repo RAR is what WinRAR would look like if it was built today:

- Dark Material Design theme with green accents
- Glitch animated tagline
- Modern file list with icons for 23 file types
- Dual panel: file list + folder tree

## Features

**Archive support**
Open ZIP, RAR, 7z, Tar, GZip. Create ZIP and 7z archives. Test archives for corruption.

**Extract**
Extract single files or full archives. Shell integration via right-click context menu.

**Scan**
Built-in Windows Defender scan. Cloud reputation lookup via VirusTotal (set `REPORAR_VT_API_KEY` env variable).

**Shell integration**
Register Repo RAR as default archive handler. Context menu entries for extract and archive creation. No admin rights required (HKCU).

## Quick Start

**Option 1: User install (no admin)**
Run `installer/Install-RepoRar.ps1` in PowerShell.

**Option 2: Machine-wide install**
Run `Release/RepoRar_Setup.exe` as Administrator.

**Option 3: Portable**
Run `Release/RepoRar.exe` directly.

## Build from source

Requirements: .NET 10 SDK, PowerShell

```powershell
# Build in Release mode
.\tools\Build-Release.ps1

# Or just open RepoRar.sln in Visual Studio 2022+
```

## Requirements

- Windows 10+ (64-bit)
- .NET 10 runtime (included in Windows Update or at dotnet.microsoft.com)

## Dev notes

Uses SharpCompress for archive handling, CommunityToolkit.Mvvm for MVVM, and MaterialDesignThemes for UI.

## License

Custom license. You can use, modify, and share Repo RAR freely. You cannot rebrand it as your own product and sell it. See [LICENSE](LICENSE) for details.
