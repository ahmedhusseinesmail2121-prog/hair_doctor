using System.Windows;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class MedicationEditWindow : Window
{
    readonly int _patientId;
    readonly int? _medId;

    static readonly string[] Doses =
        { "قرص واحد", "قرصين", "كبسولة واحدة", "1 مل", "6 بخات", "كمية مناسبة", "غسول", "أمبول" };

    static readonly string[] Frequencies =
        { "مرة يومياً", "مرتين يومياً", "3 مرات يومياً", "يوم بعد يوم", "مرتين أسبوعياً", "3 مرات أسبوعياً", "مرة أسبوعياً", "مرة شهرياً" };

    static readonly string[] Durations =
        { "أسبوع", "أسبوعين", "شهر", "شهرين", "3 شهور", "6 شهور", "مستمر حتى المتابعة" };

    public MedicationEditWindow(int patientId, int? medId = null)
    {
        InitializeComponent();
        _patientId = patientId;
        _medId = medId;

        NameCombo.ItemsSource = SettingsService.Current.Medications;
        DoseCombo.ItemsSource = Doses;
        FrequencyCombo.ItemsSource = Frequencies;
        DurationCombo.ItemsSource = Durations;
        DatePick.SelectedDate = DateTime.Today;

        if (medId.HasValue)
        {
            using var db = new AppDbContext();
            var m = db.Medications.Find(medId.Value);
            if (m != null)
            {
                TitleText.Text = "تعديل الدواء";
                NameCombo.Text = m.Name;
                DoseCombo.Text = m.Dose;
                FrequencyCombo.Text = m.Frequency;
                DurationCombo.Text = m.Duration;
                InstructionsBox.Text = m.Instructions;
                DatePick.SelectedDate = m.PrescribedAt;
                ActiveCheck.IsChecked = m.IsActive;
            }
        }

        Loaded += (_, _) => NameCombo.Focus();
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameCombo.Text.Trim();
        if (name.Length == 0) { Helpers.Warn("من فضلك اكتب اسم الدواء."); return; }

        using var db = new AppDbContext();
        var m = _medId.HasValue ? db.Medications.Find(_medId.Value) : new Medication { PatientId = _patientId };
        if (m == null) return;

        m.Name = name;
        m.Dose = DoseCombo.Text.Trim();
        m.Frequency = FrequencyCombo.Text.Trim();
        m.Duration = DurationCombo.Text.Trim();
        m.Instructions = InstructionsBox.Text.Trim();
        m.PrescribedAt = DatePick.SelectedDate ?? DateTime.Today;
        m.IsActive = ActiveCheck.IsChecked == true;
        if (!_medId.HasValue) db.Medications.Add(m);
        db.SaveChanges();

        if (!SettingsService.Current.Medications.Contains(name))
        {
            SettingsService.Current.Medications.Add(name);
            SettingsService.Save();
        }

        DialogResult = true;
    }
}
