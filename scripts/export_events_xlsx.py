#!/usr/bin/env python3
"""Экспорт мероприятий из БД в xlsx-таблицу формата «Календарь событий».

Формат совпадает с исходной школьной таблицей: лист «календарь» с колонками
«Дата», «День недели // Day of the week», «7 параллель» … «11 параллель»,
«Сотрудники/внешние события/выпускники», «Сотрудники, включенные в мероприятие»,
«Фото-видео съемка», «Мерч», «Легенда», «Комментарии». Даты идут подряд, в
колонках C–H размещаются события дня (школьные и личные), а если событий на
день больше шести — следующие строки повторяют дату (как в исходной таблице).
В колонке M для личных событий добавлена пометка «Личное».

Скрипт также создаёт скрытый лист «Предложения» (как в исходной таблице) —
пустой шаблон, чтобы структура книги была такой же.

Зависимости: Python 3.9+, openpyxl и psycopg2
(`pip install openpyxl psycopg2-binary`).

Пример:
    python scripts/export_events_xlsx.py \
        --output "Календарь событий тест.xlsx" \
        --connection "Host=localhost;Port=5432;Database=letovoschedule;Username=letovoschedule;Password=letovoschedule"

Без --connection строка подключения берётся из appsettings.json приложения
(как и в import_events_xlsx.py).
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import os
import re
import sys
from pathlib import Path

DEFAULT_CONNECTION = "Host=localhost;Port=5432;Database=letovoschedule;Username=letovoschedule;Password=letovoschedule"
WEEKDAYS = [
    ("Понедельник", "Monday"),
    ("Вторник", "Tuesday"),
    ("Среда", "Wednesday"),
    ("Четверг", "Thursday"),
    ("Пятница", "Friday"),
    ("Суббота", "Saturday"),
    ("Воскресенье", "Sunday"),
]
HEADERS = [
    "Дата",
    "День недели // Day of the week",
    "7 параллель",
    "8 параллель",
    "9 параллель",
    "10 параллель",
    "11 параллель",
    "Сотрудники/внешние события/выпускники",
    "Сотрудники, включенные в мероприятие ",
    "Фото-видео съемка",
    "Мерч",
    "Легенда",
    "Комментарии",
]
EVENT_COLUMNS = [3, 4, 5, 6, 7, 8]  # C..H 1-based


def parse_connection_string(value: str):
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
    for candidate in (Path("appsettings.json"), Path("LetovoSchedule/appsettings.json")):
        if candidate.exists():
            try:
                data = json.loads(candidate.read_text(encoding="utf-8"))
                conn = data.get("ConnectionStrings", {}).get("DefaultConnection")
                if conn:
                    return conn
            except (OSError, ValueError):
                pass
    return DEFAULT_CONNECTION


def fetch_events(connection: str):
    try:
        import psycopg2
    except ImportError:
        raise SystemExit("Нужен psycopg2: pip install psycopg2-binary")

    conn = psycopg2.connect(**parse_connection_string(connection))
    try:
        with conn.cursor() as cur:
            cur.execute(
                """SELECT "StartsAt", "Title", "Description", "Scope"
                   FROM "Events"
                   ORDER BY "StartsAt", "Id" """
            )
            return cur.fetchall()
    finally:
        conn.close()


def event_text(starts_at, title: str, description: str) -> str:
    description = (description or "").replace("\r\n", "\n").replace("\r", "\n").strip()
    title = (title or "").strip()
    parts = [title]
    if description and description != title:
        parts.append(description)
    combined = "\n".join(parts)
    # Если в тексте нет времени, добавляем строку «Время: HH:MM», чтобы при
    # повторной загрузке из таблицы время начала сохранилось.
    if not re.search(r"\d{1,2}\s*[:.]\s*\d{2}", combined):
        when = starts_at.strftime("%H:%M") if hasattr(starts_at, "strftime") else str(starts_at)[11:16]
        parts.append(f"Время: {when}")
    return "\n".join(parts)


def write_xlsx(events, output: Path):
    try:
        import openpyxl
        from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
        from openpyxl.utils import get_column_letter
    except ImportError:
        raise SystemExit("Нужен openpyxl: pip install openpyxl")

    wb = openpyxl.Workbook()
    ws = wb.active
    ws.title = "календарь"

    thin = Side(style="thin", color="D9D9D9")
    border = Border(left=thin, right=thin, top=thin, bottom=thin)
    header_fill = PatternFill("solid", fgColor="DDEBF7")

    for idx, header in enumerate(HEADERS, start=1):
        cell = ws.cell(row=1, column=idx, value=header)
        cell.font = Font(bold=True)
        cell.fill = header_fill
        cell.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        cell.border = border
    ws.row_dimensions[1].height = 32

    widths = {1: 12, 2: 22, 3: 24, 4: 24, 5: 24, 6: 24, 7: 24, 8: 30,
              9: 22, 10: 14, 11: 14, 12: 24, 13: 24}
    for col, width in widths.items():
        ws.column_dimensions[get_column_letter(col)].width = width
    ws.freeze_panes = "A2"

    # Группируем события по датам; каждая дата получает минимум одну строку.
    by_date: dict[dt.date, list] = {}
    for starts_at, title, description, scope in events:
        if hasattr(starts_at, "date"):
            day = starts_at.date() if isinstance(starts_at, dt.datetime) else starts_at
        else:
            day = dt.date.fromisoformat(str(starts_at)[:10])
        by_date.setdefault(day, []).append((starts_at, title, description, scope))

    if by_date:
        start, end = min(by_date), max(by_date)
    else:
        start = end = dt.date.today()

    row = 2
    day = start
    while day <= end:
        day_events = by_date.get(day, [])
        if not day_events:
            chunks = [[]]
        else:
            chunks = [day_events[i:i + len(EVENT_COLUMNS)] for i in range(0, len(day_events), len(EVENT_COLUMNS))]

        first_row_for_day = row
        for chunk_index, chunk in enumerate(chunks):
            date_cell = ws.cell(row=row, column=1, value=day)
            date_cell.number_format = "DD.MM.YYYY"
            date_cell.alignment = Alignment(vertical="top")
            date_cell.border = border

            weekday = f"{WEEKDAYS[day.weekday()][0]} / {WEEKDAYS[day.weekday()][1]}"
            weekday_cell = ws.cell(row=row, column=2, value=weekday)
            weekday_cell.alignment = Alignment(vertical="top", wrap_text=True)
            weekday_cell.border = border

            for col in range(1, len(HEADERS) + 1):
                ws.cell(row=row, column=col).border = border

            for event_index, (starts_at, title, description, scope) in enumerate(chunk):
                col = EVENT_COLUMNS[event_index]
                text = event_text(starts_at, title, description)
                cell = ws.cell(row=row, column=col, value=text)
                cell.alignment = Alignment(vertical="top", wrap_text=True)
                if scope == 1:
                    ws.cell(row=row, column=13, value="Личное событие").alignment = Alignment(vertical="top", wrap_text=True)
            # Для школьных событий в колонке «Легенда» ничего не обязательно;
            # оставляем её свободной под ручные пометки, как в исходном шаблоне.
            row += 1
        last_row_for_day = row - 1
        # Как в исходной таблице, дата и день недели объединены по вертикали,
        # если у одного дня несколько строк событий.
        if last_row_for_day > first_row_for_day:
            ws.merge_cells(start_row=first_row_for_day, start_column=1, end_row=last_row_for_day, end_column=1)
            ws.merge_cells(start_row=first_row_for_day, start_column=2, end_row=last_row_for_day, end_column=2)
        day += dt.timedelta(days=1)

    # Скрытый лист «Предложения» — как в исходной книге (шаблон пустой).
    proposals = wb.create_sheet("Предложения")
    proposals.sheet_state = "hidden"
    proposals.column_dimensions["A"].width = 25

    output.parent.mkdir(parents=True, exist_ok=True)
    wb.save(output)


def main(argv=None):
    parser = argparse.ArgumentParser(description="Экспорт мероприятий из БД LetovoSchedule в xlsx-календарь")
    parser.add_argument("--output", required=True, help="Куда сохранить xlsx-файл")
    parser.add_argument("--connection", help="Строка подключения Npgsql/формата Host=...;Port=...;Database=...;Username=...;Password=...")
    args = parser.parse_args(argv)

    connection = args.connection or os.environ.get("LETOVO_CONNECTION") or find_connection_from_config()
    events = fetch_events(connection)
    output = Path(args.output)
    write_xlsx(events, output)
    print(f"Экспортировано событий: {len(events)}")
    if events:
        dates = [e[0] for e in events]
        print(f"Период: {min(dates):%d.%m.%Y} — {max(dates):%d.%m.%Y}")
    print(f"Файл: {output}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
