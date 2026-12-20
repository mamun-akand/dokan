namespace ECommerceSaaS.Application.ScanEngine;

/// <summary>
/// Where a barcode number was issued, from its first three digits (the GS1 office's range). It says where
/// the brand owner registered, which is usually - not always - where the pack is made: 894 is Bangladesh,
/// 890 India, 885 Thailand. Offline and free.
/// </summary>
public static class BarcodeOrigin
{
    private static readonly (int From, int To, string En, string Bn)[] Ranges =
    [
        (0, 19, "USA / Canada", "যুক্তরাষ্ট্র / কানাডা"),
        (30, 39, "USA", "যুক্তরাষ্ট্র"),
        (60, 139, "USA / Canada", "যুক্তরাষ্ট্র / কানাডা"),
        (300, 379, "France", "ফ্রান্স"),
        (380, 380, "Bulgaria", "বুলগেরিয়া"),
        (383, 383, "Slovenia", "স্লোভেনিয়া"),
        (385, 385, "Croatia", "ক্রোয়েশিয়া"),
        (400, 440, "Germany", "জার্মানি"),
        (450, 459, "Japan", "জাপান"),
        (460, 469, "Russia", "রাশিয়া"),
        (471, 471, "Taiwan", "তাইওয়ান"),
        (479, 479, "Sri Lanka", "শ্রীলঙ্কা"),
        (480, 480, "Philippines", "ফিলিপাইন"),
        (482, 482, "Ukraine", "ইউক্রেন"),
        (489, 489, "Hong Kong", "হংকং"),
        (490, 499, "Japan", "জাপান"),
        (500, 509, "United Kingdom", "যুক্তরাজ্য"),
        (520, 521, "Greece", "গ্রিস"),
        (528, 528, "Lebanon", "লেবানন"),
        (529, 529, "Cyprus", "সাইপ্রাস"),
        (539, 539, "Ireland", "আয়ারল্যান্ড"),
        (540, 549, "Belgium / Luxembourg", "বেলজিয়াম / লুক্সেমবার্গ"),
        (560, 560, "Portugal", "পর্তুগাল"),
        (570, 579, "Denmark", "ডেনমার্ক"),
        (590, 590, "Poland", "পোল্যান্ড"),
        (594, 594, "Romania", "রোমানিয়া"),
        (599, 599, "Hungary", "হাঙ্গেরি"),
        (600, 601, "South Africa", "দক্ষিণ আফ্রিকা"),
        (608, 608, "Bahrain", "বাহরাইন"),
        (609, 609, "Mauritius", "মরিশাস"),
        (611, 611, "Morocco", "মরক্কো"),
        (613, 613, "Algeria", "আলজেরিয়া"),
        (615, 615, "Nigeria", "নাইজেরিয়া"),
        (616, 616, "Kenya", "কেনিয়া"),
        (619, 619, "Tunisia", "তিউনিসিয়া"),
        (621, 621, "Syria", "সিরিয়া"),
        (622, 622, "Egypt", "মিশর"),
        (625, 625, "Jordan", "জর্ডান"),
        (626, 626, "Iran", "ইরান"),
        (627, 627, "Kuwait", "কুয়েত"),
        (628, 628, "Saudi Arabia", "সৌদি আরব"),
        (629, 629, "United Arab Emirates", "সংযুক্ত আরব আমিরাত"),
        (630, 630, "Qatar", "কাতার"),
        (640, 649, "Finland", "ফিনল্যান্ড"),
        (690, 699, "China", "চীন"),
        (700, 709, "Norway", "নরওয়ে"),
        (729, 729, "Israel", "ইসরায়েল"),
        (730, 739, "Sweden", "সুইডেন"),
        (750, 750, "Mexico", "মেক্সিকো"),
        (754, 755, "Canada", "কানাডা"),
        (760, 769, "Switzerland", "সুইজারল্যান্ড"),
        (770, 771, "Colombia", "কলম্বিয়া"),
        (778, 779, "Argentina", "আর্জেন্টিনা"),
        (780, 780, "Chile", "চিলি"),
        (789, 790, "Brazil", "ব্রাজিল"),
        (800, 839, "Italy", "ইতালি"),
        (840, 849, "Spain", "স্পেন"),
        (858, 858, "Slovakia", "স্লোভাকিয়া"),
        (859, 859, "Czechia", "চেকিয়া"),
        (860, 860, "Serbia", "সার্বিয়া"),
        (868, 869, "Türkiye", "তুরস্ক"),
        (870, 879, "Netherlands", "নেদারল্যান্ডস"),
        (880, 880, "South Korea", "দক্ষিণ কোরিয়া"),
        (883, 883, "Myanmar", "মিয়ানমার"),
        (884, 884, "Cambodia", "কম্বোডিয়া"),
        (885, 885, "Thailand", "থাইল্যান্ড"),
        (888, 888, "Singapore", "সিঙ্গাপুর"),
        (890, 890, "India", "ভারত"),
        (893, 893, "Vietnam", "ভিয়েতনাম"),
        (894, 894, "Bangladesh", "বাংলাদেশ"),
        (896, 896, "Pakistan", "পাকিস্তান"),
        (899, 899, "Indonesia", "ইন্দোনেশিয়া"),
        (900, 919, "Austria", "অস্ট্রিয়া"),
        (930, 939, "Australia", "অস্ট্রেলিয়া"),
        (940, 949, "New Zealand", "নিউজিল্যান্ড"),
        (955, 955, "Malaysia", "মালয়েশিয়া"),
        (958, 958, "Macau", "ম্যাকাও"),
    ];

    /// <summary>The country (English, Bengali) for a standard-form barcode; null for EAN-8, shop-printed
    /// codes and ranges we do not list.</summary>
    public static (string En, string Bn)? Of(string? barcodeKey)
    {
        if (barcodeKey is not { Length: 13 } || BarcodeKey.IsStoreOnly(barcodeKey))
        {
            return null;
        }

        var prefix = int.Parse(barcodeKey[..3]);
        var match = from r in Ranges
                    where prefix >= r.From && prefix <= r.To
                    select (r.En, r.Bn);

        return match.Cast<(string, string)?>().FirstOrDefault();
    }
}
