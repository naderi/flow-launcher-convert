using System.Globalization;
using System.Text.RegularExpressions;

namespace ConvertPlugin;

public sealed class Conversion
{
    public double Input;
    public Unit From = null!;
    public Unit To = null!;
    public double Output;
    public string? Label;   // input expression for sums, e.g. "1 kg + 2 lb"
}

public sealed class Suggestion
{
    public Unit Unit = null!;
    public string Typed = "";   // the part of the query that stays unchanged (number + source unit)
}

public sealed class EvalResult
{
    public List<Conversion> Conversions { get; } = new();
    public List<(string NumberText, Unit Unit)> UnitSuggestions { get; } = new();
}

public static class Engine
{
    const int MaxList = 20;

    static readonly HashSet<string> Sep = new(StringComparer.OrdinalIgnoreCase) { "in", "to", "nach", "as", "als", "into", "zu" };

    static readonly Regex NumRx = new(@"^\s*([+-]?(?:\d[\d.,]*|[.,]\d+)(?:[eE][+-]?\d+)?)\s*(.*?)\s*$", RegexOptions.Compiled | RegexOptions.Singleline);
    static readonly Regex ArrowRx = new(@"\s*(?:->|=>|→|=)\s*", RegexOptions.Compiled);

    public static bool TryParseNumber(string s, out double value)
    {
        value = 0;
        s = s.Trim();
        string exp = "";
        var ei = s.IndexOfAny(new[] { 'e', 'E' });
        if (ei > 0) { exp = s.Substring(ei); s = s.Substring(0, ei); }

        int commas = s.Count(c => c == ','), dots = s.Count(c => c == '.');
        if (commas > 0 && dots > 0)
        {
            var dec = s.LastIndexOf(',') > s.LastIndexOf('.') ? ',' : '.';
            var th = dec == ',' ? '.' : ',';
            s = s.Replace(th.ToString(), "").Replace(dec, '.');
        }
        else if (commas > 1) s = s.Replace(",", "");
        else if (commas == 1) s = s.Replace(',', '.');
        else if (dots > 1) s = s.Replace(".", "");

        return double.TryParse(s + exp, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
               && !double.IsNaN(value) && !double.IsInfinity(value);
    }

    /// <param name="global">true when triggered without action keyword: only accept the strict "number unit in unit" form.</param>
    public static EvalResult Evaluate(string input, bool global, Registry reg)
    {
        var res = new EvalResult();
        input = input.Trim();
        if (input.Length == 0) return res;

        // "1 kg + 2 lb [in g]" -> sum of several terms
        if (TryEvaluateSum(input, global, reg, res)) return res;

        double val;
        string numText, rest;
        var m = NumRx.Match(input);
        if (m.Success && TryParseNumber(m.Groups[1].Value, out val))
        {
            numText = m.Groups[1].Value.Trim();
            rest = m.Groups[2].Value;
        }
        else if (!global)
        {
            val = 1; numText = "1"; rest = input;     // "cv km in mi" = 1 km in mi
        }
        else return res;

        rest = ArrowRx.Replace(rest, " to ").Trim();
        if (rest.Length == 0) return res;

        var tokens = rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        // "5 m in" -> user is still typing the separator
        if (tokens.Count >= 2 && Sep.Contains(tokens[^1]) && !global)
            tokens.RemoveAt(tokens.Count - 1);

        // 1) source + target
        Unit? prefixSource = null;
        string prefixText = "";
        for (int k = 1; k < tokens.Count; k++)
        {
            var left = string.Concat(tokens.Take(k));
            var from = reg.Find(left);
            if (from.Count == 0) continue;

            var rightTokens = tokens.Skip(k).ToList();
            var variants = new List<List<string>>();
            if (Sep.Contains(rightTokens[0]) && rightTokens.Count > 1) variants.Add(rightTokens.Skip(1).ToList());
            if (!global) variants.Add(rightTokens);

            foreach (var v in variants)
            {
                var right = string.Concat(v);
                var to = reg.Find(right);
                if (to.Count > 0)
                {
                    foreach (var f in from)
                    {
                        var t = to.FirstOrDefault(x => x.Category == f.Category);
                        if (t != null)
                        {
                            Add(res, val, f, t);
                            return res;
                        }
                    }
                }
                else if (!global && prefixSource == null)
                {
                    foreach (var f in from)
                        if (reg.Prefix(right, f.Category).Count > 0) { prefixSource = f; prefixText = right; break; }
                }
            }
        }

        if (global)
        {
            // "100 usd" / "5 km" without keyword: show up to 8 other units of the category
            var src = reg.Find(string.Concat(tokens));
            if (src.Count > 0)
            {
                var f = src[0];
                foreach (var t in reg.InCategory(f.Category).Where(u => u != f))
                    Add(res, val, f, t);
                if (!f.IsCurrency && val != 0)
                {
                    var sorted = res.Conversions.OrderBy(c => Magnitude(c.Output)).ToList();
                    res.Conversions.Clear();
                    res.Conversions.AddRange(sorted);
                }
                if (res.Conversions.Count > 8) res.Conversions.RemoveRange(8, res.Conversions.Count - 8);
            }
            return res;
        }

        if (prefixSource != null)
        {
            foreach (var t in reg.Prefix(prefixText, prefixSource.Category).Where(u => u != prefixSource).Take(MaxList))
                Add(res, val, prefixSource, t);
            if (res.Conversions.Count > 0) return res;
        }

        // 2) source only -> all units of its category
        var all = string.Concat(tokens);
        var single = reg.Find(all);
        if (single.Count > 0)
        {
            var f = single[0];
            foreach (var t in reg.InCategory(f.Category).Where(u => u != f))
                Add(res, val, f, t);
            if (!f.IsCurrency && val != 0)   // most readable magnitudes first (currencies keep their preferred order)
            {
                var sorted = res.Conversions.OrderBy(c => Magnitude(c.Output)).ToList();
                res.Conversions.Clear();
                res.Conversions.AddRange(sorted);
            }
            if (res.Conversions.Count > MaxList) res.Conversions.RemoveRange(MaxList, res.Conversions.Count - MaxList);
            return res;
        }

        // 3) still typing the unit -> suggestions
        foreach (var u in reg.Prefix(all).Take(10))
            res.UnitSuggestions.Add((numText, u));
        return res;
    }

    // ---------- sums of terms with different units ----------

    /// <summary>Splits "1 kg + 2 lb - 3 g" at the +/- that are followed by a number. Returns null when there is no operator.</summary>
    static List<(char Op, string Text)>? SplitTerms(string s)
    {
        var parts = new List<(char, string)>();
        char op = '+';
        int start = 0;
        for (int i = 1; i < s.Length; i++)
        {
            char c = s[i];
            if (c != '+' && c != '-') continue;
            if (i >= 2 && (s[i - 1] == 'e' || s[i - 1] == 'E') && char.IsDigit(s[i - 2])) continue;   // exponent: 1e-5
            int p = i - 1;
            while (p >= 0 && s[p] == ' ') p--;
            if (p < 0 || s[p] == '+' || s[p] == '-') continue;
            int n = i + 1;
            while (n < s.Length && s[n] == ' ') n++;
            if (n >= s.Length || !(char.IsDigit(s[n]) || ((s[n] == '.' || s[n] == ',') && n + 1 < s.Length && char.IsDigit(s[n + 1])))) continue;
            parts.Add((op, s.Substring(start, i - start).Trim()));
            op = c;
            start = i + 1;
        }
        if (parts.Count == 0) return null;
        parts.Add((op, s.Substring(start).Trim()));
        return parts;
    }

    static bool TryEvaluateSum(string input, bool global, Registry reg, EvalResult res)
    {
        input = ArrowRx.Replace(input, " to ").Trim();
        var tokens = input.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        // candidate splits: no target first (so "1 in + 2 cm" works), then at every separator word
        var splits = new List<int> { tokens.Count };
        for (int j = 1; j < tokens.Count; j++)
            if (Sep.Contains(tokens[j])) splits.Add(j);

        foreach (var j in splits)
        {
            var expr = string.Join(" ", tokens.Take(j));
            var target = j < tokens.Count ? string.Concat(tokens.Skip(j + 1)) : "";
            if (j < tokens.Count && target.Length == 0 && global) continue;
            if (TrySum(expr, target, global, reg, res)) return true;
        }
        return false;
    }

    static bool TrySum(string expr, string target, bool global, Registry reg, EvalResult res)
    {
        var parts = SplitTerms(expr);
        if (parts == null) return false;

        var terms = new List<(char Op, double Val, string NumText, List<Unit> Units)>();
        foreach (var (op, text) in parts)
        {
            var m = NumRx.Match(text);
            if (!m.Success || !TryParseNumber(m.Groups[1].Value, out var v)) return false;
            var unitText = m.Groups[2].Value.Replace(" ", "");
            if (unitText.Length == 0) return false;
            var us = reg.Find(unitText);
            if (us.Count == 0) return false;
            terms.Add((op, v, m.Groups[1].Value.Trim(), us.ToList()));
        }

        foreach (var f in terms[0].Units)
        {
            if (f.Category == "temperature") continue;   // offset scales cannot be added
            var chosen = new List<Unit> { f };
            bool ok = true;
            for (int i = 1; i < terms.Count && ok; i++)
            {
                var u = terms[i].Units.FirstOrDefault(x => x.Category == f.Category);
                if (u == null) ok = false; else chosen.Add(u);
            }
            if (!ok) continue;

            double total = 0;
            var label = new System.Text.StringBuilder();
            try
            {
                for (int i = 0; i < terms.Count; i++)
                {
                    double b = chosen[i].ToBase(terms[i].Val);
                    bool minus = terms[i].Op == '-';
                    total += minus ? -b : b;
                    if (i == 0) label.Append(minus ? "-" : "");
                    else label.Append(minus ? " − " : " + ");
                    label.Append(terms[i].NumText).Append(' ').Append(chosen[i].Symbol);
                }
            }
            catch { continue; }
            if (double.IsNaN(total) || double.IsInfinity(total)) continue;

            var outs = new List<Unit>();
            if (target.Length > 0)
            {
                var t = reg.Find(target).FirstOrDefault(x => x.Category == f.Category);
                if (t == null) continue;
                outs.Add(t);
            }
            else
            {
                outs.Add(f);
                if (!global) outs.AddRange(reg.InCategory(f.Category).Where(u => u != f));
            }

            foreach (var t in outs)
            {
                double o;
                try { o = t.FromBase(total); } catch { continue; }
                if (double.IsNaN(o) || double.IsInfinity(o)) continue;
                res.Conversions.Add(new Conversion { Input = terms[0].Val, From = f, To = t, Output = o, Label = label.ToString() });
            }
            if (!global && target.Length == 0 && !f.IsCurrency && res.Conversions.Count > 2)
            {
                var first = res.Conversions[0];
                var rest = res.Conversions.Skip(1).OrderBy(c => Magnitude(c.Output)).ToList();
                res.Conversions.Clear();
                res.Conversions.Add(first);
                res.Conversions.AddRange(rest);
            }
            if (res.Conversions.Count > MaxList) res.Conversions.RemoveRange(MaxList, res.Conversions.Count - MaxList);
            return res.Conversions.Count > 0;
        }
        return false;
    }

    static double Magnitude(double v) => v == 0 ? 99 : Math.Abs(Math.Log10(Math.Abs(v)) - 0.5);

    static void Add(EvalResult res, double val, Unit from, Unit to)
    {
        double o;
        try { o = to.FromBase(from.ToBase(val)); } catch { return; }
        if (double.IsNaN(o) || double.IsInfinity(o)) return;
        res.Conversions.Add(new Conversion { Input = val, From = from, To = to, Output = o });
    }

    // ---------- formatting ----------

    public static string Format(double v, Unit unit, int significant, bool grouping)
    {
        var ci = CultureInfo.CurrentCulture;
        if (v == 0) return "0";
        double a = Math.Abs(v);
        if (a >= 1e15 || a < 1e-9) return v.ToString("0.######E+0", ci);

        string baseFmt = grouping ? "#,0" : "0";
        int dec;
        string fmt;
        if (unit.IsCurrency)
        {
            dec = a >= 1 ? 2 : (int)Math.Min(12, 3 - Math.Floor(Math.Log10(a)));
            fmt = baseFmt + ".00" + new string('#', Math.Max(0, dec - 2));
        }
        else
        {
            dec = (int)Math.Clamp(significant - 1 - Math.Floor(Math.Log10(a)), 0, 15);
            fmt = dec > 0 ? baseFmt + "." + new string('#', dec) : baseFmt;
        }
        var s = v.ToString(fmt, ci);
        return s == "-0" ? "0" : s;
    }
}
