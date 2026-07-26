// Central game loop
// Read the rules at https://www.pagat.com/climbing/guan_dan.html

namespace GuandanDemo.Logic;
using GuandanDemo.Data;
using GuandanDemo.Generation;

public static class GameLoop
{
    private static readonly List<string> Names =
        ["Team A Player 1", "Team B Player 1", "Team A Player 2", "Team B Player 2"];

    // ---------- MATCH LOOP ----------
    // Plays hands back to back, carrying each team's level across the match, until a
    // team is promoted to level Ace (14) — that team wins the match outright, and no
    // hand is ever played at level Ace. Between hands, only the leader is resolved
    // here; the tribute card exchange is a later slice (see PLANNING.md).
    public static void Run()
    {
        var match = new MatchState();
        var rng = new Random();

        var level = 2;
        var leader = rng.Next(4);          // hand 1 only: no previous result to derive a leader from
        HandResult? lastResult = null;

        while (match.MatchWinnerTeam is null)
        {
            var deck = GenerateDeck.Generate();
            GenerateDeck.Shuffle(deck, rng);
            var hands = Deal(deck, level);

            if (lastResult is not null)
                leader = ResolveNextLeader(Names, lastResult);

            var result = PlayHand(Names, hands, level, leader);

            match.TeamLevel[result.WinnerTeam] += result.Points;
            if (match.TeamLevel[result.WinnerTeam] >= 14)
            {
                match.MatchWinnerTeam = result.WinnerTeam;
                TableView.RenderMatchWinner(result.WinnerTeam);
                break;
            }

            level = match.TeamLevel[result.WinnerTeam];   // winner is the new declarer team
            lastResult = result;
            TableView.RenderMatchStatus(match.TeamLevel, level);
        }
    }

    // ---------- HAND ----------
    // Plays a single hand to completion from already-dealt hands and a starting leader,
    // and returns its result. Owns none of the match-spanning state (level progression,
    // leader-for-next-hand) — that's the caller's job.
    private static HandResult PlayHand(
        IReadOnlyList<string> names,
        List<List<Card>> hands,
        int level,
        int startingLeader)
    {
        // ---------- STATE (owned + mutated ONLY here) ----------
        var current = startingLeader;
        Hand? leading = null; // leading hand, null => current starts the trick
        var leaderSeat = current;
        var consecutivePasses = 0;
        var liveCount = 4;
        List<int> finishOrder = [];
        var roundOver = false; // conditional on whether a team has both finished or not

        // ---------- MAIN LOOP ----------
        while (!roundOver)
        {
            // TakeTurn renders the table, runs the input loop until a LEGAL action, and
            // for a play removes the chosen cards from hands[current] in place.
            var outcome = TakeTurn(current, names, hands, leading, leaderSeat, level);

            switch (outcome)
            {
                case Passed:
                    consecutivePasses++;
                    break;

                case Played played:
                    leading = played.Hand;
                    leaderSeat = current;
                    consecutivePasses = 0;

                    if (hands[current].Count == 0)
                    {
                        finishOrder.Add(current);
                        liveCount--;
                        if (TeamFinished(finishOrder))
                        {
                            roundOver = true;
                            break;
                        }

                        // Teammate gets inserted next, ahead of the remaining opponents, rather
                        // than waiting for normal seat rotation to reach them.
                        current = Partner(current);
                        continue;    // skip trick-check + normal advance
                    }
                    break;
            }

            if (roundOver) break;

            // Trick won once every OTHER live player has passed. If the standing play's
            // owner has finished, they're no longer a live responder, so ALL live players
            // must pass (liveCount) rather than liveCount - 1.
            var passesNeeded = liveCount - (hands[leaderSeat].Count == 0 ? 0 : 1);
            if (consecutivePasses == passesNeeded)
            {
                var nextLeader = (hands[leaderSeat].Count == 0) ? Partner(leaderSeat) : leaderSeat;
                leading = null;
                consecutivePasses = 0;
                current = nextLeader;
                continue;
            }

            current = NextLiveSeat(current, hands);
        }

        // ---------- RESULTS ----------
        var winnerSeat = finishOrder[0];                 // first out is always on the winning team
        var winnerTeam = TeamOf(winnerSeat);

        // Where did the winner's partner place? IndexOf returns -1 in a 1-4 win: the hand ends
        // when the OPPONENTS both finish (3rd out), so the partner — dead last — never gets
        // appended to finishOrder. Treat -1 as 4th place.
        var partnerPlace = finishOrder.IndexOf(Partner(winnerSeat));
        if (partnerPlace == -1) partnerPlace = 3;        // 0-based: 1=>2nd, 2=>3rd, 3=>4th

        var (winType, points) = partnerPlace switch
        {
            1 => ("1-2", 3),   // partner 2nd
            2 => ("1-3", 2),   // partner 3rd
            _ => ("1-4", 1),   // partner 4th / last
        };

        TableView.RenderResults(names, finishOrder, winnerTeam, winType, points);

        return new HandResult(finishOrder, winnerTeam, winType, points);
    }

    // ---------- LEADER RESOLUTION ----------
    // No tribute card exchange yet (see PLANNING.md) — this just works out who leads.
    // Exactly one seat missing from FinishOrder (1-3 / 1-4 win) => that seat leads,
    // since they're the sole player who never finished. Two seats missing (1-2 win)
    // => the losing team took 3rd AND 4th but never finished in that relative order,
    // so the table is asked which of the two leads.
    private static int ResolveNextLeader(IReadOnlyList<string> names, HandResult last)
    {
        var missing = Enumerable.Range(0, 4).Where(s => !last.FinishOrder.Contains(s)).ToList();
        return missing.Count == 1 ? missing[0] : TableView.PromptChooseLeader(names, missing[0], missing[1]);
    }

    // ---------- TURN ----------
    // Renders the table, runs the input loop until a LEGAL action, and mutates ONLY
    // hands[seat] (removes played cards in place). Returns Passed or Played(hand).
    // Reads the full hands/names so it can render; only the acting seat's list is touched.
    private static TurnOutcome TakeTurn(
        int seat,
        IReadOnlyList<string> names,
        List<List<Card>> hands,
        Hand? leading,
        int leaderSeat,
        int level)
    {
        var hand = hands[seat];

        // Hotseat privacy: clear the previous player's cards and wait for this player.
        TableView.PromptReady(names[seat]);

        string? notice = null;
        while (true)
        {
            TableView.RenderTurn(names, hands, seat, leading, leaderSeat, level, notice);
            Console.Write("  > ");

            var input = (Console.ReadLine() ?? "").Trim();
            notice = null; // cleared for the next redraw unless we set it again below

            if (input.Length == 0)
            {
                notice = "Type 'pass' or a play, e.g. \"play 0 1\".";
                continue;
            }

            var lower = input.ToLowerInvariant();

            // --- pass (only legal when there is a standing play to pass on) ---
            if (lower is "pass" or "p")
            {
                if (leading is null)
                {
                    notice = "You are leading — you must play a hand, you can't pass.";
                    continue;
                }
                return new Passed();
            }

            // --- play: allow an optional leading "play" keyword, then read the indices ---
            var body = input;
            if (lower.StartsWith("play")) body = input[4..];

            var tokens = body.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0)
            {
                notice = "No cards selected — give the indices shown next to your cards.";
                continue;
            }

            var indices = new List<int>();
            var bad = false;
            foreach (var t in tokens)
            {
                if (!int.TryParse(t, out var idx) || idx < 0 || idx >= hand.Count || indices.Contains(idx))
                {
                    bad = true;
                    break;
                }
                indices.Add(idx);
            }
            if (bad)
            {
                notice = "Invalid selection — use the distinct indices shown next to your cards.";
                continue;
            }

            var selected = indices.OrderBy(i => i).Select(i => hand[i]).ToList();
            var played = Hand.TryCreate(selected, level);
            if (played is null)
            {
                notice = "That's not a valid combination.";
                continue;
            }
            if (leading is not null && !played.CanBeat(leading))
            {
                notice = "That doesn't beat the hand on the table.";
                continue;
            }

            // Legal play: remove the chosen cards HIGHEST INDEX FIRST so earlier
            // removals don't shift the indices of the ones still to be removed.
            foreach (var i in indices.OrderByDescending(i => i))
                hand.RemoveAt(i);

            return new Played(played);
        }
    }

    // ---------- HELPERS ----------

    // Seat directly opposite — always the same team.
    private static int Partner(int seat) => (seat + 2) % 4;

    // Next seat counterclockwise (ignores whether it is still holding cards).
    private static int NextSeat(int seat) => (seat + 1) % 4;

    // Next seat counterclockwise that still has cards. Assumes at least one other
    // live seat exists (guaranteed while the hand is in progress).
    private static int NextLiveSeat(int seat, IReadOnlyList<List<Card>> hands)
    {
        var s = NextSeat(seat);
        while (hands[s].Count == 0)
            s = NextSeat(s);
        return s;
    }

    // 0 => Team A (seats 0,2), 1 => Team B (seats 1,3).
    private static int TeamOf(int seat) => seat % 2;

    // A hand ends the moment one team has both partners out.
    private static bool TeamFinished(IReadOnlyList<int> finishOrder)
        => (finishOrder.Contains(0) && finishOrder.Contains(2))
        || (finishOrder.Contains(1) && finishOrder.Contains(3));

    private static List<List<Card>> Deal(List<Card> deck, int level)
    {
        var hands = new List<List<Card>> { new(), new(), new(), new() };
        for (int i = 0; i < deck.Count; i++)
            hands[i % 4].Add(deck[i]);

        // sort each hand low→high in LEVEL order (accounts for power card this round)
        foreach (var hand in hands)
            hand.Sort((a, b) => a.LevelRank(level).CompareTo(b.LevelRank(level)));

        return hands;
    }
}