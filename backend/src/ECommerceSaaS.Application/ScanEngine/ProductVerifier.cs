using System.Globalization;
using ECommerceSaaS.Application.DTOs.Catalog;

namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>One source's claim about what a barcode is.</summary>
public sealed record Evidence
{
    public required string Source { get; init; }

    /// <summary>The name as the source writes it.</summary>
    public required string Name { get; init; }

    /// <summary>How we would write it, when we have a better spelling (the reference list's cleaned-up name).</summary>
    public string? DisplayName { get; init; }

    public string? Brand { get; init; }
    public string? Quantity { get; init; }
    public string? Category { get; init; }
    public string? ImageUrl { get; init; }

    /// <summary>How much the source's word counts: staff-confirmed shops most, product databases less.</summary>
    public required double Weight { get; init; }
}

/// <summary>The item as staff typed it, for a check before saving.</summary>
public sealed record EnteredItem
{
    public required string Name { get; init; }
    public int BrandId { get; init; }
    public string? BrandName { get; init; }
    public string? ImageUrl { get; init; }
}

public sealed record VerifyInput
{
    /// <summary>The barcode as typed or scanned.</summary>
    public string? Typed { get; init; }

    public IReadOnlyList<Evidence> Evidence { get; init; } = [];

    /// <summary>Our other items that already carry this barcode.</summary>
    public IReadOnlyList<ScanItem> Duplicates { get; init; } = [];

    public IReadOnlyList<BrandResponse> Brands { get; init; } = [];

    /// <summary>Null for a scan (nothing typed yet): only the sources are checked.</summary>
    public EnteredItem? Entered { get; init; }
}

/// <summary>
/// Puts every source's claim about a barcode side by side and says what the pack most likely is, how sure
/// that is, and what looks wrong - in the sources (the reference list has mistakes now and then) and in the
/// item staff are saving. No source is trusted alone: a claim wins by agreeing with others. Pure: no
/// database, no network, so every rule is pinned in tests.
/// </summary>
public static class ProductVerifier
{
    private enum Likeness
    {
        Different,
        Same,

        /// <summary>The same product in another pack size.</summary>
        SameButSize,
    }

    // Whose spelling of the name to offer, most shop-like first.
    private static int NameRank(string source) => source switch
    {
        ProductSources.Shops => 0,
        ProductSources.Reference => 1,
        ProductSources.OpenFoodFacts or ProductSources.OpenBeautyFacts or ProductSources.OpenProductsFacts => 2,
        _ => 3,
    };

    // Whose word stands when two sources say different things with equal weight: the reference list is a whole
    // curated list, one shop's item may carry a misread barcode, the product databases are open to anyone.
    private static int TrustRank(string source) => source switch
    {
        ProductSources.Reference => 0,
        ProductSources.Shops => 1,
        ProductSources.OpenFoodFacts or ProductSources.OpenBeautyFacts or ProductSources.OpenProductsFacts => 2,
        _ => 3,
    };

    // Whose picture to offer: the open databases' are licensed for reuse and a clean front shot.
    private static int PictureRank(string source) => source switch
    {
        ProductSources.OpenFoodFacts or ProductSources.OpenBeautyFacts or ProductSources.OpenProductsFacts => 0,
        _ => 1,
    };

    public static ProductCheckResponse Verify(VerifyInput input)
    {
        var typed = (input.Typed ?? string.Empty).Trim();
        var key = BarcodeKey.Normalise(typed);
        var valid = key is not null && BarcodeKey.HasValidCheckDigit(key);
        var origin = valid ? BarcodeOrigin.Of(key) : null;
        var findings = new List<CheckFinding>();

        // The barcode itself.
        if (typed.Length > 0 && typed.All(char.IsAsciiDigit) && !valid)
        {
            findings.Add(new CheckFinding { Code = CheckCodes.BarcodeInvalid, Severity = CheckSeverity.Error, Value = typed });
        }
        else if (valid && BarcodeKey.IsStoreOnly(key!))
        {
            findings.Add(new CheckFinding { Code = CheckCodes.BarcodeStoreOnly, Severity = CheckSeverity.Info, Value = typed });
        }

        foreach (var duplicate in input.Duplicates)
        {
            findings.Add(new CheckFinding { Code = CheckCodes.BarcodeDuplicate, Severity = CheckSeverity.Error, Value = $"{duplicate.Name} ({duplicate.Code})" });
        }

        var claims = (from e in input.Evidence
                      where !string.IsNullOrWhiteSpace(e.Name)
                      select (Evidence: e, Name: Describe(e))).ToList();

        if (claims.Count == 0)
        {
            if (valid && !BarcodeKey.IsStoreOnly(key!))
            {
                findings.Add(new CheckFinding { Code = CheckCodes.Unknown, Severity = CheckSeverity.Info });
            }

            return new ProductCheckResponse
            {
                Barcode = key,
                BarcodeValid = valid,
                OriginName = origin?.En,
                OriginNameBn = origin?.Bn,
                Confidence = CheckConfidence.None,
                Findings = findings,
            };
        }

        // The claim most others agree with leads; everything like it is the agreed picture of the pack.
        var leader = (from c in claims
                      let support = claims.Where(o => Compare(c.Name, o.Name) != Likeness.Different).Sum(o => o.Evidence.Weight)
                      orderby support descending, c.Evidence.Weight descending, TrustRank(c.Evidence.Source)
                      select c).First();
        var agreed = claims.Where(c => Compare(leader.Name, c.Name) != Likeness.Different).ToList();
        var outliers = claims.Except(agreed).ToList();

        var agreedWeight = agreed.Sum(c => c.Evidence.Weight);
        var families = agreed.Select(c => ProductSources.Family(c.Evidence.Source)).Distinct().Count();
        // Contested: those against weigh more than half of those for - one against one, not one against two.
        var contested = outliers.Sum(o => o.Evidence.Weight) * 2 > agreedWeight;

        var confidence = contested ? CheckConfidence.Low
            : families >= 2 ? CheckConfidence.High
            : CheckConfidence.Medium;

        // The pack size most of the agreeing sources give. Another size from a lighter source (a marketplace
        // listing the family jar under the small jar's code) is worth a note; an even split is a warning.
        // Sizes a rounding apart (5 fl oz is 148 ml on one label, 150 ml on another) are one size.
        var sizeGroups = new List<(ProductName Name, double Weight)>();
        foreach (var c in agreed.Where(c => c.Name.Size is not null))
        {
            var at = sizeGroups.FindIndex(g => SameSize(g.Name, c.Name));
            if (at < 0)
            {
                sizeGroups.Add((c.Name, c.Evidence.Weight));
            }
            else
            {
                sizeGroups[at] = (sizeGroups[at].Name, sizeGroups[at].Weight + c.Evidence.Weight);
            }
        }

        // Heaviest first; on a tie the earlier claim (the list before the databases) keeps its place.
        var sizes = sizeGroups.OrderByDescending(g => g.Weight).ToList();
        var size = sizes.Select(s => s.Name).FirstOrDefault();

        if (sizes.Count > 1)
        {
            findings.Add(new CheckFinding
            {
                Code = CheckCodes.SizeConflict,
                Severity = sizes[1].Weight >= sizes[0].Weight ? CheckSeverity.Warn : CheckSeverity.Info,
                Value = string.Join(" / ", sizes.Select(s => PrettySize(s.Name))),
                Suggestion = size is null ? null : PrettySize(size),
            });
        }

        // The name to offer: the most shop-like spelling among the agreeing sources, in the agreed size.
        var named = (from c in agreed
                     orderby (size is null || c.Name.Size is null || SameSize(c.Name, size)) ? 0 : 1, NameRank(c.Evidence.Source), c.Evidence.Weight descending
                     select c).First();
        var suggestedName = named.Evidence.DisplayName ?? ProductName.Tidy(named.Name.Text);

        if (size is not null && ProductName.Parse(suggestedName).Size is null)
        {
            suggestedName = $"{suggestedName} {PrettySize(size)}";
        }

        var (brandId, brandName) = SuggestBrand(agreed.Select(c => c.Evidence).ToList(), ProductName.Parse(suggestedName), input.Brands);

        var suggested = new ProductSuggestion
        {
            Name = suggestedName,
            Size = size is null ? null : PrettySize(size),
            BrandId = brandId,
            BrandName = brandName,
            CategoryName = agreed.Select(c => c.Evidence.Category).FirstOrDefault(c => !string.IsNullOrWhiteSpace(c)),
            ImageUrl = (from c in agreed
                        where !string.IsNullOrWhiteSpace(c.Evidence.ImageUrl)
                        orderby PictureRank(c.Evidence.Source)
                        select c.Evidence.ImageUrl).FirstOrDefault(),
        };

        // The sources among themselves. The reference list standing alone against the others is its own
        // finding: it is the one source we know has mistakes in it. When some of its rows are among the agreed
        // (several shops' lists, one of them wrong), the list is not outvoted - the odd row just disagrees.
        List<(Evidence Evidence, ProductName Name)> doubtfulReference =
            agreed.Any(a => a.Evidence.Source != ProductSources.Reference) && !agreed.Any(a => a.Evidence.Source == ProductSources.Reference)
            ? outliers.Where(o => o.Evidence.Source == ProductSources.Reference).ToList()
            : [];
        if (doubtfulReference.Count > 0)
        {
            findings.Add(new CheckFinding
            {
                Code = CheckCodes.ReferenceDoubtful,
                Severity = CheckSeverity.Warn,
                Value = doubtfulReference[0].Evidence.Name,
                Suggestion = suggestedName,
            });
        }

        var disagreeing = outliers.Except(doubtfulReference).ToList();
        if (disagreeing.Count > 0)
        {
            findings.Add(new CheckFinding
            {
                Code = CheckCodes.SourcesDisagree,
                Severity = contested ? CheckSeverity.Warn : CheckSeverity.Info,
                Value = string.Join(" / ", disagreeing.Select(d => d.Evidence.DisplayName ?? ProductName.Tidy(d.Name.Text)).Distinct()),
                Suggestion = suggestedName,
                Count = disagreeing.Count,
            });
        }

        if (input.Entered is { } entered && !string.IsNullOrWhiteSpace(entered.Name))
        {
            findings.AddRange(CheckEntered(entered, agreed.Select(c => c.Name).ToList(), outliers.Select(c => c.Name).ToList(), agreed.Select(c => c.Evidence).ToList(), suggested, families));
        }

        return new ProductCheckResponse
        {
            Barcode = key,
            BarcodeValid = valid,
            OriginName = origin?.En,
            OriginNameBn = origin?.Bn,
            Confidence = confidence,
            Suggested = suggested,
            Sources = (from c in claims
                       orderby agreed.Contains(c) ? 0 : 1, NameRank(c.Evidence.Source)
                       select new CheckSource
                       {
                           Source = c.Evidence.Source,
                           Name = c.Evidence.DisplayName ?? c.Evidence.Name,
                           Brand = c.Evidence.Brand,
                           Size = c.Name.Size is null ? null : PrettySize(c.Name),
                           ImageUrl = c.Evidence.ImageUrl,
                           Agrees = agreed.Contains(c),
                       }).ToList(),
            Findings = findings,
        };
    }

    private static IEnumerable<CheckFinding> CheckEntered(EnteredItem entered, IReadOnlyList<ProductName> agreed, IReadOnlyList<ProductName> outliers, IReadOnlyList<Evidence> agreedEvidence, ProductSuggestion suggested, int families)
    {
        var ours = ProductName.Parse(entered.Name);
        var likeness = agreed.Select(a => Compare(ours, a)).DefaultIfEmpty(Likeness.Different).Min(l => l switch
        {
            Likeness.Same => 0,
            Likeness.SameButSize => 1,
            _ => 2,
        });
        var warned = false;

        if (likeness == 2)
        {
            // Matching a source the others disagree with is already said (sources-disagree); not twice.
            if (!outliers.Any(o => Compare(ours, o) != Likeness.Different))
            {
                warned = true;
                yield return new CheckFinding { Code = CheckCodes.NameMismatch, Severity = CheckSeverity.Warn, Value = entered.Name, Suggestion = suggested.Name };
            }
        }
        else if (likeness == 1)
        {
            warned = true;
            yield return new CheckFinding
            {
                Code = CheckCodes.SizeMismatch,
                Severity = CheckSeverity.Warn,
                Value = PrettySize(ours),
                Suggestion = suggested.Size is null ? suggested.Name : ReplaceSize(entered.Name, suggested.Size),
            };
        }
        else if (ours.Size is null && suggested.Size is not null)
        {
            yield return new CheckFinding
            {
                Code = CheckCodes.SizeMissing,
                Severity = CheckSeverity.Info,
                Value = entered.Name,
                Suggestion = $"{entered.Name.Trim()} {suggested.Size}",
            };
        }

        // The brand: only a brand of the shop's own can be put on in one tap; any other is a hint.
        if (entered.BrandId == 0)
        {
            if (suggested.BrandName is not null)
            {
                yield return new CheckFinding { Code = CheckCodes.BrandMissing, Severity = CheckSeverity.Info, Suggestion = suggested.BrandName, BrandId = suggested.BrandId };
            }
        }
        else if (suggested.BrandId is { } brandId && brandId != entered.BrandId)
        {
            // A brand the sources mention anywhere (UPCitemdb gives the maker - Unilever - for Dove) is not wrong.
            var ourBrandWords = ProductName.Parse(entered.BrandName).Words;
            var mentioned = ourBrandWords.Count > 0 && agreedEvidence.Any(e =>
                ourBrandWords.All(ProductName.Parse($"{e.Brand} {e.Name}").Words.Contains));

            if (!mentioned)
            {
                warned = true;
                yield return new CheckFinding { Code = CheckCodes.BrandMismatch, Severity = CheckSeverity.Warn, Value = entered.BrandName, Suggestion = suggested.BrandName, BrandId = brandId };
            }
        }

        if (string.IsNullOrWhiteSpace(entered.ImageUrl) && suggested.ImageUrl is not null)
        {
            yield return new CheckFinding { Code = CheckCodes.PictureMissing, Severity = CheckSeverity.Info, Suggestion = suggested.ImageUrl };
        }

        if (!warned && likeness == 0)
        {
            yield return new CheckFinding { Code = CheckCodes.Verified, Severity = CheckSeverity.Ok, Count = families };
        }
    }

    /// <summary>The source's name with its brand and pack size put in when it keeps them in other fields
    /// (Open Food Facts: "Nutella", brand Ferrero, 400 g).</summary>
    private static ProductName Describe(Evidence e)
    {
        var text = e.Name.Trim();
        var parsed = ProductName.Parse(text);
        var brandWords = ProductName.Parse(e.Brand).Words;

        if (brandWords.Count > 0 && !brandWords.All(parsed.Words.Contains))
        {
            text = $"{e.Brand!.Trim()} {text}";
        }

        // Written our way: "400.0 g" is 400g.
        var quantity = ProductName.Parse(e.Quantity);
        if (parsed.Size is null && quantity.Size is not null)
        {
            text = $"{text} {PrettySize(quantity)}";
        }

        return ProductName.Parse(text);
    }

    /// <summary>
    /// Two names for the same pack? They must share most of the shorter name's words, and when both have
    /// words of their own beyond the brand and the kind of thing (Chilli, Turmeric) one of those must be
    /// shared - Radhuni Chilli Powder is not Radhuni Turmeric Powder.
    /// </summary>
    private static Likeness Compare(ProductName a, ProductName b)
    {
        var aWords = Joined(a.Words, b.Words);
        var bWords = Joined(b.Words, aWords);

        if (aWords.Count == 0 || bWords.Count == 0)
        {
            return Likeness.Different;
        }

        var shared = aWords.Intersect(bWords).ToList();

        if (shared.Count == 0 || !shared.Any(w => !NameMatcher.Generic.Contains(w)))
        {
            return Likeness.Different;
        }

        if ((double)shared.Count / Math.Min(aWords.Count, bWords.Count) < 0.5)
        {
            return Likeness.Different;
        }

        var brand = aWords[0] == bWords[0] ? aWords[0] : null;

        // Beyond a shared brand, both say what the product is and nothing of it is shared: Dove Soap is not
        // Dove Shampoo, whatever the sizes.
        var aRest = aWords.Where(w => w != brand).ToList();
        var bRest = bWords.Where(w => w != brand).ToList();

        if (brand is not null && aRest.Count > 0 && bRest.Count > 0 && !aRest.Intersect(bRest).Any())
        {
            return Likeness.Different;
        }

        var aOwn = aRest.Where(w => !NameMatcher.Generic.Contains(w)).ToList();
        var bOwn = bRest.Where(w => !NameMatcher.Generic.Contains(w)).ToList();

        if (aOwn.Count > 0 && bOwn.Count > 0 && !aOwn.Intersect(bOwn).Any())
        {
            return Likeness.Different;
        }

        if (a.Size is not null && b.Size is not null && !SameSize(a, b))
        {
            return Likeness.SameButSize;
        }

        return Likeness.Same;
    }

    /// <summary>"best leaf" becomes "bestleaf" when the other name writes it as one word.</summary>
    private static List<string> Joined(IReadOnlyList<string> words, IReadOnlyCollection<string> other)
    {
        var joined = new List<string>(words.Count);
        for (var i = 0; i < words.Count; i++)
        {
            if (i + 1 < words.Count && other.Contains(words[i] + words[i + 1]))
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

    /// <summary>The brand to suggest: the shop's own brand the name starts with, or the one a source names;
    /// failing that, the brand the sources give most, as a hint.</summary>
    private static (int? BrandId, string? BrandName) SuggestBrand(IReadOnlyList<Evidence> agreed, ProductName name, IReadOnlyList<BrandResponse> brands)
    {
        // Only a brand written in Latin letters, like the shop's own brands: databases sometimes give it in the
        // script of the country that filed it (Smucker's in Thai).
        var sourceBrands = (from e in agreed
                            where !string.IsNullOrWhiteSpace(e.Brand)
                            where e.Brand.Any(char.IsLetter) && e.Brand.All(c => !char.IsLetter(c) || c < 'ɐ')
                            group e by e.Brand!.Trim().ToLowerInvariant() into g
                            orderby g.Sum(e => e.Weight) descending
                            select g.First().Brand!.Trim()).ToList();

        var ours = (from b in brands
                    let words = ProductName.Parse(b.Name).Words
                    where words.Count > 0
                    where (words.Count <= name.Words.Count && words.SequenceEqual(name.Words.Take(words.Count)))
                          || sourceBrands.Any(s => ProductName.Parse(s).Words.SequenceEqual(words))
                    orderby words.Count descending
                    select b).FirstOrDefault();

        if (ours is not null)
        {
            return (ours.BrandId, ours.Name);
        }

        return (null, sourceBrands.FirstOrDefault());
    }

    /// <summary>
    /// The same pack size as far as labels go: same unit, and the amounts within the ± either name states or
    /// within 3% - 5 fl oz is printed 148 ml on one label and 150 ml on another, 2 oz as 59 or 60 ml.
    /// </summary>
    /// <summary>Two names for the same product (in this or another pack size).</summary>
    public static bool SameProduct(string a, string b) => Compare(ProductName.Parse(a), ProductName.Parse(b)) != Likeness.Different;

    public static bool SameSize(ProductName a, ProductName b)
    {
        if (a.SizeUnit != b.SizeUnit || a.SizeAmount is not { } x || b.SizeAmount is not { } y)
        {
            return false;
        }

        var allowed = Math.Max(Math.Max(a.SizeTolerance, b.SizeTolerance), Math.Max(x, y) * 0.03m);
        return Math.Abs(x - y) <= allowed;
    }

    /// <summary>"400g", "1.5L", "10 pcs" - the way the shop writes a pack size.</summary>
    public static string PrettySize(ProductName name)
    {
        var amount = name.SizeAmount ?? 0;
        return name.SizeUnit switch
        {
            "g" when amount >= 1000 => (amount / 1000).ToString("0.###", CultureInfo.InvariantCulture) + "kg",
            "ml" when amount >= 1000 => (amount / 1000).ToString("0.###", CultureInfo.InvariantCulture) + "L",
            "pc" => amount.ToString("0.###", CultureInfo.InvariantCulture) + " pcs",
            _ => amount.ToString("0.###", CultureInfo.InvariantCulture) + name.SizeUnit,
        };
    }

    /// <summary>The name with its pack size swapped for another ("Pran Juice 250ml" -> "Pran Juice 1L").</summary>
    private static string ReplaceSize(string name, string size)
    {
        var words = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();

        for (var i = words.Count - 1; i >= 0; i--)
        {
            if (ProductName.Parse(words[i]).Size is not null)
            {
                words[i] = size;
                return string.Join(' ', words);
            }

            // "250 ml": the amount and the unit as two words.
            if (i > 0 && ProductName.Parse(words[i - 1] + words[i]).Size is not null && words[i - 1].Any(char.IsAsciiDigit))
            {
                words[i - 1] = size;
                words.RemoveAt(i);
                return string.Join(' ', words);
            }
        }

        return $"{name.Trim()} {size}";
    }
}
