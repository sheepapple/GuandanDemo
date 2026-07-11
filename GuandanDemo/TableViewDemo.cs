using GuandanDemo.Data;
using GuandanDemo.Generation;
using GuandanDemo.Logic;
using System.Text;

namespace GuandanDemo;

// TEMPORARY demo harness so you can SEE TableView in action without the input loop.
// It drives the renderer through a few hand-picked frames with canned state.
//
// Call TableViewDemo.Show() to preview the renderer. This is NOT the entry point — the
// game starts from Program.Main (Main.cs), which runs GameLoop.Run.
//
// Nothing here calls into GameLoop — it does not touch the engine's logic or flow.
public static class TableViewDemo
{
    public static void Show()
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { /* console may not allow it */ }

        const int level = 2;

        // Real deal, fixed seed => the demo looks the same every run.
        var deck = GenerateDeck.Generate();
        GenerateDeck.Shuffle(deck, new Random(20260711));
        var hands = GameState.Deal(deck, level);

        var names = new List<string>
        {
            "Team A Player 1", "Team B Player 1", "Team A Player 2", "Team B Player 2"
        };

        Banner("TableView demo — press Enter to step through each frame.");

        // Frame 1 — opening lead. leading == null, so the table invites a free play.
        // Also shows the hotseat hand-off gate.
        TableView.PromptReady(names[0]);
        TableView.RenderTurn(names, hands, current: 0, leading: null, leaderSeat: 0, level: level);
        Pause();

        // Frame 2 — responding to a standing play (a pair of 7s led by seat 0).
        var sevenPair = Hand.TryCreate(
            new List<Card>
            {
                new StandardCard(Rank.Seven, Suit.Hearts),
                new StandardCard(Rank.Seven, Suit.Spades)
            }, level)!;
        TableView.PromptReady(names[1]);
        TableView.RenderTurn(names, hands, current: 1, leading: sevenPair, leaderSeat: 0, level: level);
        Pause();

        // Frame 3 — an illegal attempt re-prompts with a notice; the board stays put.
        TableView.RenderTurn(names, hands, current: 1, leading: sevenPair, leaderSeat: 0, level: level,
            notice: "That doesn't beat the hand on the table.");
        Pause();

        // Frame 4 — late in the hand: a finished seat shows OUT, everyone's counts shrink.
        var late = new List<List<Card>>
        {
            hands[0].Take(5).ToList(),
            new List<Card>(),               // Team B Player 1 has gone out
            hands[2].Take(3).ToList(),
            hands[3].Take(9).ToList(),
        };
        var kingSingle = Hand.TryCreate(
            new List<Card> { new StandardCard(Rank.King, Suit.Diamonds) }, level)!;
        TableView.PromptReady(names[2]);
        TableView.RenderTurn(names, late, current: 2, leading: kingSingle, leaderSeat: 3, level: level);
        Pause();

        // Frame 5 — results, 1-2 win: Team A takes 1st and 2nd; seats 1 & 3 tie for last.
        TableView.RenderResults(names, new List<int> { 0, 2 }, winnerTeam: 0, winType: "1-2", points: 3);
        Pause();

        // Frame 6 — results, 1-4 win: Team A 1st, Team B 2nd & 3rd, so A's partner is dead last.
        TableView.RenderResults(names, new List<int> { 0, 1, 3 }, winnerTeam: 0, winType: "1-4", points: 1);

        Console.WriteLine();
        Console.WriteLine("  (end of demo)");
    }

    private static void Banner(string text)
    {
        Console.WriteLine();
        Console.WriteLine("  " + text);
        Console.Write("  > press Enter to begin ");
        Console.ReadLine();
    }

    private static void Pause()
    {
        Console.WriteLine();
        Console.Write("  > (demo — press Enter to continue) ");
        Console.ReadLine();
    }
}
