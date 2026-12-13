using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

internal sealed class TodoStore : IDisposable
{
    private const int ApplicationId = 1347702607;
    private const string Schema =
        "CREATE TABLE IF NOT EXISTS lists (\n    id INTEGER PRIMARY KEY,\n    name TEXT NOT NULL UNIQUE\n);" +
        "CREATE TABLE IF NOT EXISTS tasks (\n    id INTEGER PRIMARY KEY,\n    title TEXT NOT NULL,\n" +
        "    notes TEXT NOT NULL DEFAULT '',\n    list_id INTEGER REFERENCES lists(id),\n" +
        "    due TEXT,\n    planned TEXT,\n    completed TEXT\n);";
    private const string SchemaQuery = "SELECT type, name, sql FROM sqlite_master ORDER BY type, name";
    private const string Sqlite = "winsqlite3.dll";
    private IntPtr db;
    private readonly string path;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Callback(IntPtr state, int count, IntPtr values, IntPtr columns);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_open_v2(byte[] filename, out IntPtr handle, int flags, IntPtr vfs);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_close(IntPtr handle);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_busy_timeout(IntPtr handle, int milliseconds);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_exec(IntPtr handle, byte[] sql, Callback callback, IntPtr state, IntPtr error);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_errmsg(IntPtr handle);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr sqlite3_backup_init(IntPtr target, byte[] targetName, IntPtr source, byte[] sourceName);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_backup_step(IntPtr backup, int pages);
    [DllImport(Sqlite, CallingConvention = CallingConvention.Cdecl)]
    private static extern int sqlite3_backup_finish(IntPtr backup);

    public TodoStore(string databasePath) : this(databasePath, false)
    {
        try
        {
            if (Scalar("PRAGMA application_id") == "0" && Scalar("SELECT count(*) FROM sqlite_master") == "0")
                Execute("BEGIN;" + Schema + "PRAGMA application_id = " + ApplicationId + "; PRAGMA user_version = 1; COMMIT;");
            if (Scalar("PRAGMA application_id") != ApplicationId.ToString(CultureInfo.InvariantCulture)
                || Scalar("PRAGMA user_version") != "1")
                throw new InvalidDataException(L10n.T("無法使用這份待辦資料庫。"));
        }
        catch { Dispose(); throw; }
    }

    private TodoStore(string databasePath, bool readOnly)
    {
        path = databasePath;
        try
        {
            Check(sqlite3_open_v2(Utf8(path), out db, readOnly ? 1 : 6, IntPtr.Zero));
            Check(sqlite3_busy_timeout(db, 3000));
            Execute("PRAGMA foreign_keys=ON;");
        }
        catch { Dispose(); throw; }
    }

    public static string Day(DateTime value) { return value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); }
    public static string Value(string text)
    {
        if (text == null) return "NULL";
        if (text.IndexOf('\0') >= 0) throw new ArgumentException(L10n.T("欄位包含不支援的字元。"));
        return "'" + text.Replace("'", "''") + "'";
    }

    public List<string[]> Query(string sql)
    {
        var rows = new List<string[]>();
        Callback read = delegate(IntPtr state, int count, IntPtr values, IntPtr columns)
        {
            var row = new string[count];
            for (int i = 0; i < count; i++)
                row[i] = Decode(Marshal.ReadIntPtr(values, i * IntPtr.Size));
            rows.Add(row);
            return 0;
        };
        Check(sqlite3_exec(db, Utf8(sql), read, IntPtr.Zero, IntPtr.Zero));
        return rows;
    }

    public void Execute(string sql)
    {
        Check(sqlite3_exec(db, Utf8(sql), null, IntPtr.Zero, IntPtr.Zero));
    }

    private string Scalar(string sql) { return Query(sql)[0][0]; }

    public void Export(string file)
    {
        if (String.Equals(Path.GetFullPath(file), path, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L10n.T("請選擇其他位置儲存備份。"));
        var staging = Path.Combine(Path.GetDirectoryName(file), Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var copy = new TodoStore(staging, false)) CopyTo(copy);
            if (File.Exists(file)) File.Replace(staging, file, null);
            else File.Move(staging, file);
        }
        finally { File.Delete(staging); }
    }

    public void Restore(string file)
    {
        if (String.Equals(Path.GetFullPath(file), path, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L10n.T("請選擇已匯出的備份檔。"));
        using (var incoming = new TodoStore(file, true))
        {
            var expected = Query(SchemaQuery);
            var supplied = incoming.Query(SchemaQuery);
            if (incoming.Scalar("PRAGMA application_id") != ApplicationId.ToString(CultureInfo.InvariantCulture)
                || incoming.Scalar("PRAGMA user_version") != "1"
                || supplied.Count != expected.Count)
                throw new InvalidDataException(L10n.T("請選擇這個待辦工具匯出的備份檔。"));
            for (int i = 0; i < expected.Count; i++)
            {
                for (int j = 0; j < expected[i].Length; j++)
                    if (expected[i][j] != supplied[i][j])
                        throw new InvalidDataException(L10n.T("備份的資料表格式不符。"));
            }
            if (incoming.Scalar("PRAGMA integrity_check") != "ok" || incoming.Query("PRAGMA foreign_key_check").Count != 0)
                throw new InvalidDataException(L10n.T("備份檔未通過完整性檢查。"));
            string recovery = "before-restore-" + Day(DateTime.Today) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".sqlite";
            Export(Path.Combine(Path.GetDirectoryName(path), recovery));
            incoming.CopyTo(this);
        }
    }

    private void CopyTo(TodoStore target)
    {
        byte[] main = Utf8("main");
        IntPtr backup = sqlite3_backup_init(target.db, main, db, main);
        if (backup == IntPtr.Zero) target.Check(1);
        int copied;
        int finished;
        try { copied = sqlite3_backup_step(backup, -1); }
        finally { finished = sqlite3_backup_finish(backup); }
        target.Check(finished);
        if (copied != 101) target.Check(copied);
    }

    private void Check(int result)
    {
        if (result != 0)
            throw new IOException(db == IntPtr.Zero ? L10n.T("無法開啟 SQLite 資料庫。") : Decode(sqlite3_errmsg(db)));
    }

    private static byte[] Utf8(string value) { return Encoding.UTF8.GetBytes(value + "\0"); }

    private static string Decode(IntPtr pointer)
    {
        if (pointer == IntPtr.Zero) return null;
        int length = 0;
        while (Marshal.ReadByte(pointer, length) != 0) length++;
        var bytes = new byte[length];
        Marshal.Copy(pointer, bytes, 0, length);
        return Encoding.UTF8.GetString(bytes);
    }

    public void Dispose()
    {
        if (db != IntPtr.Zero) sqlite3_close(db);
        db = IntPtr.Zero;
    }
}
