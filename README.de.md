# Convert

[English](README.md) | **Deutsch**

Ein Plugin für [Flow Launcher](https://www.flowlauncher.com), das Einheiten und Währungen direkt im Suchfeld umrechnet.

![Convert in Flow Launcher](docs/screenshot.png)

- `cv 5 km in mi` eingeben und `3,106856 mi` erhalten; mit **Enter** wird der Wert kopiert
- 15 Kategorien: Länge, Fläche, Volumen, Masse, Temperatur, Zeit, Geschwindigkeit, Druck, Energie, Leistung, Daten, Winkel, Kraft, Frequenz, Verbrauch – dazu **Währungen** mit täglichen EZB-Kursen
- Einheitennamen auf Deutsch und Englisch (`mile`, `meile`, `mi`), Dezimalkomma oder -punkt
- Funktioniert auch ohne Aktionswort (globale Suche), z. B. `5km in mi` oder `100 usd`; in den Einstellungen abschaltbar
- Rechnet mit gemischten Einheiten: `cv 1 kg + 2 lb` oder `1 kg + 2 lb in g` (auch ohne Aktionswort)
- Zeigt bei nur einer Quelleinheit alle anderen Einheiten der Kategorie (`cv 5 km`), nach lesbarer Größe sortiert
- Vorschläge, während du eine Einheit tippst (`cv 5 k`)
- Währungskurse werden zwischengespeichert und im Hintergrund aktualisiert, die Umrechnung klappt daher auch offline mit den letzten Kursen

## Download

- **[Neueste Version](https://github.com/naderi/flow-launcher-convert/releases/latest)** – `Flow.Launcher.Plugin.Convert.zip` herunterladen und in einen Ordner `Convert` im Ordner `UserData\Plugins` von Flow Launcher entpacken (Einstellungen → Info → *Einstellungsordner öffnen*), danach Flow Launcher neu starten.
- Oder aus dem Plugin Store von Flow Launcher installieren (`pm install Convert`), sobald es dort gelistet ist.

## Benutzung

| Eingabe | Ergebnis |
|---|---|
| `cv 5 km in mi` | 5 km in Meilen |
| `cv 180cm ft` | das Trennwort ist optional |
| `cv 100 f c` | 100 °F in °C |
| `cv 50 usd eur` | Währungen, mit Datum des Kurses |
| `cv 8 l/100km mpg` | Verbrauch |
| `cv 5 km` | 5 km in allen anderen Längeneinheiten |
| `cv km in mi` | ohne Zahl gilt 1 |
| `cv 1 kg + 2 lb in g` | Summen und Differenzen verschiedener Einheiten einer Kategorie |
| `5km in mi` | ohne Aktionswort: *Zahl Einheit* **in** *Einheit*, Summen, und eine einzelne Einheit (`5 km`, `100 usd`) zeigt bis zu 8 andere Einheiten |

- **Enter** kopiert den Wert; das Kontextmenü (**Umschalt+Enter**) kopiert auch den Wert mit Einheit oder die ganze Rechnung
- Trennwörter: `in`, `to`, `nach`, `as`, `als`, `->`, `=`
- Einheiten als Symbol oder Name, in beliebiger Schreibweise, z. B. `kWh`, `kilowattstunde`, `°F`, `fahrenheit`, `m2`, `m²`

## Einstellungen

In den Plugin-Einstellungen von Flow Launcher:

- **Signifikante Stellen** (3–12) der Ergebnisse
- **Tausendertrennzeichen** an oder aus
- **Ohne Aktionswort umrechnen** (globale Suche) an oder aus
- **Kurse automatisch aktualisieren** alle 6, 12 oder 24 Stunden oder nie
- **Kurse jetzt aktualisieren** für die Währungskurse

Das Aktionswort `cv` lässt sich in den Plugin-Einstellungen von Flow Launcher ändern.

## Währungskurse

Die Kurse stammen von der Europäischen Zentralbank über [frankfurter.dev](https://frankfurter.dev) (rund 30 Währungen, werktags aktualisiert). Es werden nur die Kurse heruntergeladen; über dich oder deine Eingaben wird nichts gesendet. Sie sind für Überschlagsrechnungen gedacht, nicht für Finanzgeschäfte.

## Lizenz

Freeware – frei nutzbar, aber **nicht zum Verkauf**. Siehe [LICENSE](LICENSE).

## Unterstützung

Wenn Convert dir Zeit spart, kannst du die Entwicklung auf Ko‑fi unterstützen. ☕

<a href='https://ko-fi.com/N7N123QIX0' target='_blank'><img height='36' style='border:0px;height:36px;' src='https://storage.ko-fi.com/cdn/kofi2.png?v=6' border='0' alt='Buy Me a Coffee at ko-fi.com' /></a>

---

© 2026 [Ali Naderi](https://github.com/naderi) · [digitalent.dev](https://digitalent.dev/de/)
