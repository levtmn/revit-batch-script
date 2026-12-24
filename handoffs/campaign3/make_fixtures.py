"""Builds the campaign 3 fixture ZIP (Испытание3-файлы.zip) byte-exactly.

Run: python3 handoffs/campaign3/make_fixtures.py
The ZIP contains one top folder «Испытание3». Text fixtures are generated here (not stored
separately in Git) so that encodings and line endings cannot be altered by Git EOL handling.
"""
import hashlib
import pathlib
import zipfile

ROOT = pathlib.Path(__file__).resolve().parent
REPO = ROOT.parent.parent
TOP = "Испытание3"

# П01: same content as examples/Revit_Batch_parser-edge-cases.txt (Cyrillic comments, tabs,
# quotes, backslashes, case variants, blank-line runs). Read as UTF-8 and normalised to LF.
edge = (REPO / "examples" / "Revit_Batch_parser-edge-cases.txt").read_bytes().decode("utf-8")
edge = edge.replace("\r\n", "\n")

ERRORS = """# П02. Ошибки файла. Ожидаемые ошибки (номера строк — строки этого файла):
#   строка 16: нет схемы RSN://
#   строка 17: имя модели не оканчивается на .rvt
#   строка 18: нет имени сервера
#   строка 19: пустой компонент пути (двойной разделитель)
#   строка 20: компонент пути «..»
#   строка 21: пустой путь («""»)
#   строка 22: недопустимый символ «?» в имени
#   строка 24: повтор строки 23 (другой регистр)
#   строка 26: повтор строки 23 (разделитель «\\», другая группа)
#   строка 27: повтор строки 23 (все повторы ссылаются на первую строку)
# Строки 29–33 правильные (две группы), ошибок не дают.
#
# ИСПРАВЛЕНИЕ: удалите строки между двумя строками «=====», сохраните файл (Ctrl+S).
# ===== удалить строки ниже =====
revit/Test/AR/Test_S1_AR_R25.rvt
RSN://revit/Test/AR/Test_S1_AR_R25
RSN:///Test/AR/Test_S1_AR_R25.rvt
RSN://revit/Test//AR/Test_S1_AR_R25.rvt
RSN://revit/Test/../Test/Test_S1_R25.rvt
""
RSN://revit/Test/AR/Test_S1?_AR_R25.rvt
RSN://revit/Test/AR/Test_S2_AR_R25.rvt
rsn://REVIT/test/ar/test_s2_ar_r25.RVT

RSN:\\\\revit\\Test\\AR\\Test_S2_AR_R25.rvt
RSN://revit/Test/AR/Test_S2_AR_R25.rvt
# ===== удалить строки выше =====
RSN://revit/Test/Test_S1_R25.rvt
RSN://revit/Test/Test_S2_R25.rvt

RSN://revit/Test/AR/Test_S1_AR_R25.rvt
"""

EMPTY = """# П02. Файл без путей: только комментарии и пустые строки.
# Ожидается сообщение о файле без путей и повторный запрос.

# Здесь нет ни одной строки с путём.
"""

MISSING = """# П03. Ожидается: строки 6 и 7 показаны как ненайденные (строка 7 — «папка не найдена»).
# Строка 5 существует. Запросов к папкам AR и AR1 быть не должно.
# Строка 6: опечатка в имени (Tset вместо Test). Строка 7: несуществующая папка.

RSN://revit/Test/Test_S1_R25.rvt
RSN://revit/Test/Tset_S2_R25.rvt
RSN://revit/Test/Нет_такой_папки/Test_S1_R25.rvt
"""

TWO_SERVERS = """# П04 и П05. Четыре группы: две на сервере revit, две на том же сервере под IP-адресом.
# Под IP-адресом указаны другие модели, чтобы одна модель не открывалась дважды.
# Этот файл не запускает Revit: используется только с Prepare-Run.cmd.

RSN://revit/Test/Test_S1_R25.rvt

RSN://revit/Test/AR/Test_S1_AR_R25.rvt

RSN://192.168.0.99/Test/Test_S2_R25.rvt

RSN://192.168.0.99/Test/AR/Test_S2_AR_R25.rvt
"""

FIVE = """# Подход 2, задание 2: пять групп = пять сеансов Revit (порог предупреждения 4).
# Группа 1 — три модели (П10). Режим: Отсоединить; Audit: Да; рабочие наборы: Редактируемые.

RSN://revit/Test/Test_ALL_R25.rvt
RSN://revit/Test/Test_S1_R25.rvt
RSN://revit/Test/Test_S2_R25.rvt

RSN://revit/Test/AR/Test_ALL_AR_R25.rvt
RSN://revit/Test/AR/Test_S1_AR_R25.rvt

RSN://revit/Test/AR/Test_S2_AR_R25.rvt

RSN://revit/Test/AR/AR1/Test_ALL_AR1_R25.rvt
RSN://revit/Test/AR/AR1/Test_S1_AR1_R25.rvt

RSN://revit/Test/AR/AR1/Test_S2_AR1_R25.rvt
"""

CLOSE = """# Подход 2, задание 3: три группы по одной модели (П18 закрытие Launcher, П09 локальный + Audit).
# Режим: Создать новый локальный; Audit: Да; рабочие наборы: Все.

RSN://revit/Test/Test_S1_R25.rvt

RSN://revit/Test/AR/Test_S1_AR_R25.rvt

RSN://revit/Test/AR/AR1/Test_S1_AR1_R25.rvt
"""

# 200-character folder name: C:\\Испытание3\\<200> + \\Revit_Batch_<время> + \\<имя>.rvt exceeds 250.
LONG = ("Очень_длинное_имя_папки_для_проверки_предела_длины_пути_результата_" * 4)[:200]


def crlf(text: str) -> str:
    return text.replace("\n", "\r\n")


def files():
    yield "П01/01-1 UTF-8 CRLF.txt", crlf(edge).encode("utf-8")
    yield "П01/01-2 UTF-8 LF.txt", edge.encode("utf-8")
    yield "П01/01-3 UTF-8 BOM CRLF.txt", b"\xef\xbb\xbf" + crlf(edge).encode("utf-8")
    yield "П01/01-4 UTF-8 BOM LF.txt", b"\xef\xbb\xbf" + edge.encode("utf-8")
    yield "П01/01-5 UTF-16 CRLF.txt", crlf(edge).encode("utf-16")  # BOM + LE, as Notepad «UTF-16 LE»
    yield "П01/01-6 UTF-16 LF.txt", edge.encode("utf-16")
    yield "П01/01-7 Windows-1251 CRLF.txt", crlf(edge).encode("cp1251")
    yield "П01/01-8 Windows-1251 LF.txt", edge.encode("cp1251")
    yield "02 без путей.txt", crlf(EMPTY).encode("utf-8")
    yield "03 ошибки.txt", crlf(ERRORS).encode("utf-8")
    yield "04 нет на сервере.txt", crlf(MISSING).encode("utf-8")
    yield "05 два сервера.txt", crlf(TWO_SERVERS).encode("utf-8")
    yield "Задание 1 пример 12.2.txt", (REPO / "examples" / "Revit_Batch_acceptance-test.txt").read_bytes()
    yield "Задание 2 пять сеансов.txt", crlf(FIVE).encode("utf-8")
    yield "Задание 3 закрытие Launcher.txt", crlf(CLOSE).encode("utf-8")
    yield LONG + "/пусто.txt", crlf("Пустая папка с длинным именем для проверки предела длины пути (П11).\n").encode("utf-8")


def main():
    target = ROOT / "Испытание3-файлы.zip"
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as z:
        for name, data in files():
            info = zipfile.ZipInfo(f"{TOP}/{name}", date_time=(2026, 12, 16, 0, 0, 0))
            info.compress_type = zipfile.ZIP_DEFLATED
            info.flag_bits |= 0x800  # UTF-8 names for Windows Explorer
            z.writestr(info, data)
            print(f"{len(data):6d} {hashlib.sha256(data).hexdigest()[:16]} {name[:70]}")
    print(target, target.stat().st_size, hashlib.sha256(target.read_bytes()).hexdigest().upper())


if __name__ == "__main__":
    main()
