namespace GuandanDemo.Logic;
using GuandanDemo.Data;

// Console renderer for the hotseat demo. Pure presentation: it reads game state and
// draws it, but owns none of the state and mutates nothing. The controller (TakeTurn)
// decides WHEN to render and owns the input prompt; TableView only decides how the
// board LOOKS. Swap this out for a networked view later without touching the engine.
public static class TableView
{
    private const int Width = 56;

    // Hotseat hand-off: clear the previous player's cards off screen, then wait until
    // the next player says they're ready. Called by the controller before RenderTurn.
    public static void PromptReady(string name)
    {
        ClearScreen();
        Console.WriteLine();
        Console.WriteLine($"  Pass the terminal to {name}.");
        Console.Write("  Press Enter when ready… ");
        Console.ReadLine();
    }

    // Full redraw of a single turn. `notice` carries a re-prompt hint (e.g. an illegal
    // play message) so the board stays put while the controller keeps asking for input.
    public static void RenderTurn(
        IReadOnlyList<string> names,
        IReadOnlyList<List<Card>> hands,
        int current,
        Hand? leading,
        int leaderSeat,
        int level,
        string? notice = null)
    {
        ClearScreen();

        var bar = new string('=', Width);
        var title = $"GUANDAN  —  Level {RankStr((Rank)level)}";
        Console.WriteLine();
        Console.WriteLine(bar);
        Console.WriteLine(Center(title));
        Console.WriteLine(bar);
        Console.WriteLine();

        // --- player rows: active seat marked, finished seats show OUT ---
        var nameWidth = 0;
        foreach (var n in names) nameWidth = Math.Max(nameWidth, n.Length);

        for (int s = 0; s < names.Count; s++)
        {
            var marker = s == current ? ">>" : "  ";
            var status = hands[s].Count == 0 ? "OUT" : $"{hands[s].Count} cards";
            Console.WriteLine($" {marker} {names[s].PadRight(nameWidth)}  ({TeamName(s)})  {status}");
        }
        Console.WriteLine();

        // --- table center: the standing play, or a lead prompt ---
        if (leading is null)
            Console.WriteLine("  On table:  — you lead, play any valid hand —");
        else
            Console.WriteLine($"  On table:  {Describe(leading, level)}   (by {names[leaderSeat]})");
        Console.WriteLine();

        // --- current player's hand, indexed for selection ---
        Console.WriteLine($"  {names[current]}'s hand:");
        var hand = hands[current];
        const int perLine = 7;
        Console.Write("   ");
        for (int i = 0; i < hand.Count; i++)
        {
            var cell = CardStr(hand[i], level);
            Console.Write($"[{i,2}] {cell,-4} ");
            if ((i + 1) % perLine == 0 && i + 1 < hand.Count)
                Console.Write("\n   ");
        }
        Console.WriteLine();
        Console.WriteLine();

        // --- actions + optional notice; the controller prints the "> " prompt itself ---
        Console.WriteLine("  Actions:  play <indices>  (e.g. \"play 0 1\")   |   pass");
        if (notice is not null)
            Console.WriteLine($"  ! {notice}");
    }

    // Final standings for the hand. Players still holding cards share last place.
    public static void RenderResults(
        IReadOnlyList<string> names,
        IReadOnlyList<int> finishOrder,
        int winnerTeam,
        string winType,
        int points)
    {
        var bar = new string('=', Width);
        Console.WriteLine();
        Console.WriteLine(bar);
        Console.WriteLine(Center("RESULTS"));
        Console.WriteLine(bar);
        Console.WriteLine();

        var places = new[] { "1st", "2nd", "3rd", "4th" };
        for (int i = 0; i < finishOrder.Count; i++)
            Console.WriteLine($"   {places[i]}   {names[finishOrder[i]]}  ({TeamName(finishOrder[i])})");
        for (int s = 0; s < names.Count; s++)
            if (!finishOrder.Contains(s))
                Console.WriteLine($"   last  {names[s]}  ({TeamName(s)})");

        Console.WriteLine();
        var teamLetter = winnerTeam == 0 ? "A" : "B";
        var pt = points == 1 ? "point" : "points";
        Console.WriteLine($"   Winner:  Team {teamLetter}   ·   {winType} win   ·   {points} {pt}");
        Console.WriteLine(bar);
    }

    // Asked between hands when the losing team took both 3rd and 4th (a 1-2 win for
    // the other team) — neither of them ever finished, so there's no natural "who
    // paid the higher tribute" to fall back on. The team picks who leads.
    public static int PromptChooseLeader(IReadOnlyList<string> names, int seatA, int seatB)
    {
        ClearScreen();
        var bar = new string('=', Width);
        Console.WriteLine();
        Console.WriteLine(bar);
        Console.WriteLine(Center("CHOOSE YOUR LEAD"));
        Console.WriteLine(bar);
        Console.WriteLine();
        Console.WriteLine($"  Team {TeamName(seatA)} finished 3rd and 4th last hand.");
        Console.WriteLine("  Which of you leads the next hand?");
        Console.WriteLine();
        Console.WriteLine($"   [0] {names[seatA]}");
        Console.WriteLine($"   [1] {names[seatB]}");
        Console.WriteLine();

        while (true)
        {
            Console.Write("  > ");
            var input = (Console.ReadLine() ?? "").Trim();
            if (input == "0") return seatA;
            if (input == "1") return seatB;
            Console.WriteLine("  ! Enter 0 or 1.");
        }
    }

    // Shown between hands: each team's current level and the level the next hand
    // will be played at (set by the previous hand's winning team).
    public static void RenderMatchStatus(IReadOnlyList<int> teamLevel, int nextLevel)
    {
        var bar = new string('=', Width);
        Console.WriteLine();
        Console.WriteLine(bar);
        Console.WriteLine(Center("MATCH STATUS"));
        Console.WriteLine(bar);
        Console.WriteLine();
        Console.WriteLine($"   Team A level: {RankStr((Rank)teamLevel[0])}   Team B level: {RankStr((Rank)teamLevel[1])}");
        Console.WriteLine($"   Next hand plays at level {RankStr((Rank)nextLevel)}.");
        Console.WriteLine();
        Console.Write("  > press Enter for the next hand ");
        Console.ReadLine();
    }

    // A team's level has reached Ace — the match ends immediately, no hand is
    // played at level Ace (Ace-specific win/demotion rules are a later slice).
    public static void RenderMatchWinner(int winnerTeam)
    {
        var bar = new string('=', Width);
        Console.WriteLine();
        Console.WriteLine(bar);
        Console.WriteLine(Center("MATCH OVER"));
        Console.WriteLine(bar);
        Console.WriteLine();
        var teamLetter = winnerTeam == 0 ? "A" : "B";
        Console.WriteLine($"   Team {teamLetter} reaches level Ace and wins the match!");
        Console.WriteLine(bar);
    }

    // ---------- display helpers ----------

    // Human-readable one-liner for a hand, e.g. "Pair  7♥ 7♠" or "Straight  3♣ 4♦ 5♠ 6♥ 7♠".
    private static string Describe(Hand hand, int level)
    {
        var cards = string.Join(" ", hand.Cards.Select(c => CardStr(c, level)));
        return $"{FriendlyType(hand.Type)}  {cards}";
    }

    private static string FriendlyType(HandType t) => t switch
    {
        HandType.Single        => "Single",
        HandType.Pair          => "Pair",
        HandType.Triple        => "Triple",
        HandType.FullHouse     => "Full House",
        HandType.Straight      => "Straight",
        HandType.Tube          => "Tube",
        HandType.Plate         => "Plate",
        HandType.Quadruple     => "Bomb (four)",
        HandType.Quintuple     => "Bomb (five)",
        HandType.StraightFlush => "Straight Flush",
        HandType.Sextuple      => "Bomb (six)",
        HandType.Septuple      => "Bomb (seven)",
        HandType.Octuple       => "Bomb (eight)",
        HandType.Nonuple       => "Bomb (nine)",
        HandType.Decuple       => "Bomb (ten)",
        HandType.FourJoker     => "Four Jokers",
        _                      => t.ToString()
    };

    // A level card (this round's power card) is tagged with '*' so it's obvious why
    // a low-looking rank sorts up near the jokers.
    private static string CardStr(Card card, int level) => card switch
    {
        StandardCard c => $"{RankStr(c.Rank)}{SuitStr(c.Suit)}{((int)c.Rank == level ? "*" : "")}",
        Joker j        => j.Color == JokerColor.Red ? "RJ" : "BJ",
        _              => "?"
    };

    private static string RankStr(Rank r) => r switch
    {
        Rank.Ten   => "10",
        Rank.Jack  => "J",
        Rank.Queen => "Q",
        Rank.King  => "K",
        Rank.Ace   => "A",
        _          => ((int)r).ToString()
    };

    private static string SuitStr(Suit s) => s switch
    {
        Suit.Clubs    => "♣", // ♣
        Suit.Diamonds => "♦", // ♦
        Suit.Hearts   => "♥", // ♥
        Suit.Spades   => "♠", // ♠
        _             => "?"
    };

    private static string TeamName(int seat) => seat % 2 == 0 ? "A" : "B";

    private static string Center(string text)
    {
        if (text.Length >= Width) return text;
        var pad = (Width - text.Length) / 2;
        return new string(' ', pad) + text;
    }

    // Console.Clear throws when output is redirected (e.g. some IDE run windows);
    // fall back to a blank gap so the demo still runs.
    private static void ClearScreen()
    {
        try { Console.Clear(); }
        catch (IOException) { Console.WriteLine("\n\n"); }
    }
}
