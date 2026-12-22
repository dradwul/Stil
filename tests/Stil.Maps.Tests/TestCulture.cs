using System.Globalization;
using System.Runtime.CompilerServices;

namespace Stil.Maps.Tests;

internal static class TestCulture
{
    /// <summary>
    /// The components' built-in texts follow the UI culture, so the tests run with English UI texts
    /// and numbers whatever the machine's language is. Tests of other languages set the culture themselves.
    /// </summary>
    [ModuleInitializer]
    internal static void UseEnglishTexts()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }
}
