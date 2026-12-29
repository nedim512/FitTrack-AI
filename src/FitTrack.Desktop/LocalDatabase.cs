using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using FitTrack.Data;
using Npgsql;

namespace FitTrack.Desktop;

internal static class LocalDatabase
{
    public static async Task PrepareAsync(AppMode mode)
    {
        var variable = mode == AppMode.Demo ? "FITTRACK_DEMO_CONNECTION" : "FITTRACK_STANDARD_CONNECTION";
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable))) return;

        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitTrackAI");
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, "database.local.json");
        var containers = await DockerAsync(null, "ps", "-a", "--filter", "name=^/fittrack-postgres$", "--format", "{{.Status}}");
        if (!File.Exists(file))
        {
            var volume = await DockerAsync(null, "volume", "ls", "--filter", "name=^fittrack-postgres-data$", "--format", "{{.Name}}");
            if (containers.Length > 0 || volume.Length > 0)
                throw new InvalidOperationException($"Mevcut PostgreSQL verileri için database.local.json dosyasını {folder} klasörüne kopyalayın.");
            var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            JsonSerializer.Serialize(stream, new { Password = password });
        }
        using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(file));
        string secret = settings.RootElement.GetProperty("Password").GetString()!;
        if (containers.Length == 0)
            await DockerAsync(secret, "run", "-d", "--name", "fittrack-postgres", "-p", "127.0.0.1:15432:5432",
                "-e", "POSTGRES_PASSWORD", "-v", "fittrack-postgres-data:/var/lib/postgresql/data", "postgres:17");
        else if (!containers.StartsWith("Up ", StringComparison.Ordinal))
            await DockerAsync(null, "start", "fittrack-postgres");

        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1", Port = 15432, Username = "postgres", Password = secret, Database = "postgres", Timeout = 3
        };
        await using var admin = new NpgsqlConnection(connection.ConnectionString);
        for (int attempt = 0; ; attempt++)
        {
            try { await admin.OpenAsync(); break; }
            catch (NpgsqlException ex) when (attempt < 30 && ex.IsTransient) { await Task.Delay(1000); }
        }
        foreach (string database in new[] { "fittrack_standard", "fittrack_demo" })
        {
            await using var check = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = $1", admin);
            check.Parameters.AddWithValue(database);
            if (await check.ExecuteScalarAsync() != null) continue;
            await using var create = new NpgsqlCommand($"CREATE DATABASE {database}", admin);
            try { await create.ExecuteNonQueryAsync(); }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateDatabase) { }
        }
        connection.Database = mode == AppMode.Demo ? "fittrack_demo" : "fittrack_standard";
        Environment.SetEnvironmentVariable(variable, connection.ConnectionString);
    }

    private static async Task<string> DockerAsync(string? password, params string[] arguments)
    {
        var start = new ProcessStartInfo("docker.exe")
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        if (password != null) start.Environment["POSTGRES_PASSWORD"] = password;
        try
        {
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            await errors;
            if (process.ExitCode != 0) throw new InvalidOperationException("Docker Desktop'ı Linux konteynerleriyle başlatın. 15432 portunu ve internet bağlantısını kontrol edin.");
            return (await output).Trim();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException("Docker Desktop ve docker.exe gereklidir. Kurulumdan sonra uygulamayı yeniden açın.");
        }
    }
}
