using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using HairDoctor.Services;
using HairDoctor.Views;

namespace HairDoctor;

public partial class MainWindow : Window
{
    public static MainWindow Instance { get; private set; }

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => UpdateClock();
        timer.Start();
        UpdateClock();

        ShowDashboard();
        ShowWelcome();
    }

    // ============ شاشة الترحيب ============
    void ShowWelcome()
    {
        var root = (Grid)Content;
        if (root.Children.OfType<WelcomeView>().Any()) return;
        var welcome = new WelcomeView();
        Grid.SetColumnSpan(welcome, root.ColumnDefinitions.Count);
        welcome.Finished += newPatient =>
        {
            root.Children.Remove(welcome);
            ShowDashboard();
            if (newPatient) AddNewPatient();
        };
        root.Children.Add(welcome);
    }

    void UpdateClock()
    {
        ClockText.Text = DateTime.Now.ToString("hh:mm tt", Helpers.Arabic);
        DayText.Text = DateTime.Now.ToString("dddd، d MMMM yyyy", Helpers.Arabic);
    }

    // ============ التنقل ============
    public void Navigate(UserControl view)
    {
        view.Opacity = 0;
        view.RenderTransform = new TranslateTransform(0, 14);
        MainContent.Content = view;

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
        view.RenderTransform.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = ease });
    }

    public void ShowDashboard() { NavDashboard.IsChecked = true; Navigate(new DashboardView()); }
    public void ShowPatients() { NavPatients.IsChecked = true; Navigate(new PatientsView()); }
    public void ShowAppointments() { NavAppointments.IsChecked = true; Navigate(new AppointmentsView()); }
    public void ShowSettings() { NavSettings.IsChecked = true; Navigate(new SettingsView()); }

    public void OpenPatient(int id)
    {
        NavPatients.IsChecked = true;
        Navigate(new PatientDetailsView(id));
    }

    public void AddNewPatient()
    {
        var w = new PatientEditWindow { Owner = this };
        if (w.ShowDialog() == true)
        {
            ShowToast("تم تسجيل المريض بنجاح");
            OpenPatient(w.SavedPatientId);
        }
    }

    void NavDashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();
    void NavPatients_Click(object sender, RoutedEventArgs e) => ShowPatients();
    void NavAppointments_Click(object sender, RoutedEventArgs e) => ShowAppointments();
    void NavSettings_Click(object sender, RoutedEventArgs e) => ShowSettings();
    void Logo_Click(object sender, RoutedEventArgs e) => ShowWelcome();
    void NewPatient_Click(object sender, RoutedEventArgs e) => AddNewPatient();

    // ============ إشعار ============
    public void ShowToast(string message)
    {
        ToastText.Text = message;
        var anim = new DoubleAnimationUsingKeyFrames();
        anim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        anim.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(250))));
        anim.KeyFrames.Add(new EasingDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2200))));
        anim.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2600))));
        Toast.BeginAnimation(OpacityProperty, anim);
    }
}
