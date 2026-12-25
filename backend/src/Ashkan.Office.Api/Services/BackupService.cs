using System.IO.Compression;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Ashkan.Office.Api.Services;

public sealed class BackupService(IConfiguration configuration, IWebHostEnvironment environment, AuditService audit, ILogger<BackupService> logger)
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private const int RetentionCount = 14;

    public async Task<object> CreateAsync(string trigger, CancellationToken cancellationToken)
    {
        await Gate.WaitAsync(cancellationToken);
        string? temporaryDatabase = null;
        string? archivePath = null;
        try
        {
            var connectionString = configuration.GetConnectionString("OfficeDb") ?? throw new InvalidOperationException("OfficeDb connection string is missing.");
            var sourceBuilder = new SqliteConnectionStringBuilder(connectionString);
            var sourcePath = Path.IsPathRooted(sourceBuilder.DataSource) ? sourceBuilder.DataSource : Path.Combine(environment.ContentRootPath, sourceBuilder.DataSource);
            if (!File.Exists(sourcePath)) throw new FileNotFoundException("SQLite database file was not found.", sourcePath);

            var directory = GetBackupDirectory(); Directory.CreateDirectory(directory);
            var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            var fileName = $"ashkan-office-full-{stamp}-{Guid.NewGuid():N}.zip";
            archivePath = Path.Combine(directory, fileName);
            temporaryDatabase = Path.Combine(directory, $".working-{Guid.NewGuid():N}.db");

            await using (var source = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = sourcePath, Mode = SqliteOpenMode.ReadWrite }.ToString()))
            await using (var destination = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporaryDatabase }.ToString()))
            {
                await source.OpenAsync(cancellationToken); await destination.OpenAsync(cancellationToken);
                source.BackupDatabase(destination);
            }
            await using (var verify = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temporaryDatabase, Mode = SqliteOpenMode.ReadOnly }.ToString()))
            {
                await verify.OpenAsync(cancellationToken); await using var command = verify.CreateCommand(); command.CommandText = "PRAGMA integrity_check;";
                var result = Convert.ToString(await command.ExecuteScalarAsync(cancellationToken));
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"SQLite integrity check failed: {result}");
            }

            var attachmentDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "letter-attachments");
            var attachmentCount = Directory.Exists(attachmentDirectory) ? Directory.EnumerateFiles(attachmentDirectory, "*", SearchOption.AllDirectories).Count() : 0;
            var manifest = new { product = "Ashkan Office", formatVersion = 1, createdAtUtc = DateTime.UtcNow, trigger, databaseFile = "database/ashkan-office.db", attachmentsDirectory = "letter-attachments", attachmentCount, databaseIntegrity = "ok" };
            await using (var output = new FileStream(archivePath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(temporaryDatabase, "database/ashkan-office.db", CompressionLevel.Optimal);
                if (Directory.Exists(attachmentDirectory))
                    foreach (var file in Directory.EnumerateFiles(attachmentDirectory, "*", SearchOption.AllDirectories))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var relative = Path.GetRelativePath(attachmentDirectory, file).Replace('\\', '/');
                        archive.CreateEntryFromFile(file, $"letter-attachments/{relative}", CompressionLevel.Optimal);
                    }
                var entry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
                await using var manifestStream = entry.Open();
                await JsonSerializer.SerializeAsync(manifestStream, manifest, cancellationToken: cancellationToken);
            }
            PruneOldBackups(directory);
            await audit.WriteAsync("BackupCreated", "FullBackup", fileName);
            var info = new FileInfo(archivePath);
            return new { info.Name, sizeBytes = info.Length, createdAtUtc = info.CreationTimeUtc, integrity = "ok", attachmentCount, trigger };
        }
        catch
        {
            if (archivePath is not null && File.Exists(archivePath)) File.Delete(archivePath);
            throw;
        }
        finally
        {
            if (temporaryDatabase is not null && File.Exists(temporaryDatabase)) File.Delete(temporaryDatabase);
            Gate.Release();
        }
    }

    public string GetBackupDirectory()
    {
        var configured = configuration["Storage:BackupDirectory"];
        var path = string.IsNullOrWhiteSpace(configured) ? Path.Combine("App_Data", "Backups") : configured;
        return Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(environment.ContentRootPath, path));
    }

    private static void PruneOldBackups(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory, "ashkan-office-full-*.zip").Select(x => new FileInfo(x)).OrderByDescending(x => x.CreationTimeUtc).Skip(RetentionCount)) file.Delete();
    }
}
