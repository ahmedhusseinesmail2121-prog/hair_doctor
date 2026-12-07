using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class SessionEditWindow : Window
{
    readonly int _patientId;
    readonly int? _sessionId;

    public SessionEditWindow(int patientId, int? sessionId = null)
    {
        InitializeComponent();
        Helpers.FillTimeCombo(NextVisitTime);
        _patientId = patientId;
        _sessionId = sessionId;

        TypeCombo.ItemsSource = SettingsService.Current.TreatmentTypes;
        DatePick.SelectedDate = DateTime.Today;

        using var db = new AppDbContext();
        var patient = db.Patients.Find(patientId);
        PatientText.Text = patient != null ? "المريض: " + patient.FullName : "";

        var selected = new List<string>();
        if (sessionId.HasValue)
        {
            var s = db.Sessions.Find(sessionId.Value);
            if (s != null)
            {
                TitleText.Text = "تعديل جلسة العلاج";
                DatePick.SelectedDate = s.Date;
                TypeCombo.Text = s.TreatmentType;
                AreaBox.Text = s.TreatedArea;
                CostBox.Text = s.Cost > 0 ? s.Cost.ToString("0.##", CultureInfo.InvariantCulture) : "";
                NotesBox.Text = s.Notes;
                selected = Helpers.SplitList(s.Chemicals);
            }
        }
        else
        {
            SetNextVisitCheck.IsChecked = true;
            // لو بيسجل جلسة قديمة مانغيرش موعد المتابعة من غير ما يختار
            DatePick.SelectedDateChanged += (_, _) => SetNextVisitCheck.IsChecked = DatePick.SelectedDate >= DateTime.Today;
        }

        foreach (var c in SettingsService.Current.Chemicals.Union(selected))
            AddChip(c, selected.Contains(c));
        UpdateCount();
    }

    void AddChip(string text, bool isChecked)
    {
        var chip = new ToggleButton { Content = text, IsChecked = isChecked, Style = (Style)FindResource("Chip") };
        chip.Click += (_, _) => UpdateCount();
        ChemicalsPanel.Children.Add(chip);
    }

    IEnumerable<ToggleButton> Chips => ChemicalsPanel.Children.OfType<ToggleButton>();

    void UpdateCount()
    {
        var n = Chips.Count(c => c.IsChecked == true);
        SelectedCountText.Text = n == 0 ? "لم يتم اختيار مواد" : $"تم اختيار {n} مادة";
    }

    void AddChemical()
    {
        var text = NewChemicalBox.Text.Trim();
        if (text.Length == 0) return;
        var existing = Chips.FirstOrDefault(c => string.Equals(c.Content?.ToString(), text, StringComparison.OrdinalIgnoreCase));
        if (existing != null) existing.IsChecked = true;
        else AddChip(text, true);
        NewChemicalBox.Clear();
        UpdateCount();
    }

    void AddChemical_Click(object sender, RoutedEventArgs e) => AddChemical();

    void NewChemicalBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) { AddChemical(); e.Handled = true; }
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var type = TypeCombo.Text.Trim();
        if (type.Length == 0) { Helpers.Warn("من فضلك اختار نوع العلاج."); TypeCombo.Focus(); return; }
        if (DatePick.SelectedDate == null) { Helpers.Warn("من فضلك حدد تاريخ الجلسة."); return; }

        double cost = 0;
        if (CostBox.Text.Trim().Length > 0 && (!Helpers.TryParseNumber(CostBox.Text, out cost) || cost < 0))
        { Helpers.Warn("التكلفة غير صحيحة."); CostBox.Focus(); return; }

        var chemicals = string.Join("، ", Chips.Where(c => c.IsChecked == true).Select(c => c.Content.ToString()));

        using var db = new AppDbContext();
        var session = _sessionId.HasValue ? db.Sessions.Find(_sessionId.Value) : new TreatmentSession { PatientId = _patientId };
        if (session == null) return;

        session.Date = DatePick.SelectedDate.Value;
        session.TreatmentType = type;
        session.TreatedArea = AreaBox.Text.Trim();
        session.Cost = cost;
        session.Chemicals = chemicals;
        session.Notes = NotesBox.Text.Trim();
        if (!_sessionId.HasValue) db.Sessions.Add(session);

        if (SetNextVisitCheck.IsChecked == true && NextVisitCombo.SelectedItem is ComboBoxItem { Tag: string days })
        {
            var next = session.Date.Date.AddDays(int.Parse(days)) + Helpers.GetTimeCombo(NextVisitTime);
            var p = db.Patients.Find(_patientId);
            if (p != null && (next >= DateTime.Today ||
                Helpers.Confirm($"موعد المتابعة المحسوب ({next:yyyy/MM/dd}) فات.\nهل تريد تسجيله رغم كده؟\n\nلو اخترت \"لا\" هتتحفظ الجلسة والموعد الحالي يفضل زي ما هو.")))
                p.NextVisit = next;
        }

        // حفظ نوع العلاج الجديد في القائمة الجاهزة
        if (!SettingsService.Current.TreatmentTypes.Contains(type))
        {
            SettingsService.Current.TreatmentTypes.Add(type);
            SettingsService.Save();
        }

        db.SaveChanges();
        DialogResult = true;
    }
}
