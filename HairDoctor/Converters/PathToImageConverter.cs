using System.Globalization;
using System.Windows.Data;
using HairDoctor.Services;

namespace HairDoctor.Converters;

/// <summary>يحوّل مسار ملف صورة إلى BitmapImage مصغّرة (Thumbnail) بدون قفل الملف</summary>
public class PathToImageConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        int width = 0;
        if (parameter != null) int.TryParse(parameter.ToString(), out width);
        return Helpers.LoadImage(value as string, width);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
