using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class AppointmentsView : UserControl
{
    public class AppointmentGroup
    {
        public string Title { get; set; }
        public Brush Accent { get; set; }
        public Brush SoftAccent { get; set; }
        public List<PatientRow> Items { get; set; }
    }

    List<PatientRow> _rows = new();

    public AppointmentsView()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
    }

    static Brush Hex(string hex) => (Brush)new BrushConverter().ConvertFrom(hex);

    void Load()
    {
        using (var db = new AppDbContext())
        {
            _rows = db.Patients.Where(p => p.NextVisit != null).OrderBy(p => p.NextVisit)
                .Select(p => new PatientRow { Id = p.Id, FullName = p.FullName, Phone = p.Phone, NextVisit = p.NextVisit })
                .ToList();
        }

        var today = DateTime.Today;
        var groups = new List<AppointmentGroup>
        {
            new() { Title = "متأخرة (لم يحضر)", Accent = Hex("#EF4444"), SoftAccent = Hex("#FDECEC"),
                    Items = _rows.Where(r => r.NextVisit.Value.Date < today).OrderByDescending(r => r.NextVisit).ToList() },
            new() { Title = "اليوم", Accent = Hex("#0E6A5F"), SoftAccent = Hex("#E8F2F0"),
                    Items = _rows.Where(r => r.NextVisit.Value.Date == today).ToList() },
            new() { Title = "خلال الأسبوع", Accent = Hex("#0E6A5F"), SoftAccent = Hex("#E8F2F0"),
                    Items = _rows.Where(r => r.NextVisit.Value.Date > today && r.NextVisit.Value.Date <= today.AddDays(7)).ToList() },
            new() { Title = "لاحقاً", Accent = Hex("#6B7280"), SoftAccent = Hex("#F3F4F6"),
                    Items = _rows.Where(r => r.NextVisit.Value.Date > today.AddDays(7)).ToList() },
        };

        GroupsList.ItemsSource = groups.Where(g => g.Items.Count > 0).ToList();
        EmptyState.Visibility = _rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    static int IdOf(object sender) => sender is FrameworkElement { Tag: int id } ? id : 0;

    void Open_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.OpenPatient(IdOf(sender));

    void Remind_Click(object sender, RoutedEventArgs e)
    {
        var r = _rows.FirstOrDefault(x => x.Id == IdOf(sender));
        if (r?.NextVisit != null) Helpers.OpenWhatsApp(r.Phone, Helpers.ReminderMessage(r.FullName, r.NextVisit.Value));
    }

    void Done_Click(object sender, RoutedEventArgs e)
    {
        using (var db = new AppDbContext())
        {
            var p = db.Patients.Find(IdOf(sender));
            if (p == null) return;
            p.NextVisit = null;
            db.SaveChanges();
        }
        Load();
        MainWindow.Instance.ShowToast("تم إغلاق الموعد");
    }
}
