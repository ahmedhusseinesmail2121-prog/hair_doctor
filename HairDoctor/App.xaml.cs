using System.Windows;
using HairDoctor.Services;
using HairDoctor.Views;

namespace HairDoctor;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, ex) =>
        {
            Helpers.Error("حدث خطأ غير متوقع:\n" + ex.Exception.Message);
            ex.Handled = true;
        };

        AppPaths.Ensure();
        new SplashWindow().Show();
    }
}
