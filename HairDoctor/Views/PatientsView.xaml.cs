using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class PatientsView : UserControl
{
    List<PatientRow> _all = new();

    public PatientsView()
    {
        InitializeComponent();
        Loaded += (_, _) => { Load(); SearchBox.Focus(); };
    }

    void Load()
    {
        using var db = new AppDbContext();
        _all = db.Patients.OrderByDescending(p => p.CreatedAt)
            .Select(p => new PatientRow
            {
                Id = p.Id,
                FullName = p.FullName,
                Phone = p.Phone,
                Age = p.Age,
                Gender = p.Gender,
                Diagnosis = p.Diagnosis,
                NextVisit = p.NextVisit,
                SessionsCount = p.Sessions.Count,
                LastVisit = p.Sessions.Max(s => (DateTime?)s.Date)
            }).ToList();
        ApplyFilter();
    }

    void ApplyFilter()
    {
        var q = Helpers.NormalizeArabic(Helpers.ToLatinDigits(SearchBox.Text.Trim()));
        IEnumerable<PatientRow> list = _all;

        if (q.Length > 0)
            list = list.Where(r => Helpers.NormalizeArabic(r.FullName).Contains(q)
                                || Helpers.ToLatinDigits(r.Phone).Contains(q)
                                || Helpers.NormalizeArabic(r.Diagnosis).Contains(q));

        if (FilterMale.IsChecked == true) list = list.Where(r => r.Gender == "ذكر");
        else if (FilterFemale.IsChecked == true) list = list.Where(r => r.Gender == "أنثى");
        else if (FilterFollow.IsChecked == true) list = list.Where(r => r.NextVisit != null && r.NextVisit >= DateTime.Today);

        var result = list.ToList();
        PatientsGrid.ItemsSource = result;
        CountText.Text = $"{_all.Count} مريض مسجل" + (result.Count != _all.Count ? $"  •  المعروض {result.Count}" : "");
        EmptyState.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
    void Filter_Click(object sender, RoutedEventArgs e) => ApplyFilter();

    static int IdOf(object sender) => sender is FrameworkElement { Tag: int id } ? id : 0;

    void Add_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.AddNewPatient();
    void Open_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.OpenPatient(IdOf(sender));

    void PatientsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (PatientsGrid.SelectedItem is PatientRow row) MainWindow.Instance.OpenPatient(row.Id);
    }

    void WhatsApp_Click(object sender, RoutedEventArgs e)
    {
        var row = _all.FirstOrDefault(r => r.Id == IdOf(sender));
        if (row == null) return;
        var msg = row.NextVisit.HasValue ? Helpers.ReminderMessage(row.FullName, row.NextVisit.Value)
                                         : $"مرحباً {row.FullName}\n";
        Helpers.OpenWhatsApp(row.Phone, msg);
    }

    void Edit_Click(object sender, RoutedEventArgs e)
    {
        var w = new PatientEditWindow(IdOf(sender)) { Owner = Window.GetWindow(this) };
        if (w.ShowDialog() == true)
        {
            Load();
            MainWindow.Instance.ShowToast("تم حفظ التعديلات");
        }
    }

    void Delete_Click(object sender, RoutedEventArgs e)
    {
        var id = IdOf(sender);
        var row = _all.FirstOrDefault(r => r.Id == id);
        if (row == null) return;
        if (!Helpers.Confirm($"هل أنت متأكد من حذف المريض \"{row.FullName}\"؟\nسيتم حذف كل الجلسات والأدوية والصور والفيديوهات الخاصة به نهائياً."))
            return;

        PatientService.Delete(id);
        Load();
        MainWindow.Instance.ShowToast("تم حذف المريض");
    }
}
