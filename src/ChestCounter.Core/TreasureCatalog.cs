using System.Globalization;

namespace ChestCounter;

public sealed record TreasureOdds(string Kind, string Label, int OneIn, string ShortLabel, string HexColor);

public sealed record TreasureWeek(
    int Number,
    DateTime StartUtc,
    DateTime EndUtc,
    string Title,
    IReadOnlyDictionary<string, string> Prizes);

public sealed record TreasureHour(
    DateTime StartUtc,
    DateTime EndUtc,
    IReadOnlyDictionary<string, double> Boosts,
    string Title = "Hora do Tesouro",
    bool IsGrandFinale = false);

// Treasure-hunt odds, weekly prizes, Golden Week buffs, Treasure Hours and cumulative probability
// mathematics for the Fortnite Chapter 7 "Treasure Hunters" mini-season.
public static class TreasureCatalog
{
    public const string Outfit = "outfit", Token = "token", Car = "car", Pickaxe = "pickaxe",
        Jam = "jam", Loading = "loading", Gizmo = "gizmo";

    public const int TokenOneIn = 137_500;
    public const int OutfitOneIn = 1_562_500;
    public const int CarOneIn = 7_813;

    public static readonly IReadOnlyList<TreasureOdds> Odds =
    [
        new(Token,   "Ficha da Loja Pirata",             TokenOneIn,   "Token Loja Pirata", "#F5B942"),
        new(Outfit,  "Traje Dourado da Semana",         OutfitOneIn,   "Traje Dourado",     "#FF3D6B"),
        new(Car,     "Adesivo / Veículo Dourado",          CarOneIn,   "Veículo Dourado",   "#A78BFA"),
        new(Pickaxe, "Picareta / Acessório de Costas",          568,   "Picareta / Costas", "#4CC9F0"),
        new(Jam,     "Música de Improviso (Jam)",               391,   "Música Jam",        "#3DDC84"),
        new(Loading, "Tela de Carregamento",                    272,   "Tela Carregamento", "#6EE7B7"),
        new(Gizmo,   "Engenhoca do Esquadrão",                  127,   "Engenhoca",         "#94A3B8"),
    ];

    private static DateTime Utc(int month, int day, int hour, int minute = 0) =>
        new(2026, month, day, hour, minute, 0, DateTimeKind.Utc);

    public static readonly DateTime SeasonStartUtc = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime GoldenWeekStartUtc = Utc(11, 28, 14);
    public static readonly DateTime FinalTreasureHourStartUtc = Utc(12, 5, 16, 20); // 11:20 AM ET / 13:20 BRT
    public static readonly DateTime FinalTreasureHourEndUtc = Utc(12, 5, 18, 20);   // 1:20 PM ET / 15:20 BRT (doors open)
    public static readonly DateTime OutOfTimeEventUtc = Utc(12, 5, 19);             // 2:00 PM ET / 16:00 BRT

    public static readonly IReadOnlyList<TreasureWeek> Weeks =
    [
        new(1, Utc(11, 1, 14), Utc(11, 8, 14), "A$AP Arrives", new Dictionary<string, string>
        {
            [Outfit] = "Solid Gold A$AP Rocky",
            [Pickaxe] = "Solid Gold A$AP Rocky's Gauntlets",
            [Car] = "Gold Mercedes-AMG G 63 Decal",
            [Jam] = "No Trespassing",
            [Loading] = "Plunder in Paradise",
        }),
        new(2, Utc(11, 8, 14), Utc(11, 15, 14), "Lil Uzi Arrives", new Dictionary<string, string>
        {
            [Outfit] = "Solid Gold Lil Uzi Vert",
            [Pickaxe] = "Diamond and Gold",
            [Car] = "Gold Cadillac CT5-V Decal",
            [Jam] = "London",
            [Loading] = "So Kawaii",
        }),
        new(3, Utc(11, 15, 14), Utc(11, 22, 14), "Miku Arrives", new Dictionary<string, string>
        {
            [Outfit] = "Solid Gold Hatsune Miku",
            [Pickaxe] = "Golden Miku's Takarakabako",
            [Car] = "Gold Corvette ZR1 (Llama Crew)",
            [Jam] = "PPP",
            [Loading] = "May Fortune Find You",
        }),
        new(4, Utc(11, 22, 14), Utc(11, 28, 14), "Oscar & Teto Arrive", new Dictionary<string, string>
        {
            [Outfit] = "Solid Gold Kasane Teto",
            [Pickaxe] = "Rogue Wave & Tidewalker",
            [Car] = "Gold Lamborghini Urus SE",
            [Jam] = "Sea Shanty",
            [Loading] = "Oscar's Wraps",
        }),
        new(5, GoldenWeekStartUtc, FinalTreasureHourEndUtc, "Semana Dourada · A Caçada Final", new Dictionary<string, string>
        {
            [Outfit] = "Solid Gold Captain X + Semanas 1–4 (×2)",
            [Pickaxe] = "Solid Gold Roasted Meat + Semanas 1–4",
            [Car] = "Golden Llama Crew - Sleek (G 63) + Semanas 1–4",
            [Jam] = "I Follow Rivers (The Magician Remix) + Semanas 1–4",
            [Loading] = "Jones and the Straw Hats + Semanas 1–4",
        }),
    ];

    // Weeks 1–4 standard Treasure Hour multipliers.
    public static readonly IReadOnlyDictionary<string, double> UsualBoosts =
        new Dictionary<string, double> { [Outfit] = 7.5, [Token] = 1.5, [Car] = 10.0 };

    // Nov 28–29 Golden Week regular Treasure Hours (7.5x TH * 2x Golden Week = 15x Outfits).
    public static readonly IReadOnlyDictionary<string, double> GoldenWeekUsualBoosts =
        new Dictionary<string, double> { [Outfit] = 15.0, [Token] = 1.5, [Car] = 10.0 };

    // Final Special Treasure Hour (Dec 5, 16:20–18:20 UTC / 13:20–15:20 BRT):
    // 10x Pirate Shop Access (1 in 13,750), 10x Gold Vehicles (1 in 781), 20x Gold Outfits (10x * 2x Golden Week = 1 in 78,125 specific).
    public static readonly IReadOnlyDictionary<string, double> FinalBoosts =
        new Dictionary<string, double> { [Token] = 10.0, [Outfit] = 20.0, [Car] = 10.0 };

    private static readonly DateTime RegularScheduleEndUtc = Utc(11, 30, 0);

    public static DateTime SeasonEndUtc => Weeks[^1].EndUtc;

    public static bool IsGoldenWeek(DateTime utc) => utc >= GoldenWeekStartUtc && utc < SeasonEndUtc;

    public static double ActiveBaseBoost(string kind, DateTime utc) =>
        kind == Outfit && IsGoldenWeek(utc) ? 2.0 : 1.0;

    public static TreasureWeek? WeekAt(DateTime utc) =>
        Weeks.FirstOrDefault(w => utc >= w.StartUtc && utc < w.EndUtc);

    // The Treasure Hour running at `utc`, or the next scheduled one. Null once the final Treasure Hour has ended.
    public static TreasureHour? CurrentOrNext(DateTime utc)
    {
        if (utc >= FinalTreasureHourEndUtc)
            return null;

        var startDay = utc.Date < SeasonStartUtc.Date ? SeasonStartUtc.Date : utc.Date.AddDays(-1);
        for (var day = startDay; day < RegularScheduleEndUtc; day = day.AddDays(1))
        {
            int hour = day.DayOfWeek switch { DayOfWeek.Saturday => 19, DayOfWeek.Sunday => 2, _ => -1 };
            if (hour < 0) continue;
            var start = DateTime.SpecifyKind(day.AddHours(hour), DateTimeKind.Utc);
            var end = start.AddHours(2);
            if (end > utc && start < RegularScheduleEndUtc)
            {
                var boosts = start >= GoldenWeekStartUtc ? GoldenWeekUsualBoosts : UsualBoosts;
                return new TreasureHour(start, end, boosts);
            }
        }

        var finale = new TreasureHour(
            FinalTreasureHourStartUtc,
            FinalTreasureHourEndUtc,
            FinalBoosts,
            "Última Hora do Tesouro",
            IsGrandFinale: true);

        return finale.EndUtc > utc ? finale : null;
    }

    // Boost multipliers relevant for charts & comparisons at `utc` (active/next Treasure Hour, or FinalBoosts post-season).
    public static IReadOnlyDictionary<string, double> ReferenceBoostsAt(DateTime utc) =>
        CurrentOrNext(utc)?.Boosts ?? FinalBoosts;

    public static bool IsLive(TreasureHour hour, DateTime utc) => utc >= hour.StartUtc && utc < hour.EndUtc;

    // Exact cumulative probability P(X >= 1) = 1 - (1 - 1/oneIn)^chests using high-precision log1p/expm1.
    public static double ChanceOfAtLeastOne(double oneIn, long chests)
    {
        if (chests <= 0 || oneIn <= 0.0 || double.IsNaN(oneIn)) return 0.0;
        if (oneIn <= 1.0) return 1.0;
        double logComplement = chests * double.LogP1(-1.0 / oneIn);
        if (logComplement < -40.0) return 1.0;
        return -double.ExpM1(logComplement);
    }

    public static double ChanceOfAtLeastOne(int oneIn, long chests) =>
        ChanceOfAtLeastOne((double)oneIn, chests);

    // Number of chests required to reach `targetProb` (e.g. 0.50 for 50% coin-flip chance).
    public static long ChestsForTargetProbability(double oneIn, double targetProb)
    {
        if (targetProb <= 0 || oneIn <= 0.0 || double.IsNaN(oneIn)) return 0;
        if (targetProb >= 0.999999) targetProb = 0.999999;
        if (oneIn <= 1.0) return 1;
        return (long)Math.Ceiling(Math.Log(1.0 - targetProb) / double.LogP1(-1.0 / oneIn));
    }

    // Expected number of drops E[X] = chests / oneIn.
    public static double ExpectedPulls(double oneIn, long chests) =>
        chests <= 0 || oneIn <= 0 || double.IsNaN(oneIn) ? 0.0 : chests / oneIn;

    // Human-friendly formatted percentage with smart precision so rare odds clearly show progress.
    public static string FormatChance(double p, bool highPrecision = false)
    {
        var culture = CultureInfo.CurrentCulture;
        double pct = p * 100.0;
        if (pct <= 0.0 || double.IsNaN(pct)) return $"{0.0.ToString("0.00", culture)}%";
        if (pct >= 99.95) return $">{99.9.ToString("0.0", culture)}%";
        if (highPrecision)
            return pct < 1.0 ? $"{pct.ToString("0.000", culture)}%" : $"{pct.ToString("0.00", culture)}%";
        if (pct < 0.01) return $"{pct.ToString("0.000", culture)}%";
        if (pct < 10.0) return $"{pct.ToString("0.00", culture)}%";
        return $"{pct.ToString("0.0", culture)}%";
    }
}
