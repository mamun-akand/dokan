namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Which of our items a reference product's name describes. Plain word overlap, with two hard rules:
/// a different pack size is never the same product, and at least one real word must be shared.
/// </summary>
public static class NameMatcher
{
    public const double Threshold = 0.45;

    // What kind of thing or pack it is, shared by many products - not what tells one from another.
    internal static readonly HashSet<string> Generic = new(StringComparer.OrdinalIgnoreCase)
    {
        "tea", "bag", "powder", "milk", "soap", "shampoo", "conditioner", "liquid", "oil", "cleaner", "spray",
        "refill", "bar", "box", "bottle", "jar", "pouch", "foil", "tin", "instant", "full", "cream", "lotion",
        "gel", "detergent", "can", "sachet",
    };

    /// <summary>
    /// Two neighbouring words written as one on the other side ("best leaf" / "bestleaf") become that one word.
    /// </summary>
    private static List<string> JoinSplitWords(List<string> words, ICollection<string> other)
    {
        var joined = new List<string>(words.Count);
        for (var i = 0; i < words.Count; i++)
        {
            if (i + 1 < words.Count && !other.Contains(words[i]) && !other.Contains(words[i + 1]) && other.Contains(words[i] + words[i + 1]))
            {
                joined.Add(words[i] + words[i + 1]);
                i++;
            }
            else
            {
                joined.Add(words[i]);
            }
        }

        return joined;
    }

    public static IReadOnlyList<ScanCandidate> Rank(ProductName reference, IEnumerable<ScanItem> items, int take = 3)
    {
        var ranked =
            from item in items
            let score = Score(reference, item)
            where score >= Threshold
            orderby score descending, item.Name
            select new ScanCandidate { Item = item, Score = Math.Round(score, 2) };

        return ranked.Take(take).ToList();
    }

    /// <summary>
    /// The same, when the source knows the pack under several names (two supplier codes, or a cleaned-up
    /// English name beside the raw one): each of our items keeps its best score against any of them.
    /// </summary>
    public static IReadOnlyList<ScanCandidate> Rank(IReadOnlyList<ProductName> references, IEnumerable<ScanItem> items, int take = 3)
    {
        var ranked =
            from item in items
            let score = references.Count == 0 ? 0 : references.Max(r => Score(r, item))
            where score >= Threshold
            orderby score descending, item.Name
            select new ScanCandidate { Item = item, Score = Math.Round(score, 2) };

        return ranked.Take(take).ToList();
    }

    public static double Score(ProductName reference, ScanItem item)
    {
        var ours = ProductName.Parse(item.Name);

        // 50g and 100g of the same spice are two products on two shelves - but "180±10ml" is the 170 ml bottle.
        if (reference.Size is not null && ours.Size is not null && !ProductName.SameSize(reference, ours))
        {
            return 0;
        }

        // The reference names start with the brand; ours keep it in the name or on the brand. The brand is
        // compared on its own, so "Radhuni Turmeric 50g" is not close to "Radhuni Chilli 50g" just for sharing it.
        var brand = reference.Words.FirstOrDefault();
        var ourBrandWords = ProductName.Parse(item.BrandName).Words;
        var ourWords = ours.Words.Concat(ourBrandWords).ToHashSet();
        var sameBrand = brand is not null && ourWords.Contains(brand);

        // A two-word brand ("Brooke Bond") leaves both of its words out on both sides, not just the first.
        var referenceCore = reference.Words.Where(w => w != brand && !(sameBrand && ourBrandWords.Contains(w))).ToList();
        var ourCore = ours.Words.Where(w => w != brand && !ourBrandWords.Contains(w)).ToList();

        // "Bestleaf" and "Best Leaf", "Hair Fall" and "Hairfall": one word on one side, two on the other.
        referenceCore = JoinSplitWords(referenceCore, ourCore);
        ourCore = JoinSplitWords(ourCore, referenceCore);

        var shared = referenceCore.Count(ourCore.Contains);

        if (shared == 0)
        {
            return 0;
        }

        // Both say what kind it is and they disagree - Green Tea and Tulsi Tea, Rose and Lemon - even when
        // "tea", "bag" and the size are shared. Two different products.
        var referenceOwn = referenceCore.Where(w => !Generic.Contains(w)).ToList();
        var ourOwn = ourCore.Where(w => !Generic.Contains(w)).ToList();
        if (referenceOwn.Count > 0 && ourOwn.Count > 0 && !referenceOwn.Any(ourOwn.Contains))
        {
            return 0;
        }

        var score = (double)shared / referenceCore.Union(ourCore).Count();

        if (!sameBrand)
        {
            score *= 0.4;
        }

        // Ours may have no size in the name (sold loose); a little less sure then.
        if (reference.Size is not null && ours.Size is null)
        {
            score *= 0.8;
        }

        return score;
    }
}
