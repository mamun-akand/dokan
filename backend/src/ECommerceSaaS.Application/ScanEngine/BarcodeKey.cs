namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// One standard form for a barcode, so a pack reads the same whichever way it was typed or scanned:
/// UPC-A "816903000746" and EAN-13 "0816903000746" are the same code. The rules match the BarcodeKey
/// fill in database/Scripts/Load-ItemReference.ps1 - change both together.
/// </summary>
public static class BarcodeKey
{
    /// <summary>Trim, drop a leading "ex", digits only; 8 stays 8, 11/12 get their leading zeros back,
    /// 13 stays, 14 starting with 0 loses it. Anything else is not a barcode shape: null.</summary>
    public static string? Normalise(string? raw)
    {
        var value = (raw ?? string.Empty).Trim();

        if (value.StartsWith("ex", StringComparison.OrdinalIgnoreCase))
        {
            value = value[2..];
        }

        if (value.Length == 0 || !value.All(char.IsAsciiDigit))
        {
            return null;
        }

        return value.Length switch
        {
            8 => value,
            11 => "00" + value,
            12 => "0" + value,
            13 => value,
            14 when value[0] == '0' => value[1..],
            _ => null,
        };
    }

    /// <summary>The last digit agrees with the others (GS1 check digit), which a misread or a typo rarely does.</summary>
    public static bool HasValidCheckDigit(string key)
    {
        var padded = key.PadLeft(14, '0');
        var sum = 0;

        for (var i = 0; i < 13; i++)
        {
            var digit = padded[i] - '0';
            sum += i % 2 == 0 ? digit * 3 : digit;
        }

        return (10 - sum % 10) % 10 == padded[13] - '0';
    }

    /// <summary>Codes a shop prints for itself (weighed goods, coupons): they mean something only inside
    /// the shop that printed them, so another shop's list can't tell us what they are.</summary>
    public static bool IsStoreOnly(string key) => key.Length switch
    {
        8 => key[0] is '0' or '2',
        _ => key[0] == '2' || key.StartsWith("02") || key.StartsWith("04") || key.StartsWith("05")
             || key.StartsWith("98") || key.StartsWith("99"),
    };

    /// <summary>Every spelling our own items may carry for this scan: as typed, the standard form, and the
    /// 12-digit UPC form, since staff saved barcodes before there was a standard.</summary>
    public static IReadOnlyList<string> Spellings(string raw)
    {
        var typed = raw.Trim();
        var forms = new List<string> { typed };
        var key = Normalise(typed);

        if (key is not null)
        {
            forms.Add(key);

            if (key.Length == 13 && key[0] == '0')
            {
                forms.Add(key[1..]);
            }
        }

        return forms.Distinct().ToList();
    }
}
