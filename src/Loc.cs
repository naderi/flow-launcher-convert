using System.Globalization;

namespace ConvertPlugin;

/// <summary>German when Windows UI is German, otherwise English.</summary>
public static class Loc
{
    public static bool German => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";

    public static string T(string de, string en) => German ? de : en;

    static readonly Dictionary<string, (string De, string En)> Cats = new()
    {
        ["length"] = ("Länge", "Length"),
        ["area"] = ("Fläche", "Area"),
        ["volume"] = ("Volumen", "Volume"),
        ["mass"] = ("Masse", "Mass"),
        ["temperature"] = ("Temperatur", "Temperature"),
        ["time"] = ("Zeit", "Time"),
        ["speed"] = ("Geschwindigkeit", "Speed"),
        ["pressure"] = ("Druck", "Pressure"),
        ["energy"] = ("Energie", "Energy"),
        ["power"] = ("Leistung", "Power"),
        ["data"] = ("Daten", "Data"),
        ["angle"] = ("Winkel", "Angle"),
        ["force"] = ("Kraft", "Force"),
        ["frequency"] = ("Frequenz", "Frequency"),
        ["fuel"] = ("Verbrauch", "Fuel economy"),
        ["currency"] = ("Währung", "Currency"),
    };

    public static string Category(string key) => Cats.TryGetValue(key, out var c) ? (German ? c.De : c.En) : key;
}
