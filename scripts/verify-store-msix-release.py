"""Fail release CI unless both Store submissions and their bundle are complete."""
import hashlib
import pathlib
import sys
import xml.etree.ElementTree as ET
import zipfile


def check(condition, message):
    if not condition:
        raise SystemExit(message)


version = sys.argv[1] + ".0"
root = pathlib.Path("StoreOutput")
expected_arches = {"x64", "arm64"}
cover = pathlib.Path("TubaWinUi3.WinUI3/WidgetGuidePreview/Desktop.jpg").read_bytes()
expected_files = {f"TubaWinUi3_{version}_{arch}.msix" for arch in expected_arches}
bundle = f"TubaWinUi3_{version}.msixbundle"
check({p.name for p in root.glob("*.msix*")} == expected_files | {bundle}, "Missing or unexpected Store outputs")
for arch in sorted(expected_arches):
    path = root / f"TubaWinUi3_{version}_{arch}.msix"
    with zipfile.ZipFile(path) as z:
        names = set(z.namelist())
        check(z.testzip() is None, f"Malformed {arch} package")
        identity = ET.fromstring(z.read("AppxManifest.xml")).find("{*}Identity")
        check(identity is not None and identity.get("Name") == "DA3D64F4.winui3" and identity.get("Version") == version and identity.get("ProcessorArchitecture") == arch, f"Wrong package identity/version/architecture: {arch}")
        check(identity.get("Publisher") == "CN=CC2339A5-C760-46C3-91D8-130408AF3528", "Unexpected Store publisher")
        manifest = ET.fromstring(z.read("AppxManifest.xml"))
        check(any(x.get("Name") == "Microsoft.WebView2" for x in manifest.findall(".//{*}PackageDependency")), "Missing Store WebView2 dependency")
        check("AppxSignature.p7x" not in names, "Expected unsigned Store submission")
        check(not any(n.lower().startswith("tools/") for n in names), "Store package contains Tools")
        check("TubaWinUi3.exe" in names and "TubaWinUi3.ShellExtension.dll" in names and "TubaWinUi3.pri" in names, "Missing app, native shell extension or PRI")
        check(z.read("WidgetGuidePreview/Desktop.jpg") == cover, "Approved guide cover mismatch")
    print(f"Verified unsigned Store package: {path.name}, SHA256 {hashlib.file_digest(path.open('rb'), 'sha256').hexdigest()}")
with zipfile.ZipFile(root / bundle) as z:
    check(z.testzip() is None, "Malformed Store bundle")
    manifest = ET.fromstring(z.read("AppxMetadata/AppxBundleManifest.xml"))
    identity = manifest.find("{*}Identity")
    check(identity is not None and identity.get("Version") == version and identity.get("Name") == "DA3D64F4.winui3", "Wrong bundle identity/version")
    packages = manifest.findall(".//{*}Package")
    check({p.get("Architecture") for p in packages} == expected_arches, "Bundle architecture mismatch")
    check({p.get("FileName") for p in packages} == expected_files, "Bundle package filenames mismatch")
    check("AppxSignature.p7x" not in z.namelist(), "Unexpected bundle signature")
print(f"Verified unsigned Store bundle: {bundle}")
