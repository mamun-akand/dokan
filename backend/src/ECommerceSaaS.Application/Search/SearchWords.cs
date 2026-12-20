namespace ECommerceSaaS.Application.Search;

/// <summary>
/// Words that mean the same thing to a shopper: one line per thing, Bengali first, then its English
/// names. Banglish needs no line of its own - chini, cheeni and cini already sound like চিনি - so a
/// line is only needed where the words themselves differ (চিনি / sugar, পেঁয়াজ / onion).
/// Add a line whenever shoppers search for something by a name our items don't carry.
/// </summary>
public static class SearchWords
{
    private const string Lines = """
        চিনি, sugar
        লবণ, নুন, salt
        চাল, rice
        ডাল, dal, daal, lentil, lentils
        আটা, atta, flour
        ময়দা, maida, flour
        সুজি, semolina, suji, sooji
        মুড়ি, puffed
        চিড়া, flattened, poha
        তেল, oil
        সয়াবিন, soybean, soyabean, soya
        সরিষা, mustard
        ঘি, ghee
        মাখন, butter
        মসলা, masala, spice, spices
        হলুদ, turmeric
        মরিচ, লঙ্কা, ঝাল, chili, chilli, chilly
        জিরা, cumin
        ধনিয়া, coriander
        আদা, ginger
        রসুন, garlic
        পেঁয়াজ, onion, onions
        আলু, potato, potatoes
        ডিম, egg, eggs
        দুধ, milk
        দই, yogurt, yoghurt, curd
        পনির, paneer
        চিজ, cheese
        পাউরুটি, রুটি, bread
        বিস্কুট, biscuit, biscuits, cookie, cookies
        বাদাম, nut, nuts, peanut, peanuts
        খেজুর, date, dates
        মধু, honey
        চা, tea
        কফি, coffee
        পানি, জল, water
        জুস, juice
        নুডলস, noodle, noodles
        সেমাই, vermicelli
        সাবান, soap
        শ্যাম্পু, shampoo
        টুথপেস্ট, মাজন, toothpaste
        ব্রাশ, brush
        ডায়াপার, diaper, diapers
        টিস্যু, tissue
        ডিটারজেন্ট, detergent
        মশা, mosquito
        কয়েল, coil
        ব্যাটারি, battery, batteries
        খোলা, loose
        কেজি, kg, kilo
        গ্রাম, gm, gram, grams
        লিটার, liter, litre, ltr
        মিলি, ml
        শিশু, বাচ্চা, baby, kids
        মুরগি, chicken
        মাছ, fish
        মাংস, meat
        গরু, beef
        খাসি, mutton
        সবজি, vegetable, vegetables
        ফল, fruit, fruits
        কলা, banana
        আম, mango
        লেবু, lemon
        টমেটো, tomato
        শসা, cucumber
        বেগুন, brinjal, eggplant
        কুমড়া, pumpkin
        লাউ, gourd
        ঢেঁড়স, okra
        পালং, spinach
        ফুলকপি, cauliflower
        বাঁধাকপি, cabbage
        গাজর, carrot
        ছোলা, chickpea, chickpeas
        সুগন্ধি, aromatic
        সিদ্ধ, boiled
        আচার, pickle
        সস, sauce, ketchup
        গুঁড়া, powder
        তরল, liquid
        চকলেট, chocolate
        আইসক্রিম, icecream
        স্যালাইন, saline, orsaline
        মিষ্টি, sweet, sweets
        লাল, red
        সাদা, white
        কালো, black
        বাদামী, brown
        তেলাপোকা, cockroach
        টয়লেট, toilet
        মেঝে, floor
        কাপড়, cloth, clothes
        থালা, dish, dishes
        """;

    /// <summary>Every line as its words, normalised.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Groups { get; } =
        (from line in Lines.Split('\n')
         let words = (from w in line.Split(',') select SearchText.Normalise(w.Trim())).Where(w => w.Length > 0).ToList()
         where words.Count > 1
         select (IReadOnlyList<string>)words).ToList();
}
