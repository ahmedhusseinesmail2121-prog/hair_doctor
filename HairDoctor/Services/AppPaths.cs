namespace HairDoctor.Services;

/// <summary>أماكن حفظ البيانات: %LocalAppData%\HairDoctor</summary>
public static class AppPaths
{
    // المتغير HAIRDOCTOR_DATA للتجربة على بيانات منفصلة عن البيانات الحقيقية
    public static string Root { get; } = Environment.GetEnvironmentVariable("HAIRDOCTOR_DATA") is { Length: > 0 } custom
        ? Path.GetFullPath(custom)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HairDoctor");

    public static string Backups => Root + ".backups";

    public static string Database => Path.Combine(Root, "hairdoctor.db");
    public static string Media => Path.Combine(Root, "Media");
    public static string Settings => Path.Combine(Root, "settings.json");

    public static void Ensure()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Media);
    }
}
