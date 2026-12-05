using System.Windows;
using System.Windows.Media.Animation;
using HairDoctor.Data;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    async void OnLoaded(object sender, RoutedEventArgs e)
    {
        // قص الزوايا الدائرية عشان الدوائر الزخرفية ماتطلعش برا
        Root.Clip = new System.Windows.Media.RectangleGeometry(new Rect(0, 0, Root.ActualWidth, Root.ActualHeight), 8, 8);

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        // ظهور اللوجو والنصوص
        Logo.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600)));
        var scale = new DoubleAnimation(0.96, 1, TimeSpan.FromMilliseconds(800)) { EasingFunction = ease };
        LogoScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scale);
        LogoScale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scale);
        AppName.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(700)) { BeginTime = TimeSpan.FromMilliseconds(300) });
        Tagline.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(700)) { BeginTime = TimeSpan.FromMilliseconds(550) });
        ProgressFill.BeginAnimation(WidthProperty, new DoubleAnimation(0, 320, TimeSpan.FromMilliseconds(2600)) { EasingFunction = ease });

        try
        {
            StatusText.Text = "تجهيز قاعدة البيانات...";
            var minDelay = Task.Delay(2700);
            await Task.Run(() =>
            {
                SettingsService.Load();
                DatabaseSetup.Initialize();
            });
            StatusText.Text = "تحميل بيانات المرضى...";
            await minDelay;
            StatusText.Text = "أهلاً بك";
        }
        catch (Exception ex)
        {
            Helpers.Error("تعذر تجهيز قاعدة البيانات:\n" + ex.Message);
            Application.Current.Shutdown();
            return;
        }

        var main = new MainWindow();
        Application.Current.MainWindow = main;
        main.Show();
        if (SettingsService.LoadWarning != null) Helpers.Warn(SettingsService.LoadWarning);

        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(300));
        fade.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fade);
    }
}
