# KenoraCast

KenoraCast is a Windows-native, WinUI 3 AirPlay receiver shell for creators. It uses **UxPlay as an external, replaceable protocol backend**—no proprietary AirPlay protocol is implemented in this repository. The current Windows App SDK UI target is .NET 8 for supported XAML compilation; the solution is built with the installed .NET 9 SDK.

## Status

This repository is a production-oriented foundation: DI, MVVM home screen, settings persistence, daily rolling logs, supervised backend launch, state/error reporting, async process I/O, and extension boundaries for D3D11 rendering, WASAPI audio, Bonjour/networking, and an OBS shared-texture source. It is not distributable until a compatible, separately licensed UxPlay Windows build and its dependencies are packaged and integration-tested.

## Architecture

| Project | Responsibility |
| --- | --- |
| `KenoraCast.UI` | WinUI 3 MVVM shell, dark/system theme-ready UI, DPI-aware manifest |
| `KenoraCast.Core` | Models and dependency contracts |
| `KenoraCast.Services` | Receiver coordinator, UxPlay adapter, JSON settings, rolling Serilog logs |
| `KenoraCast.Network` | Future backend-discovery boundary |
| `KenoraCast.Rendering` | D3D11 presentation contract |
| `KenoraCast.Audio` | WASAPI output contract |
| `KenoraCast.Settings` | Settings module boundary |
| `KenoraCast.OBS` | Shared-D3D11-texture OBS-source contract |

## Build

Prerequisites: Windows 10 2004+, Visual Studio 2022 17.12+ with **.NET desktop development** and **Windows App SDK C# templates**, Windows 10 SDK, and .NET 9 SDK.

```powershell
dotnet restore
dotnet build KenoraCast.sln -c Release
dotnet test tests/KenoraCast.Tests/KenoraCast.Tests.csproj
```

## Install / run locally

1. Package UxPlay as described in [ThirdParty/AirPlayBackend/README.md](ThirdParty/AirPlayBackend/README.md).
2. Copy `uxplay-windows.exe` and its complete extracted folder contents to `KenoraCast.UI/bin/<configuration>/net8.0-windows10.0.19041.0/ThirdParty/AirPlayBackend/`.
3. Run the WinUI project. Permit the UxPlay/Bonjour firewall prompts on Private networks.
4. On the iPhone/iPad, use Control Center → Screen Mirroring and select the receiver name shown in KenoraCast.

Logs and settings live in `%LOCALAPPDATA%\\KenoraCast`. Release packaging should code-sign both the MSIX and any backend binaries, document UxPlay notices, and test hardware decode, audio, reconnection, portrait/landscape, firewall, DPI, multi-monitor, and OBS texture handoff on supported Intel/NVIDIA/AMD hardware.