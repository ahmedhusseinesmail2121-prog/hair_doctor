using System.Windows;
using System.Windows.Controls;
using HairDoctor.Data;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class PatientEditWindow : Window
{
    readonly int? _id;
    public int SavedPatientId { get; private set; }

    static readonly string[] HairLossStages =
    {
        "نوروود 1", "نوروود 2", "نوروود 3", "نوروود 3 Vertex", "نوروود 4", "نوروود 5", "نوروود 6", "نوروود 7",
        "لودفيج I (خفيف)", "لودفيج II (متوسط)", "لودفيج III (شديد)", "لا ينطبق"
    };

    public PatientEditWindow(int? patientId = null)
    {
        InitializeComponent();
        Helpers.FillTimeCombo(NextVisitTime);
        _id = patientId;

        DiagnosisCombo.ItemsSource = SettingsService.Current.Diagnoses;
        StageCombo.ItemsSource = HairLossStages;

        if (_id.HasValue)
        {
            using var db = new AppDbContext();
            var p = db.Patients.Find(_id.Value);
            if (p != null)
            {
                TitleText.Text = "تعديل بيانات المريض";
                NameBox.Text = p.FullName;
                PhoneBox.Text = p.Phone;
                AgeBox.Text = p.Age > 0 ? p.Age.ToString() : "";
                GenderCombo.SelectedIndex = p.Gender == "أنثى" ? 1 : 0;
                OccupationBox.Text = p.Occupation;
                AddressBox.Text = p.Address;
                DiagnosisCombo.Text = p.Diagnosis;
                StageCombo.Text = p.HairLossStage;
                HistoryBox.Text = p.MedicalHistory;
                NotesBox.Text = p.Notes;
                NextVisitPicker.SelectedDate = p.NextVisit;
                Helpers.SetTimeCombo(NextVisitTime, p.NextVisit);
            }
        }

        Loaded += (_, _) => NameBox.Focus();
    }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        var phone = Helpers.ToLatinDigits(PhoneBox.Text.Trim());

        if (name.Length < 3) { Helpers.Warn("من فضلك اكتب اسم المريض بالكامل."); NameBox.Focus(); return; }
        if (phone.Count(char.IsDigit) < 8) { Helpers.Warn("من فضلك اكتب رقم تليفون صحيح."); PhoneBox.Focus(); return; }

        int age = 0;
        if (AgeBox.Text.Trim().Length > 0)
        {
            if (!Helpers.TryParseNumber(AgeBox.Text, out var a) || a < 0 || a > 120)
            { Helpers.Warn("السن غير صحيح."); AgeBox.Focus(); return; }
            age = (int)a;
        }

        using var db = new AppDbContext();

        // تنبيه لو الرقم متسجل لمريض تاني
        var duplicate = db.Patients.FirstOrDefault(p => p.Phone == phone && (!_id.HasValue || p.Id != _id.Value));
        if (duplicate != null &&
            !Helpers.Confirm($"رقم التليفون ده متسجل بالفعل للمريض \"{duplicate.FullName}\".\nهل تريد المتابعة والحفظ؟"))
            return;

        Patient patient = _id.HasValue ? db.Patients.Find(_id.Value) : new Patient { CreatedAt = DateTime.Now };
        if (patient == null) return;

        patient.FullName = name;
        patient.Phone = phone;
        patient.Age = age;
        patient.Gender = (GenderCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "ذكر";
        patient.Occupation = OccupationBox.Text.Trim();
        patient.Address = AddressBox.Text.Trim();
        patient.Diagnosis = DiagnosisCombo.Text.Trim();
        patient.HairLossStage = StageCombo.Text.Trim();
        patient.MedicalHistory = HistoryBox.Text.Trim();
        patient.Notes = NotesBox.Text.Trim();
        patient.NextVisit = Helpers.CombineVisit(NextVisitPicker.SelectedDate, NextVisitTime);

        if (!_id.HasValue) db.Patients.Add(patient);
        db.SaveChanges();

        SavedPatientId = patient.Id;
        DialogResult = true;
    }
}
