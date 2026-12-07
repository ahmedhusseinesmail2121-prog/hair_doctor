using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;
using Microsoft.Win32;

namespace HairDoctor.Views;

public partial class PatientDetailsView : UserControl
{
    readonly int _id;
    Patient _p;
    List<MediaFile> _media = new();
    List<MediaFile> _shownMedia = new();

    public PatientDetailsView(int patientId)
    {
        _id = patientId;
        InitializeComponent();
        StageCombo.ItemsSource = Helpers.Stages;
        StageCombo.SelectedIndex = 0;
        Loaded += (_, _) => Reload();
    }

    static int IdOf(object sender) => sender is FrameworkElement { Tag: int id } ? id : 0;
    Window OwnerWin => Window.GetWindow(this);

    // ================= تحميل البيانات =================
    void Reload()
    {
        _p = PatientService.LoadFull(_id);
        if (_p == null)
        {
            Helpers.Warn("المريض غير موجود.");
            MainWindow.Instance.ShowPatients();
            return;
        }

        // الرأس
        InitialsText.Text = Helpers.Initials(_p.FullName);
        NameText.Text = _p.FullName;
        FileNoText.Text = $"ملف رقم {_p.Id:0000}";
        PhoneText.Text = _p.Phone;
        AgeGenderText.Text = (_p.Age > 0 ? $"{_p.Age} سنة  •  " : "") + _p.Gender;
        AddressText.Text = Helpers.OrDash(_p.Address);
        CreatedText.Text = $"مسجل منذ {_p.CreatedAt:yyyy/MM/dd}";

        // نظرة عامة
        DiagnosisText.Text = Helpers.OrDash(_p.Diagnosis);
        StageText.Text = Helpers.OrDash(_p.HairLossStage);
        HistoryText.Text = string.IsNullOrWhiteSpace(_p.MedicalHistory) ? "لا يوجد" : _p.MedicalHistory;
        NotesText.Text = string.IsNullOrWhiteSpace(_p.Notes) ? "لا توجد ملاحظات" : _p.Notes;
        SessionsCountText.Text = _p.Sessions.Count.ToString();
        TotalPaidText.Text = Helpers.Money(_p.Sessions.Sum(s => s.Cost));
        ActiveMedsText.Text = _p.Medications.Count(m => m.IsActive).ToString();
        MediaCountText.Text = _p.Media.Count.ToString();
        var last = _p.Sessions.OrderByDescending(s => s.Date).FirstOrDefault();
        LastVisitText.Text = last == null ? "لم يتم تسجيل جلسات بعد" : $"آخر جلسة: {last.Date:yyyy/MM/dd} ({last.TreatmentType})";
        NextVisitPicker.SelectedDate = _p.NextVisit;
        if (NextVisitTime.Items.Count == 0) Helpers.FillTimeCombo(NextVisitTime);
        Helpers.SetTimeCombo(NextVisitTime, _p.NextVisit);
        NextVisitWhen.Text = _p.NextVisit.HasValue ? Helpers.RelativeDay(_p.NextVisit) + Helpers.AtTime(_p.NextVisit.Value) : "";

        // الجلسات
        var sessions = _p.Sessions.OrderByDescending(s => s.Date).ThenByDescending(s => s.Id).ToList();
        SessionsGrid.ItemsSource = sessions;
        SessionsEmpty.Visibility = sessions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // الأدوية
        var meds = _p.Medications.OrderByDescending(m => m.IsActive).ThenByDescending(m => m.PrescribedAt).ToList();
        MedsGrid.ItemsSource = meds;
        MedsEmpty.Visibility = meds.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        // الوسائط
        _media = _p.Media.OrderByDescending(m => m.AddedAt).ToList();
        ApplyMediaFilter();
        FillCompare();
    }

    // ================= الرأس =================
    void Back_Click(object sender, RoutedEventArgs e) => MainWindow.Instance.ShowPatients();

    void Edit_Click(object sender, RoutedEventArgs e)
    {
        var w = new PatientEditWindow(_id) { Owner = OwnerWin };
        if (w.ShowDialog() == true) { Reload(); MainWindow.Instance.ShowToast("تم حفظ التعديلات"); }
    }

    void WhatsApp_Click(object sender, RoutedEventArgs e) => Helpers.OpenWhatsApp(_p.Phone, $"مرحباً {_p.FullName}\n");

    void Prescription_Click(object sender, RoutedEventArgs e)
    {
        new PrescriptionWindow(_id) { Owner = OwnerWin }.ShowDialog();
        Reload();
    }

    void PrintReport_Click(object sender, RoutedEventArgs e) =>
        PrintService.Print(PrintService.BuildPatientReport(_p), $"ملف المريض - {_p.FullName}");

    // ================= موعد المتابعة =================
    void QuickDate_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string days })
            NextVisitPicker.SelectedDate = DateTime.Today.AddDays(int.Parse(days));
    }

    void SaveNextVisit_Click(object sender, RoutedEventArgs e)
    {
        using (var db = new AppDbContext())
        {
            var p = db.Patients.Find(_id);
            if (p == null) return;
            p.NextVisit = Helpers.CombineVisit(NextVisitPicker.SelectedDate, NextVisitTime);
            db.SaveChanges();
        }
        Reload();
        MainWindow.Instance.ShowToast("تم حفظ موعد المتابعة");
    }

    void Remind_Click(object sender, RoutedEventArgs e)
    {
        var date = Helpers.CombineVisit(NextVisitPicker.SelectedDate, NextVisitTime);
        if (date == null) { Helpers.Warn("حدد موعد المتابعة الأول."); return; }
        Helpers.OpenWhatsApp(_p.Phone, Helpers.ReminderMessage(_p.FullName, date.Value));
    }

    // ================= الجلسات =================
    void AddSession_Click(object sender, RoutedEventArgs e)
    {
        var w = new SessionEditWindow(_id) { Owner = OwnerWin };
        if (w.ShowDialog() == true) { Reload(); MainWindow.Instance.ShowToast("تم حفظ الجلسة"); }
    }

    void EditSession(int sessionId)
    {
        var w = new SessionEditWindow(_id, sessionId) { Owner = OwnerWin };
        if (w.ShowDialog() == true) { Reload(); MainWindow.Instance.ShowToast("تم تعديل الجلسة"); }
    }

    void EditSession_Click(object sender, RoutedEventArgs e) => EditSession(IdOf(sender));

    void SessionsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (SessionsGrid.SelectedItem is TreatmentSession s) EditSession(s.Id);
    }

    void DeleteSession_Click(object sender, RoutedEventArgs e)
    {
        if (!Helpers.Confirm("هل تريد حذف هذه الجلسة؟")) return;
        using (var db = new AppDbContext())
        {
            var s = db.Sessions.Find(IdOf(sender));
            if (s != null) { db.Sessions.Remove(s); db.SaveChanges(); }
        }
        Reload();
    }

    // ================= الأدوية =================
    void AddMed_Click(object sender, RoutedEventArgs e)
    {
        var w = new MedicationEditWindow(_id) { Owner = OwnerWin };
        if (w.ShowDialog() == true) { Reload(); MainWindow.Instance.ShowToast("تم إضافة الدواء"); }
    }

    void EditMed(int medId)
    {
        var w = new MedicationEditWindow(_id, medId) { Owner = OwnerWin };
        if (w.ShowDialog() == true) Reload();
    }

    void EditMed_Click(object sender, RoutedEventArgs e) => EditMed(IdOf(sender));

    void MedsGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (MedsGrid.SelectedItem is Medication m) EditMed(m.Id);
    }

    void ToggleMed_Click(object sender, RoutedEventArgs e)
    {
        using (var db = new AppDbContext())
        {
            var m = db.Medications.Find(IdOf(sender));
            if (m == null) return;
            m.IsActive = !m.IsActive;
            db.SaveChanges();
        }
        Reload();
    }

    void DeleteMed_Click(object sender, RoutedEventArgs e)
    {
        if (!Helpers.Confirm("هل تريد حذف هذا الدواء؟")) return;
        using (var db = new AppDbContext())
        {
            var m = db.Medications.Find(IdOf(sender));
            if (m != null) { db.Medications.Remove(m); db.SaveChanges(); }
        }
        Reload();
    }

    // ================= الصور والفيديو =================
    void ApplyMediaFilter()
    {
        IEnumerable<MediaFile> list = _media;
        if (MediaBefore.IsChecked == true) list = list.Where(m => m.Stage == Helpers.Stages[0]);
        else if (MediaDuring.IsChecked == true) list = list.Where(m => m.Stage == Helpers.Stages[1]);
        else if (MediaAfter.IsChecked == true) list = list.Where(m => m.Stage == Helpers.Stages[2]);
        else if (MediaVideos.IsChecked == true) list = list.Where(m => m.IsVideo);

        _shownMedia = list.ToList();
        MediaList.ItemsSource = _shownMedia;
        MediaEmpty.Visibility = _shownMedia.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void MediaFilter_Click(object sender, RoutedEventArgs e) => ApplyMediaFilter();

    void AddMedia_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Multiselect = true, Filter = Helpers.MediaFilter, Title = "اختار صور أو فيديوهات المريض" };
        if (dlg.ShowDialog() == true) Import(dlg.FileNames);
    }

    void Import(IEnumerable<string> files)
    {
        var stage = StageCombo.SelectedItem as string ?? Helpers.Stages[0];
        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var added = PatientService.ImportMedia(_id, files, stage);
            Reload();
            MainWindow.Instance.ShowToast(added > 0 ? $"تم إضافة {added} ملف ({stage})" : "لم يتم إضافة ملفات مدعومة");
        }
        catch (Exception ex)
        {
            Helpers.Error("تعذر إضافة الملفات:\n" + ex.Message);
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    void Media_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    void Media_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files) Import(files);
    }

    void MediaTile_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { Tag: MediaFile m })
        {
            var index = _shownMedia.IndexOf(m);
            new MediaViewerWindow(_shownMedia, Math.Max(0, index)) { Owner = OwnerWin }.ShowDialog();
        }
    }

    void DeleteMedia_Click(object sender, RoutedEventArgs e)
    {
        if (!Helpers.Confirm("هل تريد حذف هذا الملف نهائياً؟")) return;
        PatientService.DeleteMedia(IdOf(sender));
        Reload();
    }

    // ================= المقارنة =================
    void FillCompare()
    {
        var images = _media.Where(m => m.IsImage).OrderBy(m => m.AddedAt).ToList();
        var befores = images.Where(m => m.Stage != Helpers.Stages[2]).ToList();
        var afters = images.Where(m => m.Stage != Helpers.Stages[0]).ToList();
        if (befores.Count == 0) befores = images;
        if (afters.Count == 0) afters = images;

        BeforeCombo.ItemsSource = befores;
        AfterCombo.ItemsSource = afters;
        BeforeCombo.SelectedItem = befores.FirstOrDefault(m => m.Stage == Helpers.Stages[0]) ?? befores.FirstOrDefault();
        AfterCombo.SelectedItem = afters.LastOrDefault(m => m.Stage == Helpers.Stages[2]) ?? afters.LastOrDefault();
        CompareEmpty.Visibility = images.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void CompareCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        BeforeImage.Source = (BeforeCombo.SelectedItem as MediaFile) is { } b ? Helpers.LoadImage(b.FullPath, 1600) : null;
        AfterImage.Source = (AfterCombo.SelectedItem as MediaFile) is { } a ? Helpers.LoadImage(a.FullPath, 1600) : null;
        UpdateCompareClip();
    }

    void CompareSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => UpdateCompareClip();
    void CompareHost_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateCompareClip();

    void CompareHost_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || CompareHost.ActualWidth <= 0) return;
        CompareSlider.Value = Math.Clamp(e.GetPosition(CompareHost).X / CompareHost.ActualWidth, 0, 1);
    }

    void UpdateCompareClip()
    {
        if (CompareHost == null || BeforeImage == null || Divider == null || CompareSlider == null) return;
        var w = CompareHost.ActualWidth;
        var h = CompareHost.ActualHeight;
        var x = w * CompareSlider.Value;
        BeforeImage.Clip = new RectangleGeometry(new Rect(0, 0, Math.Max(0, x), Math.Max(0, h)));
        Divider.Margin = new Thickness(Math.Max(0, x - 1.5), 0, 0, 0);
    }
}
