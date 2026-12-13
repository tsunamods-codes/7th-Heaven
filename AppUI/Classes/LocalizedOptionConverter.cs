using System;
using System.Globalization;
using System.Windows.Data;
using AppCore;

namespace AppUI.Classes
{
    public class LocalizedOptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return GetLocalizedValue(value);
        }

        public static string GetDisplayName(object value)
        {
            return GetLocalizedValue(value)?.ToString();
        }

        private static object GetLocalizedValue(object value)
        {
            string name = value?.ToString();
            StringKey? key = name switch
            {
                "Dark Mode" => StringKey.ThemeDark,
                "Dark Mode w/ Background" => StringKey.ThemeDarkWithBackground,
                "Light Mode" => StringKey.ThemeLight,
                "Light Mode w/ Background" => StringKey.ThemeLightWithBackground,
                "Custom" => StringKey.ThemeCustom,
                "Left" => StringKey.AlignmentLeft,
                "Right" => StringKey.AlignmentRight,
                "Top" => StringKey.AlignmentTop,
                "Bottom" => StringKey.AlignmentBottom,
                "Center" => StringKey.AlignmentCenter,
                "Stretch" => StringKey.AlignmentStretch,
                "None" => StringKey.BackgroundStretchNone,
                "Fill" => StringKey.BackgroundStretchFill,
                "Uniform" => StringKey.BackgroundStretchUniform,
                "UniformToFill" => StringKey.BackgroundStretchUniformToFill,
                "Stable" => StringKey.UpdateChannelStable,
                "Canary" => StringKey.UpdateChannelCanary,
                _ => null,
            };

            return key.HasValue ? ResourceHelper.Get(key.Value) : value;
        }

        public object ConvertBack(
            object value,
            Type targetType,
            object parameter,
            CultureInfo culture
        )
        {
            return Binding.DoNothing;
        }
    }
}
