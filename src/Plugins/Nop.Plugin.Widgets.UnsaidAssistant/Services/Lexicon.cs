using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Nop.Plugin.Widgets.UnsaidAssistant.Services;

/// <summary>
/// Understands shopper wording in English, Arabic (MSA), Jordanian dialect and Arabizi.
/// Every word is mapped to a "concept"; each concept knows which English catalog words it matches.
/// </summary>
public static partial class Lexicon
{
    /// <summary>What a concept means for the catalog</summary>
    public record Concept(string Key, string[] CatalogWords, string Category = null, string Intent = null);

    // Concept definitions: key, catalog words to look for, optional category, optional intent
    private static readonly Concept[] _concepts =
    {
        // product types
        new("hearts", new[] { "heart" }, "Signature Hearts"),
        new("box", new[] { "box", "quartet" }, "Gift Boxes"),
        new("brownie", new[] { "brownie", "blondie" }),
        new("cheesecake", new[] { "cheesecake" }),
        new("milkCake", new[] { "tres leches" }),
        new("gateau", new[] { "gâteau" }),
        new("macaron", new[] { "macaron" }),
        new("eclair", new[] { "éclair" }),
        new("tiramisu", new[] { "tiramisu" }),
        new("pie", new[] { "pie", "galette" }),
        new("cake", new[] { "cake", "heart", "sponge" }, "Cakes"),
        new("croissant", new[] { "croissant", "pain au chocolat" }, "Croissants & Pastries"),
        new("tart", new[] { "tart" }, "Tarts & Pies"),
        new("cookie", new[] { "cookie" }, "Cookies & Brownies"),
        new("kids", new[] { "cookie", "brownie", "cupcake", "mini" }),
        new("pastry", new[] { "croissant", "tart", "cookie", "pain au chocolat" }),
        new("coffee", new[] { "croissant", "pain au chocolat", "cookie", "tart", "coffee", "espresso" }, Intent: "pairing"),
        new("sweet", Array.Empty<string>()),

        // flavours
        new("chocolate", new[] { "chocolate", "cocoa", "ganache", "gianduja" }),
        new("vanilla", new[] { "vanilla" }),
        new("strawberry", new[] { "strawberry", "strawberries" }),
        new("raspberry", new[] { "raspberry", "raspberries" }),
        new("berry", new[] { "berry", "berries", "blueberry", "raspberry", "strawberry", "cherry" }),
        new("pistachio", new[] { "pistachio" }),
        new("caramel", new[] { "caramel", "toffee" }),
        new("lemon", new[] { "lemon" }),
        new("rose", new[] { "rose" }),
        new("honey", new[] { "honey" }),
        new("hazelnut", new[] { "hazelnut", "praline", "gianduja" }),
        new("almond", new[] { "almond" }),
        new("redvelvet", new[] { "red velvet" }),
        new("coffeeflavour", new[] { "coffee", "espresso" }),
        new("lavender", new[] { "lavender" }),
        new("cinnamon", new[] { "cinnamon", "chai" }),

        // occasions / feelings (categories)
        new("sorry", new[] { "sorry", "forgive", "apology", "wrong", "fault" }, "I'm Sorry"),
        new("love", new[] { "love", "romance", "forever" }, "I Love You"),
        new("miss", new[] { "miss", "distance", "away" }, "I Miss You"),
        new("thanks", new[] { "thank", "grateful", "gratitude" }, "Thank You"),
        new("mother", new[] { "mother" }),
        new("father", new[] { "father" }),
        new("friend", new[] { "friend" }),
        new("teacher", new[] { "teacher", "mentor" }),
        new("anniversary", new[] { "anniversary", "forever", "love" }, "I Love You"),
        new("gift", Array.Empty<string>(), Intent: "recommend"),

        // modifiers / intents
        new("cheaper", Array.Empty<string>(), Intent: "cheaper"),
        new("sugarfree", Array.Empty<string>(), Intent: "dietary"),
        new("glutenfree", Array.Empty<string>(), Intent: "dietary"),
        new("custom", Array.Empty<string>(), Intent: "custom"),
        new("message", Array.Empty<string>(), Intent: "message"),
        new("recommend", Array.Empty<string>(), Intent: "recommend"),
        new("shipping", Array.Empty<string>(), Intent: "shipping"),
        new("payment", Array.Empty<string>(), Intent: "payment"),
        new("discount", Array.Empty<string>(), Intent: "discount"),
        new("order", Array.Empty<string>(), Intent: "order"),
        new("cart", Array.Empty<string>(), Intent: "cart"),
        new("wishlist", Array.Empty<string>(), Intent: "wishlist"),
        new("category", Array.Empty<string>(), Intent: "category"),
        new("greeting", Array.Empty<string>(), Intent: "greeting"),
        new("thanksbye", Array.Empty<string>(), Intent: "bye"),
    };

    // Words (already normalized) -> concept key. Multi-word phrases are matched on the whole text.
    private static readonly Dictionary<string, string> _words = BuildWords();

    private static readonly (string Phrase, string Concept)[] _phrases =
    {
        ("sugar free", "sugarfree"), ("no sugar", "sugarfree"), ("without sugar", "sugarfree"), ("بدون سكر", "sugarfree"), ("بلا سكر", "sugarfree"), ("خالي من السكر", "sugarfree"), ("bdon sukkar", "sugarfree"), ("bdoon sokar", "sugarfree"),
        ("gluten free", "glutenfree"), ("بدون جلوتين", "glutenfree"), ("بدون غلوتين", "glutenfree"),
        ("red velvet", "redvelvet"), ("ريد فلفت", "redvelvet"),
        ("what do you sell", "category"), ("شو بتبيعو", "category"), ("شو عندكم", "sweet"),
        ("اشي حلو", "sweet"), ("eshi 7elo", "sweet"), ("ishi 7elo", "sweet"),
        ("what should i write", "message"), ("what to write", "message"), ("شو اكتب", "message"), ("شو بكتب", "message"), ("ماذا اكتب", "message"), ("sho aktob", "message"), ("sho bektob", "message"),
        ("make up", "sorry"), ("make it up", "sorry"),
        ("يعطيك العافية", "thanks"), ("عيد زواج", "anniversary"), ("عيد حب", "love"), ("valentine", "love"),
        ("thank you", "thanksbye"),
    };

    private static Dictionary<string, string> BuildWords()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Add(string concept, params string[] words) { foreach (var w in words) d[w] = concept; }

        Add("cake", "cake", "cakes", "كيك", "كيكة", "كيكه", "كعكة", "كعكه", "كعك", "تورتة", "تورته", "قالب", "keka", "kekeh", "cake");
        Add("hearts", "heart", "hearts", "قلب", "قلوب");
        Add("box", "box", "boxes", "بوكس", "علبة");
        Add("brownie", "brownies", "brownie", "براونيز", "بلوندي");
        Add("cheesecake", "cheesecake", "cheesecakes", "تشيزكيك", "تشيز");
        Add("milkCake", "tres", "leches", "tralice", "تريليتشا", "ترليتشا");
        Add("gateau", "gateau", "gâteau", "gâteaux", "جاتو");
        Add("macaron", "macaron", "macarons", "ماكرون");
        Add("eclair", "éclair", "eclair", "eclairs", "اكلير");
        Add("tiramisu", "tiramisu", "تيراميسو");
        Add("pie", "pie", "pies", "فطيرة");
        Add("croissant", "croissant", "croissants", "كرواسون", "كرواسان", "krwason", "crwason");
        Add("tart", "tart", "tarts", "تارت", "تارتة");
        Add("cookie", "cookie", "cookies", "كوكيز", "كوكي", "بسكويت", "kukiz", "cookiz");
        Add("pastry", "pastry", "pastries", "معجنات", "مخبوزات", "بيكري", "bakery");
        Add("coffee", "coffee", "قهوة", "قهوه", "اهوة", "اهوه", "gahwa", "ahwe", "2ahwe", "qahwa", "espresso", "اسبريسو", "latte", "لاتيه", "nescafe", "نسكافيه", "tea", "شاي");
        Add("sweet", "sweet", "sweets", "dessert", "desserts", "حلو", "حلوة", "حلويات", "حلوى", "تحلاية", "7elo", "helo", "7alawiyat", "7lw");

        Add("chocolate", "chocolate", "choco", "شوكولاتة", "شوكولاته", "شوكولا", "شوكلت", "شوكليت", "شوكلاتة", "شكولاتة", "shokolata", "shoklata", "chocolata", "nutella", "نوتيلا");
        Add("vanilla", "vanilla", "فانيلا", "فانيليا", "vanila");
        Add("strawberry", "strawberry", "فراولة", "فراوله", "frawleh", "frawla");
        Add("raspberry", "raspberry", "توت", "رازبيري", "toot");
        Add("berry", "berry", "berries", "blueberry", "توت_بري");
        Add("pistachio", "pistachio", "فستق", "فستق_حلبي", "fosto2", "fostoq", "fozdo2");
        Add("caramel", "caramel", "كراميل", "karamel", "toffee", "توفي");
        Add("lemon", "lemon", "ليمون", "laymoon", "lamon");
        Add("rose", "rose", "ورد", "وردة", "ward");
        Add("honey", "honey", "عسل", "3asal");
        Add("hazelnut", "hazelnut", "بندق", "bonduq", "praline");
        Add("almond", "almond", "لوز", "looz", "lawz");
        Add("coffeeflavour", "mocha", "موكا");
        Add("lavender", "lavender", "لافندر", "خزامى");
        Add("cinnamon", "cinnamon", "قرفة", "قرفه", "2erfeh", "chai");

        Add("sorry", "sorry", "apology", "apologize", "apologise", "forgive", "forgiveness", "angry", "upset", "fight", "fought", "mad",
            "اسف", "آسف", "اسفة", "آسفة", "سامحني", "سامحيني", "اعتذار", "اعتذر", "أعتذر", "اصالح", "أصالح", "اصالحها", "أصالحها", "اصالحه", "أصالحه", "اراضي", "أراضي", "اراضيها", "زعلانة", "زعلانه", "زعلان", "زعلت", "زعلتها", "متخانقين", "تخانقنا", "صلحة", "مصالحة",
            "asif", "asfe", "sam7ini", "sam7eni", "z3lane", "za3lane", "z3lan", "asale7ha", "asal7ha", "sorry");
        Add("love", "love", "lover", "girlfriend", "boyfriend", "wife", "husband", "romantic", "romance", "crush", "valentines",
            "حب", "حبيبتي", "حبيبي", "بحبك", "احبك", "أحبك", "بحبها", "خطيبتي", "خطيبي", "مرتي", "زوجتي", "زوجي", "جوزي", "رومانسي", "رومانسية",
            "7abibti", "habibti", "7abibi", "habibi", "b7ebek", "ba7ebek", "b7bk", "5atibti", "khatibti", "marti");
        Add("miss", "miss", "missing", "far", "distance", "abroad", "travel", "travelling", "goodbye",
            "اشتقت", "اشتقتلك", "مشتاق", "مشتاقة", "مشتاقلك", "وحشتني", "بعيد", "بعيدة", "مسافر", "مسافرة", "سفر", "غربة", "وداع",
            "mshta2", "mshta2a", "ishta2tlak", "eshta2tlek", "msafer", "bi3eed");
        Add("thanks", "thanks", "thank", "grateful", "gratitude", "appreciate", "appreciation",
            "شكر", "شكرا", "شكراً", "امتنان", "ممتن", "ممتنة", "تقدير", "shukran", "shokran", "mamnoon");
        Add("mother", "mom", "mum", "mother", "mama", "mommy", "امي", "أمي", "ماما", "الام", "الأم", "والدتي", "immi", "mama");
        Add("father", "dad", "father", "papa", "daddy", "ابوي", "أبوي", "ابي", "أبي", "بابا", "والدي", "abooy", "baba");
        Add("friend", "friend", "bestie", "bff", "صاحبي", "صاحبتي", "صديقي", "صديقتي", "رفيقتي", "sa7bti", "sa7bi");
        Add("teacher", "teacher", "mentor", "معلم", "معلمة", "معلمتي", "استاذ", "أستاذ", "استاذة", "مس", "teacher's");
        Add("anniversary", "anniversary", "ذكرى");
        Add("kids", "kid", "kids", "children", "child", "kiddos", "اطفال", "أطفال", "ولاد", "الاولاد", "wlad", "atfal");
        Add("gift", "gift", "present", "surprise", "هدية", "هديه", "هدايا", "مفاجأة", "مفاجئة", "hdeyeh", "hdiyye", "hadiyye");

        Add("cheaper", "cheaper", "cheapest", "cheap", "less", "affordable", "budget", "ارخص", "أرخص", "رخيص", "رخيصة", "ارخصلي", "arkhas", "ar5as", "r5ees");
        Add("custom", "customize", "customise", "customized", "personalize", "personalise", "personalized", "custom", "engrave", "name",
            "تخصيص", "خصص", "أخصص", "اخصص", "اسم", "عبارة", "مخصص", "تعديل");
        Add("message", "write", "writing", "message", "quote", "caption", "words", "wording", "note", "card",
            "اكتب", "أكتب", "رسالة", "رساله", "كلام", "جملة", "عبارة_على", "بطاقة", "aktob", "ektob", "resale", "risale");
        Add("recommend", "recommend", "recommendation", "suggest", "suggestion", "best", "popular", "favourite", "favorite", "bestseller", "advise",
            "انصح", "أنصح", "تنصح", "تنصحني", "بتنصحني", "اقترح", "اقترحلي", "تقترح", "رشح", "ترشح", "افضل", "أفضل", "احلى", "أحلى", "انسب", "أنسب",
            "bt2tare7", "ensa7ni", "a7la", "afdal");
        Add("shipping", "ship", "shipping", "delivery", "deliver", "deliveries", "courier", "شحن", "الشحن", "توصيل", "التوصيل", "بتوصلو", "توصلو", "دليفري", "tawseel", "delivery", "btwaslo");
        Add("payment", "pay", "payment", "paypal", "card", "visa", "cash", "cod", "دفع", "الدفع", "بدفع", "ادفع", "فيزا", "كاش", "كاشات", "باي_بال", "edfa3", "bedfa3", "kash");
        Add("discount", "discount", "discounts", "coupon", "coupons", "offer", "offers", "sale", "promo", "promotion", "code",
            "خصم", "خصومات", "كوبون", "كود", "عرض", "عروض", "تخفيض", "تخفيضات", "تنزيلات", "5asm", "khasm", "3rood", "3ard");
        Add("wishlist", "wishlist", "wish list", "wishlists", "favorites", "favourites", "favorite", "saved", "المفضلة", "مفضلة", "المفضله", "قائمة الأمنيات", "قائمة الامنيات", "الويش ليست", "wishlist");
        Add("cart", "cart", "basket", "bag", "total", "subtotal", "سلة", "السلة", "سلتي", "بالسلة", "المجموع", "مجموع", "الحساب", "كم المجموع", "salle", "salti", "majmoo3", "added", "i added", "ضفت", "ضفتهم", "حطيت");
        Add("order", "order", "orders", "tracking", "track", "طلب", "طلبي", "طلبيتي", "طلبية", "طلباتي", "الطلب", "تتبع", "اوردر", "أوردر", "talabi", "talabiyti", "order");
        Add("category", "category", "categories", "sections", "collections", "menu", "اقسام", "أقسام", "الأقسام", "فئات", "تصنيفات", "منيو", "aqsam");
        Add("greeting", "hi", "hello", "hey", "salam", "marhaba", "مرحبا", "مرحبتين", "السلام", "سلام", "اهلا", "أهلا", "هلا", "هاي", "صباح", "مساء", "ahlan", "hala", "mar7aba");
        return d;
    }

    /// <summary>Lower-cases, turns Arabic-Indic digits into 0-9 and unifies common Arabic letter variants</summary>
    public static string Normalize(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text.ToLowerInvariant())
        {
            sb.Append(ch switch
            {
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                'إ' or 'آ' => 'ا',
                'ى' => 'ي',
                'ـ' => '\0',
                '٫' => '.',
                _ => ch
            });
        }
        // remove tashkeel and tatweel
        return DiacriticsRegex().Replace(sb.ToString().Replace("\0", ""), "");
    }

    public static bool IsArabicScript(string text) => ArabicRegex().IsMatch(text ?? "");

    /// <summary>Latin text that uses Arabizi digits (2,3,5,7) inside words, or known Arabizi words</summary>
    public static bool IsArabizi(string text)
    {
        if (string.IsNullOrEmpty(text) || IsArabicScript(text)) return false;
        var lower = text.ToLowerInvariant();
        if (ArabiziDigitsRegex().IsMatch(lower)) return true;
        return Regex.IsMatch(lower, @"\b(sho|shu|badi|bdi|baddi|3ndko|3andkom|fi|eshi|ishi|kaman|ya3ni|wallah|habibti|7abibti|mshan|3shan|bas|kteer|ktir|mni7|tamam|yalla|shukran|marhaba)\b");
    }

    /// <summary>Finds every concept mentioned in the text</summary>
    public static HashSet<string> FindConcepts(string normalized)
    {
        var found = new HashSet<string>();
        foreach (var (phrase, concept) in _phrases)
            if (normalized.Contains(phrase)) found.Add(concept);

        foreach (var raw in Tokens(normalized))
        {
            if (_words.TryGetValue(raw, out var c)) { found.Add(c); continue; }
            // Arabic prefixes: ال (the), و (and), ب (with), ل (for), بال, وال, لل
            foreach (var prefix in new[] { "وال", "بال", "لل", "ال", "و", "ب", "ل" })
                if (raw.Length > prefix.Length + 2 && raw.StartsWith(prefix) && _words.TryGetValue(raw[prefix.Length..], out c)) { found.Add(c); break; }
            // simple English plural
            if (raw.EndsWith('s') && _words.TryGetValue(raw[..^1], out c)) found.Add(c);
        }

        // "thank you" alone is a goodbye, but "thank you cake / gift" is the Thank You occasion
        if (found.Contains("thanksbye") && found.Count > 1) { found.Remove("thanksbye"); found.Add("thanks"); }
        return found;
    }

    public static Concept Get(string key) => _concepts.FirstOrDefault(c => c.Key == key);

    public static IEnumerable<string> Tokens(string normalized) =>
        TokenRegex().Split(normalized).Where(t => t.Length > 1);

    /// <summary>Reads a maximum budget like "under 10 JOD", "أقل من ٥ دنانير", "ta7t 5", "b 20 dinar"</summary>
    public static decimal? FindBudget(string normalized)
    {
        var m = BudgetRegex().Match(normalized);
        if (!m.Success) m = BudgetCurrencyRegex().Match(normalized);
        if (m.Success && decimal.TryParse(m.Groups["n"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v > 0 && v < 10000)
            return v;
        return null;
    }

    [GeneratedRegex(@"[\u0600-\u06FF]")]
    private static partial Regex ArabicRegex();

    [GeneratedRegex(@"[a-z][2357][a-z]|\b[2357][a-z]{2,}|[a-z]{2,}[2357]\b")]
    private static partial Regex ArabiziDigitsRegex();

    [GeneratedRegex(@"[\u064B-\u065F\u0670]")]
    private static partial Regex DiacriticsRegex();

    [GeneratedRegex(@"[^\p{L}\p{N}_']+")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"(under|below|less than|cheaper than|max(imum)?|up to|within|no more than|budget( of| is)?|اقل من|أقل من|تحت|ما بتزيد عن|ما يزيد عن|حدود|بحدود|لحد|ميزانيتي|ta7t|a2al men|a2al min|b7dod|ma bt3adi)\s*(jod|jd|دينار|دنانير)?\s*(?<n>\d+(\.\d+)?)")]
    private static partial Regex BudgetRegex();

    [GeneratedRegex(@"(?<n>\d+(\.\d+)?)\s*(jod|jd|dinar|dinars|دينار|دنانير|ليرة|lira)")]
    private static partial Regex BudgetCurrencyRegex();
}
