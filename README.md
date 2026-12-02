<img src="src/AcerControlCenter.App/app.ico" width="64" alt="Acer Control Center logo">

# Acer Control Center

A small, fast Windows app for Acer laptops: live hardware readings and everyday controls in one clean window.

**[Download for Windows x64](https://github.com/arsyuska/acer-control-center/releases/latest/download/AcerControlCenter.exe)** · [Website](https://acer-control-center-landing.vercel.app/)

![Overview](docs/screenshots/overview.png)

| Control | Device |
|---|---|
| ![Control](docs/screenshots/control.png) | ![Device](docs/screenshots/device.png) |

## Features

- CPU and GPU temperature and load, fan speed, battery, memory and a temperature chart
- Windows power mode, display refresh rate and brightness
- A new refresh rate reverts after 15 seconds unless you confirm it; brightness never goes below 10%
- Dark and light themes, English and Ukrainian
- Never writes to the BIOS or embedded controller

## Requirements

- Windows 10 22H2 or Windows 11, x64
- Portable: one `.exe`, nothing to install (.NET is built in)
- Temperatures and fan speed need the Acer NitroSense or PredatorSense service; GPU load needs NVIDIA graphics
- Tested on the Acer Nitro 5 AN515-58 only

## Build

```powershell
dotnet run --project .\src\AcerControlCenter.App -c Release
dotnet test .\AcerControlCenter.slnx --filter "Category!=Hardware"
powershell -ExecutionPolicy Bypass -File .\build\publish.ps1
```

## Architecture

| Project | Role |
|---|---|
| `AcerControlCenter.Core` | Contracts, telemetry engine, in-memory caching |
| `AcerControlCenter.Hardware` | Adapters for Windows, Acer and NVIDIA |
| `AcerControlCenter.App` | WPF user interface (MVVM) |

To support new hardware, implement `ITelemetrySource` or a control contract, register it in an `IHardwareAdapter` and add the adapter to `HardwareCatalog`.

---

Icons: Google Material Symbols (Apache 2.0). Independent project, not affiliated with or endorsed by Acer Inc.
