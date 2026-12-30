"""Build and smoke-test a desktop Samples archive against an installed Core SDK."""

import argparse
import json
import os
from pathlib import Path
import platform
import shutil
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
PLATFORMS = {
    ("Windows", "amd64"): "windows-x64",
    ("Linux", "x86_64"): "linux-x64",
    ("Darwin", "arm64"): "macos-arm64",
}
PROJECTS = [
    "counter/csharp/code/CounterCode.csproj",
    "counter/csharp/fleck/CounterFleck.csproj",
    "showcase/csharp/code/ShowcaseCode.csproj",
    "showcase/csharp/fleck/ShowcaseFleck.csproj",
    "mvvm-csharp/Inventory.csproj",
    "toolkit/Services.csproj",
    "form_editor/FormEditor.csproj",
    "desktop_interaction/DesktopInteraction.csproj",
]


def run(*args, cwd=ROOT):
    print("+", *args, flush=True)
    subprocess.run(args, cwd=cwd, check=True)


def build(sdk, build_dir, stage):
    native = build_dir / "native"
    run("cmake", "-S", ROOT, "-B", native, "-G", "Ninja",
        "-DCMAKE_BUILD_TYPE=Release", "-DCMAKE_TRY_COMPILE_CONFIGURATION=Release",
        "-DBUILD_TESTING=ON", "-DSUNFLECK_SAMPLES_PORTABLE=ON",
        f"-DSunfleck_DIR={sdk / 'lib/cmake/Sunfleck'}")
    run("cmake", "--build", native, "--parallel", "3")
    run("ctest", "--test-dir", native, "--output-on-failure", "--no-tests=error")
    run("cmake", "--install", native, "--prefix", stage)

    for project in PROJECTS:
        run("dotnet", "publish", project, "-c", "Release", "--self-contained", "false",
            "--disable-build-servers", "--artifacts-path", build_dir / "managed",
            f"-p:SunfleckSdkRoot={sdk}", "-o", stage / "csharp" / Path(project).stem)

    shutil.copy2(ROOT / "README.md", stage)
    shutil.copy2(ROOT / "LICENSE", stage)
    shared = sdk / "share/sunfleck"
    licenses = stage / "licenses"
    shutil.copytree(shared / "licenses", licenses)
    shutil.copy2(shared / "LICENSE", licenses / "Sunfleck-LICENSE")
    deps = stage / "csharp/CounterFleck/CounterFleck.deps.json"
    packages = json.loads(deps.read_text(encoding="utf-8-sig"))["libraries"]
    toolkit = next(lib["path"] for name, lib in packages.items() if name.startswith("CommunityToolkit.Mvvm/"))
    for name in ("License.md", "ThirdPartyNotices.txt"):
        shutil.copy2(Path(os.environ["NUGET_PACKAGES"]) / toolkit / name, licenses / f"CommunityToolkit.Mvvm-{name}")


def verify(folder):
    programs = sorted((folder / "native").glob("*.exe" if os.name == "nt" else "*"))
    expected = {f"{app}_{language}_{style}" for app in ("counter", "showcase")
                for language in ("c", "cpp") for style in ("code", "fleck")}
    expected.update(("mvvm_cpp", "form_editor", "desktop_interaction"))
    actual = {program.stem for program in programs}
    if actual != expected:
        raise RuntimeError(f"Missing native samples: {expected - actual}, unexpected: {actual - expected}")
    for program in programs:
        run(program, "--test", cwd=folder)
    for project in PROJECTS:
        name = Path(project).stem
        run("dotnet", folder / "csharp" / name / f"{name}.dll", "--test", cwd=folder)
    run("cmake", "-Ddotnet=dotnet", "-Dcode=csharp/ShowcaseCode/ShowcaseCode.dll",
        "-Dfleck=csharp/ShowcaseFleck/ShowcaseFleck.dll", "-P", ROOT / "tests/showcase_parity.cmake", cwd=folder)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sdk", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=ROOT / "out/release")
    args = parser.parse_args()
    target = PLATFORMS[platform.system(), platform.machine().lower()]
    name = f"Sunfleck-Samples-{target}"
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    os.environ.setdefault("NUGET_PACKAGES", str(Path.home() / ".nuget/packages"))
    os.environ.pop("SUNFLECK_RESTART_STATE_FILE", None)
    with tempfile.TemporaryDirectory(dir=output) as tmp:
        work = Path(tmp)
        # Test after the build tree is gone, so missing resources cannot be masked.
        with tempfile.TemporaryDirectory(dir=work) as build_dir:
            build(args.sdk.resolve(strict=True), Path(build_dir), work / name)
        archive = Path(shutil.make_archive(str(work / name), "zip" if os.name == "nt" else "gztar", work, name))
        shutil.unpack_archive(archive, work / "unpacked")
        verify(work / "unpacked" / name)
        archive.replace(output / archive.name)
        print("Verified", output / archive.name)


if __name__ == "__main__":
    main()
