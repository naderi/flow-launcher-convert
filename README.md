# Convert

**English** | [Deutsch](README.de.md)

A plugin for [Flow Launcher](https://www.flowlauncher.com) that converts units and currencies right in the search box.

![Convert in Flow Launcher](docs/screenshot.png)

- Type `cv 5 km in mi` and get `3.106856 mi`; press **Enter** to copy the value
- 15 categories: length, area, volume, mass, temperature, time, speed, pressure, energy, power, data, angle, force, frequency, fuel economy – plus **currencies** with daily ECB exchange rates
- Unit names in English and German (`mile`, `meile`, `mi`), decimal comma or point
- Works without the keyword too (global search), e.g. `5km in mi` or `100 usd`; can be switched off in the settings
- Calculates with mixed units: `cv 1 kg + 2 lb` or `1 kg + 2 lb in g` (also without keyword)
- Shows all other units of a category when you give only the source unit (`cv 5 km`), sorted by readable size
- Suggestions while you type a unit (`cv 5 k`)
- Currency rates are cached and refreshed in the background, so conversions also work offline with the last known rates

## Download

- **[Latest release](https://github.com/naderi/flow-launcher-convert/releases/latest)** – download `Flow.Launcher.Plugin.Convert.zip` and unpack it into a folder `Convert` inside Flow Launcher's `UserData\Plugins` folder (Settings → About → *Open settings folder*), then restart Flow Launcher.
- Or install it from the Flow Launcher Plugin Store (`pm install Convert`) once it is listed there.

## Using it

| You type | You get |
|---|---|
| `cv 5 km in mi` | 5 km in miles |
| `cv 180cm ft` | the separator is optional |
| `cv 100 f c` | 100 °F in °C |
| `cv 50 usd eur` | currencies, with the date of the rate |
| `cv 8 l/100km mpg` | fuel economy |
| `cv 5 km` | 5 km in all other length units |
| `cv km in mi` | no number means 1 |
| `cv 1 kg + 2 lb in g` | sums and differences of different units of one category |
| `5km in mi` | without keyword: *number unit* **in** *unit*, sums, and a single unit (`5 km`, `100 usd`) lists up to 8 other units |

- **Enter** copies the value; the context menu (**Shift+Enter**) also copies the value with unit or the whole expression
- Separators: `in`, `to`, `nach`, `as`, `als`, `->`, `=`
- Units can be written as symbol or name, in any case, e.g. `kWh`, `kilowattstunde`, `°F`, `fahrenheit`, `m2`, `m²`

## Settings

In Flow Launcher's plugin settings:

- **Significant digits** (3–12) of the results
- **Thousands separator** on or off
- **Convert without keyword** (global search) on or off
- **Refresh rates automatically** every 6, 12 or 24 hours, or never
- **Refresh rates now** for the currency rates

The action keyword `cv` can be changed in Flow Launcher's plugin settings.

## Currency rates

Rates come from the European Central Bank via [frankfurter.dev](https://frankfurter.dev) (about 30 currencies, updated on working days). Only the rates are downloaded; nothing about you or your queries is sent. They are meant for everyday estimates, not for financial transactions.

## License

Freeware – free to use, but **not for sale**. See [LICENSE](LICENSE).

## Support

If Convert saves you time, you can support its development on Ko‑fi. ☕

<a href='https://ko-fi.com/N7N123QIX0' target='_blank'><img height='36' style='border:0px;height:36px;' src='https://storage.ko-fi.com/cdn/kofi2.png?v=6' border='0' alt='Buy Me a Coffee at ko-fi.com' /></a>

---

© 2026 [Ali Naderi](https://github.com/naderi) · [digitalent.dev](https://digitalent.dev/en/)
