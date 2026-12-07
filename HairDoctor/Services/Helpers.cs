using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace HairDoctor.Services;

public static class Helpers
{
    public static readonly CultureInfo Arabic = new("ar-EG");

    public static readonly string[] Stages = { "قبل العلاج", "أثناء العلاج", "بعد العلاج" };

    public static readonly HashSet<string> ImageExt = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".webp", ".tif", ".tiff", ".heic" };

    public static readonly HashSet<string> VideoExt = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mov", ".avi", ".wmv", ".mkv", ".m4v", ".3gp" };

    public const string MediaFilter =
        "الصور والفيديو|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp;*.tif;*.tiff;*.heic;*.mp4;*.mov;*.avi;*.wmv;*.mkv;*.m4v;*.3gp" +
        "|الصور فقط|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.webp;*.tif;*.tiff;*.heic" +
        "|الفيديو فقط|*.mp4;*.mov;*.avi;*.wmv;*.mkv;*.m4v;*.3gp";

    // ---------- نصوص ----------
    public static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "؟";
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // ZWNJ لمنع اتصال الحروف العربية
        return parts.Length == 1 ? parts[0][..1] : $"{parts[0][0]}‌{parts[1][0]}";
    }

    public static string NormalizeArabic(string s) =>
        (s ?? "").Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا')
                 .Replace('ة', 'ه').Replace('ى', 'ي').ToLowerInvariant();

    public static string ToLatinDigits(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
        {
            if (c >= '٠' && c <= '٩') sb.Append((char)('0' + (c - '٠')));
            else if (c >= '۰' && c <= '۹') sb.Append((char)('0' + (c - '۰')));
            else if (c == '٫') sb.Append('.');
            else sb.Append(c);
        }
        return sb.ToString();
    }

    public static bool TryParseNumber(string s, out double value) =>
        double.TryParse(ToLatinDigits(s?.Trim()).Replace(',', '.'), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out value);

    public static List<string> SplitList(string s) =>
        (s ?? "").Split(new[] { '،', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .Distinct().ToList();

    public static List<string> Lines(string s) =>
        (s ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                 .Distinct().ToList();

    public static string Money(double v) => $"{v:N0} ج.م";

    // ---------- وقت موعد المتابعة ----------
    // الوقت 12:00 ص بيتعامل معاه كأنه "بدون وقت" (المواعيد القديمة كلها كده)
    public static bool HasTime(DateTime d) => d.TimeOfDay != TimeSpan.Zero;

    public static string TimeText(DateTime d) => d.ToString("hh:mm tt", Arabic);

    /// <summary>التاريخ مع الساعة لو الساعة متحددة: 2026/12/07 • 05:30 م</summary>
    public static string VisitText(DateTime d) =>
        d.ToString("yyyy/MM/dd") + (HasTime(d) ? "  •  " + TimeText(d) : "");

    /// <summary>للجمل: " الساعة 05:30 م" أو نص فاضي</summary>
    public static string AtTime(DateTime d) => HasTime(d) ? " الساعة " + TimeText(d) : "";

    const int FirstSlotHour = 9, LastSlotHour = 23, SlotMinutes = 15;

    /// <summary>قائمة أوقات كل 15 دقيقة من 9 ص لـ 11 م، وأولها "بدون وقت"</summary>
    public static void FillTimeCombo(ComboBox combo)
    {
        combo.Items.Clear();
        combo.Items.Add(new ComboBoxItem { Content = "بدون وقت", Tag = TimeSpan.Zero });
        for (var t = TimeSpan.FromHours(FirstSlotHour); t <= TimeSpan.FromHours(LastSlotHour); t += TimeSpan.FromMinutes(SlotMinutes))
            combo.Items.Add(new ComboBoxItem { Content = TimeText(DateTime.Today + t), Tag = t });
        combo.SelectedIndex = 0;
    }

    public static void SetTimeCombo(ComboBox combo, DateTime? visit)
    {
        var time = visit.HasValue && HasTime(visit.Value) ? visit.Value.TimeOfDay : TimeSpan.Zero;
        var item = combo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag is TimeSpan t && t == time);
        if (item == null) // وقت خارج القائمة (مثلاً اتسجل بطريقة تانية): نضيفه عشان مايضيعش
        {
            item = new ComboBoxItem { Content = TimeText(DateTime.Today + time), Tag = time };
            combo.Items.Add(item);
        }
        combo.SelectedItem = item;
    }

    public static TimeSpan GetTimeCombo(ComboBox combo) =>
        combo.SelectedItem is ComboBoxItem { Tag: TimeSpan t } ? t : TimeSpan.Zero;

    /// <summary>تاريخ من DatePicker + وقت من قائمة الأوقات</summary>
    public static DateTime? CombineVisit(DateTime? date, ComboBox timeCombo) =>
        date?.Date + GetTimeCombo(timeCombo);

    public static string OrDash(string s) => string.IsNullOrWhiteSpace(s) ? "—" : s;

    public static string RelativeDay(DateTime? date)
    {
        if (date == null) return "—";
        var days = (date.Value.Date - DateTime.Today).Days;
        return days switch
        {
            0 => "اليوم",
            1 => "غداً",
            -1 => "أمس",
            > 1 => $"بعد {days} يوم",
            _ => $"متأخر {-days} يوم"
        };
    }

    // ---------- واتساب ----------
    public static string WhatsAppNumber(string phone)
    {
        var d = new string(ToLatinDigits(phone).Where(char.IsDigit).ToArray());
        if (d.StartsWith("00")) d = d[2..];
        else if (d.StartsWith("0")) d = "20" + d[1..];             // رقم مصري محلي 01xxxxxxxxx
        else if (d.Length == 10 && d.StartsWith("1")) d = "20" + d;
        return d;
    }

    public static void OpenWhatsApp(string phone, string message)
    {
        var number = WhatsAppNumber(phone);
        if (number.Length < 8)
        {
            Warn("رقم التليفون غير صحيح لإرسال رسالة واتساب.");
            return;
        }
        OpenUrl($"https://wa.me/{number}?text={Uri.EscapeDataString(message)}");
    }

    public static string ReminderMessage(string name, DateTime date)
    {
        var s = SettingsService.Current;
        return $"مرحباً {name}\n" +
               $"نذكّرك بموعد المتابعة في {s.ClinicName} يوم {date.ToString("dddd d/M/yyyy", Arabic)}{AtTime(date)}.\n" +
               $"{s.PrescriptionFooter}";
    }

    public static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { Error("تعذر الفتح: " + ex.Message); }
    }

    // ---------- صور ----------
    public static BitmapImage LoadImage(string path, int decodeWidth = 0)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            if (!ImageExt.Contains(Path.GetExtension(path))) return null;
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;          // لا يقفل الملف
            bi.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (decodeWidth > 0) bi.DecodePixelWidth = decodeWidth;
            bi.UriSource = new Uri(path);
            bi.EndInit();
            bi.Freeze();
            return bi;
        }
        catch { return null; }
    }

    // ---------- رسائل ----------
    const MessageBoxOptions Rtl = MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign;

    public static bool Confirm(string msg) =>
        MessageBox.Show(msg, "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No, Rtl)
        == MessageBoxResult.Yes;

    public static void Info(string msg) =>
        MessageBox.Show(msg, "Hair Doctor", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, Rtl);

    public static void Warn(string msg) =>
        MessageBox.Show(msg, "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK, Rtl);

    public static void Error(string msg) =>
        MessageBox.Show(msg, "خطأ", MessageBoxButton.OK, MessageBoxImage.Error, MessageBoxResult.OK, Rtl);
}
