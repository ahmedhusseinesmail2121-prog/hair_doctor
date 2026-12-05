using System.Diagnostics;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using HairDoctor.Services;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace HairDoctor.Views;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();
        var s = SettingsService.Current;
        ClinicNameBox.Text = s.ClinicName;
        DoctorNameBox.Text = s.DoctorName;
        DoctorTitleBox.Text = s.DoctorTitle;
        QualificationsBox.Text = s.Qualifications;
        PhoneBox.Text = s.Phone;
        AddressBox.Text = s.Address;
        FooterBox.Text = s.PrescriptionFooter;
        TreatmentsBox.Text = string.Join(Environment.NewLine, s.TreatmentTypes);
        ChemicalsBox.Text = string.Join(Environment.NewLine, s.Chemicals);
        MedicationsBox.Text = string.Join(Environment.NewLine, s.Medications);
        DiagnosesBox.Text = string.Join(Environment.NewLine, s.Diagnoses);
        DataPathText.Text = AppPaths.Root;
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var s = SettingsService.Current;
        s.ClinicName = string.IsNullOrWhiteSpace(ClinicNameBox.Text) ? "Hair Doctor" : ClinicNameBox.Text.Trim();
        s.DoctorName = DoctorNameBox.Text.Trim();
        s.DoctorTitle = DoctorTitleBox.Text.Trim();
        s.Qualifications = QualificationsBox.Text.Trim();
        s.Phone = PhoneBox.Text.Trim();
        s.Address = AddressBox.Text.Trim();
        s.PrescriptionFooter = FooterBox.Text.Trim();
        s.TreatmentTypes = Helpers.Lines(TreatmentsBox.Text);
        s.Chemicals = Helpers.Lines(ChemicalsBox.Text);
        s.Medications = Helpers.Lines(MedicationsBox.Text);
        s.Diagnoses = Helpers.Lines(DiagnosesBox.Text);
        SettingsService.Save();
        MainWindow.Instance.ShowToast("تم حفظ الإعدادات");
    }

    void Backup_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog
        {
            Filter = "نسخة احتياطية (*.zip)|*.zip",
            FileName = $"HairDoctor_Backup_{DateTime.Now:yyyy-MM-dd_HH-mm}.zip",
            Title = "حفظ النسخة الاحتياطية"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            SqliteConnection.ClearAllPools();
            if (File.Exists(dlg.FileName)) File.Delete(dlg.FileName);
            ZipFile.CreateFromDirectory(AppPaths.Root, dlg.FileName, CompressionLevel.Fastest, false);
            Mouse.OverrideCursor = null;
            Helpers.Info("تم إنشاء النسخة الاحتياطية بنجاح:\n" + dlg.FileName);
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Helpers.Error("تعذر إنشاء النسخة الاحتياطية:\n" + ex.Message);
        }
    }

    void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "نسخة احتياطية (*.zip)|*.zip", Title = "اختار ملف النسخة الاحتياطية" };
        if (dlg.ShowDialog() != true) return;

        if (!Helpers.Confirm("استرجاع النسخة هيستبدل كل البيانات الحالية بالبيانات اللي في النسخة.\nالبيانات الحالية هتتحفظ في فولدر جانبي احتياطي.\n\nهل تريد المتابعة؟"))
            return;

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var previous = RestoreService.Restore(dlg.FileName, AppPaths.Root);
            Mouse.OverrideCursor = null;

            Helpers.Info("تم استرجاع النسخة بنجاح. سيتم إعادة تشغيل البرنامج.\n\nالبيانات القديمة محفوظة هنا:\n" + previous);
            var exe = Environment.ProcessPath;
            if (exe != null) Process.Start(exe);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            Mouse.OverrideCursor = null;
            Helpers.Error("تعذر استرجاع النسخة، وبياناتك الحالية زي ما هي:\n" + ex.Message);
        }
    }

    void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try { Process.Start("explorer.exe", AppPaths.Root); }
        catch (Exception ex) { Helpers.Error(ex.Message); }
    }
}
