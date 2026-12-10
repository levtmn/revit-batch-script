"""Package a data-only handoff over the pinned .22 ZIP; never build the application."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BASE_SHA = "1A42C79ABC963C6B24A6868944D0AF15F2C678E298DDBDAC03C6FBFA32F26850"
BASE_COMMIT = "c7f9b6b1c2f5d05b2222765ffca180d302ff93b5"
BUILD_ID = "0.1.0+c7f9b6b1c2f5." + BASE_COMMIT
PRIOR_RUN = "d5ca7801365a4341a0dc521da1da0e9b"
VERSION = "0.1.0-diagnostic.22.1-restoration"
FILES = ("Run-Rule-Restoration.cmd", "dialog-rules.json",
         "examples/Revit_Batch_rule-restoration.txt", "ПРОВЕРКА возврата правила.txt")


def sha(data):
    return hashlib.sha256(data).hexdigest().upper()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--source-ref", default="HEAD")
    args = parser.parse_args()
    base_bytes = args.base.read_bytes()
    if sha(base_bytes) != BASE_SHA:
        raise SystemExit("Base archive is not the verified diagnostic .22 ZIP.")
    with zipfile.ZipFile(args.base) as z:
        if z.testzip() is not None or len(z.namelist()) != len(set(z.namelist())):
            raise SystemExit("Invalid base ZIP.")
        original = {n: z.read(n) for n in z.namelist()}
    inventory = json.loads(original["package-sha256.json"])
    if set(inventory) != set(original) - {"package-sha256.json"} or any(
            sha(original[n]) != h for n, h in inventory.items()):
        raise SystemExit("Base package inventory mismatch.")
    info = json.loads(original["build-info.json"])
    if info["buildId"] != BUILD_ID or info["gitCommit"] != BASE_COMMIT or info != json.loads(original["addin/build-info.json"]):
        raise SystemExit("Base executable identity mismatch.")
    commit = subprocess.check_output(["git", "rev-parse", "--verify", args.source_ref + "^{commit}"], cwd=ROOT).decode().strip()
    payload = {}
    for name in FILES:
        # Read only committed payload bytes, regardless of unrelated working-tree edits.
        data = subprocess.check_output(["git", "show", commit + ":handoffs/rule-restoration/" + name], cwd=ROOT)
        if name.endswith(".cmd"):
            data = data.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
        payload[name] = data
    rules = json.loads(payload["dialog-rules.json"])
    rule = rules["rules"][0]
    if rules["schemaVersion"] != 1 or len(rules["rules"]) != 1 or rule != dict(
            id="ignore-unresolved-links-restored-d5ca7801", mechanism="dialog",
            dialogId="TaskDialog_Unresolved_References", action="overrideResult", result=1002,
            enabled=True, description=rule["description"]) or PRIOR_RUN not in rule["description"]:
        raise SystemExit("Unexpected restored data rule.")
    changed = {n: sha(data) for n, data in payload.items()}
    payload["handoff-info.json"] = json.dumps(dict(
        packageVersion=VERSION, sourceCommit=commit, applicationRebuilt=False,
        applicationBuildId=BUILD_ID, executableCommit=BASE_COMMIT, baseArchiveSha256=BASE_SHA,
        priorRemovalRunId=PRIOR_RUN, priorEmptyRulesSha256="529A8C9941652F7D11C282A9816067F48208D7C7E2709546A6C1E7363550D10B",
        originalRulesSha256=sha(original["dialog-rules.json"]), restoredRulesSha256=changed["dialog-rules.json"],
        files=changed, nativeRestorationVerified=False), ensure_ascii=False, indent=2).encode("utf-8")
    package = {**original, **payload}
    for n, data in original.items():
        if n not in {"dialog-rules.json", "package-sha256.json"} and package[n] != data:
            raise SystemExit("Unexpected change to base file: " + n)
    package["package-sha256.json"] = json.dumps({n: sha(data) for n, data in sorted(package.items())
        if n != "package-sha256.json"}, indent=2).encode("utf-8")
    args.output.mkdir(parents=True, exist_ok=True)
    archive = args.output / ("RevitBatch-" + VERSION + ".zip")
    # Exclusive creation avoids replacing an earlier handoff.
    with archive.open("xb") as target, zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as z:
        for name, data in sorted(package.items()):
            item = zipfile.ZipInfo(name, (2026, 10, 23, 0, 0, 0))
            item.compress_type = zipfile.ZIP_DEFLATED
            z.writestr(item, data)
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        assert all(sha(z.read(n)) == h for n, h in json.loads(z.read("package-sha256.json")).items())
    digest = sha(archive.read_bytes())
    archive.with_suffix(".zip.sha256").write_text(digest + "  " + archive.name + "\n", encoding="ascii")
    print(json.dumps(dict(archive=str(archive), bytes=archive.stat().st_size, sha256=digest,
        sourceCommit=commit, applicationBuildId=BUILD_ID, applicationRebuilt=False,
        files=len(package), inventoryEntries=len(package)-1, restoredRulesSha256=changed["dialog-rules.json"]), indent=2))


if __name__ == "__main__":
    main()
