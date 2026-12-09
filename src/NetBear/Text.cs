namespace NetBear;

// Los valores se guardan en el registro: no reordenar.
public enum Language { Spanish = 0, English = 1 }

// Textos de la interfaz. La app tiene un solo hilo de interfaz, así que el idioma actual es estado global.
internal static class Text
{
    const ushort LangSpanish = 0x0A;

    public static Language Current { get; set; } = SystemLanguage();

    // Con InvariantGlobalization CultureInfo no sabe el idioma real: se pregunta a Windows.
    public static Language SystemLanguage() => FromLangId(Native.GetUserDefaultUILanguage());

    internal static Language FromLangId(ushort langId) =>
        (langId & 0x3FF) == LangSpanish ? Language.Spanish : Language.English;

    static string T(string spanish, string english) => Current == Language.English ? english : spanish;

    public static string Offline => T("Sin conexión", "Offline");
    public static string Unavailable(string what) => T($"{what} no disponible", $"{what} unavailable");
    public static string Of => T("de", "of");
    public static string RunsBy => T("El oso corre según", "The bear runs on");
    public static string LanguageMenu => T("Idioma", "Language");
    public static string StartWithWindows => T("Iniciar con Windows", "Start with Windows");
    public static string GitHub => T("Ver en GitHub", "View on GitHub");
    public static string Exit => T("Salir", "Exit");

    // Cada idioma se nombra en sí mismo, así se encuentra aunque no se entienda el otro.
    public static string NativeName(Language language) => language == Language.English ? "English" : "Español";
}
