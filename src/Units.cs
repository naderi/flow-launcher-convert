using System.Globalization;
using System.Text;

namespace ConvertPlugin;

public sealed class Unit
{
    public string Symbol { get; }
    public string Category { get; }
    public Func<double, double> ToBase { get; }
    public Func<double, double> FromBase { get; }
    public string[] Keys { get; }          // normalized lookup keys (case kept)
    public string[] LowerKeys { get; }

    public Unit(string category, string symbol, Func<double, double> toBase, Func<double, double> fromBase, IEnumerable<string> aliases)
    {
        Category = category;
        Symbol = symbol;
        ToBase = toBase;
        FromBase = fromBase;
        Keys = new[] { symbol }.Concat(aliases).Select(Norm.Key).Where(k => k.Length > 0).Distinct().ToArray();
        LowerKeys = Keys.Select(k => k.ToLowerInvariant()).Distinct().ToArray();
    }

    public bool IsCurrency => Category == "currency";
}

public static class Norm
{
    /// <summary>Normalizes a unit token for lookup: no spaces/dots/carets, ASCII-fied superscripts and micro sign.</summary>
    public static string Key(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Trim())
        {
            switch (ch)
            {
                case ' ': case '.': case '^': case '·': case ' ': case '_': continue;
                case '²': sb.Append('2'); break;
                case '³': sb.Append('3'); break;
                case 'µ': case 'μ': sb.Append('u'); break;
                default: sb.Append(ch); break;
            }
        }
        var r = sb.ToString();
        if (r.Length > 1) r = r.Replace("°", "");
        return r;
    }
}

public static class UnitData
{
    static readonly List<Unit> list = new();

    static void Lin(string cat, string sym, double factor, string aliases = "")
        => list.Add(new Unit(cat, sym, v => v * factor, b => b / factor,
            aliases.Split('|', StringSplitOptions.RemoveEmptyEntries)));

    static void Fn(string cat, string sym, Func<double, double> toBase, Func<double, double> fromBase, string aliases = "")
        => list.Add(new Unit(cat, sym, toBase, fromBase, aliases.Split('|', StringSplitOptions.RemoveEmptyEntries)));

    public static List<Unit> Static()
    {
        if (list.Count > 0) return list;

        // Length (m)
        Lin("length", "nm", 1e-9, "nanometer");
        Lin("length", "µm", 1e-6, "um|mikrometer|micron|micrometer");
        Lin("length", "mm", 1e-3, "millimeter|millimetre");
        Lin("length", "cm", 1e-2, "zentimeter|centimeter|centimetre");
        Lin("length", "dm", 0.1, "dezimeter|decimeter");
        Lin("length", "m", 1, "meter|metre|metres|meters");
        Lin("length", "km", 1000, "kilometer|kilometre|kilometers");
        Lin("length", "in", 0.0254, "inch|inches|zoll|\"|″");
        Lin("length", "ft", 0.3048, "foot|feet|fuss|fuß|'");
        Lin("length", "yd", 0.9144, "yard|yards");
        Lin("length", "mi", 1609.344, "mile|miles|meile|meilen");
        Lin("length", "nmi", 1852, "seemeile|seemeilen|nauticalmile|sm");
        Lin("length", "au", 149597870700, "ae|astronomicalunit");
        Lin("length", "ly", 9460730472580800, "lichtjahr|lightyear");

        // Area (m²)
        Lin("area", "mm²", 1e-6, "sqmm|qmm");
        Lin("area", "cm²", 1e-4, "sqcm|qcm");
        Lin("area", "m²", 1, "sqm|qm|quadratmeter|squaremeter");
        Lin("area", "km²", 1e6, "sqkm|qkm|quadratkilometer");
        Lin("area", "ha", 1e4, "hektar|hectare|hectares");
        Lin("area", "in²", 0.00064516, "sqin");
        Lin("area", "ft²", 0.09290304, "sqft");
        Lin("area", "yd²", 0.83612736, "sqyd");
        Lin("area", "ac", 4046.8564224, "acre|acres");
        Lin("area", "mi²", 2589988.110336, "sqmi");

        // Volume (L)
        Lin("volume", "ml", 0.001, "milliliter|millilitre");
        Lin("volume", "cl", 0.01, "zentiliter|centiliter");
        Lin("volume", "dl", 0.1, "deziliter|deciliter");
        Lin("volume", "l", 1, "L|liter|litre|liters|litres");
        Lin("volume", "hl", 100, "hektoliter|hectoliter");
        Lin("volume", "m³", 1000, "cbm|kubikmeter|cubicmeter");
        Lin("volume", "cm³", 0.001, "ccm|cc");
        Lin("volume", "mm³", 1e-6, "");
        Lin("volume", "in³", 0.016387064, "cuin");
        Lin("volume", "ft³", 28.316846592, "cuft");
        Lin("volume", "gal (US)", 3.785411784, "gal|usgal|gallon|gallons");
        Lin("volume", "gal (UK)", 4.54609, "impgal|ukgal");
        Lin("volume", "qt", 0.946352946, "quart|usqt");
        Lin("volume", "pt", 0.473176473, "pint|uspt");
        Lin("volume", "cup", 0.2365882365, "cups|tasse");
        Lin("volume", "fl oz", 0.0295735295625, "floz|usfloz");
        Lin("volume", "tbsp", 0.01478676478125, "el|tablespoon|esslöffel|essloeffel");
        Lin("volume", "tsp", 0.00492892159375, "tl|teaspoon|teelöffel|teeloeffel");
        Lin("volume", "bbl", 158.987294928, "barrel");

        // Mass (kg)
        Lin("mass", "µg", 1e-9, "ug|mikrogramm|microgram");
        Lin("mass", "mg", 1e-6, "milligramm|milligram");
        Lin("mass", "g", 1e-3, "gramm|gram|grams");
        Lin("mass", "kg", 1, "kilogramm|kilogram|kilo|kilos");
        Lin("mass", "t", 1000, "tonne|tonnen|tonnes|metricton");
        Lin("mass", "oz", 0.028349523125, "ounce|ounces|unze|unzen");
        Lin("mass", "lb", 0.45359237, "lbs|pound|pounds");
        Lin("mass", "st", 6.35029318, "stone");
        Lin("mass", "ct", 0.0002, "carat|karat");
        Lin("mass", "ton (US)", 907.18474, "shortton|uston|ston");
        Lin("mass", "ton (UK)", 1016.0469088, "longton|ukton|lton");

        // Temperature (°C)
        Fn("temperature", "°C", v => v, b => b, "c|celsius|gradcelsius");
        Fn("temperature", "°F", v => (v - 32) * 5 / 9, b => b * 9 / 5 + 32, "f|fahrenheit|gradfahrenheit");
        Fn("temperature", "K", v => v - 273.15, b => b + 273.15, "kelvin");

        // Time (s)
        Lin("time", "ns", 1e-9, "nanosekunde|nanosecond");
        Lin("time", "µs", 1e-6, "us|mikrosekunde|microsecond");
        Lin("time", "ms", 1e-3, "millisekunde|millisecond");
        Lin("time", "s", 1, "sec|sek|second|seconds|sekunde|sekunden");
        Lin("time", "min", 60, "minute|minuten|minutes");
        Lin("time", "h", 3600, "hr|hour|hours|stunde|stunden|std");
        Lin("time", "d", 86400, "day|days|tag|tage|tagen");
        Lin("time", "wk", 604800, "w|week|weeks|woche|wochen");
        Lin("time", "mo", 2629746, "month|months|monat|monate|monaten");
        Lin("time", "yr", 31556952, "y|a|year|years|jahr|jahre|jahren");

        // Speed (m/s)
        Lin("speed", "m/s", 1, "mps");
        Lin("speed", "km/h", 1 / 3.6, "kmh|kph|kmph");
        Lin("speed", "mph", 0.44704, "mi/h|milesperhour");
        Lin("speed", "kn", 1852.0 / 3600, "kt|kts|knot|knots|knoten");
        Lin("speed", "ft/s", 0.3048, "fps");
        Lin("speed", "Mach", 340.29, "mach");

        // Pressure (Pa)
        Lin("pressure", "Pa", 1, "pascal");
        Lin("pressure", "hPa", 100, "hektopascal|hectopascal|mbar|millibar");
        Lin("pressure", "kPa", 1000, "kilopascal");
        Lin("pressure", "MPa", 1e6, "megapascal");
        Lin("pressure", "bar", 1e5, "");
        Lin("pressure", "atm", 101325, "atmosphere|atmosphäre");
        Lin("pressure", "Torr", 101325.0 / 760, "mmhg");
        Lin("pressure", "psi", 6894.757293168, "lbf/in2");
        Lin("pressure", "inHg", 3386.389, "");

        // Energy (J)
        Lin("energy", "J", 1, "joule");
        Lin("energy", "kJ", 1000, "kilojoule");
        Lin("energy", "MJ", 1e6, "megajoule");
        Lin("energy", "cal", 4.184, "kalorie|calorie");
        Lin("energy", "kcal", 4184, "Cal|kilokalorie|kilocalorie");
        Lin("energy", "Wh", 3600, "wattstunde");
        Lin("energy", "kWh", 3.6e6, "kilowattstunde");
        Lin("energy", "MWh", 3.6e9, "megawattstunde");
        Lin("energy", "eV", 1.602176634e-19, "elektronenvolt");
        Lin("energy", "BTU", 1055.05585262, "");
        Lin("energy", "ft·lbf", 1.3558179483314004, "footpound");

        // Power (W)
        Lin("power", "mW", 1e-3, "milliwatt");
        Lin("power", "W", 1, "watt");
        Lin("power", "kW", 1000, "kilowatt");
        Lin("power", "MW", 1e6, "megawatt");
        Lin("power", "GW", 1e9, "gigawatt");
        Lin("power", "PS", 735.49875, "pferdestärke|pferdestaerke");
        Lin("power", "hp", 745.69987158227, "horsepower");
        Lin("power", "BTU/h", 0.29307107, "btuh");

        // Data (B)
        Lin("data", "bit", 0.125, "bits|b");
        Lin("data", "B", 1, "byte|bytes");
        Lin("data", "KB", 1000, "kB|kilobyte");
        Lin("data", "MB", 1e6, "megabyte");
        Lin("data", "GB", 1e9, "gigabyte");
        Lin("data", "TB", 1e12, "terabyte");
        Lin("data", "PB", 1e15, "petabyte");
        Lin("data", "KiB", 1024, "kibibyte");
        Lin("data", "MiB", 1048576, "mebibyte");
        Lin("data", "GiB", 1073741824, "gibibyte");
        Lin("data", "TiB", 1099511627776, "tebibyte");
        Lin("data", "PiB", 1125899906842624, "pebibyte");
        Lin("data", "kbit", 125, "Kbit|Kb|kilobit");
        Lin("data", "Mbit", 125000, "Mb|megabit");
        Lin("data", "Gbit", 1.25e8, "Gb|gigabit");
        Lin("data", "Tbit", 1.25e11, "Tb|terabit");

        // Angle (°)
        Lin("angle", "°", 1, "deg|degree|degrees|grad");
        Lin("angle", "rad", 180 / Math.PI, "radian|radiant|radians");
        Lin("angle", "gon", 0.9, "gradian|neugrad");
        Lin("angle", "arcmin", 1.0 / 60, "bogenminute|′");
        Lin("angle", "arcsec", 1.0 / 3600, "bogensekunde|″");
        Lin("angle", "turn", 360, "rev|revolution|umdrehung|umdrehungen");

        // Force (N)
        Lin("force", "N", 1, "newton");
        Lin("force", "kN", 1000, "kilonewton");
        Lin("force", "lbf", 4.4482216152605, "poundforce");
        Lin("force", "kgf", 9.80665, "kp");
        Lin("force", "dyn", 1e-5, "dyne");

        // Frequency (Hz)
        Lin("frequency", "Hz", 1, "hertz");
        Lin("frequency", "kHz", 1e3, "kilohertz");
        Lin("frequency", "MHz", 1e6, "megahertz");
        Lin("frequency", "GHz", 1e9, "gigahertz");
        Lin("frequency", "THz", 1e12, "terahertz");
        Lin("frequency", "rpm", 1.0 / 60, "u/min|upm");

        // Fuel consumption (base km/L)
        Fn("fuel", "L/100km", v => 100 / v, b => 100 / b, "l/100|lper100km");
        Lin("fuel", "km/L", 1, "kmpl");
        Lin("fuel", "mpg (US)", 0.425143707, "mpg|usmpg");
        Lin("fuel", "mpg (UK)", 0.354006189, "ukmpg|mpgimp");

        return list;
    }

    static readonly Dictionary<string, string> CurrencyAliases = new()
    {
        ["EUR"] = "€|euro|euros",
        ["USD"] = "$|dollar|dollars|usdollar",
        ["GBP"] = "£|sterling|britishpound",
        ["JPY"] = "¥|yen",
        ["CHF"] = "franken|swissfranc",
        ["CNY"] = "yuan|rmb",
        ["INR"] = "rupie|rupee",
        ["RUB"] = "rubel|ruble",
        ["KRW"] = "won",
        ["TRY"] = "lira",
        ["PLN"] = "zloty|zł",
        ["CZK"] = "krone|koruna",
        ["SEK"] = "schwedischekrone",
        ["NOK"] = "norwegischekrone",
        ["DKK"] = "dänischekrone",
        ["BRL"] = "real",
    };

    static readonly string[] CurrencyOrder = { "EUR", "USD", "GBP", "CHF", "JPY", "CNY", "CAD", "AUD" };

    /// <summary>Currency units; rates are "units per 1 EUR".</summary>
    public static List<Unit> Currencies(IReadOnlyDictionary<string, double> rates)
    {
        var res = new List<Unit>();
        var codes = rates.Keys.OrderBy(c => { var i = Array.IndexOf(CurrencyOrder, c); return i < 0 ? 999 : i; })
                              .ThenBy(c => c, StringComparer.Ordinal);
        foreach (var code in codes)
        {
            var r = rates[code];
            if (r <= 0) continue;
            CurrencyAliases.TryGetValue(code, out var al);
            res.Add(new Unit("currency", code, v => v / r, b => b * r,
                (al ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries)));
        }
        return res;
    }
}

public sealed class Registry
{
    public IReadOnlyList<Unit> Units { get; }
    readonly Dictionary<string, List<Unit>> exact = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<Unit>> lower = new(StringComparer.Ordinal);

    public Registry(IEnumerable<Unit> units)
    {
        Units = units.ToList();
        foreach (var u in Units)
        {
            foreach (var k in u.Keys) Add(exact, k, u);
            foreach (var k in u.LowerKeys) Add(lower, k, u);
        }
    }

    static void Add(Dictionary<string, List<Unit>> d, string key, Unit u)
    {
        if (!d.TryGetValue(key, out var l)) d[key] = l = new List<Unit>();
        if (!l.Contains(u)) l.Add(u);
    }

    public IReadOnlyList<Unit> Find(string token)
    {
        var k = Norm.Key(token);
        if (k.Length == 0) return Array.Empty<Unit>();
        if (exact.TryGetValue(k, out var e)) return e;
        if (lower.TryGetValue(k.ToLowerInvariant(), out var l)) return l;
        return Array.Empty<Unit>();
    }

    /// <summary>Units having a key that starts with the typed text (for autocomplete while typing).</summary>
    public List<Unit> Prefix(string token, string? category = null)
    {
        var k = Norm.Key(token).ToLowerInvariant();
        if (k.Length == 0) return new List<Unit>();
        return Units.Where(u => (category == null || u.Category == category) && u.LowerKeys.Any(x => x.StartsWith(k, StringComparison.Ordinal))).ToList();
    }

    public IEnumerable<Unit> InCategory(string category) => Units.Where(u => u.Category == category);
}
