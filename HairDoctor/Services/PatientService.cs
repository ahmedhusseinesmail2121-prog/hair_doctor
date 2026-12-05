using HairDoctor.Data;
using HairDoctor.Models;
using Microsoft.EntityFrameworkCore;

namespace HairDoctor.Services;

public static class PatientService
{
    public static Patient LoadFull(int id)
    {
        using var db = new AppDbContext();
        return db.Patients.AsNoTracking()
            .Include(p => p.Sessions)
            .Include(p => p.Medications)
            .Include(p => p.Media)
            .AsSplitQuery()
            .FirstOrDefault(p => p.Id == id);
    }

    public static void Delete(int id)
    {
        using (var db = new AppDbContext())
        {
            var p = db.Patients.Include(x => x.Sessions).Include(x => x.Medications).Include(x => x.Media)
                               .FirstOrDefault(x => x.Id == id);
            if (p == null) return;
            db.Patients.Remove(p);
            db.SaveChanges();
        }

        try
        {
            var dir = Path.Combine(AppPaths.Media, id.ToString());
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
        catch { /* الملف ممكن يكون مفتوح - مش مشكلة */ }
    }

    /// <summary>نسخ ملفات الصور/الفيديو لفولدر المريض وتسجيلها</summary>
    public static int ImportMedia(int patientId, IEnumerable<string> files, string stage)
    {
        var dir = Path.Combine(AppPaths.Media, patientId.ToString());
        Directory.CreateDirectory(dir);

        using var db = new AppDbContext();
        int added = 0;
        foreach (var f in files)
        {
            var ext = Path.GetExtension(f);
            string type = Helpers.ImageExt.Contains(ext) ? "Image" : Helpers.VideoExt.Contains(ext) ? "Video" : null;
            if (type == null || !File.Exists(f)) continue;

            var name = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}"[..28] + ext.ToLowerInvariant();
            File.Copy(f, Path.Combine(dir, name));
            db.MediaFiles.Add(new MediaFile
            {
                PatientId = patientId,
                FileName = Path.Combine(patientId.ToString(), name),
                MediaType = type,
                Stage = stage,
                Caption = Path.GetFileNameWithoutExtension(f),
                AddedAt = DateTime.Now
            });
            added++;
        }
        db.SaveChanges();
        return added;
    }

    public static void DeleteMedia(int mediaId)
    {
        using var db = new AppDbContext();
        var m = db.MediaFiles.Find(mediaId);
        if (m == null) return;
        var path = m.FullPath;
        db.MediaFiles.Remove(m);
        db.SaveChanges();
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}
