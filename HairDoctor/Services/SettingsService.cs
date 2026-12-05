using System.Text.Encodings.Web;
using System.Text.Json;

namespace HairDoctor.Services;

public class ClinicSettings
{
    public string ClinicName { get; set; } = "Hair Doctor";
    public string DoctorName { get; set; } = "د. اسم الطبيب";
    public string DoctorTitle { get; set; } = "أخصائي الأمراض الجلدية وعلاج الشعر";
    public string Qualifications { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public string PrescriptionFooter { get; set; } = "مع تمنياتنا لكم بدوام الصحة والعافية";

    public List<string> TreatmentTypes { get; set; } = new()
    {
        "بلازما (PRP)", "ميزوثيرابي", "إكسوزوم", "ليزر منخفض الطاقة (LLLT)",
        "ميكرونيدلينج / ديرمارولر", "حقن فيتامينات وفروة الرأس", "حقن كورتيزون موضعي (ثعلبة)",
        "تقشير وتنظيف فروة الرأس", "زراعة شعر FUE", "زراعة شعر DHI", "جلسة متابعة"
    };

    public List<string> Chemicals { get; set; } = new()
    {
        "مينوكسيديل 5%", "فيناسترايد موضعي", "بيوتين", "ببتيدات النحاس", "كافيين",
        "هيالورونيك أسيد", "دكستبانثينول", "زنك", "عوامل نمو (Growth Factors)",
        "تريامسينولون (كيناكورت)", "ليدوكايين (مخدر موضعي)", "أحماض أمينية", "فيتامينات مركبة"
    };

    public List<string> Medications { get; set; } = new()
    {
        "مينوكسيديل 5% محلول موضعي", "فيناسترايد 1 مجم", "بيوتين 10000 ميكروجرام",
        "حديد + فيتامين سي", "فيتامين د 50000 وحدة", "زنك 50 مجم", "أوميجا 3",
        "شامبو كيتوكونازول 2%", "لوشن كلوبيتاسول", "مكمل غذائي للشعر"
    };

    public List<string> Diagnoses { get; set; } = new()
    {
        "ثعلبة وراثية (أندروجينية)", "ثعلبة بقعية", "تساقط كربي (Telogen Effluvium)",
        "قشرة وفطريات فروة الرأس", "ضعف وتقصف الشعر", "تساقط ما بعد الولادة",
        "تساقط بسبب نقص الفيتامينات", "نتف الشعر القهري", "التهاب فروة الرأس"
    };
}

public static class SettingsService
{
    static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static ClinicSettings Current { get; private set; } = new();

    /// <summary>رسالة للدكتور لو ملف الإعدادات كان بايظ</summary>
    public static string LoadWarning { get; private set; }

    public static void Load()
    {
        LoadWarning = null;
        if (!File.Exists(AppPaths.Settings))
        {
            Current = new ClinicSettings();
            Save();
            return;
        }

        // لو الملف مش مقروء أصلاً (مفتوح أو ممنوع) بنوقف بدل ما نكتب فوقه
        var json = File.ReadAllText(AppPaths.Settings);
        try
        {
            Current = JsonSerializer.Deserialize<ClinicSettings>(json, Options) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            // نحتفظ بنسخة من الملف البايظ قبل أي حفظ
            var copy = Path.Combine(AppPaths.Root, $"settings.damaged-{DateTime.Now:yyyyMMdd_HHmmss}.json");
            File.Copy(AppPaths.Settings, copy, true);
            Current = new ClinicSettings();
            LoadWarning = "ملف الإعدادات تالف، فالبرنامج شغال بالإعدادات الافتراضية.\nاحتفظنا بنسخة من الملف القديم هنا:\n" + copy;
        }
    }

    public static void Save()
    {
        AppPaths.Ensure();
        // نكتب في ملف مؤقت الأول عشان لو الكهربا قطعت الملف الأصلي مايبوظش
        var temp = AppPaths.Settings + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(Current, Options));
        File.Move(temp, AppPaths.Settings, true);
    }
}
