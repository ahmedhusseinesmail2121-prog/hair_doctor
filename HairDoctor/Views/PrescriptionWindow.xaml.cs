using System.Windows;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class PrescriptionWindow : Window
{
    public class SelectableMed
    {
        public Medication Med { get; set; }
        public bool Selected { get; set; }
        public string Details => string.Join(" • ", new[] { Med.Dose, Med.Frequency, Med.Duration }
                                        .Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    readonly int _patientId;
    Patient _p;
    List<SelectableMed> _meds = new();
    bool _ready;

    public PrescriptionWindow(int patientId)
    {
        InitializeComponent();
        _patientId = patientId;
        LoadData();
        _ready = true;
        Refresh(null, null);
    }

    void LoadData()
    {
        // نحافظ على اختيارات المستخدم، والدواء الجديد يتحدد تلقائياً
        var oldIds = _meds.Select(m => m.Med.Id).ToHashSet();
        var selectedIds = _meds.Where(m => m.Selected).Select(m => m.Med.Id).ToHashSet();
        _p = PatientService.LoadFull(_patientId);
        PatientText.Text = $"{_p.FullName}  •  {DateTime.Today:yyyy/MM/dd}";

        _meds = _p.Medications.OrderByDescending(m => m.IsActive).ThenByDescending(m => m.PrescribedAt)
            .Select(m => new SelectableMed
            {
                Med = m,
                Selected = oldIds.Count == 0 ? m.IsActive
                                             : selectedIds.Contains(m.Id) || (!oldIds.Contains(m.Id) && m.IsActive)
            }).ToList();
        MedsList.ItemsSource = _meds;
        MedsEmpty.Visibility = _meds.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void Refresh(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        Preview.Document = Build();
    }

    System.Windows.Documents.FlowDocument Build() =>
        PrintService.BuildPrescription(_p, _meds.Where(m => m.Selected).Select(m => m.Med),
                                       NotesBox.Text.Trim(), NextVisitCheck.IsChecked == true);

    void AddMed_Click(object sender, RoutedEventArgs e)
    {
        var w = new MedicationEditWindow(_patientId) { Owner = this };
        if (w.ShowDialog() == true)
        {
            LoadData();
            Refresh(null, null);
        }
    }

    void Print_Click(object sender, RoutedEventArgs e)
    {
        if (!_meds.Any(m => m.Selected) && string.IsNullOrWhiteSpace(NotesBox.Text)
            && !Helpers.Confirm("لم يتم اختيار أي دواء. هل تريد الطباعة على أي حال؟"))
            return;

        // مستند جديد للطباعة (منفصل عن المعاينة)
        PrintService.Print(Build(), $"روشتة - {_p.FullName}");
    }
}
