import os
import re
import time
import pyodbc

SQL_SERVER = os.getenv("SQL_SERVER", "sqlserver,1433")
SA_PASSWORD = os.getenv("SA_PASSWORD", "CineGo@2026!")
ODBC_DRIVER = os.getenv("ODBC_DRIVER", "ODBC Driver 18 for SQL Server")
FORCE_INIT = os.getenv("FORCE_INIT_DB", "false").lower() == "true"

conn_str = (
    f"DRIVER={{{ODBC_DRIVER}}};SERVER={SQL_SERVER};DATABASE=master;"
    f"UID=sa;PWD={SA_PASSWORD};TrustServerCertificate=yes;"
)

conn = None
for attempt in range(1, 40):
    try:
        conn = pyodbc.connect(conn_str, autocommit=True, timeout=5)
        print(f"[db-init] Connected to SQL Server on attempt {attempt}.")
        break
    except Exception as e:
        print(f"[db-init] Waiting for SQL Server ({attempt}/40): {e}")
        time.sleep(3)

if conn is None:
    raise RuntimeError("Could not connect to SQL Server container.")

cur = conn.cursor()
already_seeded = False
if not FORCE_INIT:
    cur.execute("SELECT DB_ID(N'CSDL_DatVeXemPhim');")
    if cur.fetchone()[0] is not None:
        try:
            cur.execute("SELECT COUNT(*) FROM CSDL_DatVeXemPhim.dbo.Phim;")
            if (cur.fetchone()[0] or 0) > 0:
                already_seeded = True
        except Exception:
            already_seeded = False

if already_seeded:
    print("[db-init] CSDL_DatVeXemPhim already exists and is seeded. Skipping re-init.")
else:
    for sql_file in ["/sql/Tao_CSDL.sql", "/sql/CSDL_DatVeXemPhim_InsertData.sql"]:
        print(f"[db-init] Running {sql_file}...")
        with open(sql_file, "r", encoding="utf-8-sig") as f:
            content = f.read()
        batches = re.split(r"^\s*GO\s*$", content, flags=re.MULTILINE | re.IGNORECASE)
        for batch in batches:
            stmt = batch.strip()
            if stmt:
                cur.execute(stmt)
        print(f"[db-init] Completed {sql_file}.")

conn.close()
print("[db-init] Database initialization finished successfully.")
