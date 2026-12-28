# EstudioCases R94 launcher

[Get the full Windows kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94) · [Disc IDs and expected hashes](../../README.md#disc-requirements)

This directory builds the **launcher**, not a new game executable. The Windows ZIP includes the existing command-line kit under `R94/`. Source downloads from GitHub do not include that kit.

## Run

Extract the complete release. The graphical launcher needs Windows x64 with .NET Framework 4.8. It does not need the development tools below. Drop your two ISO/GCM files on the window, browse for them or place one image from each region next to the launcher. File names do not determine their regions.

The launcher reads the Windows UI language, falling back to English if unsupported. The menu switches between English, Spanish, French, German and Italian without changing the game package. Output is written locally. No disc data is sent anywhere.

To use the original CLI instead, from the extracted folder:

```powershell
.\R94\Generar-ACGC-R94.exe --usa "C:\Discs\USA.iso" --pal "C:\Discs\Europe.iso" --out ".\ACGCPS3-R94.pkg"
.\R94\Generar-ACGC-R94.exe --verify ".\ACGCPS3-R94.pkg"
```

See `R94/LEEME.txt` for the full CLI reference in Spanish. Close any application still writing a disc image before you start. If a resource fails validation, extract the complete ZIP again; do not mix kit versions.

## Build and test the launcher

For contributors only: Windows PowerShell, a current .NET SDK with Roslyn, and the .NET Framework 4.8 targeting pack. From the repository root:

```powershell
powershell.exe -STA -NoProfile -ExecutionPolicy Bypass -File .\tools\r94-launcher\Build.ps1 -Tests
```

The result is `tools/r94-launcher/build/EstudioCases-R94.exe`. To try it, put it next to an extracted `R94` directory. The assembly embeds its XAML, translations and icon data. The cover and seal are read from the validated resource file at runtime. To render previews using a local kit:

```powershell
.\tools\r94-launcher\build\LauncherTests.exe "C:\R94-kit" "C:\R94-previews"
```

- `App.cs`, `Window.xaml` and `Strings.xml` implement the WPF interface. `Tests.cs` checks translations, button layout, invalid inputs, output protection and progress parsing without needing either ISO.
- `Kit.cs` checks the CLI and resource hashes before launching. The CLI verifies full disc hashes. Cancellation targets the current build's Windows job, including the bundled runtime. The launcher checks the resulting size and SHA-256 before moving the file to its destination without replacing an existing PKG.
- `package_kit.py` is only for packaging releases. It requires Python 3.11+ and the original **CLI-only** ZIP with SHA-256 `88f67d2e325a905360a33c5e0db5d7733c5fa8b34286c21b8eba0ce50cdc9e33`. The script wraps its 29 files without modifying their contents. It does not read any disc or PKG.

```powershell
python -I -S -B .\tools\r94-launcher\package_kit.py "C:\Input\ACGC-PS3-R94-Estudiocases-2ISO-Windows-x64.zip" "C:\Output"
```

For an end-to-end check, extract the release into an empty folder, supply both supported images, then compare the verified PKG against the reference SHA-256 in the [project guide](../../README.md#disc-requirements). Do not commit the discs, extracted game files or package.

Lucide icon notices are in [Lucide.LICENSE](Lucide.LICENSE). The release contains additional credits and notices in `R94/CREDITOS.txt` and `R94/licencias/`.
