# Sealed

*[Türkçe](README.md)*

A Windows tray app that wraps [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI) with a modern UI, ready-made presets for Turkish ISPs (Superonline and friends), and one-click background operation via a Windows service. English and Turkish localization included.

## What it does

Sealed loads GoodbyeDPI's DPI-circumvention engine in-process and drives it through a set of built-in presets — standard config, several Superonline TTL/fragmentation variants, or your own custom arguments — with optional DNS redirection to Yandex, Cloudflare, Google, or Quad9. It can run from the tray while you're logged in, or install itself as a Windows service so protection starts at boot.

## Requirements

- Windows 10/11, x64
- Administrator privileges (needed by the underlying WinDivert driver)

## Installing

Download the latest `SealedSetup-X.Y.Z.exe` from [Releases](https://github.com/tsdorgut/Sealed/releases) and run it — it installs Sealed to Program Files, adds a Start Menu shortcut, and registers an uninstaller. The app's About tab can check for and install new versions from there afterwards.

Prefer a portable copy? Grab the `Sealed-X.Y.Z-win-x64.zip` from the same release instead, extract it anywhere, and run `Sealed.exe` — no installer, no uninstall entry, no in-app updates.

## Building

```
git clone --recurse-submodules https://github.com/tsdorgut/Sealed.git
cd Sealed
dotnet publish Sealed/Sealed.csproj -c Release -o publish
```

The native engine (`goodbyedpi.dll`, `Sealed.EngineService.exe`, WinDivert) is cross-compiled separately by CI from `external/GoodbyeDPI` — see `.github/workflows/`. Grab a prebuilt release instead if you just want to run the app.

## Disclaimer

Sealed automates a network-filtering driver (WinDivert) and a DPI-circumvention tool (GoodbyeDPI) that intercept and rewrite your own traffic. Use it only on networks and devices you're authorized to configure, and only where doing so is legal in your jurisdiction — laws on this vary and it's your responsibility to know them. This project is provided **as-is, with no warranty of any kind**. It is not affiliated with, endorsed by, or supported by any ISP or DNS provider named in its presets, and the maintainers take no responsibility for how it's used or for any disruption, data loss, or legal exposure that results.

## Credits

- [GoodbyeDPI](https://github.com/ValdikSS/GoodbyeDPI) by ValdikSS — the DPI circumvention engine this app is built around (Apache 2.0).
- [GoodbyeDPI-Turkey](https://github.com/cagritaskn/GoodbyeDPI-Turkey) by cagritaskn — Sealed's Superonline presets are adapted from this project's Turkey-focused GoodbyeDPI configurations.
- [WinDivert](https://github.com/basil00/Divert) by basil00 — the packet-filtering driver GoodbyeDPI runs on.
- [WPF-UI](https://github.com/lepoco/wpfui) and [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) for the UI.

## License

Sealed's own code is licensed under the [MIT License](LICENSE). GoodbyeDPI, which it builds and runs in-process, is licensed under Apache 2.0; see [external/GoodbyeDPI/LICENSE](external/GoodbyeDPI/LICENSE).
