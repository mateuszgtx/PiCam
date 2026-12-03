using Microsoft.Data.Sqlite;

namespace pi_camera.Services;

public sealed record PhotoInput(string? FileName, string? Title, string? Description, bool Favorite = false);
public sealed record PhotoEntry(long Id, string FileName, string Title, string Description, bool Favorite, string CreatedUtc);

// A catalog entry describes a photo on disk. Removing an entry does not erase the original image.
public sealed class PhotoCatalog
{
    private readonly string _connectionString;
    private readonly string _mediaRoot;

    public PhotoCatalog(string databasePath, string mediaRoot)
    {
        _mediaRoot = Path.GetFullPath(mediaRoot);
        Directory.CreateDirectory(_mediaRoot);
        databasePath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, DefaultTimeout = 10 }.ToString();
        using var db = Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS photos (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                file_name TEXT NOT NULL UNIQUE,
                title TEXT NOT NULL,
                description TEXT NOT NULL,
                favorite INTEGER NOT NULL CHECK(favorite IN (0,1)),
                created_utc TEXT NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
    }

    private SqliteConnection Open()
    {
        var db = new SqliteConnection(_connectionString);
        db.Open();
        return db;
    }

    public string? ResolvePhoto(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." || name.Contains('/') || name.Contains('\\') || name.Contains('\0')) return null;
        if (name.EndsWith(".preview.jpg", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".thumb.jpg", StringComparison.OrdinalIgnoreCase)) return null;
        if (Path.GetExtension(name).ToLowerInvariant() is not (".jpg" or ".jpeg" or ".png" or ".bmp")) return null;
        var path = Path.Combine(_mediaRoot, name);
        if (!File.Exists(path) || (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
        return path;
    }

    public string[] AvailableFiles() => Directory.EnumerateFiles(_mediaRoot).Select(Path.GetFileName)
        .OfType<string>().Where(n => ResolvePhoto(n) != null).OrderBy(n => n).ToArray();

    public Dictionary<string, string[]> Validate(PhotoInput? input, bool creating)
    {
        var errors = new Dictionary<string, string[]>();
        if (input is null) { errors["body"] = ["Brak danych."]; return errors; }
        if (creating && ResolvePhoto(input.FileName) is null) errors["fileName"] = ["Wybierz istniejący plik JPG, PNG lub BMP z katalogu kamery."];
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Trim().Length > 100) errors["title"] = ["Tytuł musi mieć od 1 do 100 znaków."];
        if ((input.Description?.Trim().Length ?? 0) > 500) errors["description"] = ["Opis może mieć maksymalnie 500 znaków."];
        return errors;
    }

    private static PhotoEntry Read(SqliteDataReader r) => new(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4), r.GetString(5));
    private const string Columns = "id, file_name, title, description, favorite, created_utc";

    public IReadOnlyList<PhotoEntry> List(string? search, bool favoritesOnly)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = $"SELECT {Columns} FROM photos WHERE ($favorite=0 OR favorite=1) AND (instr(lower(title),lower($q))>0 OR instr(lower(description),lower($q))>0 OR instr(lower(file_name),lower($q))>0) ORDER BY id DESC";
        cmd.Parameters.AddWithValue("$favorite", favoritesOnly ? 1 : 0);
        cmd.Parameters.AddWithValue("$q", search?.Trim() ?? "");
        using var r = cmd.ExecuteReader(); var items = new List<PhotoEntry>();
        while (r.Read()) items.Add(Read(r));
        return items;
    }

    public PhotoEntry? Get(long id)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = $"SELECT {Columns} FROM photos WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        using var r = cmd.ExecuteReader(); return r.Read() ? Read(r) : null;
    }

    public PhotoEntry? Create(PhotoInput input)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = $"INSERT INTO photos(file_name,title,description,favorite,created_utc) VALUES($file,$title,$description,$favorite,$created) ON CONFLICT(file_name) DO NOTHING RETURNING {Columns}";
        cmd.Parameters.AddWithValue("$file", input.FileName!);
        cmd.Parameters.AddWithValue("$created", DateTime.UtcNow.ToString("O"));
        Bind(cmd, input);
        using var r = cmd.ExecuteReader(); return r.Read() ? Read(r) : null;
    }

    public PhotoEntry? Update(long id, PhotoInput input)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = $"UPDATE photos SET title=$title,description=$description,favorite=$favorite WHERE id=$id RETURNING {Columns}";
        cmd.Parameters.AddWithValue("$id", id); Bind(cmd, input);
        using var r = cmd.ExecuteReader(); return r.Read() ? Read(r) : null;
    }

    private static void Bind(SqliteCommand cmd, PhotoInput input)
    {
        cmd.Parameters.AddWithValue("$title", input.Title!.Trim());
        cmd.Parameters.AddWithValue("$description", input.Description?.Trim() ?? "");
        cmd.Parameters.AddWithValue("$favorite", input.Favorite ? 1 : 0);
    }

    public bool Delete(long id)
    {
        using var db = Open(); using var cmd = db.CreateCommand();
        cmd.CommandText = "DELETE FROM photos WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id); return cmd.ExecuteNonQuery() == 1;
    }
}
