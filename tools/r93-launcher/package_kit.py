"""Wrap the authorized, immutable R93 CLI kit. Not needed to use the Windows GUI."""
import argparse
import hashlib
import json
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile, ZipInfo, ZIP_STORED, ZIP_DEFLATED


ROOT = Path(__file__).resolve().parent
CLI_ZIP = "c19ef7d4aede9ebec80242973aad109f79cbf85ed0e42fd8e7c33b96304ddfc4"
LAUNCHER = "EstudioCases-R93.exe"
NAME = "EstudioCases-ACGC-PS3-R93-Windows-x64.zip"


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def add(archive, name, data, hashes):
    if not data or name in hashes:
        raise ValueError(name)
    if name.lower().endswith((".iso", ".gcm", ".pkg", ".port", ".elf", ".bin", ".pdb")):
        raise ValueError(name)
    info = ZipInfo(name, (2026, 12, 20, 0, 0, 0))
    info.create_system = 0
    store = name in ("R93/Generar-ACGC-R93.exe", "R93/R93.recursos")
    archive.writestr(info, data, compress_type=ZIP_STORED if store else ZIP_DEFLATED, compresslevel=None if store else 9)
    hashes[name] = hashlib.sha256(data).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path)
    parser.add_argument("out", type=Path)
    parser.add_argument("--launcher", type=Path, default=ROOT / "build" / LAUNCHER)
    args = parser.parse_args()
    if digest(args.original) != CLI_ZIP:
        parser.error("Expected the audited R93 Windows x64 two-ISO kit.")
    args.out.mkdir(parents=True, exist_ok=True)
    if any((args.out / n).exists() for n in (NAME, NAME+".sha256")):
        parser.error("Refusing to overwrite an existing package.")
    hashes = {}
    with TemporaryDirectory(dir=args.out) as folder:
        target = Path(folder) / NAME
        with ZipFile(args.original) as source, ZipFile(target, "x") as archive:
            add(archive, LAUNCHER, args.launcher.read_bytes(), hashes)
            guide = (ROOT / "START.txt").read_text(encoding="utf-8").replace("\n", "\r\n")
            add(archive, "START.txt", guide.encode("utf-8-sig"), hashes)
            add(archive, "Lucide.LICENSE", (ROOT / "Lucide.LICENSE").read_bytes(), hashes)
            for entry in source.namelist():
                add(archive, "R93/" + entry, source.read(entry), hashes)
            sums = "".join(f"{h}  {name}\n" for name,h in sorted(hashes.items()))
            add(archive, "SHA256SUMS.txt", sums.encode("ascii"), hashes)
        with ZipFile(target) as check:
            if len(check.infolist()) != 33 or set(check.namelist()) != set(hashes):
                raise ValueError("Unexpected ZIP contents")
            for name, value in hashes.items():
                if hashlib.sha256(check.read(name)).hexdigest() != value:
                    raise ValueError(name)
            audit = json.loads(check.read("R93/auditoria.json"))
            if hashes["R93/R93.recursos"] != audit["resources_sha256"]:
                raise ValueError("Resources changed")
        sha = digest(target)
        target.rename(args.out/NAME)
        with (args.out/(NAME+".sha256")).open("x", encoding="ascii", newline="\n") as out:
            out.write(sha+"  "+NAME+"\n")
        print(sha, NAME, hashes[LAUNCHER])


if __name__ == "__main__":
    main()
