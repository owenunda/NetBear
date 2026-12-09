using Microsoft.Win32;

namespace NetBear;

// Preferencias en HKCU\Software\NetBear. Dentro de MSIX Windows virtualiza esta clave por paquete.
internal static class Settings
{
    const string KeyPath = @"Software\NetBear";
    const string MetricValue = "Metric";
    const string LanguageValue = "Language";

    public static Metric LoadMetric() => ParseMetric(Load(MetricValue));

    public static Language LoadLanguage() => ParseLanguage(Load(LanguageValue), Text.SystemLanguage());

    public static void SaveMetric(Metric metric) => Save(MetricValue, (int)metric);

    public static void SaveLanguage(Language language) => Save(LanguageValue, (int)language);

    internal static Metric ParseMetric(object? stored) =>
        stored is int value && Enum.IsDefined((Metric)value) ? (Metric)value : Metric.Internet;

    // Sin valor guardado se sigue el idioma de Windows.
    internal static Language ParseLanguage(object? stored, Language fallback) =>
        stored is int value && Enum.IsDefined((Language)value) ? (Language)value : fallback;

    static object? Load(string name)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(name);
        }
        catch (Exception) { return null; }
    }

    static void Save(string name, int value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
        key.SetValue(name, value, RegistryValueKind.DWord);
    }
}
