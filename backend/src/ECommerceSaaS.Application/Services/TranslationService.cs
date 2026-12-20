using System.Collections.Concurrent;
using ECommerceSaaS.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Application.Services;

public sealed class TranslationService : ITranslationService
{
    private static readonly Dictionary<string, string> BnToEn = new(StringComparer.Ordinal)
    {
        ["চাল"] = "Rice", ["মিনিকেট"] = "Miniket", ["চিনিগুঁড়া"] = "Chinigura", ["আটা"] = "Atta", ["ময়দা"] = "Flour", ["সুজি"] = "Semolina",
        ["ডাল"] = "Lentils", ["মসুর"] = "Masoor", ["মুগ"] = "Moong", ["ছোলা"] = "Chickpea", ["তেল"] = "Oil", ["সয়াবিন"] = "Soybean", ["সরিষা"] = "Mustard",
        ["মসলা"] = "Spices", ["মরিচ"] = "Chilli", ["হলুদ"] = "Turmeric", ["জিরা"] = "Cumin", ["ধনিয়া"] = "Coriander", ["গুঁড়া"] = "Powder", ["গুড়া"] = "Powder",
        ["লবণ"] = "Salt", ["চিনি"] = "Sugar", ["গুড়"] = "Jaggery", ["ডিম"] = "Eggs", ["দুধ"] = "Milk", ["দই"] = "Yogurt", ["ঘি"] = "Ghee", ["মাখন"] = "Butter",
        ["পেঁয়াজ"] = "Onion", ["আলু"] = "Potato", ["রসুন"] = "Garlic", ["আদা"] = "Ginger", ["টমেটো"] = "Tomato", ["সবজি"] = "Vegetables", ["শাক"] = "Greens",
        ["ফল"] = "Fruits", ["কলা"] = "Banana", ["আম"] = "Mango", ["আপেল"] = "Apple", ["লেবু"] = "Lemon",
        ["মাছ"] = "Fish", ["মাংস"] = "Meat", ["মুরগি"] = "Chicken", ["গরু"] = "Beef", ["খাসি"] = "Mutton",
        ["চা"] = "Tea", ["কফি"] = "Coffee", ["বিস্কুট"] = "Biscuits", ["নাস্তা"] = "Snacks", ["চিপস"] = "Chips", ["নুডলস"] = "Noodles", ["পানীয়"] = "Drinks", ["পানি"] = "Water", ["জুস"] = "Juice",
        ["সাবান"] = "Soap", ["শ্যাম্পু"] = "Shampoo", ["টুথপেস্ট"] = "Toothpaste", ["ডিটারজেন্ট"] = "Detergent", ["পরিচ্ছন্নতা"] = "Cleaning", ["গৃহস্থালি"] = "Household", ["রান্নাঘর"] = "Kitchen",
        ["শিশু"] = "Baby", ["ডায়াপার"] = "Diapers", ["ওষুধ"] = "Medicine", ["অন্যান্য"] = "Others", ["ও"] = "&", ["এবং"] = "and",
        ["কেজি"] = "kg", ["গ্রাম"] = "gm", ["লিটার"] = "ltr", ["পিস"] = "pc", ["প্যাকেট"] = "pkt", ["ডজন"] = "dz", ["বোতল"] = "bottle",
    };

    private static readonly Dictionary<string, string> EnToBn = BuildReverse();

    private readonly IPublicTranslator _remote;
    private readonly ILogger<TranslationService> _logger;
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

    public TranslationService(IPublicTranslator remote, ILogger<TranslationService> logger)
    {
        _remote = remote;
        _logger = logger;
    }

    public async Task<string?> SuggestAsync(string text, string to, CancellationToken ct)
    {
        var source = text.Trim();

        if (source.Length == 0 || source.Length > 200 || to is not ("en" or "bn"))
        {
            return null;
        }

        var key = to + "|" + source;

        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var local = FromDictionary(source, to);

        if (local is not null)
        {
            _cache[key] = local;
            return local;
        }

        try
        {
            var remote = await _remote.TranslateAsync(source, to == "en" ? "bn" : "en", to, ct);

            if (!string.IsNullOrWhiteSpace(remote))
            {
                _cache[key] = remote.Trim();
                return remote.Trim();
            }
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(error, "Translation service unreachable; no suggestion for {Text}", source);
        }

        return null;
    }

    private static string? FromDictionary(string source, string to)
    {
        var dictionary = to == "en" ? BnToEn : EnToBn;
        var words = source.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var output = new List<string>(words.Length);

        foreach (var word in words)
        {
            if (word.All(c => char.IsDigit(c) || c is '.' or '০' or '১' or '২' or '৩' or '৪' or '৫' or '৬' or '৭' or '৮' or '৯'))
            {
                output.Add(word);
                continue;
            }

            if (!dictionary.TryGetValue(to == "en" ? word : word.ToLowerInvariant(), out var hit))
            {
                return null;
            }

            output.Add(hit);
        }

        return string.Join(' ', output);
    }

    private static Dictionary<string, string> BuildReverse()
    {
        var reverse = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (bn, en) in BnToEn)
        {
            reverse.TryAdd(en.ToLowerInvariant(), bn);
        }

        reverse["egg"] = "ডিম";
        reverse["lentil"] = "ডাল";
        reverse["vegetable"] = "সবজি";
        reverse["fruit"] = "ফল";
        reverse["grains"] = "শস্য";
        reverse["grain"] = "শস্য";
        reverse["cooking"] = "রান্নার";
        reverse["snack"] = "নাস্তা";
        reverse["drink"] = "পানীয়";
        reverse["other"] = "অন্যান্য";

        return reverse;
    }
}
