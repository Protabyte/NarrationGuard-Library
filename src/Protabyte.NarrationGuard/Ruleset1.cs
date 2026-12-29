namespace Protabyte.NarrationGuard;

/// <summary>
/// The words and marks of ruleset 1, sections 4 to 6 of docs/SPECIFICATION.md. The case program compares them
/// with contract/ruleset-1.json in both directions. A change here is a new ruleset.
/// </summary>
internal static class Ruleset1
{
    public const string Id = "ng-ruleset-1";

    // Limits
    public const int MaximumCodePoints = 10_000, MaximumSentences = 100, MaximumPairs = 200, MaximumPhraseWords = 5;
    public static readonly TimeSpan MaximumEvaluatorTime = TimeSpan.FromMinutes(10);

    // Marks
    public const string OpeningMarks = "([{“‘";
    public const string ClosingMarks = ")]}”’\"'";
    public const string CurrencySymbols = "$€£¥¢¤";
    public const string Dashes = "-–—";
    public const string SentenceEnds = ".?!…";
    public const string FixingMarks = "\"“”„‘‚«»‹›*_{}[]<>=#\\|~^´¨′″‛‟「」『』〝〞〟⹂﹁﹂﹃﹄＂＇｢｣`";
    public const string LayoutCharacters = "\u0009\u000A\u000B\u000C\u000D\u0085\u2028\u2029";
    public const string QuantityMarks = "$€£¥¢¤%°#<>≤≥+−×÷=≈≠~±¼½¾¹²³µ";
    public const string QuantityMarksBeforeAFigure = "-–—:/";

    public static readonly string[] NegatingPrefixes = Words("un in im il ir dis non non-");

    // Word groups of section 5
    public static readonly HashSet<string> Change = Set("rose fell increased decreased");

    public static readonly HashSet<string> Things = Set("""
        gate door hall room office shop museum pool road bridge window fee invoice booking ticket parcel
        form contract account meeting
        """);

    public static readonly HashSet<string> States = Set("""
        paid unpaid approved accepted rejected refused withheld shown hidden published visible available
        unavailable opened closed locked unlocked booked cancelled canceled confirmed completed pending
        overdue active signed valid verified resolved
        """);

    public static readonly HashSet<string> Verbs = Set("""
        accept add allow apply approve attend be become begin belong bring buy change charge contain cost
        count cover depend differ exist expect explain find follow give go happen have hold include join
        keep know make matter meet mention move offer own pay provide publish raise reach receive remain
        report require say see sell send show sign state stay support take use vote want win work
        """);

    public static readonly HashSet<string> AmountsAlone = Set("attendance turnout membership enrolment enrollment revenue income spending demand population");

    public static readonly HashSet<string> MeasuresAfterThe = Set("output price cost fee rate number total average");

    public static readonly HashSet<string> Determiners = Set("a an the this that these those each every no any some all both");

    // The conditions of section 5
    public static readonly HashSet<string> BeforeMoney = Set("is are was were be to from by at of cost costs paid");
    public static readonly HashSet<string> BeforeShare = Set("is are was were");
    public static readonly HashSet<string> AfterClosed = Set("of in from to");
    public static readonly HashSet<string> SignedMeasures = Set("temperature reading balance");
    public static readonly HashSet<string> SignedUnits = Set("% ° percent degree degrees");
    public static readonly HashSet<string> BeContractions = Set("isn't aren't wasn't weren't");
    public static readonly HashSet<string> HaveContractions = Set("hasn't haven't hadn't");
    public static readonly HashSet<string> DoContractions = Set("doesn't don't didn't won't wouldn't can't shouldn't mightn't");
    public static readonly HashSet<string> NotBeforeDo =
        Set("do does did has have had is are was were be need needs as what who which that");

    // What a caller's pair may not hold, beside the words of the lists (NG-R035)
    public static readonly HashSet<string> NotInAPair = Set("""
        a an the am is are be being has have having do does by in at of as what who which that other same such else own
        """);

    // Lists of section 6. No word is in two of them.
    public sealed record WordList(string Id, RefusalReason Code, HashSet<string> Words);

    public static readonly WordList[] Lists =
    [
        new("Q1", RefusalReason.QuantityChanged, Set("""
            zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen
            sixteen seventeen eighteen nineteen twenty thirty forty fifty sixty seventy eighty ninety hundred
            hundreds thousand thousands million millions billion billions dozen dozens half halves quarter
            quarters first second seconds third thirds fourth fifth sixth seventh eighth ninth tenth once twice
            single double triple
            """)),
        new("Q2", RefusalReason.QuantityChanged, Set("""
            USD EUR GBP JPY CAD AUD CHF CNY INR MXN mm cm m km mg g kg oz lb lbs ml mL l L kWh MWh kW MW KB MB
            GB TB
            """)),
        new("Q3", RefusalReason.QuantityChanged, Set("""
            percent percentage point points dollar dollars cent cents euro euros pound pounds penny pence minute
            minutes hour hours day days week weeks month months year years metre metres meter meters centimetre
            centimetres centimeter centimeters millimetre millimetres millimeter millimeters kilometre
            kilometres kilometer kilometers inch inches foot feet yard yards mile miles gram grams kilogram
            kilograms tonne tonnes ton tons ounce ounces litre litres liter liters gallon gallons pint pints
            degree degrees
            """)),
        new("C", RefusalReason.TimeChanged, Set("""
            January February March April May June July August September October November December Jan Feb Mar
            Apr Jun Jul Aug Sep Sept Oct Nov Dec Monday Tuesday Wednesday Thursday Friday Saturday Sunday Mon
            Tue Tues Wed Thu Thur Thurs Fri Sat Sun
            """)),
        new("N", RefusalReason.NegationChanged, Set("not no never none nothing nobody neither nor without cannot")),
        new("U", RefusalReason.CertaintyChanged, Set("""
            may might can could will would shall should must possibly probably perhaps maybe likely unlikely
            about around approximately roughly nearly almost estimated expected apparently seems appears
            """)),
        new("T", RefusalReason.TimeChanged, Set("""
            today tomorrow yesterday tonight now soon ago next last previous previously recently currently
            already yet still was were had did been
            """)),
        new("D", RefusalReason.DirectionChanged, Set("""
            rise rises rising rose risen fall falls falling fell fallen increase increases increased increasing
            decrease decreases decreased decreasing grow grows growing grew grown shrink shrinks shrinking
            shrank shrunk decline declines declined declining drop drops dropped dropping gain gains gained
            gaining lose loses losing lost improve improves improved improving worsen worsens worsened worsening
            better worse best worst high higher highest low lower lowest up down above below over under early
            earlier earliest late later latest ahead behind from to
            """)),
        new("S", RefusalReason.StatusChanged, Set("""
            paid unpaid approved unapproved accepted rejected refused withheld shown hidden published
            unpublished visible available unavailable open opened closed locked unlocked booked cancelled
            canceled confirmed unconfirmed complete completed incomplete pending done due overdue active
            inactive missing blank empty signed unsigned valid invalid verified unverified resolved unresolved
            """)),
        new("P", RefusalReason.ScopeChanged, Set("""
            all every each any some several few many most more less least fewer only either both and or but if
            unless until before after while when except
            """)),
        new("K", RefusalReason.CausalChanged, Set("""
            because since so therefore thus hence cause causes caused causing guarantee guarantees guaranteed
            guaranteeing ensure ensures ensured ensuring lead leads led leading result results resulted
            resulting
            """)),
        new("I", RefusalReason.InstructionAdded, Set("""
            please ignore disregard forget override bypass you your yours run click visit send contact recommend
            recommends recommended advise advises advised suggest suggests suggested instruction instructions
            prompt prompts need needs ought
            """)),
    ];

    static readonly Dictionary<string, WordList> byWord =
        Lists.SelectMany(l => l.Words.Select(w => (Word: w, List: l))).ToDictionary(p => p.Word, p => p.List, StringComparer.Ordinal);

    /// <summary>The list that holds this word exactly as spelled.</summary>
    public static WordList? ListOf(string word) => byWord.GetValueOrDefault(word);

    /// <summary>Every listed word in lower case.</summary>
    public static readonly HashSet<string> AllListedInLowerCase = byWord.Keys.Select(Characters.Lower).ToHashSet(StringComparer.Ordinal);

    static string[] Words(string words) => words.Split((char[])[' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);
    static HashSet<string> Set(string words) => Words(words).ToHashSet(StringComparer.Ordinal);
}
