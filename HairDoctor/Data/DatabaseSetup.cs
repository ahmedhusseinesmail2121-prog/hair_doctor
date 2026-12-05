using HairDoctor.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HairDoctor.Data;

/// <summary>إنشاء قاعدة البيانات وترقيتها بين إصدارات البرنامج من غير ما بيانات الدكتور تضيع</summary>
public static class DatabaseSetup
{
    /// <summary>
    /// أي تعديل على الجداول بعد تسليم البرنامج: عدّل الـ Models وضيف أمر SQL هنا في آخر القائمة.
    /// ماتعدلش ولا تمسح أمر اتسلم للدكتور قبل كده. مثال:
    /// "ALTER TABLE Patients ADD COLUMN Email TEXT NOT NULL DEFAULT ''"
    /// </summary>
    static readonly string[] Upgrades = { };

    public static void Initialize() => Initialize(Upgrades);

    public static void Initialize(IReadOnlyList<string> upgrades)
    {
        // الإصدار 1 هو شكل قاعدة البيانات الأصلي
        int latest = 1 + upgrades.Count;

        using var db = new AppDbContext();
        if (db.Database.EnsureCreated())
        {
            SetVersion(db, latest); // قاعدة جديدة بتتعمل بآخر شكل على طول
            return;
        }

        int stored = GetVersion(db);
        int version = Math.Max(1, stored);
        if (version > latest)
            throw new InvalidOperationException("قاعدة البيانات اتعملت بإصدار أحدث من البرنامج. شغّل آخر إصدار.");

        if (version < latest) BackupDatabase(version);

        for (; version < latest; version++)
        {
            using var transaction = db.Database.BeginTransaction();
            db.Database.ExecuteSqlRaw(upgrades[version - 1]);
            SetVersion(db, version + 1);
            transaction.Commit();
        }

        if (stored == 0) SetVersion(db, latest);
    }

    static int GetVersion(AppDbContext db)
    {
        db.Database.OpenConnection();
        try
        {
            using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = "PRAGMA user_version";
            return Convert.ToInt32(command.ExecuteScalar());
        }
        finally { db.Database.CloseConnection(); }
    }

    static void SetVersion(AppDbContext db, int version)
    {
        var sql = "PRAGMA user_version = " + version;
        db.Database.ExecuteSqlRaw(sql);
    }

    /// <summary>نسخة من قاعدة البيانات قبل أي ترقية</summary>
    static void BackupDatabase(int version)
    {
        Directory.CreateDirectory(AppPaths.Backups);
        var target = Path.Combine(AppPaths.Backups, $"hairdoctor-v{version}-{DateTime.Now:yyyyMMdd_HHmmss}.db");

        using var source = new SqliteConnection($"Data Source={AppPaths.Database};Pooling=False");
        using var copy = new SqliteConnection($"Data Source={target};Pooling=False");
        source.Open();
        copy.Open();
        source.BackupDatabase(copy);
    }
}
