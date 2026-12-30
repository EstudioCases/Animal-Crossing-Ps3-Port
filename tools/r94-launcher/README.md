# EstudioCases R94.1 launcher

[Get the full Windows kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94.1) · [Disc IDs and expected hashes](../../README.md#disc-requirements)

This directory builds the **launcher**, not a new game executable. The Windows ZIP includes both command-line builders under `R94/`. Source downloads from GitHub do not include that kit.

## Run

Extract the complete release. The graphical launcher needs Windows x64 with .NET Framework 4.8. It does not need the development tools below. Drop your two ISO/GCM files on the window, browse for them or place one image from each region next to the launcher. File names do not determine their regions.

The launcher reads the Windows UI language, falling back to English if unsupported. The menu switches between English, Spanish, French, German and Italian without changing the game package. Output is written locally. No disc data is sent anywhere.

Select **CFW / RPCS3** (default) to reproduce the original R94, or **HEN R94** to build the R94 offline shader profile. The latter is a development package, not a signed retail release. See [what was checked in RPCS3](../../docs/r94-profiles.md). Both target the same title ID.

To use the CLI from the extracted folder, run the pair of commands for the desired profile:

```powershell
.\R94\Generar-ACGC-R94.exe --usa "C:\Discs\USA.iso" --pal "C:\Discs\Europe.iso" --out ".\ACGCPS3-R94.pkg"
.\R94\Generar-ACGC-R94.exe --verify ".\ACGCPS3-R94.pkg"

.\R94\Generar-R94-HEN.exe --usa "C:\Discs\USA.iso" --pal "C:\Discs\Europe.iso" --out ".\ACGCPS3-R94-HEN.pkg"
.\R94\Generar-R94-HEN.exe --verify ".\ACGCPS3-R94-HEN.pkg"
```

See `R94/LEEME.txt` for the original CLI reference in Spanish or use `--help` with either executable. Close any application still writing a disc image before you start. If a resource fails validation, extract the complete ZIP again; do not mix kit versions.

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
- `package_kit.py` is only for packaging releases. It requires Python 3.11+, the original [R94 Windows ZIP](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94) (SHA-256 `486e8f545102a6cdd18f8cd90a0acb675538fda6e1023ed34eeac53d692ab8d2`), and the `R94` folder from an extracted R94.1 kit. The script checks the component hashes, includes both CLI source trees and verifies that the original CFW files are unchanged. It does not read discs or PKGs.

```powershell
python -I -S -B .\tools\r94-launcher\package_kit.py "C:\Input\EstudioCases-ACGC-PS3-R94-Windows-x64.zip" "C:\R94-kit\R94" "C:\R94-kit\R94\hen-src" "C:\Output"
```

For the profile isolation and end-to-end checks, extract the release into a new writable directory without PKGs. These scripts run against the **extracted EXE**, not the build output in this directory. The first uses disposable copies to reject missing, damaged or swapped components. The second runs the WPF build workflow in both modes and leaves the two generated packages in the kit directory. Allow at least 3 GB free in addition to the two images.

```powershell
powershell -STA -NoProfile -File .\tools\r94-launcher\qa\Isolation.ps1 -Root "C:\R94-kit"
powershell -STA -NoProfile -File .\tools\r94-launcher\qa\BuildBoth.ps1 -Root "C:\R94-kit" -USA "C:\Discs\USA.iso" -PAL "C:\Discs\Europe.iso"
```

Compare each output with the [reference hashes](../../README.md#generated-packages). Do not commit the discs, extracted game content or packages.

Lucide icon notices are in [Lucide.LICENSE](Lucide.LICENSE). The release contains additional credits and notices in `R94/CREDITOS.txt` and `R94/licencias/`.
