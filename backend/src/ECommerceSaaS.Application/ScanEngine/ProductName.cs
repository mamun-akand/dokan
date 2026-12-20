using System.Globalization;
using System.Text.RegularExpressions;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// A product name taken apart: its pack size in one unit ("1Ltr." and "1000 ml" are both 1000ml),
/// and its words in lower case without the size, so "RADHUNI Chilli 50g" and "Radhuni Chilli Powder 50 gm"
/// can be compared.
/// </summary>
public sealed partial class ProductName
{
    private static readonly Dictionary<string, (string Unit, decimal Factor)> Units = new(StringComparer.OrdinalIgnoreCase)
    {
        ["g"] = ("g", 1), ["gm"] = ("g", 1), ["gms"] = ("g", 1), ["gram"] = ("g", 1), ["grams"] = ("g", 1), ["gr"] = ("g", 1),
        ["kg"] = ("g", 1000), ["kgs"] = ("g", 1000),
        ["ml"] = ("ml", 1), ["l"] = ("ml", 1000), ["ltr"] = ("ml", 1000), ["lt"] = ("ml", 1000), ["ltrs"] = ("ml", 1000),
        ["litre"] = ("ml", 1000), ["liter"] = ("ml", 1000), ["lit"] = ("ml", 1000),
        ["pc"] = ("pc", 1), ["pcs"] = ("pc", 1), ["piece"] = ("pc", 1), ["pieces"] = ("pc", 1), ["s"] = ("pc", 1),
    };

    // Words that say nothing about which product it is.
    private static readonly HashSet<string> Filler = new(StringComparer.OrdinalIgnoreCase)
    {
        "and", "with", "the", "of", "for", "new", "pack", "pkt", "packet", "combo", "free", "buy", "get", "off",
        "poly", "bogof",
    };

    // Shorthand in supplier lists, written out so it meets the shop's full words:
    // "Inst.Full Cream", "I.f.c.m.p", "Ifcmp", "(P.Bag)", "T.Bags", "HF.Solution", "A.Dandruff".
    private static readonly (Regex Pattern, string Written)[] Shorthand =
    [
        (new Regex(@"\bi\.?\s?f\.?\s?c\.?\s?m\.?\s?p\b\.?", RegexOptions.IgnoreCase), " instant full cream milk powder "),
        (new Regex(@"\bf\.?\s?c\.?\s?m\.?\s?p\b\.?", RegexOptions.IgnoreCase), " full cream milk powder "),
        (new Regex(@"\binst\b\.?", RegexOptions.IgnoreCase), " instant "),
        (new Regex(@"\bpwd\b\.?", RegexOptions.IgnoreCase), " powder "),
        (new Regex(@"\bp\.\s?bag", RegexOptions.IgnoreCase), " poly bag "),
        (new Regex(@"\bt\.\s?bags?\b", RegexOptions.IgnoreCase), " tea bag "),
        (new Regex(@"\bhf\b\.?", RegexOptions.IgnoreCase), " hair fall "),
        (new Regex(@"\ba\.\s?dandruff", RegexOptions.IgnoreCase), " anti dandruff "),
    ];

    // The same word in another form.
    private static readonly Dictionary<string, string> SameWord = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cleaning"] = "cleaner",
    };

    // "475±25ml", "180(±)10ml", "125g ± 25g", "500+/-20g": the pack is the first amount; the rest is how
    // far it may vary, kept so 170 ml and "180±10ml" can be the same bottle.
    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*([a-z]*)\s*(?:\(\s*±\s*\)|±|\+/-)\s*(\d+(?:\.\d+)?)\s*([a-z]*)", RegexOptions.IgnoreCase)]
    private static partial Regex PlusMinusPattern();

    // Not straight after a letter or digit, so "B3 G1 Free" is no 3g - but "5X20g" still reads 20g.
    [GeneratedRegex(@"(?<![a-wyz0-9.])(\d+(?:\.\d+)?)\s*(kgs?|gms?|grams?|gr|g|ml|ltrs?|lt|litre|liter|lit|l|pcs|pc|pieces|piece|s)(?![a-z])", RegexOptions.IgnoreCase)]
    private static partial Regex SizePattern();

    [GeneratedRegex(@"[a-z0-9]+", RegexOptions.IgnoreCase)]
    private static partial Regex WordPattern();

    public string Text { get; }

    /// <summary>"500g", "1000ml", "10pc" - null when the name carries no size.</summary>
    public string? Size { get; }

    /// <summary>The size's amount in its unit (500 for "500g") and how far it may vary (the ± part), same unit.</summary>
    public decimal? SizeAmount { get; }

    public string? SizeUnit { get; }

    public decimal SizeTolerance { get; }

    public IReadOnlyList<string> Words { get; }

    private ProductName(string text, string? size, decimal? amount, string? unit, decimal tolerance, IReadOnlyList<string> words)
    {
        Text = text;
        Size = size;
        SizeAmount = amount;
        SizeUnit = unit;
        SizeTolerance = tolerance;
        Words = words;
    }

    /// <summary>The same pack size: same unit, and the amounts within the ± either name states.</summary>
    public static bool SameSize(ProductName a, ProductName b) =>
        a.SizeUnit == b.SizeUnit
        && a.SizeAmount is { } x && b.SizeAmount is { } y
        && Math.Abs(x - y) <= Math.Max(a.SizeTolerance, b.SizeTolerance);

    // Supplier lists mark a product they stopped with "X-" in front and "(B)"/"(Block)" behind, and cut names at
    // 40 characters ("...Shampoo 360m(B", "...Spray 150ml ("). Real brands that start with X- keep it.
    [GeneratedRegex(@"^X-(?!(?:men|tra|mini|pert)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex StoppedMarkPattern();

    [GeneratedRegex(@"\s*\((?:blocked|block|b)?\)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex BlockedMarkPattern();

    // A size glued to the word before it ("Shampoo100ml", "Cookies141gm") or after it ("226gUS").
    [GeneratedRegex(@"(?<=[A-Za-z]{3})(?=\d+(?:\.\d+)?\s*(?:kgs?|gms?|g|ml|ltrs?|lt|l)\b)", RegexOptions.IgnoreCase)]
    private static partial Regex SizeGluedAfterWordPattern();

    [GeneratedRegex(@"(?<=\d(?:gm|g|ml|kg|L|l))(?=[A-Z]{2,})")]
    private static partial Regex SizeGluedBeforeWordPattern();

    /// <summary>The name without supplier-list marks and with glued sizes set apart:
    /// "X-Basils Duplex Cookies141gm(B)" is "Basils Duplex Cookies 141gm".</summary>
    public static string Clean(string? name)
    {
        var text = Regex.Replace((name ?? string.Empty).Replace('`', '\''), @"\s+", " ").Trim();
        text = StoppedMarkPattern().Replace(text, string.Empty);
        text = BlockedMarkPattern().Replace(text, string.Empty);
        text = SizeGluedAfterWordPattern().Replace(text, " ");
        text = SizeGluedBeforeWordPattern().Replace(text, " ");
        return text.Trim();
    }

    public static ProductName Parse(string? name)
    {
        var text = Clean(name);
        string? size = null;
        decimal? sizeAmount = null;
        string? sizeUnit = null;
        decimal tolerance = 0;

        // "475±25ml" reads as 475 ml, give or take 25.
        decimal? plusMinus = null;
        var working = PlusMinusPattern().Replace(text, m =>
        {
            // The unit may sit before the ± ("125g ± 25g") or only after it ("475±25ml").
            plusMinus = decimal.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            var unit = m.Groups[2].Value.Length > 0 ? m.Groups[2].Value : m.Groups[4].Value;
            return m.Groups[1].Value + unit;
        });

        foreach (var (pattern, written) in Shorthand)
        {
            working = pattern.Replace(working, written);
        }

        var withoutSize = working;

        // The last size wins: "5X20g" is sold as the 20g sachet line, "Oil 5Ltr." as 5 litres.
        var sizes = SizePattern().Matches(working);

        if (sizes.Count > 0)
        {
            var last = sizes[^1];
            var amount = decimal.Parse(last.Groups[1].Value, CultureInfo.InvariantCulture);
            var (unit, factor) = Units[last.Groups[2].Value];
            sizeAmount = amount * factor;
            sizeUnit = unit;
            tolerance = (plusMinus ?? 0) * factor;
            size = sizeAmount.Value.ToString("0.###", CultureInfo.InvariantCulture) + unit;
            withoutSize = SizePattern().Replace(working, " ");
        }

        var words = (from Match m in WordPattern().Matches(withoutSize)
                     let lower = m.Value.ToLowerInvariant()
                     let word = SameWord.TryGetValue(lower, out var same) ? same : Stem(lower)
                     where word.Length > 1 && !Filler.Contains(word)
                     select word).Distinct().ToList();

        return new ProductName(text, size, sizeAmount, sizeUnit, tolerance, words);
    }

    /// <summary>"Spices" and "SPICE" are the same word for matching.</summary>
    public static string Stem(string word) =>
        word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss") ? word[..^1] : word;

    /// <summary>
    /// The name as we would write it: shouting words in title case, the size spelled our way
    /// ("RADHUNI Beef Masala 25Gm" -> "Radhuni Beef Masala 25g", "Oil 1Ltr." -> "Oil 1L").
    /// Short capitals such as ACI stay: they are usually initials.
    /// </summary>
    public static string Tidy(string? name)
    {
        var text = Clean(name);

        text = SizePattern().Replace(text, m =>
        {
            var amount = m.Groups[1].Value;
            var unit = Units[m.Groups[2].Value].Unit;
            var factor = Units[m.Groups[2].Value].Factor;
            var written = factor == 1000 ? (unit == "g" ? "kg" : "L") : unit;
            return amount + written;
        });

        text = Regex.Replace(text, @"(?<=\d(?:kg|g|ml|L|pc))\.", string.Empty);

        var words = text.Split(' ').Select(w => w.Length > 3 && w.All(c => !char.IsLetter(c) || char.IsUpper(c)) && w.Any(char.IsLetter)
            ? char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant()
            : w);

        return string.Join(' ', words);
    }
}
