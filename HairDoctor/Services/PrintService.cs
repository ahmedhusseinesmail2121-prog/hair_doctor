using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using HairDoctor.Models;

namespace HairDoctor.Services;

/// <summary>بناء وطباعة الروشتة وملف المريض</summary>
public static class PrintService
{
    static readonly Brush Primary = B("#0E6A5F");
    static readonly Brush Accent = B("#0E6A5F");
    static readonly Brush Muted = B("#6B7280");
    static readonly Brush Soft = B("#F2F6F5");
    static readonly Brush Line = B("#DDE2E0");
    static readonly FontFamily Font = new(new Uri("pack://application:,,,/"), "./Fonts/#Cairo, Segoe UI");

    static Brush B(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFrom(hex);
        b.Freeze();
        return b;
    }

    static Brush Gradient() => Primary;

    // ================= أدوات مساعدة =================
    static FlowDocument NewDoc() => new()
    {
        FlowDirection = FlowDirection.RightToLeft,
        FontFamily = Font,
        FontSize = 13.5,
        PagePadding = new Thickness(48, 40, 48, 40),
        PageWidth = 794,          // A4 عند 96 DPI
        ColumnWidth = 794,
        Background = Brushes.White,
        Foreground = Brushes.Black,
        LineHeight = 22
    };

    static Paragraph P(string text, double size = 13.5, bool bold = false, Brush color = null,
                       double bottom = 4, TextAlignment? align = null)
    {
        var p = new Paragraph(new Run(text ?? ""))
        {
            FontSize = size,
            FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
            Margin = new Thickness(0, 0, 0, bottom)
        };
        if (color != null) p.Foreground = color;
        if (align.HasValue) p.TextAlignment = align.Value;
        return p;
    }

    static Paragraph LabelValue(string label, string value)
    {
        var p = new Paragraph { Margin = new Thickness(0), FontSize = 13.5 };
        p.Inlines.Add(new Run(label + ": ") { Foreground = Muted });
        p.Inlines.Add(new Run(Helpers.OrDash(value)) { FontWeight = FontWeights.SemiBold });
        return p;
    }

    static TableCell Cell(Block content, Thickness? padding = null) =>
        new(content) { Padding = padding ?? new Thickness(10, 7, 10, 7) };

    static Table InfoBox(params (string label, string value)[] items)
    {
        // صندوق معلومات بخلفية فاتحة - 3 أعمدة
        var t = new Table { CellSpacing = 0, Background = Soft, Margin = new Thickness(0, 0, 0, 16) };
        for (int i = 0; i < 3; i++) t.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        var g = new TableRowGroup();
        TableRow row = null;
        for (int i = 0; i < items.Length; i++)
        {
            if (i % 3 == 0) { row = new TableRow(); g.Rows.Add(row); }
            row.Cells.Add(Cell(LabelValue(items[i].label, items[i].value)));
        }
        while (row != null && row.Cells.Count < 3) row.Cells.Add(new TableCell());
        t.RowGroups.Add(g);
        return t;
    }

    static Table DataTable(string[] headers, double[] widths, IEnumerable<string[]> rows)
    {
        var t = new Table { CellSpacing = 0, BorderBrush = Line, BorderThickness = new Thickness(1), Margin = new Thickness(0, 2, 0, 16) };
        foreach (var w in widths) t.Columns.Add(new TableColumn { Width = new GridLength(w, GridUnitType.Star) });
        var g = new TableRowGroup();

        var header = new TableRow { Background = Soft };
        foreach (var h in headers) header.Cells.Add(Cell(P(h, 12.5, true, Primary, 0)));
        g.Rows.Add(header);

        foreach (var r in rows)
        {
            var tr = new TableRow();
            foreach (var c in r)
                tr.Cells.Add(new TableCell(P(Helpers.OrDash(c), 12, false, null, 0))
                {
                    Padding = new Thickness(10, 6, 10, 6),
                    BorderBrush = Line,
                    BorderThickness = new Thickness(0, 1, 0, 0)
                });
            g.Rows.Add(tr);
        }
        t.RowGroups.Add(g);
        return t;
    }

    static Paragraph SectionTitle(string text) => P(text, 15.5, true, Primary, 6);

    static Section Header(string subtitle)
    {
        var s = SettingsService.Current;
        var sec = new Section();

        var t = new Table { CellSpacing = 0, Margin = new Thickness(0) };
        t.Columns.Add(new TableColumn { Width = new GridLength(1.5, GridUnitType.Star) });
        t.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });

        var right = new TableCell { Padding = new Thickness(0) };
        right.Blocks.Add(P(s.DoctorName, 21, true, Primary, 0));
        right.Blocks.Add(P(s.DoctorTitle, 12.5, false, Muted, 0));
        if (!string.IsNullOrWhiteSpace(s.Qualifications))
            right.Blocks.Add(P(s.Qualifications, 11.5, false, Muted, 0));

        var left = new TableCell { Padding = new Thickness(0) };
        left.Blocks.Add(P(s.ClinicName, 25, true, Primary, 0, TextAlignment.Right));
        left.Blocks.Add(P(subtitle, 12, false, Accent, 0, TextAlignment.Right));

        var row = new TableRow();
        row.Cells.Add(right);
        row.Cells.Add(left);
        var g = new TableRowGroup();
        g.Rows.Add(row);
        t.RowGroups.Add(g);

        sec.Blocks.Add(t);
        sec.Blocks.Add(new BlockUIContainer(new Border
        {
            Height = 4,
            CornerRadius = new CornerRadius(2),
            Background = Gradient(),
            Margin = new Thickness(0, 8, 0, 16)
        }));
        return sec;
    }

    static Section Footer()
    {
        var s = SettingsService.Current;
        var sec = new Section { Margin = new Thickness(0, 26, 0, 0) };
        sec.Blocks.Add(P("توقيع الطبيب: ..................................", 13, false, Muted, 18, TextAlignment.Right));
        sec.Blocks.Add(new BlockUIContainer(new Border { Height = 1, Background = Line, Margin = new Thickness(0, 0, 0, 8) }));
        if (!string.IsNullOrWhiteSpace(s.PrescriptionFooter))
            sec.Blocks.Add(P(s.PrescriptionFooter, 12.5, true, Primary, 2, TextAlignment.Center));
        var contact = string.Join("   |   ", new[]
        {
            string.IsNullOrWhiteSpace(s.Phone) ? null : "ت: " + s.Phone,
            string.IsNullOrWhiteSpace(s.Address) ? null : s.Address
        }.Where(x => x != null));
        if (contact.Length > 0) sec.Blocks.Add(P(contact, 11.5, false, Muted, 0, TextAlignment.Center));
        return sec;
    }

    // ================= الروشتة =================
    public static FlowDocument BuildPrescription(Patient p, IEnumerable<Medication> meds, string notes, bool includeNextVisit)
    {
        var doc = NewDoc();
        doc.Blocks.Add(Header("روشتة علاج"));

        doc.Blocks.Add(InfoBox(
            ("اسم المريض", p.FullName),
            ("السن", p.Age > 0 ? $"{p.Age} سنة" : ""),
            ("التاريخ", DateTime.Today.ToString("yyyy/MM/dd")),
            ("التشخيص", p.Diagnosis),
            ("التليفون", p.Phone),
            ("رقم الملف", p.Id.ToString("0000"))));

        doc.Blocks.Add(new Paragraph(new Run("℞"))
        {
            FontFamily = new FontFamily("Segoe UI Symbol"),
            FontSize = 38,
            FontWeight = FontWeights.Bold,
            Foreground = Primary,
            Margin = new Thickness(0, 0, 0, 6)
        });

        int i = 1;
        foreach (var m in meds)
        {
            var name = new Paragraph { Margin = new Thickness(0, 6, 0, 0), FontSize = 15.5 };
            name.Inlines.Add(new Run($"{i}.  ") { Foreground = Primary, FontWeight = FontWeights.Bold });
            name.Inlines.Add(new Run(m.Name) { FontWeight = FontWeights.Bold });
            doc.Blocks.Add(name);

            var duration = string.IsNullOrWhiteSpace(m.Duration) ? null
                         : m.Duration.Contains("مستمر") ? m.Duration : "لمدة " + m.Duration;
            var details = string.Join("   •   ", new[] { m.Dose, m.Frequency, duration }
                                .Where(x => !string.IsNullOrWhiteSpace(x)));
            if (details.Length > 0)
                doc.Blocks.Add(new Paragraph(new Run(details)) { Margin = new Thickness(28, 0, 0, 0), FontSize = 13.5 });
            if (!string.IsNullOrWhiteSpace(m.Instructions))
                doc.Blocks.Add(new Paragraph(new Run(m.Instructions))
                { Margin = new Thickness(28, 0, 0, 0), FontSize = 12.5, Foreground = Muted });
            i++;
        }

        if (i == 1)
            doc.Blocks.Add(P("لم يتم اختيار أدوية.", 13, false, Muted, 8));

        if (!string.IsNullOrWhiteSpace(notes))
        {
            doc.Blocks.Add(P("تعليمات وملاحظات", 14.5, true, Primary, 4).WithTop(18));
            doc.Blocks.Add(P(notes, 13.5, false, null, 4));
        }

        if (includeNextVisit && p.NextVisit.HasValue)
            doc.Blocks.Add(P($"موعد المتابعة القادم: {p.NextVisit.Value.ToString("dddd d/M/yyyy", Helpers.Arabic)}{Helpers.AtTime(p.NextVisit.Value)}",
                             14, true, Accent, 0).WithTop(16));

        doc.Blocks.Add(Footer());
        return doc;
    }

    // ================= ملف المريض الكامل =================
    public static FlowDocument BuildPatientReport(Patient p)
    {
        var doc = NewDoc();
        doc.Blocks.Add(Header("ملف المريض"));

        doc.Blocks.Add(InfoBox(
            ("الاسم", p.FullName),
            ("السن", p.Age > 0 ? $"{p.Age} سنة" : ""),
            ("النوع", p.Gender),
            ("التليفون", p.Phone),
            ("العنوان", p.Address),
            ("الوظيفة", p.Occupation),
            ("تاريخ التسجيل", p.CreatedAt.ToString("yyyy/MM/dd")),
            ("الزيارة القادمة", p.NextVisit.HasValue ? Helpers.VisitText(p.NextVisit.Value) : null),
            ("رقم الملف", p.Id.ToString("0000"))));

        doc.Blocks.Add(SectionTitle("التشخيص"));
        doc.Blocks.Add(InfoBox(("التشخيص", p.Diagnosis), ("درجة التساقط", p.HairLossStage), ("عدد الجلسات", p.Sessions.Count.ToString())));
        if (!string.IsNullOrWhiteSpace(p.MedicalHistory))
        {
            doc.Blocks.Add(SectionTitle("التاريخ المرضي والحساسية"));
            doc.Blocks.Add(P(p.MedicalHistory, 13, false, null, 14));
        }

        doc.Blocks.Add(SectionTitle($"جلسات العلاج ({p.Sessions.Count})"));
        doc.Blocks.Add(DataTable(
            new[] { "التاريخ", "نوع العلاج", "المنطقة", "المواد المستخدمة", "التكلفة" },
            new[] { 1.1, 1.6, 1.1, 2.6, 0.9 },
            p.Sessions.OrderBy(s => s.Date).Select(s => new[]
                { s.Date.ToString("yyyy/MM/dd"), s.TreatmentType, s.TreatedArea, s.Chemicals, Helpers.Money(s.Cost) })));

        doc.Blocks.Add(SectionTitle($"الأدوية ({p.Medications.Count})"));
        doc.Blocks.Add(DataTable(
            new[] { "الدواء", "الجرعة", "التكرار", "المدة", "الحالة" },
            new[] { 2.2, 1.2, 1.3, 1, 0.8 },
            p.Medications.OrderByDescending(m => m.IsActive).Select(m => new[]
                { m.Name, m.Dose, m.Frequency, m.Duration, m.StatusText })));

        // صورة قبل وصورة بعد
        var before = p.Media.Where(m => m.IsImage && m.Stage == Helpers.Stages[0]).OrderBy(m => m.AddedAt).FirstOrDefault();
        var after = p.Media.Where(m => m.IsImage && m.Stage == Helpers.Stages[2]).OrderByDescending(m => m.AddedAt).FirstOrDefault();
        if (before != null || after != null)
        {
            doc.Blocks.Add(SectionTitle("مقارنة قبل وبعد"));
            var grid = new Grid { FlowDirection = FlowDirection.LeftToRight, Height = 250, Margin = new Thickness(0, 0, 0, 10) };
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            AddPhoto(grid, after, 0, "بعد");
            AddPhoto(grid, before, 2, "قبل");
            doc.Blocks.Add(new BlockUIContainer(grid));
        }

        if (!string.IsNullOrWhiteSpace(p.Notes))
        {
            doc.Blocks.Add(SectionTitle("ملاحظات"));
            doc.Blocks.Add(P(p.Notes, 13, false, null, 8));
        }

        doc.Blocks.Add(Footer());
        return doc;
    }

    static void AddPhoto(Grid grid, MediaFile m, int col, string label)
    {
        if (m == null) return;
        var panel = new DockPanel();
        var caption = new TextBlock
        {
            Text = $"{label} - {m.AddedAt:yyyy/MM/dd}",
            FontFamily = Font,
            FontSize = 12,
            Foreground = Muted,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 4, 0, 0)
        };
        DockPanel.SetDock(caption, Dock.Bottom);
        panel.Children.Add(caption);
        panel.Children.Add(new Image { Source = Helpers.LoadImage(m.FullPath, 900), Stretch = Stretch.Uniform });
        Grid.SetColumn(panel, col);
        grid.Children.Add(panel);
    }

    static Paragraph WithTop(this Paragraph p, double top)
    {
        p.Margin = new Thickness(p.Margin.Left, top, p.Margin.Right, p.Margin.Bottom);
        return p;
    }

    // ================= الطباعة =================
    public static void Print(FlowDocument doc, string description)
    {
        var dlg = new PrintDialog();
        if (dlg.ShowDialog() != true) return;

        doc.PageWidth = dlg.PrintableAreaWidth;
        doc.PageHeight = dlg.PrintableAreaHeight;
        doc.ColumnWidth = dlg.PrintableAreaWidth;

        dlg.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, description);
    }
}
