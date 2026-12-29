using Avalonia86.Xplat;
using Avalonia.Controls;
using Avalonia86.Tools;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Reflection;

#if MSDB
using SQLiteConnection = Microsoft.Data.Sqlite.SqliteConnection;
using SQLiteCommand = Microsoft.Data.Sqlite.SqliteCommand;
using SQLiteDataReader = Microsoft.Data.Sqlite.SqliteDataReader;
using SQLiteTransaction = Microsoft.Data.Sqlite.SqliteTransaction;
using SQLiteException = Microsoft.Data.Sqlite.SqliteException;
#else
using System.Data.SQLite;
#endif

namespace Avalonia86.Core;

/// <summary>
/// We want to avoid making the app too dependent on System.Data.SQLite, so this serves as a wrapper around the DB
/// </summary>
internal sealed class DBStore
{
    public enum DBTestResult
    {
        Ok,
        Corrupted,
        TooNew,
        OtherError
    }

    /// <summary>
    /// Increment when making any change in the DB layout
    /// </summary>
    /// <remarks>Do not set this to zero when incrementing the major version</remarks>
    const int CUR_MINOR_DB_VER = 4;

    /// <summary>
    /// Increment when you don't want the previous version of the app to open the new DB
    /// </summary>
    const int CUR_MAJOR_DB_VER = 5;

    /// <summary>
    /// All tables that must be in the database. Update this list when adding, removing or renaming a table.
    /// </summary>
    private static readonly string[] REQUIRED_TABLES =
        ["FileInfo", "Windows", "AppSettings", "VMs", "VMSettings", "Tag", "TagAttachment", "Executables"];

    #region Static fields

#if MSDB
    private static SQLiteTransaction _current_transaction = null;
    private static SQLiteCommand NewCommand(string cmd, SQLiteConnection db) => new SQLiteCommand(cmd, db, _current_transaction);
#else
    private static SQLiteCommand NewCommand(string cmd, SQLiteConnection db) => new SQLiteCommand(cmd, db);
#endif

    private static readonly SQLiteConnection _db;
    private static bool _in_memeory_db;
    const string SettingsFolder = "Avalonia86";
    const string AppName = SettingsFolder;

    public static bool HasDatabase => _db != null;
    public static bool InMemDB => _in_memeory_db;

    /// <summary>
    /// If the database was corrupted, this is where the corrupted file was moved to. Null if there was nothing wrong.
    /// </summary>
    public static string CorruptDBPath { get; private set; }

    static DBStore()
    {
        _db = OpenDB();
        using (var cmd = _db.CreateCommand())
        {
            cmd.CommandText = "PRAGMA foreign_keys = ON";
            cmd.ExecuteNonQuery();
        }
    }

    public static int DBVersion
    {
        get => GetDBVersion(_db);
        set => SetDBVersion(value, _db);
    }

    private static int GetDBVersion(SQLiteConnection db)
    {
        using (var cmd = NewCommand("PRAGMA user_version", db))
        {
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                    return r.GetInt32(0);

                return -1;
            }
        }
    }

    private static void SetDBVersion(int value, SQLiteConnection db)
    {
        using (var cmd = NewCommand($"PRAGMA user_version = {value}", db))
        {
            cmd.ExecuteNonQuery();
        }
    }

    internal static void CloseDatabase()
    {
        if (_db != null)
        {
            _db.Close();
            _db.Dispose();
        }
    }
    private static SQLiteConnection OpenDB()
    {
        string db_name = AppName + ".sqlite";

        //First, we look for a database in the local folder or appdata folder.
        string local_path = CurrentApp.TrueStartupPath;

        string app_folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SettingsFolder);
        string app_path = Path.Combine(app_folder, db_name);
        SQLiteConnection con;
        bool use_local = true;
        
        try
        {
            use_local = FolderHelper.IsDirectoryWritable(local_path);
            
            local_path = Path.Combine(local_path, db_name);
        } catch { use_local = false; }

        if (!Design.IsDesignMode)
        {
            var paths = new List<string>();
            if (use_local)
                paths.Add(local_path);
            paths.Add(app_path);

            foreach (var path in paths)
            {
                //Note, we throw exceptions here because the UI has not been initialized yet, so we depend on the caller to show a message box with the error.
                //      on Windows this is done with the built in MessageBox. See NativeMSG for how it's done on Linux and Mac.

                var result = TryOpenDB(path, out con);
                if (result == DBTestResult.Ok)
                    return con;
                else if (result == DBTestResult.TooNew)
                {
                    //Note: Without the database we don't know what language the user wants, so we just show the message in English.
                    throw new Exception($"Settings database at {path} is from a newer version of Avalonia 86. I can't open it.");
                }
                else if (result == DBTestResult.Corrupted)
                {
                    // We move the file out of the way instead of deleting it, as it may be possible to rescue
                    // data from it. The user is told about it when the main window opens.
                    try { CorruptDBPath = MoveCorruptDB(path); }
                    catch
                    {
                        throw new Exception($"Settings database at {path} is corrupted. Try to delete the file.");
                    }

                    // We drop to the next step, which will try to create a new database
                    break;
                }
                else if (File.Exists(path))
                {
                    //There is a database, but we can't use it. It may be in use by another program, or the upgrade failed.
                    //If we go on, the user will get an empty database and think that all the machines are gone.
                    throw new Exception($"Can't open the settings database at {path}. It may be in use by another program, or it could not be upgraded.");
                }
            }

            //Next, we try to create a new settings database.
            if (use_local && TryCreateDB(local_path, null, out con) || TryCreateDB(app_path, app_folder, out con))
                return con;
        }

        //Open DB in memory
        //Message.Snack("Unable to open settings, sorry. Settings will note be saved.");
        con = new SQLiteConnection("Data Source=:memory:");
        con.Open();
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "PRAGMA foreign_keys = OFF";
            cmd.ExecuteNonQuery();
        }

#if MSDB
        if (!InitDB(con))
#else
        if (con.IsReadOnly(null) || !InitDB(con))
#endif
            throw new Exception();
        _in_memeory_db = true;

#if DEBUG
        if (Design.IsDesignMode)
            PopulateDB(con);
#endif

        return con;
    }

    /// <summary>
    /// Creates or upgrades the database.
    /// </summary>
    /// <remarks>It's done in a transaction, so if something fails, the database is left as it was.</remarks>
    private static bool InitDB(SQLiteConnection db, int current_minor = -1)
    {
        using var t = db.BeginTransaction();

#if MSDB
        _current_transaction = t;
        try
        {
#endif
            if (!RunScripts(db, current_minor))
                return false; //<-- Disposing the transaction undoes the changes.

            t.Commit();
            return true;
#if MSDB
        }
        finally { _current_transaction = null; }
#endif
    }

    private static bool RunScripts(SQLiteConnection db, int current_minor)
    {
        const string SCRIPT_DIV = "--§";
        const string SCRIPT_VERSION = SCRIPT_DIV + "Version";
        const string SCRIPT_VERSION_NR = SCRIPT_DIV + "v1.";
        const string SCRIPT_MAIN = SCRIPT_DIV + "Main";

        try
        {
            var scripts = CreateDefaultDB().Split(SCRIPT_VERSION);
            int minor_version = 0;

            for (int c=0;c < scripts.Length; c++)
            {
                var script = scripts[c].TrimStart();
                int end = script.IndexOfAny(new char[] { '\n', '\r' }, SCRIPT_VERSION_NR.Length);

                //Gets the version number
                if (!script.StartsWith(SCRIPT_VERSION_NR) || !int.TryParse(script.AsSpan(SCRIPT_VERSION_NR.Length, end - SCRIPT_VERSION_NR.Length + 1), out minor_version))
                    throw new Exception("Failed to find version of script");

                if (minor_version > current_minor)
                {
                    //First comes an upgrade script.
                    var sub_script = script.Substring(end).TrimStart().Split(SCRIPT_MAIN);
                    if (sub_script.Length != 2)
                        throw new Exception("Failed to find main script");


                    for (int i = 0; i < sub_script.Length; i++)
                    {
                        var commands = sub_script[i].TrimStart().Split(SCRIPT_DIV);

                        foreach (var command in commands)
                        {
                            if (!string.IsNullOrEmpty(command))
                            {
                                using var cmd = NewCommand(command, db);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }

            //Inserts the version number
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            if (current_minor != -1)
            {
   
                using var cmd = NewCommand($"UPDATE FileInfo SET Updater = '{AppName} {version.Major}.{version.Minor}.{version.Build}', Version = {CUR_MAJOR_DB_VER}.0", db);
                cmd.ExecuteNonQuery();
            }
            else
            {
                using var cmd = NewCommand($"INSERT INTO FileInfo(Creator, Version) VALUES('{AppName} {version.Major}.{version.Minor}.{version.Build}', {CUR_MAJOR_DB_VER}.0)", db);
                cmd.ExecuteNonQuery();
            }

            SetDBVersion(CUR_MINOR_DB_VER, db);

            return true;
        }
        catch 
        {
            return false; 
            //throw;
        }
    }

#if DEBUG
    private static bool PopulateDB(SQLiteConnection db)
    {
        try
        {
            var commands = CreateDefaultDB("/TestDB.sql").Split("--§");

            foreach (var command in commands)
            {
                using var cmd = NewCommand(command, db);
                cmd.ExecuteNonQuery();
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
#endif

    private static bool TryCreateDB(string path, string folder, out SQLiteConnection db)
    {
        bool created = false;
        db = null;

        try
        {
            if (folder != null)
                Directory.CreateDirectory(folder);

            //Creates an empty file. Note that "CreateNew" fails if there already is a file, so we never overwrite a database.
            using (new FileStream(path, FileMode.CreateNew)) { }
            created = true;

            if (TryOpenDB(path, out db, false) == DBTestResult.Ok && InitDB(db))
            {
                //Message.Log("Using default settings, storing at: " + path);
                return true;
            }
        }
        catch { }

        CloseDB(ref db);

        //Don't leave an empty file behind.
        if (created)
        {
            try { File.Delete(path); }
            catch { }
        }

        return false;
    }

    /// <summary>
    /// Renames the file to "[name].corrupt", or "[name].corrupt2" and so on if there already is one.
    /// </summary>
    /// <returns>The new path</returns>
    private static string MoveCorruptDB(string path)
    {
        string dest = path + ".corrupt";
        for (int c = 2; File.Exists(dest); c++)
            dest = path + ".corrupt" + c;

        File.Move(path, dest);

        return dest;
    }

    /// <summary>
    /// Closes the database and lets go of the file, so that it can be moved or deleted.
    /// </summary>
    private static void CloseDB(ref SQLiteConnection db)
    {
        if (db == null)
            return;

        try
        {
            db.Close();

            //Microsoft's library keeps the file open for reuse, even after "Close".
            SQLiteConnection.ClearPool(db);
            db.Dispose();
        }
        catch { }

        db = null;
    }

    private static string CreateDefaultDB(string script = "/CreateDB.sql")
    {
        using (var strm = Tools.Resources.FindResource(script))
        {
            //byte[] temp = new byte[strm.Length];
            //strm.Read(temp, 0, temp.Length);
            using (var sr = new StreamReader(strm))
                return sr.ReadToEnd();
        }
    }

    private static DBTestResult TryOpenDB(string path, out SQLiteConnection db, bool test_db = true)
    {
        var result = DBTestResult.OtherError;
        db = null;

        try
        {
            if (File.Exists(path))
            {
                //Try open the db
#if MSDB
                db = new SQLiteConnection("Data Source=" + path);
#else
                db = new SQLiteConnection(new SQLiteConnectionStringBuilder { DataSource = path }.ConnectionString);
                db.ParseViaFramework = true; //<-- Without this, network paths (\\server\share) lose a backslash.
#endif
                db.Open();

                //Both libraries come with a build of SQLite that has this setting on by default, which is a problem
                //when creating the database. Also, it can only be turned off outside a transaction, so we can't sneak
                //these commands into the db script.
                using (var cmd = db.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA foreign_keys = OFF";
                    cmd.ExecuteNonQuery();
                }

#if !MSDB
                if (!db.IsReadOnly(null))
#endif
                {
                    result = test_db ? TestDB(db) : DBTestResult.Ok;

                    //First version of the DB, does not have the "Minor" column.
                    if (test_db && result == DBTestResult.Ok && GetDBVersion(db) < CUR_MINOR_DB_VER)
                    {
                        //We got to upgrade.
                        if (!InitDB(db, GetDBVersion(db)))
                            result = DBTestResult.OtherError;
                    }

                    //Message.Log("Fetching settings storing at: " + path);
                    if (result == DBTestResult.Ok)
                        return result;
                }
            }
        }
        catch { result = DBTestResult.OtherError; }

        CloseDB(ref db);
        return result;
    }

    /// <summary>
    /// Checks that the file isn't damaged, that it's a complete Avalonia86 database, and that it isn't from a newer
    /// version of the app.
    /// </summary>
    private static DBTestResult TestDB(SQLiteConnection db)
    {
        try
        {
            //SQLite databases can be corrupted, here we used a built-in command to check if the database is ok. Note that
            //it only knows about damage to the file itself. It has no idea about what tables and data should be there.
            using (var check = NewCommand("PRAGMA integrity_check", db))
            using (var r = check.ExecuteReader())
            {
                if (!r.Read() || r.GetString(0) != "ok")
                    return DBTestResult.Corrupted;
            }

            //We also check if the version number is correct, to avoid opening a database from a newer version of the app.
            using (var fetch = NewCommand("select Version from FileInfo", db))
            using (var r = fetch.ExecuteReader())
            {
                //The version number is the last thing we write when creating a database. If it's missing, then the database
                //was never completed.
                if (!r.Read())
                    return DBTestResult.Corrupted;

                if (r.GetFloat(0) > CUR_MAJOR_DB_VER)
                    return DBTestResult.TooNew;
            }

            //Older databases don't have all the tables, they get them when upgraded.
            if (GetDBVersion(db) >= CUR_MINOR_DB_VER)
            {
                var names = string.Join("','", REQUIRED_TABLES);
                using (var count = NewCommand($"select count(*) from sqlite_master where type = 'table' and name in ('{names}')", db))
                {
                    if (Convert.ToInt32(count.ExecuteScalar()) != REQUIRED_TABLES.Length)
                        return DBTestResult.Corrupted;
                }
            }

            return DBTestResult.Ok;
        }
        catch (SQLiteException e)
        {
            //When the damage is bad enough we get an exception instead of an answer. Everything else, such as the
            //database being locked by another program, doesn't mean that it's corrupted.
            const int SQLITE_ERROR = 1;    //<-- The "FileInfo" table is missing
            const int SQLITE_CORRUPT = 11;
            const int SQLITE_NOTADB = 26;

#if MSDB
            int code = e.SqliteErrorCode;
#else
            int code = (int)e.ResultCode & 0xFF;
#endif
            return code is SQLITE_ERROR or SQLITE_CORRUPT or SQLITE_NOTADB ? DBTestResult.Corrupted : DBTestResult.OtherError;
        }
    }

    internal static void UpdateWindow(string id, double top, double left, double height, double width, bool maximized)
    {
#if MSDB
        var update = new SQLiteCommand(null, _db, _current_transaction)
#else
        var update = new SQLiteCommand(_db)
#endif
        {
            CommandText =
                @"UPDATE Windows SET Top = @t, ""Left"" = @l, Height = @h, Width = @w, Maximized = @m WHERE ID = @id"
        };

        try
        {
            update.Parameters.AddWithValue("@id", id);
            update.Parameters.AddWithValue("@t", top);
            update.Parameters.AddWithValue("@l", left);
            update.Parameters.AddWithValue("@h", height);
            update.Parameters.AddWithValue("@w", width);
            update.Parameters.AddWithValue("@m", maximized);

            if (update.ExecuteNonQuery() != 1)
            {
                update.CommandText = @"Insert into Windows (ID, Top, ""Left"", Height, Width, Maximized) values (@id, @t, @l, @h, @w, @m)";

                update.ExecuteNonQuery();
            }
        }
        catch { }
        finally { update.Dispose(); }
    }

    internal static SizeWindow FetchWindowSize(string id)
    {
#if MSDB
        var fetch = new SQLiteCommand(null, _db, _current_transaction)
#else
        var fetch = new SQLiteCommand(_db)
#endif
        {
            CommandText =
                @$"select Top, ""Left"", Height, Width, Maximized from Windows where ID = '{id}'"
        };

        try
        {
            using (var r = fetch.ExecuteReader())
            {
                if (r.Read())
                {
                    return new SizeWindow(r.GetFloat(0), r.GetFloat(1), r.GetFloat(2), r.GetFloat(3), r.GetBoolean(4));
                }
            }
        } 
        catch { }
        finally { fetch.Dispose(); }


        return null;
    }

    internal sealed class SizeWindow
    {
        public readonly double Top, Left, Height, Width;
        public readonly bool Maximized;

        public SizeWindow(double top, double left, double height, double width, bool maximized)
        {
            Top = top;
            Left = left;
            Height = height;
            Width = width;
            Maximized = maximized;
        }
    }

#endregion

    /// <summary>
    /// Execute the command and return the number of rows inserted/updated affected by it.
    /// </summary>
    /// <returns>The number of rows inserted/updated affected by it.</returns>
    public int Execute(string query, params SQLParam[] parameters)
    {
        using (var cmd = NewCommand(query, _db))
        {
            foreach (var param in parameters)
                cmd.Parameters.AddWithValue($"@{param.Name}", param.Value);

            return cmd.ExecuteNonQuery();
        }
    }

    public void SetOrUpdate(string update, string set, params SQLParam[] parameters)
    {
        using (var cmd = NewCommand(update, _db))
        {
            foreach (var param in parameters)
                cmd.Parameters.AddWithValue($"@{param.Name}", param.Value);

            if (cmd.ExecuteNonQuery() == 0)
            {
                cmd.CommandText = set;

                cmd.ExecuteNonQuery();
            }
        }
    }

    /// <remarks>
    /// Bug:
    /// Can potentially leak memory if a reader do not read all values, or if an
    /// exception happens during reading.
    /// 
    /// Workaround: Only call this from a "foreach"
    /// </remarks>
    public IEnumerable<IDataReader> Query(string query)
    {
        using (var cmd = NewCommand(query, _db))
        using (SQLiteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
                yield return new DataReader(r);
        }
    }

    /// <remarks>
    /// Bug:
    /// Can potentially leak memory if a reader do not read all values, or if an
    /// exception happens during reading.
    /// 
    /// Workaround: Only call this from a "foreach"
    /// </remarks>
    public IEnumerable<IDataReader> QueryAll(string query)
    {
        using (var cmd = NewCommand(query, _db))
        using (SQLiteDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
                yield return new MemoryDataReader(r);
        }
    }

    /// <remarks>
    /// Bug:
    /// Can potentially leak memory if a reader do not read all values, or if an
    /// exception happens during reading.
    /// 
    /// Workaround: Only call this from a "foreach"
    /// </remarks>
    public IEnumerable<IDataReader> Query(string query, params SQLParam[] parameters)
    {
        using (var cmd = NewCommand(query, _db))
        {
            foreach (var param in parameters)
                cmd.Parameters.AddWithValue($"@{param.Name}", param.Value);

            using (SQLiteDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                    yield return new DataReader(r);
            }
        }
    }

    /// <summary>
    /// Nested transactions are not supported, so this is useful
    /// to know.
    /// </summary>
#if MSDB
    public bool InTransaction => _current_transaction != null;
#else
    // Nested transactions are supported, so there's no need to
    // avoid starting a new one.
    public bool InTransaction => false;
#endif

    public Transaction BeginTransaction()
    {
#if MSDB
        if (_current_transaction != null)
            throw new NotImplementedException("Nested transactions");
        _current_transaction = _db.BeginTransaction();
        return new Transaction(_current_transaction);
#else
        return new Transaction(_db.BeginTransaction());
#endif
    }

    public interface IDataReader
    {
        object this[int col_index] { get; }
        object this[string name] { get; }
    }

    // Your original live reader
    private sealed class DataReader : IDataReader
    {
        private readonly SQLiteDataReader _r;

        public object this[int col_index] => _r[col_index];
        public object this[string name] => _r[name];

        public DataReader(SQLiteDataReader r)
        {
            _r = r;
        }
    }

    // The new disconnected memory-backed reader
    private sealed class MemoryDataReader : IDataReader
    {
        private readonly object[] _byIndex;
        private readonly Dictionary<string, object> _byName;

        public object this[int col_index] => _byIndex[col_index];
        public object this[string name] => _byName[name];

        public MemoryDataReader(SQLiteDataReader r)
        {
            int fieldCount = r.FieldCount;
            _byIndex = new object[fieldCount];
            _byName = new Dictionary<string, object>(fieldCount, System.StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < fieldCount; i++)
            {
                object value = r.GetValue(i);
                string name = r.GetName(i);

                _byIndex[i] = value;
                _byName[name] = value;
            }
        }
    }

    public class Transaction : IDisposable
    {
        readonly SQLiteTransaction _t;

        internal Transaction(SQLiteTransaction db) { _t = db; }
#if MSDB
        public void Dispose() { _t.Dispose(); _current_transaction = null; }
        public void Commit() { _t.Commit(); _current_transaction = null; }
#else
        public void Dispose() { _t.Dispose(); }
        public void Commit() { _t.Commit(); }
#endif
    }
}

public struct SQLParam
{
    public string Name;
    public object Value;

    public SQLParam(string name, object val)
    {
        Name = name;
#if MSDB
        Value = val ?? DBNull.Value;
#else
        Value = val;
#endif
    }
}
