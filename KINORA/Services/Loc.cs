using System.Globalization;
using System.Windows.Markup;

namespace KINORA.Services;

/// <summary>
/// Lokalisering. Vælger automatisk sprog ud fra Windows' visningssprog
/// (CultureInfo.CurrentUICulture). Ukendte sprog falder tilbage til engelsk.
/// </summary>
public static class Loc
{
    private const string Fallback = "en";

    private static Dictionary<string, string> _current = Strings.All[Fallback];

    static Loc() => Init(null);

    public static string LanguageCode { get; private set; } = Fallback;

    /// <param name="overrideLanguage">Kun til test, fx "de". Null = brug Windows-sproget.</param>
    public static void Init(string? overrideLanguage)
    {
        var code = Normalize(string.IsNullOrWhiteSpace(overrideLanguage)
            ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            : overrideLanguage.Trim());

        if (!Strings.All.ContainsKey(code))
        {
            code = Fallback;
        }

        LanguageCode = code;
        _current = Strings.All[code];
    }

    private static string Normalize(string code)
    {
        code = code.ToLowerInvariant();
        if (code.Length > 2)
        {
            code = code[..2];
        }

        // Norsk bokmål/nynorsk deler oversættelse.
        return code is "no" or "nn" ? "nb" : code;
    }

    public static string Get(string key)
    {
        if (_current.TryGetValue(key, out var s))
        {
            return s;
        }

        return Strings.All[Fallback].TryGetValue(key, out var en) ? en : key;
    }

    public static string Format(string key, params object[] args)
        => string.Format(CultureInfo.CurrentCulture, Get(key), args);

    public static string Minutes(int n)
        => n == 1 ? Get("Minutes.One") : Format("Minutes.Many", n);
}

/// <summary>XAML: Text="{loc:T Header.Title}"</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TExtension : MarkupExtension
{
    public TExtension()
    {
    }

    public TExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.Get(Key);
}
