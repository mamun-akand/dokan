using System.Collections.Concurrent;

namespace ECommerceSaaS.Application.Search;

/// <summary>What of an item a search looks at.</summary>
public sealed class SearchEntry
{
    public int ItemId { get; init; }
    public string Name { get; init; } = "";
    public string? NameBn { get; init; }
    public string? Code { get; init; }
    public string? Sku { get; init; }
    public string? Barcode { get; init; }
    public string? BrandName { get; init; }
    public string? BrandNameBn { get; init; }
    public string? CategoryName { get; init; }
    public string? CategoryNameBn { get; init; }
    public string? ParentCategoryName { get; init; }
    public string? ParentCategoryNameBn { get; init; }
}

public readonly record struct SearchHit(int ItemId, double Score);

/// <summary>
/// Which items a shopper means, however they typed it: Bengali, English or Banglish, with spelling
/// mistakes. Each word of the search is tried against each item's names from the strictest match to
/// the loosest - same word, a word it starts, one that sounds the same, one it is a slip away from -
/// and against the words that mean the same (<see cref="SearchWords"/>). The name counts most, then
/// the brand, then the category, so "chini" puts চিনি above চিনিগুড়া চাল and both above the shelf
/// they sit on.
/// </summary>
public static class ItemMatcher
{
    private const double Exact = 100;
    private const double SoundsSame = 90;
    private const double SoundsClose = 75;
    private const double Starts = 70;
    private const double CodeContains = 90;
    private const double Inside = 50;
    private const double StartsLikeSound = 45;
    private const double Slip = 40;

    private const double NameWeight = 1.0;
    private const double BrandWeight = 0.7;
    private const double CategoryWeight = 0.5;
    private const double ParentCategoryWeight = 0.4;
    private const double SynonymWeight = 0.9;

    /// <summary>An item scoring under this share of the best is noise next to it.</summary>
    private const double KeepShare = 0.5;

    public static List<SearchHit> Match(string? term, IEnumerable<SearchEntry> entries)
    {
        var words = SearchText.Words(term).Take(5).ToList();
        if (words.Count == 0)
        {
            return [];
        }

        var asked = (from w in words select Asked.For(w)).ToList();

        var scored =
            (from entry in entries
             let fields = Field.Of(entry)
             let codes = CodesOf(entry)
             let perWord = (from a in asked select a.ScoreIn(fields, codes)).ToList()
             let matched = perWord.Count(s => s > 0)
             where matched > 0
             select new { entry.ItemId, entry.Name, Score = perWord.Sum(), Matched = matched })
            .ToList();

        if (scored.Count == 0)
        {
            return [];
        }

        // Items that have every word; when none does, those that have the most of them.
        var most = scored.Max(s => s.Matched);
        var best = scored.Where(s => s.Matched == most).Max(s => s.Score);

        return
            (from s in scored
             where s.Matched == most && s.Score >= best * KeepShare
             orderby s.Score descending, s.Name, s.ItemId
             select new SearchHit(s.ItemId, s.Score))
            .ToList();
    }

    private static string CodesOf(SearchEntry entry) =>
        string.Join(' ', SearchText.Normalise(entry.Code), SearchText.Normalise(entry.Sku), SearchText.Normalise(entry.Barcode));

    /// <summary>One word of the search, with the words that mean the same.</summary>
    private sealed class Asked
    {
        private Asked(Term word, List<Term> alike)
        {
            Word = word;
            Alike = alike;
        }

        public Term Word { get; }
        public List<Term> Alike { get; }

        public static Asked For(string word)
        {
            var term = Term.Of(word);
            var alike =
                (from g in SearchWords.Groups
                 where g.Any(w => SameWord(Term.Of(w), term))
                 from w in g
                 where w != word
                 select Term.Of(w))
                .DistinctBy(t => t.Text)
                .ToList();

            return new Asked(term, alike);
        }

        public double ScoreIn(List<Field> fields, string codes)
        {
            var best = Word.Text.Length >= 3 && codes.Contains(Word.Text) ? CodeContains : 0;

            foreach (var field in fields)
            {
                best = Math.Max(best, Level(Word, field) * field.Weight);

                foreach (var other in Alike)
                {
                    best = Math.Max(best, Level(other, field) * field.Weight * SynonymWeight);
                }
            }

            return best;
        }

        private static bool SameWord(Term a, Term b) =>
            a.Text == b.Text
            || (a.LettersOnly && b.LettersOnly && SearchText.SoundsAlike(a.Sound, b.Sound));
    }

    /// <summary>How well one word of the search matches one field of an item, 0 when it doesn't.</summary>
    private static double Level(Term asked, Field field)
    {
        double best = 0;

        foreach (var word in field.Words)
        {
            if (word.Text == asked.Text)
            {
                return Exact;
            }

            if (asked.Text.Length >= 2 && word.Text.StartsWith(asked.Text, StringComparison.Ordinal))
            {
                best = Math.Max(best, Starts);
            }

            if (!asked.LettersOnly || !word.LettersOnly)
            {
                continue;
            }

            if (word.Sound.Folded == asked.Sound.Folded)
            {
                best = Math.Max(best, SoundsSame);
            }
            else if (SearchText.SoundsAlike(word.Sound, asked.Sound))
            {
                best = Math.Max(best, SoundsClose);
            }

            if (best < StartsLikeSound && asked.Sound.Folded.Length >= 3 && word.Sound.Folded.StartsWith(asked.Sound.Folded, StringComparison.Ordinal))
            {
                best = StartsLikeSound;
            }

            if (best < Slip && asked.Text.Length >= 4)
            {
                var allowed = SearchText.Allowance(asked.Text.Length);
                if (Math.Abs(word.Text.Length - asked.Text.Length) <= allowed && SearchText.Distance(word.Text, asked.Text) <= allowed)
                {
                    best = Slip;
                }
            }
        }

        // Written together or apart: "cocacola" in "Coca-Cola", "এসিআই" in "এ সি আই".
        if (best < Inside && asked.Text.Length >= 3 && field.Compact.Contains(asked.Text, StringComparison.Ordinal))
        {
            best = Inside;
        }

        return best;
    }

    private sealed record Term(string Text, SearchText.Sound Sound, bool LettersOnly)
    {
        public static Term Of(string word) => new(word, SearchText.SoundOf(word), SearchText.IsLettersOnly(word));
    }

    private sealed record Field(List<Term> Words, string Compact, double Weight)
    {
        public static List<Field> Of(SearchEntry entry)
        {
            var fields = new List<Field>();
            Add(entry.Name, NameWeight);
            Add(entry.NameBn, NameWeight);
            Add(entry.BrandName, BrandWeight);
            Add(entry.BrandNameBn, BrandWeight);
            Add(entry.CategoryName, CategoryWeight);
            Add(entry.CategoryNameBn, CategoryWeight);
            Add(entry.ParentCategoryName, ParentCategoryWeight);
            Add(entry.ParentCategoryNameBn, ParentCategoryWeight);
            return fields;

            void Add(string? text, double weight)
            {
                if (string.IsNullOrWhiteSpace(text))
                {
                    return;
                }

                var (words, compact) = Split(text);
                if (words.Count > 0)
                {
                    fields.Add(new Field(words, compact, weight));
                }
            }
        }

        // The shop's names barely change, so each is split into words once, not on every search.
        private static readonly ConcurrentDictionary<string, (List<Term> Words, string Compact)> Splits = new();

        private static (List<Term> Words, string Compact) Split(string text)
        {
            if (Splits.TryGetValue(text, out var known))
            {
                return known;
            }

            var words = SearchText.Words(text);
            var split = ((from w in words select Term.Of(w)).ToList(), string.Concat(words));

            if (Splits.Count < 50_000)
            {
                Splits[text] = split;
            }

            return split;
        }
    }
}
