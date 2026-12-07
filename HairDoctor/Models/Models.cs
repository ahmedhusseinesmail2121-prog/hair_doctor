using System.ComponentModel.DataAnnotations.Schema;
using HairDoctor.Services;

namespace HairDoctor.Models;

/// <summary>المريض</summary>
public class Patient
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
    public int Age { get; set; }
    public string Gender { get; set; } = "ذكر";
    public string Occupation { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public string HairLossStage { get; set; } = "";
    public string MedicalHistory { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? NextVisit { get; set; }

    public List<TreatmentSession> Sessions { get; set; } = new();
    public List<Medication> Medications { get; set; } = new();
    public List<MediaFile> Media { get; set; } = new();
}

/// <summary>جلسة علاج</summary>
public class TreatmentSession
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string TreatmentType { get; set; } = "";
    public string TreatedArea { get; set; } = "";
    /// <summary>المواد الكيميائية المستخدمة مفصولة بـ "، "</summary>
    public string Chemicals { get; set; } = "";
    public double Cost { get; set; }
    public string Notes { get; set; } = "";

    [NotMapped] public string CostText => Helpers.Money(Cost);
}

/// <summary>دواء مكتوب للمريض</summary>
public class Medication
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; }
    public string Name { get; set; } = "";
    public string Dose { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string Duration { get; set; } = "";
    public string Instructions { get; set; } = "";
    public DateTime PrescribedAt { get; set; } = DateTime.Today;
    public bool IsActive { get; set; } = true;

    [NotMapped] public string StatusText => IsActive ? "مستمر" : "متوقف";
}

/// <summary>صورة أو فيديو للمريض</summary>
public class MediaFile
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; }
    /// <summary>مسار نسبي داخل فولدر Media</summary>
    public string FileName { get; set; } = "";
    public string MediaType { get; set; } = "Image"; // Image | Video
    public string Stage { get; set; } = "قبل العلاج";
    public string Caption { get; set; } = "";
    public DateTime AddedAt { get; set; } = DateTime.Now;

    [NotMapped] public string FullPath => Path.Combine(AppPaths.Media, FileName);
    [NotMapped] public bool IsVideo => MediaType == "Video";
    [NotMapped] public bool IsImage => !IsVideo;
    [NotMapped] public string Display => $"{Stage}  •  {AddedAt:yyyy/MM/dd}  •  {Caption}";
}

/// <summary>صف عرض في جداول المرضى</summary>
public class PatientRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public int Age { get; set; }
    public string Gender { get; set; } = "";
    public string Diagnosis { get; set; } = "";
    public DateTime? LastVisit { get; set; }
    public DateTime? NextVisit { get; set; }
    public int SessionsCount { get; set; }

    public string Initials => Helpers.Initials(FullName);
    public string LastVisitText => LastVisit?.ToString("yyyy/MM/dd") ?? "—";
    public string NextVisitText => NextVisit.HasValue ? Helpers.VisitText(NextVisit.Value) : "—";
    public string WhenText => Helpers.RelativeDay(NextVisit);
    public string DiagnosisText => string.IsNullOrWhiteSpace(Diagnosis) ? "بدون تشخيص" : Diagnosis;
}
