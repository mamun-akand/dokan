using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace ECommerceSaaS.Application.Search;

/// <summary>
/// Brings a shopper's words and our names to forms that can be compared however they were typed:
/// capitals, Bengali digits and accents fold away, and every word - Bengali or Latin - gets a
/// <see cref="Sound"/>, so চিনি, chini, cini and cheeni all sound the same.
/// </summary>
public static class SearchText
{
    /// <summary>Lower case, one Unicode form, Bengali digits as 0-9, Latin accents gone.</summary>
    public static string Normalise(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var lowered = text.Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var result = new StringBuilder(lowered.Length);

        foreach (var ch in lowered)
        {
            if (ch is >= '০' and <= '৯')
            {
                result.Append((char)('0' + (ch - '০')));
            }
            else if (ch is '‌' or '‍')
            {
                // Zero-width joiners change how a word looks, not what it says.
            }
            else if (ch is >= 'À' and <= 'ɏ')
            {
                // é in Nescafé is the e a shopper types.
                result.Append(ch.ToString().Normalize(NormalizationForm.FormD)[0]);
            }
            else
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// The words of a text, normalised. Anything that is not a letter, digit or Bengali vowel sign
    /// separates words, and so does a change between digits and letters: "2kg" is "2" and "kg".
    /// </summary>
    public static List<string> Words(string? text)
    {
        var words = new List<string>();
        var word = new StringBuilder();

        foreach (var ch in Normalise(text))
        {
            if (!IsWordChar(ch))
            {
                Flush();
                continue;
            }

            if (word.Length > 0 && char.IsDigit(word[^1]) != char.IsDigit(ch) && !IsMark(ch))
            {
                Flush();
            }

            word.Append(ch);
        }

        Flush();
        return words;

        void Flush()
        {
            if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }
    }

    /// <summary>A text with everything but its letters and digits taken out: "coca-cola" is "cocacola".</summary>
    public static string Compact(string? text) => string.Concat(Words(text));

    /// <summary>
    /// How a word sounds, in Latin letters. <see cref="Folded"/> keeps the vowels (চিনি and chini are
    /// both "cini"); <see cref="Skeleton"/> keeps only the consonants, since Banglish vowels are
    /// anyone's guess (sugar, suger and shugar are all "sgr").
    /// </summary>
    public readonly record struct Sound(string Folded, string Skeleton);

    private static readonly ConcurrentDictionary<string, Sound> Sounds = new();

    public static Sound SoundOf(string word)
    {
        if (Sounds.TryGetValue(word, out var known))
        {
            return known;
        }

        var sound = MakeSound(word);

        // The words of a catalogue are a few thousand; the cap only guards against junk queries.
        if (Sounds.Count < 50_000)
        {
            Sounds[word] = sound;
        }

        return sound;
    }

    /// <summary>Whether a word is letters only - digits (sizes, codes) are never guessed at.</summary>
    public static bool IsLettersOnly(string word)
    {
        foreach (var ch in word)
        {
            if (char.IsDigit(ch))
            {
                return false;
            }
        }

        return word.Length > 0;
    }

    /// <summary>How many edits two words are apart: a letter added, dropped, changed, or two swapped.</summary>
    public static int Distance(string a, string b)
    {
        // Words are short: the three rows live on the stack, so a search compares thousands for free.
        var size = b.Length + 1;
        Span<int> previous2 = size <= 64 ? stackalloc int[size] : new int[size];
        Span<int> previous = size <= 64 ? stackalloc int[size] : new int[size];
        Span<int> current = size <= 64 ? stackalloc int[size] : new int[size];

        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;

            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);

                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    current[j] = Math.Min(current[j], previous2[j - 2] + 1);
                }
            }

            var spare = previous2;
            previous2 = previous;
            previous = current;
            current = spare;
        }

        return previous[b.Length];
    }

    /// <summary>
    /// Whether two words with the same <see cref="Sound.Skeleton"/> are the same word: close enough
    /// in spelling, or one is the other with vowels added. Bengali leaves most vowels unwritten
    /// (লবণ is "lbn"), and a Banglish writer puts them back (lobon).
    /// </summary>
    public static bool SoundsAlike(Sound a, Sound b)
    {
        if (a.Skeleton != b.Skeleton)
        {
            return false;
        }

        if (Distance(a.Folded, b.Folded) <= Allowance(Math.Max(a.Folded.Length, b.Folded.Length)))
        {
            return true;
        }

        var (shorter, longer) = a.Folded.Length <= b.Folded.Length ? (a.Folded, b.Folded) : (b.Folded, a.Folded);
        return a.Skeleton.Length >= 2 && OnlyVowelsAdded(shorter, longer);
    }

    private static bool OnlyVowelsAdded(string shorter, string longer)
    {
        var i = 0;
        foreach (var ch in longer)
        {
            if (i < shorter.Length && shorter[i] == ch)
            {
                i++;
            }
            else if (!IsVowel(ch))
            {
                return false;
            }
        }

        return i == shorter.Length;
    }

    /// <summary>How many edits a word of this length may be off and still be meant: none for short words.</summary>
    public static int Allowance(int length) => length switch
    {
        <= 3 => 0,
        <= 7 => 1,
        _ => 2,
    };

    private static Sound MakeSound(string word)
    {
        var folded = Fold(Transliterate(word));
        var skeleton = new StringBuilder();

        for (var i = 0; i < folded.Length; i++)
        {
            if (!IsVowel(folded[i]))
            {
                skeleton.Append(folded[i]);
            }
            else if (i == 0)
            {
                // A word that starts with a vowel keeps that it did: alu is not lau.
                skeleton.Append('a');
            }
        }

        return new Sound(folded, skeleton.ToString());
    }

    /// <summary>Bengali letters as a Banglish writer would spell them; Latin letters and digits stay.</summary>
    private static string Transliterate(string word)
    {
        var text = word
            .Replace("অ্যা", "a").Replace("এ্যা", "a").Replace("্যা", "a")  // ক্যাডবেরি: the English "a"
            .Replace("্য", "")
            .Replace("ড়", "r").Replace("ঢ়", "r").Replace("য়", "y");

        var latin = new StringBuilder(text.Length + 4);

        foreach (var ch in text)
        {
            if (Bengali.TryGetValue(ch, out var sound))
            {
                latin.Append(sound);
            }
            else if (ch is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                latin.Append(ch);
            }
        }

        return latin.ToString();
    }

    /// <summary>
    /// One spelling for the many ways Banglish is written: ee/i/y, oo/u, ph/f, v/b, z/j; an "h" after a
    /// consonant is dropped (chini = cini, shorisha = sorisa, khejur = kejur) and doubled letters are one.
    /// </summary>
    private static string Fold(string latin)
    {
        var text = latin
            .Replace("ee", "i").Replace("oo", "u").Replace("ph", "f").Replace("ck", "k")
            .Replace("q", "k").Replace("x", "ks").Replace("z", "j").Replace("v", "b").Replace("w", "o").Replace("y", "i");

        var folded = new StringBuilder(text.Length);

        foreach (var ch in text)
        {
            if (folded.Length > 0)
            {
                var last = folded[^1];

                if (ch == 'h' && char.IsLetter(last) && !IsVowel(last))
                {
                    continue;
                }

                if (ch == last)
                {
                    continue;
                }
            }

            folded.Append(ch);
        }

        return folded.ToString();
    }

    private static bool IsVowel(char ch) => ch is 'a' or 'e' or 'i' or 'o' or 'u';

    private static bool IsMark(char ch) =>
        CharUnicodeInfo.GetUnicodeCategory(ch) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

    private static bool IsWordChar(char ch) => char.IsLetterOrDigit(ch) || IsMark(ch);

    private static readonly Dictionary<char, string> Bengali = new()
    {
        ['অ'] = "o", ['আ'] = "a", ['ই'] = "i", ['ঈ'] = "i", ['উ'] = "u", ['ঊ'] = "u", ['ঋ'] = "ri",
        ['এ'] = "e", ['ঐ'] = "oi", ['ও'] = "o", ['ঔ'] = "ou",
        ['া'] = "a", ['ি'] = "i", ['ী'] = "i", ['ু'] = "u", ['ূ'] = "u", ['ৃ'] = "ri",
        ['ে'] = "e", ['ৈ'] = "oi", ['ো'] = "o", ['ৌ'] = "ou",
        ['ক'] = "k", ['খ'] = "kh", ['গ'] = "g", ['ঘ'] = "gh", ['ঙ'] = "ng",
        ['চ'] = "c", ['ছ'] = "ch", ['জ'] = "j", ['ঝ'] = "jh", ['ঞ'] = "n",
        ['ট'] = "t", ['ঠ'] = "th", ['ড'] = "d", ['ঢ'] = "dh", ['ণ'] = "n",
        ['ত'] = "t", ['থ'] = "th", ['দ'] = "d", ['ধ'] = "dh", ['ন'] = "n",
        ['প'] = "p", ['ফ'] = "f", ['ব'] = "b", ['ভ'] = "bh", ['ম'] = "m",
        ['য'] = "j", ['র'] = "r", ['ল'] = "l", ['শ'] = "sh", ['ষ'] = "sh", ['স'] = "s", ['হ'] = "h",
        ['ড়'] = "r", ['ঢ়'] = "r", ['য়'] = "y", ['ৎ'] = "t",
        ['ং'] = "ng", ['ঃ'] = "", ['ঁ'] = "", ['্'] = "", ['়'] = "",
    };
}
