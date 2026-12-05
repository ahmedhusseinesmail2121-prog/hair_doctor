using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using HairDoctor.Data;
using HairDoctor.Services;

namespace HairDoctor.Views;

/// <summary>شاشة الترحيب اللي بتظهر أول ما البرنامج يفتح</summary>
public partial class WelcomeView : UserControl
{
    /// <summary>بتتنادى بعد ما الشاشة تختفي. القيمة true لو الدكتور اختار "مريض جديد"</summary>
    public event Action<bool> Finished;

    bool _leaving;

    public WelcomeView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { Leave(false); e.Handled = true; } };
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        var now = DateTime.Now;
        var morning = now.Hour < 12;
        TimeText.Text = (morning ? "صباح الخير" : "مساء الخير") + "  •  " + now.ToString("dddd d MMMM", Helpers.Arabic);

        // لو الدكتور لسه ماكتبش اسمه في الإعدادات نرحب بيه من غير اسم
        var name = SettingsService.Current.DoctorName?.Trim();
        HelloText.Text = string.IsNullOrEmpty(name) || name == new ClinicSettings().DoctorName
            ? "أهلاً يا دكتور"
            : "أهلاً يا " + name;

        int today, late, total;
        using (var db = new AppDbContext())
        {
            var start = DateTime.Today;
            var end = start.AddDays(1);
            today = db.Patients.Count(p => p.NextVisit >= start && p.NextVisit < end);
            late = db.Patients.Count(p => p.NextVisit < start);
            total = db.Patients.Count();
        }

        MoodText.Text = today > 0 ? "عندك مرضى مستنيينك النهارده، ربنا يوفقك."
                      : late > 0 ? "مفيش مواعيد النهارده، وفيه متابعات متأخرة محتاجة تليفون."
                      : "مفيش مواعيد متسجلة النهارده. يوم هادي إن شاء الله.";

        // العناصر تظهر ورا بعض
        for (int i = 0; i < Intro.Children.Count; i++)
            Reveal((FrameworkElement)Intro.Children[i], 150 + i * 130);

        CountUp(TodayText, today);
        CountUp(LateText, late);
        CountUp(TotalText, total);

        StartButton.Focus();
    }

    static void Reveal(FrameworkElement el, int delay)
    {
        var begin = TimeSpan.FromMilliseconds(delay);
        var move = new TranslateTransform(0, 26);
        el.RenderTransform = move;
        el.Opacity = 0;
        el.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(550)) { BeginTime = begin });
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(26, 0, TimeSpan.FromMilliseconds(700))
        { BeginTime = begin, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    static void CountUp(TextBlock text, int target)
    {
        if (target <= 0) { text.Text = "0"; return; }
        const int steps = 30;
        int step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(35) };
        timer.Tick += (_, _) =>
        {
            step++;
            text.Text = ((int)Math.Ceiling(target * (double)step / steps)).ToString();
            if (step >= steps) timer.Stop();
        };
        timer.Start();
    }

    void Start_Click(object sender, RoutedEventArgs e) => Leave(false);
    void NewPatient_Click(object sender, RoutedEventArgs e) => Leave(true);

    void Leave(bool newPatient)
    {
        if (_leaving) return;
        _leaving = true;
        IsHitTestVisible = false;

        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var move = new TranslateTransform();
        RenderTransform = move;
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(420)) { EasingFunction = ease };
        fade.Completed += (_, _) => Finished?.Invoke(newPatient);
        move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -60, TimeSpan.FromMilliseconds(420)) { EasingFunction = ease });
        BeginAnimation(OpacityProperty, fade);
    }
}
