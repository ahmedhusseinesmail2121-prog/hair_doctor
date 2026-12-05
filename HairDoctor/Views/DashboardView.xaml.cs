using System.Windows;
using System.Windows.Controls;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class DashboardView : UserControl
{
    public class TreatmentStat
    {
        public string Name { get; set; }
        public int Count { get; set; }
        public int Max { get; set; }
    }

    public DashboardView()
    {
        InitializeComponent();
        Loaded += (_, _) => Load();
    }

    void Load()
    {
        var now = DateTime.Now;
        GreetingText.Text = "لوحة التحكم";
        DateText.Text = now.ToString("dddd، d MMMM yyyy", Helpers.Arabic);

        using var db = new AppDbContext();
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(now.Year, now.Month, 1);

        TotalPatientsText.Text = db.Patients.Count().ToString();
        NewPatientsText.Text = db.Patients.Count(p => p.CreatedAt >= monthStart).ToString();
        TodayCountText.Text = db.Patients.Count(p => p.NextVisit >= today && p.NextVisit < tomorrow).ToString();

        var monthSessions = db.Sessions.Where(s => s.Date >= monthStart)
                                       .Select(s => new { s.TreatmentType, s.Cost }).ToList();
        SessionsMonthText.Text = monthSessions.Count.ToString();
        RevenueText.Text = Helpers.Money(monthSessions.Sum(s => s.Cost));

        var recent = db.Patients.OrderByDescending(p => p.CreatedAt).Take(6)
            .Select(p => new PatientRow
            {
                Id = p.Id, FullName = p.FullName, Phone = p.Phone, Diagnosis = p.Diagnosis,
                SessionsCount = p.Sessions.Count
            }).ToList();
        RecentList.ItemsSource = recent;
        RecentEmpty.Visibility = recent.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var upcoming = db.Patients.Where(p => p.NextVisit != null && p.NextVisit >= today)
            .OrderBy(p => p.NextVisit).Take(5)
            .Select(p => new PatientRow { Id = p.Id, FullName = p.FullName, Phone = p.Phone, NextVisit = p.NextVisit })
            .ToList();
        UpcomingList.ItemsSource = upcoming;
        UpcomingEmpty.Visibility = upcoming.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // أكثر العلاجات (كل الأوقات)
        var types = db.Sessions.Select(s => s.TreatmentType).ToList()
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .GroupBy(t => t).Select(g => new TreatmentStat { Name = g.Key, Count = g.Count() })
            .OrderByDescending(t => t.Count).Take(5).ToList();
        var max = types.Count > 0 ? types.Max(t => t.Count) : 1;
        types.ForEach(t => t.Max = max);
        TreatmentsList.ItemsSource = types;
        TreatmentsEmpty.Visibility = types.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void OpenPatient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: int id }) MainWindow.Instance.OpenPatient(id);
    }

    void NewPatient_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.AddNewPatient();
    void Appointments_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.ShowAppointments();
    void AllPatients_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.ShowPatients();
}
