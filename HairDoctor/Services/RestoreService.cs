using System.IO.Compression;
using Microsoft.Data.Sqlite;

namespace HairDoctor.Services;

/// <summary>استرجاع نسخة احتياطية بأمان: البيانات الحالية ماتتلمسش إلا لما النسخة تتفك وتتفحص</summary>
public static class RestoreService
{
    /// <returns>الفولدر اللي اتحفظت فيه البيانات القديمة</returns>
    public static string Restore(string zipPath, string dataFolder)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var staging = dataFolder + ".restore-" + stamp;
        var previous = dataFolder + ".before-restore-" + stamp;

        try
        {
            ZipFile.ExtractToDirectory(zipPath, staging);
            CheckDatabase(Path.Combine(staging, "hairdoctor.db"));

            SqliteConnection.ClearAllPools();
            Directory.Move(dataFolder, previous);
            try { Directory.Move(staging, dataFolder); }
            catch
            {
                Directory.Move(previous, dataFolder); // نرجع كل حاجة زي ما كانت
                throw;
            }
            return previous;
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch { }
        }
    }

    static void CheckDatabase(string path)
    {
        const string invalid = "الملف ده مش نسخة احتياطية سليمة من Hair Doctor.";
        if (!File.Exists(path)) throw new InvalidDataException(invalid);

        try
        {
            using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA integrity_check";
            if (command.ExecuteScalar() as string != "ok") throw new InvalidDataException(invalid);
            command.CommandText = "SELECT COUNT(*) FROM Patients";
            command.ExecuteScalar();
        }
        catch (SqliteException ex) { throw new InvalidDataException(invalid, ex); }
    }
}
