"""Build and package the diagnostic pilot; Autodesk references stay outside the ZIP."""
import argparse
import datetime as dt
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import zipfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("--api-dir", type=Path, required=True)
parser.add_argument("--dotnet", default="dotnet")
parser.add_argument("--output", type=Path, default=root / "artifacts")
options = parser.parse_args()
api_dir = options.api_dir.resolve()
output = options.output.resolve()
output.mkdir(parents=True, exist_ok=True)

def run(*args, capture=False):
    return subprocess.run([str(a) for a in args], cwd=root, check=True, text=True,
                          stdout=subprocess.PIPE if capture else None).stdout

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

commit = run("git", "rev-parse", "HEAD", capture=True).strip()
dirty = bool(run("git", "status", "--porcelain", capture=True).strip())
stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%SZ")
build_id = commit[:12] + (".dirty." + stamp if dirty else "")
properties = ["-c", "Release", "-p:BuildId=" + build_id]
run(options.dotnet, "build", "tests/RevitBatch.Tests", *properties)
test_dll = root / "tests/RevitBatch.Tests/bin/Release/net8.0/RevitBatch.Tests.dll"
run(options.dotnet, test_dll)
reference_info = json.loads(run(options.dotnet, test_dll, "--reference-info", api_dir / "RevitAPI.dll", api_dir / "RevitAPIUI.dll", capture=True))
references = reference_info["files"]
run(options.dotnet, "build", "src/RevitBatch.Addin", *properties, "-p:RevitApiDir=" + str(api_dir))

package = output / ("RevitBatch-0.1.0-diagnostic-" + build_id)
if package.exists():
    raise SystemExit("Output already exists; choose a fresh --output directory: " + str(package))
run(options.dotnet, "publish", "src/RevitBatch.Launcher", *properties, "-r", "win-x64",
    "--self-contained", "true", "-p:PublishSingleFile=false", "-o", package)
addin = package / "addin"
addin.mkdir()
for name in ("RevitBatch.Addin.dll", "RevitBatch.Addin.deps.json", "RevitBatch.Core.dll"):
    shutil.copy2(root / "src/RevitBatch.Addin/bin/Release/net8.0-windows" / name, addin / name)
for path in (root / "deploy").iterdir():
    if path.suffix == ".cmd":
        (package / path.name).write_bytes(path.read_text(encoding="utf-8").replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-8"))
    elif path.is_file():
        shutil.copy2(path, package / path.name)
shutil.copy2(root / "ИНСТРУКЦИЯ диагностика.txt", package / "ИНСТРУКЦИЯ.txt")
for name in ("ПРОВЕРКА сохранности.txt", "ПРОВЕРКА все наборы.txt", "ПРОВЕРКА две модели.txt", "ПРОВЕРКА отказ сохранения.txt", "ПРОВЕРКА отказ SaveAs.txt", "ПРОВЕРКА списка.txt", "ПРОВЕРКА сервера.txt", "ПРОВЕРКА плана.txt", "ПРОВЕРКА два процесса.txt", "ПРОВЕРКА параллельные очереди.txt", "ПРОВЕРКА три очереди.txt", "ПРОВЕРКА фон.txt", "ПРОВЕРКА подготовки.txt", "ПРОВЕРКА запуска списка.txt", "ПРОВЕРКА режимов списка.txt", "ПРОВЕРКА автоответа.txt", "ПРОВЕРКА удаления правила.txt", "ПРОВЕРКА два автоответа.txt", "ПРАВИЛА сообщений.txt", "СООБЩЕНИЯ проверки.txt"):
    shutil.copy2(root / name, package / name)
for name in ("ПРОВЕРКА отказа пакетного сохранения.txt", "ПРОВЕРКА закрытия Launcher.txt", "ПРОВЕРКА ресурсов малых моделей.txt", "ПРОВЕРКА отсоединения и Audit.txt", "ПРОВЕРКА содержимого пакета.txt", "ПРОВЕРКА пересечения и Audit.txt", "ПРОВЕРКА параллельной кампании.txt", "ПРОВЕРКА продолжения .40.txt", "ПРОВЕРКА кампании.txt", "ПРОВЕРКА меню открытия.txt", "ПРОВЕРКА предложения наборов.txt", "ПРОВЕРКА выбора без открытия.txt", "ПРОВЕРКА окна Revit.txt", "ПРОВЕРКА UI наборов.txt", "ПРОВЕРКА повторного открытия.txt", "ПРОВЕРКА ошибок списка.txt", "ПРОВЕРКА сообщений.txt", "ПРОВЕРКА координаций.txt", "ПРОВЕРКА автоисправления размеров.txt", "Пересмотр решений v1.4.txt", "Техническое задание — пакетное открытие моделей Revit 2025 v1.4.txt"):
    shutil.copy2(root / name, package / name)
(package / "examples").mkdir()
for name in ("Revit_Batch_save-fault.txt", "Revit_Batch_parser-edge-cases.txt", "Revit_Batch_parser-errors.txt", "Revit_Batch_acceptance-test.txt", "Revit_Batch_server-check.txt", "Revit_Batch_plan-preview.txt", "Revit_Batch_prepare-run.txt", "Revit_Batch_run-local.txt", "Revit_Batch_run-options.txt", "Revit_Batch_run-rules.txt", "Revit_Batch_run-failures.txt", "Revit_Batch_rule-removal.txt", "Revit_Batch_parallel-rules.txt", "Revit_Batch_parallel-failures.txt", "Revit_Batch_overlap-audit.txt", "Revit_Batch_detach-content-audit.txt", "Revit_Batch_small-resource.txt"):
    shutil.copy2(root / "examples" / name, package / "examples" / name)
shutil.copy2(root / "АНАЛИЗ испытаний 2026-10-16.txt", package / "АНАЛИЗ испытаний.txt")
shutil.copy2(root / "АНАЛИЗ испытаний 2026-10-16_2.txt", package / "АНАЛИЗ испытаний 2.txt")
own_files = sorted(p for p in package.rglob("RevitBatch.*") if p.suffix in (".dll", ".exe"))
info = dict(version="0.1.0", buildId=reference_info["buildId"], gitCommit=commit, dirty=dirty,
            builtUtc=dt.datetime.now(dt.timezone.utc).isoformat(), sdk=run(options.dotnet, "--version", capture=True).strip(),
            targetRevitFileVersion="25.1.0.44", referenceFiles=references,
            modules=[dict(path=str(p.relative_to(package)).replace("\\", "/"), sha256=digest(p)) for p in own_files])
for path in (package / "build-info.json", addin / "build-info.json"):
    path.write_text(json.dumps(info, ensure_ascii=False, indent=2), encoding="utf-8")
for path in package.rglob("*"):
    if path.name.lower().startswith("revitapi"):
        raise SystemExit("Autodesk binary found in package: " + str(path))
inventory = {str(p.relative_to(package)).replace("\\", "/"): digest(p) for p in sorted(package.rglob("*")) if p.is_file()}
(package / "package-sha256.json").write_text(json.dumps(inventory, indent=2), encoding="utf-8")
archive = Path(str(package) + ".zip")
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED) as z:
    for path in sorted(package.rglob("*")):
        if path.is_file():
            z.write(path, arcname=str(path.relative_to(package)))
archive.with_suffix(".zip.sha256").write_text(digest(archive) + "  " + archive.name + "\n", encoding="ascii")
print("Package:", archive)
