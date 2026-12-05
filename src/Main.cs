using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Flow.Launcher.Plugin;

namespace ConvertPlugin;

public class Settings
{
    public int SignificantDigits { get; set; } = 8;
    public bool Grouping { get; set; } = true;
    /// <summary>Hours between automatic rate refreshes; 0 = never.</summary>
    public int RefreshHours { get; set; } = 12;
    /// <summary>Convert also without action keyword (global search).</summary>
    public bool GlobalSearch { get; set; } = true;
}

sealed class ResultInfo
{
    public string Value = "";
    public string WithUnit = "";
    public string Expression = "";
}

public class Main : IAsyncPlugin, IContextMenu, ISettingProvider
{
    PluginInitContext ctx = null!;
    Settings settings = new();
    CurrencyService currency = null!;
    volatile Registry registry = new(UnitData.Static());
    string keyword = "cv";

    public Task InitAsync(PluginInitContext context)
    {
        ctx = context;
        settings = ctx.API.LoadSettingJsonStorage<Settings>();
        settings.SignificantDigits = Math.Clamp(settings.SignificantDigits, 3, 12);
        if (ctx.CurrentPluginMetadata.ActionKeywords?.Count > 0)
            keyword = ctx.CurrentPluginMetadata.ActionKeywords.FirstOrDefault(k => k != "*") ?? "cv";

        if (settings.RefreshHours < 0) settings.RefreshHours = 12;
        currency = new CurrencyService(ctx.CurrentPluginMetadata.PluginCacheDirectoryPath) { MaxAgeHours = settings.RefreshHours };
        currency.Updated += Rebuild;
        Rebuild();
        currency.RefreshIfStale();
        return Task.CompletedTask;
    }

    void Rebuild()
    {
        var units = new List<Unit>(UnitData.Static());
        if (currency.Current != null) units.AddRange(UnitData.Currencies(currency.Current.Rates));
        registry = new Registry(units);
    }

    public Task<List<Result>> QueryAsync(Query query, CancellationToken token)
    {
        var results = new List<Result>();
        bool global = string.IsNullOrEmpty(query.ActionKeyword);
        var search = query.Search.Trim();

        if (global && !settings.GlobalSearch) return Task.FromResult(results);

        currency.RefreshIfStale();

        if (search.Length == 0)
        {
            if (!global) results.Add(Hint(Loc.T("Einheiten umrechnen", "Convert units"),
                Loc.T("Beispiele: 5 km in mi · 180 cm ft · 100 f c · 50 usd eur", "Examples: 5 km in mi · 180 cm ft · 100 f c · 50 usd eur")));
            return Task.FromResult(results);
        }

        var eval = Engine.Evaluate(search, global, registry);
        int score = 1000;

        foreach (var c in eval.Conversions)
        {
            token.ThrowIfCancellationRequested();
            results.Add(MakeResult(c, score--));
        }

        foreach (var (num, u) in eval.UnitSuggestions)
        {
            var text = $"{keyword} {num} {u.Symbol}";
            results.Add(new Result
            {
                Title = $"{num} {u.Symbol}",
                SubTitle = Loc.Category(u.Category),
                IcoPath = ctx.CurrentPluginMetadata.IcoPath,
                Score = score--,
                AutoCompleteText = text,
                Action = _ => { ctx.API.ChangeQuery(text, true); return false; }
            });
        }

        if (results.Count == 0 && !global)
        {
            var sub = Loc.T("Beispiel: 5 km in mi", "Example: 5 km in mi");
            if (currency.Current == null)
                sub += " · " + Loc.T("Währungskurse sind (noch) nicht geladen", "currency rates are not loaded (yet)");
            results.Add(Hint(Loc.T("Keine Umrechnung gefunden", "No conversion found"), sub));
        }
        return Task.FromResult(results);
    }

    Result Hint(string title, string sub) => new()
    {
        Title = title,
        SubTitle = sub,
        IcoPath = ctx.CurrentPluginMetadata.IcoPath,
        Score = 0
    };

    Result MakeResult(Conversion c, int score)
    {
        int sig = settings.SignificantDigits;
        var shown = Engine.Format(c.Output, c.To, sig, settings.Grouping);
        var plain = Engine.Format(c.Output, c.To, sig, false);
        var inText = c.Label ?? $"{Engine.Format(c.Input, c.From, 12, settings.Grouping)} {c.From.Symbol}";

        var sub = $"{Loc.Category(c.To.Category)} · {inText} = {shown} {c.To.Symbol}";
        if (c.To.IsCurrency && currency.Current != null && currency.Current.Date.Length > 0)
            sub += $" · {Loc.T("Kurs vom", "rate of")} {currency.Current.Date}";

        var info = new ResultInfo
        {
            Value = plain,
            WithUnit = $"{plain} {c.To.Symbol}",
            Expression = $"{inText} = {shown} {c.To.Symbol}"
        };

        return new Result
        {
            Title = $"{shown} {c.To.Symbol}",
            SubTitle = sub,
            IcoPath = ctx.CurrentPluginMetadata.IcoPath,
            Score = score,
            ContextData = info,
            Action = _ => { ctx.API.CopyToClipboard(info.Value, false, true); return true; }
        };
    }

    public List<Result> LoadContextMenus(Result selectedResult)
    {
        var list = new List<Result>();
        if (selectedResult.ContextData is not ResultInfo i) return list;

        list.Add(CopyItem(Loc.T("Wert kopieren", "Copy value"), i.Value));
        list.Add(CopyItem(Loc.T("Wert mit Einheit kopieren", "Copy value with unit"), i.WithUnit));
        list.Add(CopyItem(Loc.T("Rechnung kopieren", "Copy expression"), i.Expression));
        return list;
    }

    Result CopyItem(string title, string text) => new()
    {
        Title = title,
        SubTitle = text,
        IcoPath = ctx.CurrentPluginMetadata.IcoPath,
        Action = _ => { ctx.API.CopyToClipboard(text, false, true); return true; }
    };

    // ---------- settings page ----------

    public Control CreateSettingPanel()
    {
        var panel = new StackPanel { Margin = new Thickness(12) };

        var digits = new TextBox { Text = settings.SignificantDigits.ToString(CultureInfo.InvariantCulture), Width = 60, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 12) };
        digits.LostFocus += (_, _) =>
        {
            if (int.TryParse(digits.Text, out var n)) settings.SignificantDigits = Math.Clamp(n, 3, 12);
            digits.Text = settings.SignificantDigits.ToString(CultureInfo.InvariantCulture);
            ctx.API.SaveSettingJsonStorage<Settings>();
        };
        panel.Children.Add(new TextBlock { Text = Loc.T("Signifikante Stellen (3–12)", "Significant digits (3–12)") });
        panel.Children.Add(digits);

        var grouping = new CheckBox { Content = Loc.T("Tausendertrennzeichen anzeigen", "Show thousands separator"), IsChecked = settings.Grouping, Margin = new Thickness(0, 0, 0, 16) };
        grouping.Click += (_, _) => { settings.Grouping = grouping.IsChecked == true; ctx.API.SaveSettingJsonStorage<Settings>(); };
        panel.Children.Add(grouping);

        var globalSearch = new CheckBox { Content = Loc.T("Auch ohne Schlüsselwort umrechnen (globale Suche)", "Also convert without keyword (global search)"), IsChecked = settings.GlobalSearch, Margin = new Thickness(0, 0, 0, 16) };
        globalSearch.Click += (_, _) => { settings.GlobalSearch = globalSearch.IsChecked == true; ctx.API.SaveSettingJsonStorage<Settings>(); };
        panel.Children.Add(globalSearch);

        panel.Children.Add(new TextBlock { Text = Loc.T("Kurse automatisch aktualisieren", "Refresh rates automatically") });
        var options = new[]
        {
            (Hours: 6, Label: Loc.T("alle 6 Stunden", "every 6 hours")),
            (Hours: 12, Label: Loc.T("alle 12 Stunden", "every 12 hours")),
            (Hours: 24, Label: Loc.T("alle 24 Stunden", "every 24 hours")),
            (Hours: 0, Label: Loc.T("nie (nur manuell)", "never (manual only)"))
        };
        var interval = new ComboBox { Width = 200, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 4, 0, 16) };
        foreach (var o in options) interval.Items.Add(o.Label);
        var idx = Array.FindIndex(options, o => o.Hours == settings.RefreshHours);
        interval.SelectedIndex = idx >= 0 ? idx : 1;
        interval.SelectionChanged += (_, _) =>
        {
            if (interval.SelectedIndex < 0) return;
            settings.RefreshHours = options[interval.SelectedIndex].Hours;
            currency.MaxAgeHours = settings.RefreshHours;
            ctx.API.SaveSettingJsonStorage<Settings>();
        };
        panel.Children.Add(interval);

        var status = new TextBlock { Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap };
        void ShowStatus() => status.Text = currency.Current == null
            ? Loc.T("Währungskurse: nicht geladen", "Currency rates: not loaded")
            : Loc.T("Währungskurse vom ", "Currency rates of ") + currency.Current.Date + " (ECB)";
        ShowStatus();

        var btn = new Button { Content = Loc.T("Kurse jetzt aktualisieren", "Refresh rates now"), HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(12, 4, 12, 4) };
        btn.Click += async (_, _) =>
        {
            btn.IsEnabled = false;
            var ok = await currency.RefreshAsync();
            ShowStatus();
            if (!ok) status.Text += " – " + Loc.T("Aktualisierung fehlgeschlagen", "refresh failed");
            btn.IsEnabled = true;
        };
        panel.Children.Add(btn);
        panel.Children.Add(status);

        panel.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 16, 0, 0),
            Opacity = 0.7,
            Text = "Convert 1.0.0 · " + Loc.T("Entwickler", "Developer") + ": Ali Naderi · https://digitalent.dev"
        });
        return new UserControl { Content = panel };
    }
}
