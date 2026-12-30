"""Assemble the two-profile installer from the pinned base and HEN components."""
import argparse
import hashlib
import json
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZIP_DEFLATED, ZIP_STORED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parent
NAME = "EstudioCases-ACGC-PS3-R94.1-Windows-x64.zip"
EXE = "EstudioCases-R94.exe"
EXPECTED = {
    "R94/Generar-ACGC-R94.exe": "f35512cc12b6a026738c9d898b8d91ab67b7f996a7475783459f145414ecd4c3",
    "R94/R94.recursos": "2af3d9b97f6bc32e28b8a0e52c1805f18da8cedc8b1683422884d51571eaca87",
    "R94/R94-HEN.recursos": "ecfbaf93f0b4cdbf6946f4cdeeace1da567671c402a4644b4ed12cfa65b90de1",
    "R94/Generar-R94-HEN.exe": "a3b850467df3d0b884c8ce3fd00818711f05aaf3498e7685f440e8717344e5f5",
}


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def bundle(base, components, source, out):
    if digest(base) != "486e8f545102a6cdd18f8cd90a0acb675538fda6e1023ed34eeac53d692ab8d2":
        raise ValueError("Expected the original R94 two-ISO kit.")
    out.mkdir(exist_ok=True, parents=True)
    if (out / NAME).exists() or (out / (NAME + ".sha256")).exists():
        raise FileExistsError("Use a new folder for this version.")
    hashes = {}

    def add(name, data):
        if not data or name in hashes or name.lower().endswith((".iso", ".gcm", ".pkg", ".port", ".elf", ".bin", ".pdb")):
            raise ValueError(name)
        info = ZipInfo(name, (2026, 12, 30, 0, 0, 0))
        info.create_system = 0
        store = name in EXPECTED
        archive.writestr(info, data, compress_type=ZIP_STORED if store else ZIP_DEFLATED,
                         compresslevel=None if store else 9)
        hashes[name] = hashlib.sha256(data).hexdigest()

    with TemporaryDirectory(dir=out) as tmp, ZipFile(base) as original:
        temp = Path(tmp) / NAME
        with ZipFile(temp, "x") as archive:
            add(EXE, (ROOT / "build" / EXE).read_bytes())
            text = (ROOT / "START.txt").read_text(encoding="utf-8").replace("\n", "\r\n")
            add("START.txt", text.encode("utf-8-sig"))
            for name in original.namelist():
                if name.startswith("R94/") or name == "Lucide.LICENSE":
                    add(name, original.read(name))
            for name in ("R94-HEN.recursos", "Generar-R94-HEN.exe"):
                add("R94/" + name, (components / name).read_bytes())
            updates = {"clean_r94_discs.py","clean_r94_pkg.py","r94_two_iso.py","test_r94_two_iso.py"}
            for name in sorted(original.namelist()):
                if name.startswith("R94/src/") and name.endswith(".py"):
                    filename = name.removeprefix("R94/src/")
                    data = (source / filename).read_bytes() if filename in updates else original.read(name)
                    add("R94/hen-src/" + filename, data)
            if not all("R94/hen-src/" + n in hashes for n in updates):
                raise ValueError("Missing HEN sources")
            if not EXPECTED.items() <= hashes.items():
                raise ValueError("Unrecognized runtime or installer resources")
            audit = dict(revision="R94", title_id="ACGC00001", profile="R94_OFFLINE_SDK_DEVELOPMENT",
                         cursor_fix=True, embedded_shaders=72, signed_release=False, hen_hardware_verified=False,
                         package_size=958924624, package_sha256="e8e673ddd2c9f831b71987d50b63b5c4677ce886bbb52521c662215d405e76d1",
                         eboot_sha256="73cd0a26cb9dbad6ebe6effdb4d71cac8860707fa22e2bf9307d0b8dc9f8f876",
                         inputs=EXPECTED)
            add("R94/HEN-R94.json", json.dumps(audit, indent=2).encode("ascii"))
            add("SHA256SUMS.txt", "".join(f"{h}  {name}\n" for name,h in sorted(hashes.items())).encode("ascii"))
        with ZipFile(temp) as checked:
            if len(checked.namelist()) != len(hashes) or set(checked.namelist()) != set(hashes):
                raise ValueError("ZIP inventory mismatch")
            for name, value in hashes.items():
                if hashlib.sha256(checked.read(name)).hexdigest() != value:
                    raise ValueError(name)
            untouched = [n for n in original.namelist() if n.startswith("R94/")]
            if not all(original.read(n) == checked.read(n) for n in untouched):
                raise ValueError("CFW files changed")
            print(len(untouched), "CFW files unchanged;", len(hashes), "total files.")
        sha = digest(temp)
        temp.rename(out / NAME)
        with (out / (NAME + ".sha256")).open("x", encoding="ascii") as f:
            f.write(sha + "  " + NAME + "\n")
        print(sha, out / NAME)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("original", type=Path)
    parser.add_argument("components", type=Path, help="directory with the pinned HEN builder and R94-HEN.recursos")
    parser.add_argument("source", type=Path, help="HEN builder source directory")
    parser.add_argument("out", type=Path)
    args = parser.parse_args()
    bundle(args.original, args.components, args.source, args.out)
