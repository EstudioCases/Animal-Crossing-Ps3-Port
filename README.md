# Animal Crossing for PS3 · R94

**[Download the Windows x64 kit / Descargar el kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94/EstudioCases-ACGC-PS3-R94-Windows-x64.zip)** · [SHA-256](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94/EstudioCases-ACGC-PS3-R94-Windows-x64.zip.sha256) · [Release notes](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94)

Build the R94 PS3 package on your own PC from your **US and European GameCube discs**. The kit includes the EstudioCases launcher, the command-line builder and the precompiled R94 resources. It does not include either disc image or the finished PKG.

**R94:** The hand and its shadow now line up with inventory items on widescreen displays. This is the only in-game change since [R93](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R93). [Fix and verification](docs/r94-inventory-hand.md).

<img src="tools/r94-launcher/launcher.png" width="728" alt="EstudioCases R94 launcher with US and European disc selectors, output location and Build PKG button">

## Quick start

Windows x64, .NET Framework 4.8 and 2 GB of free space on the output drive, in addition to the two disc images. No separate Python installation, PS3 SDK or online service is needed to build the package.

1. Download **`EstudioCases-ACGC-PS3-R94-Windows-x64.zip`**, not GitHub's automatic source archive. Extract the entire ZIP into a writable folder.
2. Open **`EstudioCases-R94.exe`**. Leave the `R94` folder beside it. Drag both images into the window in either order, or select them with the file pickers.
3. Choose a destination and click **Build PKG**. Wait for the SHA-256 check to finish, then open the output folder. The default name is `ACGCPS3-R94.pkg`. Existing packages are not overwritten.

The launcher follows your Windows interface language and can be switched at the top right. The **game** follows the PS3 language setting independently of the launcher.

| Language | Getting started |
| --- | --- |
| Español | Extrae todo el ZIP, abre `EstudioCases-R94.exe` y arrastra las dos ISO originales. Elige la ruta, pulsa **Crear PKG** y espera la verificación. |
| Français | Extrayez tout le ZIP, ouvrez `EstudioCases-R94.exe` et déposez les deux ISO originales dans la fenêtre. Choisissez la destination, puis **Créer le PKG**. |
| Deutsch | ZIP vollständig entpacken, `EstudioCases-R94.exe` öffnen und beide Original-ISOs ins Fenster ziehen. Ziel wählen und **PKG erstellen** anklicken. |
| Italiano | Estrai tutto lo ZIP, apri `EstudioCases-R94.exe` e trascina le due ISO originali nella finestra. Scegli la destinazione e premi **Crea PKG**. |

## Disc requirements

Use your own unmodified **revision 0** GameCube images in `.iso` or `.gcm` format, **1,459,978,240 bytes each**. The launcher identifies each image by its header. The builder checks the full contents, so renaming a different revision or a compressed file will not work.

| Disc | ID | SHA-256 |
| --- | --- | --- |
| USA · NTSC | `GAFE01` | `ca870a9c11ae26cd4d3fb94befd7ecbd075c36244589061d22e3ddc4552dc379` |
| Europe · PAL | `GAFP01` | `d2772f13031b283384ff9308e2546c3e0761745088e2ee13eba9f6f6d7f9d46e` |

**Expected R94 PKG:** 1,008,773,040 bytes, SHA-256 `e296ab6578d13c3965bd693bb089a817582070d778bffc96674b1425c1b5089a`. This is the hash of the generated PKG, not of the ZIP.

To check the downloaded ZIP in PowerShell, compare the result with the [published checksum](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94/EstudioCases-ACGC-PS3-R94-Windows-x64.zip.sha256):

```powershell
Get-FileHash .\EstudioCases-ACGC-PS3-R94-Windows-x64.zip -Algorithm SHA256
```

For help, include the launcher message, your Windows version and the disc IDs in an issue. Do not upload ISO files, extracted game content or the resulting PKG.

## Source and credits

- [Launcher source, build instructions and tests](tools/r94-launcher/README.md). The release also includes the local command-line builder's source under `R94/src`.
- [Early PS3 development notes and screenshots](docs/ps3-early-development.md). The older platform code in this repository is a development reference, not a complete source build of R94. The downloadable kit uses the precompiled port with linked runtime components.
- **PS3 port, launcher and HD textures:** EstudioCases. Based on the work of ACreTeam and FlyingMeta. See `R94/CREDITOS.txt`, `R94/licencias/` and `Lucide.LICENSE` in the kit for credits and notices.

Unofficial fan project. Not affiliated with or endorsed by Nintendo or Sony. Original game content and trademarks belong to their respective owners.
