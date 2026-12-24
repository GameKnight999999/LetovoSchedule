#!/usr/bin/env python3
"""Загрузка общешкольных мероприятий из xlsx-календаря (формат «Календарь событий»).

Скрипт читает лист «календарь» исходной таблицы, извлекает события из колонок
параллелей (C–G) и колонки «Сотрудники/внешние события/выпускники» (H), с учётом
объединённых ячеек (в том числе вертикальных — событие на несколько дней) и
перенесённых дат (когда строка с событием входит в вертикальное объединение A),
и загружает их в таблицу Events PostgreSQL как общешкольные (Scope = 0).

Время начала берётся из текста события (диапазон «18:00-22:00», «Время: 19:20»,
«с 9.30 до 15.30» и т.п.); если времени нет — 09:00 (начало учебного дня).
Заголовок — первая строка текста (до 200 символов), описание — остальные строки
ячейки (место, время, ответственный и т.п.), а если их нет — сам текст события.

Загрузка идёт одной транзакцией, повторный запуск безопасен: уже существующие
пары (Title, StartsAt) для школьных событий пропускаются (используется
частичный уникальный индекс UX_Events_School_Title_StartsAt).

Зависимости: Python 3.9+ и psycopg2 (`pip install psycopg2-binary`).
Разбор xlsx сделан на стандартной библиотеке (zipfile + ElementTree), поэтому
не требует openpyxl и читает файл, даже если стили исходной таблицы ему не нравятся.

Пример:
    python scripts/import_events_xlsx.py \
        --file "Календарь событий 26-27 итог 16.06..xlsx" \
        --connection "Host=localhost;Port=5432;Database=letovoschedule;Username=letovoschedule;Password=letovoschedule"

Без --connection берётся строка подключения из appsettings.json приложения.
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import os
import re
import sys
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

NS = {"s": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
REL_NS = "http://schemas.openxmlformats.org/officeDocument/2006/relationships"
EVENT_COLUMNS = range(3, 9)  # C..H: 7-11 параллели и сотрудники/внешние события
DEFAULT_TIME = (9, 0)
DEFAULT_CONNECTION = "Host=localhost;Port=5432;Database=letovoschedule;Username=letovoschedule;Password=letovoschedule"


def cell_ref(ref: str):
    m = re.fullmatch(r"([A-Z]+)(\d+)", ref)
    if not m:
        return None
    col = 0
    for ch in m.group(1):
        col = col * 26 + ord(ch) - 64
    return col, int(m.group(2))


def read_sheet(path: Path):
    """Возвращает (cells, merges) для листа «календарь»."""
    with zipfile.ZipFile(path) as z:
        shared = []
        if "xl/sharedStrings.xml" in z.namelist():
            root = ET.fromstring(z.read("xl/sharedStrings.xml"))
            for si in root.findall("s:si", NS):
                shared.append("".join(t.text or "" for t in si.iter(f"{{{NS['s']}}}t")))

        wb = ET.fromstring(z.read("xl/workbook.xml"))
        rels = ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))
        rel_target = {
            rel.get("Id"): rel.get("Target")
            for rel in rels
            if rel.get("Id") and rel.get("Target")
        }
        sheet_path = None
        for sheet in wb.findall(".//s:sheet", NS):
            name = sheet.get("name", "")
            if name.strip().lower() in ("календарь", "календар"):
                rid = sheet.get(f"{{{REL_NS}}}id")
                target = rel_target.get(rid, "")
                if target:
                    target = target.lstrip("/")
                    if not target.startswith("xl/"):
                        target = "xl/" + target
                    sheet_path = target
                break
        if sheet_path is None:
            raise SystemExit(f"В файле {path} нет листа «календарь»")

        sheet = ET.fromstring(z.read(sheet_path))
        cells = {}
        for row in sheet.findall(".//s:sheetData/s:row", NS):
            for c in row.findall("s:c", NS):
                pos = cell_ref(c.get("r", ""))
                if not pos:
                    continue
                col, row_num = pos
                cell_type = c.get("t")
                if cell_type == "inlineStr":
                    is_el = c.find("s:is", NS)
                    if is_el is None:
                        continue
                    value = "".join(t.text or "" for t in is_el.iter(f"{{{NS['s']}}}t"))
                else:
                    v = c.find("s:v", NS)
                    if v is None:
                        continue
                    value = v.text or ""
                    if cell_type == "s" and value.isdigit():
                        idx = int(value)
                        value = shared[idx] if idx < len(shared) else ""
                value = str(value).strip()
                if value:
                    cells[(row_num, col)] = value

        merges = []
        mc = sheet.find("s:mergeCells", NS)
        if mc is not None:
            for m in mc.findall("s:mergeCell", NS):
                parts = m.get("ref", "").split(":")
                if len(parts) != 2:
                    continue
                a, b = cell_ref(parts[0]), cell_ref(parts[1])
                if a and b:
                    merges.append((a[1], a[0], b[1], b[0]))
        return cells, merges


def build_dates(cells, merges):
    """Дата для каждой строки: дата из A, с учётом вертикальных объединений A и переноса вниз."""
    dates = {}
    current = None
    max_row = max([r for (r, _c) in cells] or [0])
    for r in range(2, max_row + 1):
        raw = cells.get((r, 1))
        if raw is not None:
            try:
                current = dt.date(1899, 12, 30) + dt.timedelta(days=int(float(raw)))
            except (TypeError, ValueError):
                pass
        dates[r] = current

    # Если A объединено по вертикали (A4:A5), дата применяется ко всем строкам диапазона.
    for r1, c1, r2, c2 in merges:
        if c1 == 1 and c2 == 1 and (r1, 1) in cells:
            raw = cells[(r1, 1)]
            try:
                d = dt.date(1899, 12, 30) + dt.timedelta(days=int(float(raw)))
            except (TypeError, ValueError):
                continue
            for r in range(r1, r2 + 1):
                dates[r] = d
    return dates


def merge_at(merges, row, col):
    for r1, c1, r2, c2 in merges:
        if r1 <= row <= r2 and c1 <= col <= c2:
            return r1, c1, r2, c2
    return None


def clean_text(value: str) -> str:
    """Нормализует переносы строк и пробелы, сохраняя пустые строки (абзацы Markdown)."""
    value = value.replace("\r\n", "\n").replace("\r", "\n").replace("\xa0", " ")
    lines = [re.sub(r"[ \t]+", " ", line).strip() for line in value.split("\n")]
    return "\n".join(lines).strip()


def _hm(h: int, m: int):
    return (h, m) if 0 <= h <= 23 and 0 <= m <= 59 else None


def parse_time(text: str):
    """Ищет время начала в тексте события. Возвращает (час, минута) или None."""
    # Диапазон дат «с 03.05. до 16.05» — это не время, убираем его перед разбором.
    search_text = re.sub(
        r"\b\d{1,2}\.\d{2}\.?\s*(?:до|по)\s*\d{1,2}\.\d{2}\.?",
        " ",
        text,
        flags=re.I,
    )
    # Диапазон времени «18:00-22:00», «09:00 - 15:00», «16.10-18.00».
    for m in re.finditer(r"(\d{1,2})\s*[:.]\s*(\d{2})\s*[-–—]\s*(\d{1,2})\s*[:.]\s*(\d{2})", search_text):
        p = _hm(int(m.group(1)), int(m.group(2)))
        if p:
            return p
    # Явные подписи «Время: 19:20», «Начало в 18:00», «Start: 10.00».
    for m in re.finditer(r"(?:время|начало|start)\s*:?\s*(?:с\s*)?(\d{1,2})\s*[:.]\s*(\d{2})", search_text, re.I):
        p = _hm(int(m.group(1)), int(m.group(2)))
        if p:
            return p
    # Время через двоеточие в любом месте текста (09:00, 19:20), но не окончание
    # «до 12:00» — если других времён нет, считаем началом учебного дня.
    for m in re.finditer(r"(\d{1,2})\s*:\s*(\d{2})", search_text):
        p = _hm(int(m.group(1)), int(m.group(2)))
        if not p:
            continue
        prefix = search_text[max(0, m.start() - 4):m.start()].lower()
        if re.search(r"\bдо\s*$", prefix):
            continue
        return p
    # Время через точку после предлога «с 9.30 до 15.30» (без ведущего нуля).
    for m in re.finditer(r"(?:с|до|в)\s+([1-9]\d?)\s*\.\s*(\d{2})", search_text, re.I):
        p = _hm(int(m.group(1)), int(m.group(2)))
        if p:
            return p
    return None


def extract_events(path: Path):
    cells, merges = read_sheet(path)
    dates = build_dates(cells, merges)
    max_row = max([r for (r, _c) in cells] or [0])

    # Ключ (дата, текст) убирает повторы одного события в нескольких колонках (параллелях),
    # но сохраняет событие, если оно объединено по вертикали на несколько дней.
    events = {}
    for r in range(2, max_row + 1):
        for c in EVENT_COLUMNS:
            value = cells.get((r, c))
            if not value:
                continue
            merge = merge_at(merges, r, c)
            if merge:
                if (merge[0], merge[1]) != (r, c):
                    continue  # значение хранится только в левой верхней ячейке объединения
                rows = range(merge[0], merge[2] + 1)
            else:
                rows = [r]

            text = clean_text(value)
            if not text:
                continue
            for rr in rows:
                d = dates.get(rr)
                if not d:
                    continue
                key = (d, text)
                if key in events:
                    continue
                lines = text.split("\n")
                title = re.sub(r"\s+", " ", lines[0]).strip()[:200]
                # В школьной таблице первая строка ячейки — название, остальные —
                # подробности (место, время, ответственный). Если подробностей нет,
                # описанием считаем сам текст, чтобы поле не было пустым.
                details = "\n".join(lines[1:]).strip()
                description = (details if details else text)[:4000]
                h, m = parse_time(text) or DEFAULT_TIME
                starts_at = dt.datetime(d.year, d.month, d.day, h, m)
                events[key] = {
                    "startsAt": starts_at,
                    "title": title,
                    "description": description,
                }
    return sorted(events.values(), key=lambda e: (e["startsAt"], e["title"]))


def parse_connection_string(value: str):
    """Разбирает строку подключения Npgsql в параметры psycopg2."""
    params = {}
    for part in value.split(";"):
        if "=" not in part:
            continue
        k, v = part.split("=", 1)
        params[k.strip().lower()] = v.strip()
    return {
        "host": params.get("host", "localhost"),
        "port": int(params.get("port", 5432)),
        "dbname": params.get("database", "letovoschedule"),
        "user": params.get("username", params.get("user id", "letovoschedule")),
        "password": params.get("password", ""),
    }


def find_connection_from_config() -> str:
    for candidate in (
        Path("appsettings.json"),
        Path("LetovoSchedule/appsettings.json"),
    ):
        if candidate.exists():
            try:
                data = json.loads(candidate.read_text(encoding="utf-8"))
                conn = data.get("ConnectionStrings", {}).get("DefaultConnection")
                if conn:
                    return conn
            except (OSError, ValueError):
                pass
    return DEFAULT_CONNECTION


def ensure_admin_id(cur):
    cur.execute(
        """SELECT "Id" FROM "AspNetUsers"
           WHERE "Email" = 'admin@letovoschedule.local'
              OR "Id" IN (SELECT "UserId" FROM "AspNetUserRoles"
                          JOIN "AspNetRoles" ON "AspNetRoles"."Id" = "AspNetUserRoles"."RoleId"
                          WHERE "AspNetRoles"."Name" = 'Admin')
           ORDER BY CASE WHEN "Email" = 'admin@letovoschedule.local' THEN 0 ELSE 1 END
           LIMIT 1"""
    )
    row = cur.fetchone()
    if not row:
        raise SystemExit(
            "В базе нет администратора: запустите приложение один раз (DbSeeder создаст admin@letovoschedule.local)."
        )
    return row[0]


def import_events(events, connection: str):
    try:
        import psycopg2
    except ImportError:
        raise SystemExit("Нужен psycopg2: pip install psycopg2-binary")

    conn = psycopg2.connect(**parse_connection_string(connection))
    try:
        with conn:
            with conn.cursor() as cur:
                admin_id = ensure_admin_id(cur)
                inserted = 0
                skipped = 0
                for ev in events:
                    cur.execute(
                        """INSERT INTO "Events" ("StartsAt", "Title", "Description", "OwnerUserId", "Scope")
                           VALUES (%s, %s, %s, %s, 0)
                           ON CONFLICT ("Title", "StartsAt") WHERE "Scope" = 0 DO NOTHING
                           RETURNING "Id\"""",
                        (ev["startsAt"], ev["title"], ev["description"], admin_id),
                    )
                    if cur.fetchone():
                        inserted += 1
                    else:
                        skipped += 1
        return inserted, skipped
    finally:
        conn.close()


def main(argv=None):
    parser = argparse.ArgumentParser(description="Импорт общешкольных мероприятий из xlsx в БД LetovoSchedule")
    parser.add_argument("--file", required=True, help="Путь к xlsx-файлу календаря")
    parser.add_argument("--connection", help="Строка подключения Npgsql/формата Host=...;Port=...;Database=...;Username=...;Password=...")
    parser.add_argument("--dry-run", action="store_true", help="Только показать, сколько событий будет загружено")
    parser.add_argument("--dump-json", help="Дополнительно сохранить извлечённые события в JSON")
    args = parser.parse_args(argv)

    path = Path(args.file)
    if not path.exists():
        raise SystemExit(f"Файл не найден: {path}")

    events = extract_events(path)
    if args.dump_json:
        Path(args.dump_json).write_text(
            json.dumps(
                [
                    {
                        "startsAt": e["startsAt"].isoformat(timespec="minutes"),
                        "title": e["title"],
                        "description": e["description"],
                    }
                    for e in events
                ],
                ensure_ascii=False,
                indent=1,
            ),
            encoding="utf-8",
        )

    if not events:
        print("События не найдены.")
        return 0

    print(f"Извлечено событий: {len(events)}")
    print(f"Период: {events[0]['startsAt']:%d.%m.%Y} — {events[-1]['startsAt']:%d.%m.%Y}")
    print("Примеры:")
    for e in events[:5]:
        print(f"  {e['startsAt']:%d.%m.%Y %H:%M}  {e['title']}")

    if args.dry_run:
        print("Dry-run: изменения в БД не вносились.")
        return 0

    connection = args.connection or os.environ.get("LETOVO_CONNECTION") or find_connection_from_config()
    inserted, skipped = import_events(events, connection)
    print(f"Загружено: {inserted}, пропущено как уже существующие: {skipped}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
