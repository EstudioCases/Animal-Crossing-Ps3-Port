# Animal Crossing for PS3 · R94.1 kit

**[Download the Windows x64 kit / Descargar el kit](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94.1/EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip)** · [SHA-256](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94.1/EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip.sha256) · [Release notes](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94.1)

Build the R94 PS3 package on your own PC from your **US and European GameCube discs**. The kit includes the EstudioCases launcher, two command-line builders and the precompiled R94 resources. It does not include either disc image or the finished PKG.

**R94.1 is a launcher update.** Both profiles build R94 with the [widescreen inventory hand and shadow fix](docs/r94-inventory-hand.md). **CFW / RPCS3** is the default and reproduces the [original R94](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/tag/R94) byte for byte. **HEN R94** uses a separate development build with 72 precompiled RSX shaders.

[RPCS3 comparison](docs/r94-profiles.md) · The HEN profile is a development package, not a signed retail release. Its name describes the intended target. Launch on physical HEN hardware and a fix for [error 80010009](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/issues/2) are **not confirmed**. Both packages use `ACGC00001` and will not install side by side.

<img src="tools/r94-launcher/launcher.png" width="728" alt="EstudioCases R94 launcher with US and European disc selectors, output location and Build PKG button">

## Quick start

Windows x64, .NET Framework 4.8 and 2 GB of free space on the output drive, in addition to the two disc images. No separate Python installation, PS3 SDK or online service is needed to build the package.

1. Download **`EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip`**, not GitHub's automatic source archive. Extract the entire ZIP into a writable folder.
2. Open **`EstudioCases-R94.exe`**. Leave the `R94` folder beside it. Drag both images into the window in either order, or select them with the file pickers.
3. Select **CFW / RPCS3** or **HEN R94**, choose a destination and click **Build PKG**. Wait for SHA-256 verification. Existing files are not overwritten.

The launcher follows your Windows interface language and can be switched at the top right. The **game** follows the PS3 language setting independently of the launcher.

| Language | Getting started |
| --- | --- |
| Español | Extrae todo el ZIP, abre `EstudioCases-R94.exe` y arrastra las dos ISO originales. Elige perfil y carpeta, pulsa **Crear PKG** y espera la verificación. |
| Français | Extrayez tout le ZIP, ouvrez `EstudioCases-R94.exe` et déposez les deux ISO originales dans la fenêtre. Choisissez le profil et la destination, puis **Créer le PKG**. |
| Deutsch | ZIP vollständig entpacken, `EstudioCases-R94.exe` öffnen und beide Original-ISOs ins Fenster ziehen. Profil und Ziel wählen und **PKG erstellen** anklicken. |
| Italiano | Estrai tutto lo ZIP, apri `EstudioCases-R94.exe` e trascina le due ISO originali nella finestra. Scegli il profilo e la destinazione e premi **Crea PKG**. |

## Disc requirements

Use your own unmodified **revision 0** GameCube images in `.iso` or `.gcm` format, **1,459,978,240 bytes each**. The launcher identifies each image by its header. The builder checks the full contents, so renaming a different revision or a compressed file will not work.

| Disc | ID | SHA-256 |
| --- | --- | --- |
| USA · NTSC | `GAFE01` | `ca870a9c11ae26cd4d3fb94befd7ecbd075c36244589061d22e3ddc4552dc379` |
| Europe · PAL | `GAFP01` | `d2772f13031b283384ff9308e2546c3e0761745088e2ee13eba9f6f6d7f9d46e` |

## Generated packages

| Profile | Default file | Bytes | SHA-256 of the PKG |
| --- | --- | ---: | --- |
| CFW / RPCS3 | `ACGCPS3-R94.pkg` | 1,008,773,040 | `e296ab6578d13c3965bd693bb089a817582070d778bffc96674b1425c1b5089a` |
| HEN R94 | `ACGCPS3-R94-HEN.pkg` | 958,924,624 | `e8e673ddd2c9f831b71987d50b63b5c4677ce886bbb52521c662215d405e76d1` |

To check the downloaded ZIP in PowerShell, compare the result with the [published checksum](https://github.com/EstudioCases/Animal-Crossing-Ps3-Port/releases/download/R94.1/EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip.sha256):

```powershell
Get-FileHash .\EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip -Algorithm SHA256
```

For help, include the launcher message, your Windows version and the disc IDs in an issue. Do not upload ISO files, extracted game content or the resulting PKG.

## Source and credits

- [Launcher source, build instructions and tests](tools/r94-launcher/README.md). The release also includes the builders' source under `R94/src` and `R94/hen-src`.
- [Early PS3 development notes and screenshots](docs/ps3-early-development.md). The older platform code in this repository is a development reference, not a complete source build of R94. The downloadable kit uses the precompiled port with linked runtime components.
- **PS3 port, launcher and HD textures:** EstudioCases. Based on the work of ACreTeam and FlyingMeta. See `R94/CREDITOS.txt`, `R94/licencias/` and `Lucide.LICENSE` in the kit for credits and notices.

Unofficial fan project. Not affiliated with or endorsed by Nintendo or Sony. Original game content and trademarks belong to their respective owners.
