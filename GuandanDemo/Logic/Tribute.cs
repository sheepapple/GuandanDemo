using GuandanDemo.Data;

namespace GuandanDemo.Logic;

// Runs between deal and play on hand 2+ (see PLANNING.md). Mutates the freshly dealt
// hands in place — moving tribute and return-gift cards — and returns the seat that
// leads the hand about to be played. No-op card exchange when tribute is cancelled.
public static class Tribute
{
    public static int Resolve(IReadOnlyList<string> names, List<List<Card>> hands, HandResult last, int level)
    {
        var missing = Enumerable.Range(0, 4).Where(s => !last.FinishOrder.Contains(s)).ToList();

        var leader = missing.Count == 1
            ? ResolveSolo(names, hands, last, level, missing[0])
            : ResolvePair(names, hands, last, level, missing[0], missing[1]);

        // Cards that changed hands were appended, not inserted in order — re-sort so
        // the hand display stays low->high in level order, same as a fresh Deal.
        foreach (var hand in hands)
            hand.Sort((a, b) => a.LevelRank(level).CompareTo(b.LevelRank(level)));

        return leader;
    }

    // 1-3 / 1-4 win: the sole seat that never finished pays the previous 1st place.
    private static int ResolveSolo(
        IReadOnlyList<string> names, List<List<Card>> hands, HandResult last, int level, int payer)
    {
        var recipient = last.FinishOrder[0];
        var redJokers = CountRedJokers(hands[payer]);

        if (redJokers == 2)
        {
            TableView.PromptRevealRedJokers(names, hands, payer, redJokers, level);
            return recipient; // cancelled: no cards move, previous 1st place leads
        }

        var tributeCard = HighestNonWild(hands[payer], level);
        var payIdx = TableView.PromptDonate(names, hands, payer, tributeCard, names[recipient], level);
        MoveCard(hands, payer, payIdx, recipient);

        var giftIdx = TableView.PromptReturnGift(names, hands, recipient, tributeCard, level);
        MoveCard(hands, recipient, giftIdx, payer);

        return payer; // paying tribute earns the lead
    }

    // 1-2 win: both losers pay. Ranks differ => higher card's payer leads. Ranks tie =>
    // payers agree who leads, winners agree who takes which (identically ranked) card.
    private static int ResolvePair(
        IReadOnlyList<string> names, List<List<Card>> hands, HandResult last, int level, int payerA, int payerB)
    {
        var recipient1 = last.FinishOrder[0];
        var recipient2 = last.FinishOrder[1];

        var redJokers = CountRedJokers(hands[payerA]) + CountRedJokers(hands[payerB]);
        if (redJokers == 2)
        {
            var aCount = CountRedJokers(hands[payerA]);
            if (aCount > 0) TableView.PromptRevealRedJokers(names, hands, payerA, aCount, level);
            var bCount = CountRedJokers(hands[payerB]);
            if (bCount > 0) TableView.PromptRevealRedJokers(names, hands, payerB, bCount, level);
            return recipient1; // cancelled: no cards move, previous 1st place leads
        }

        var cardA = HighestNonWild(hands[payerA], level);
        var cardB = HighestNonWild(hands[payerB], level);
        var idxA = TableView.PromptDonate(names, hands, payerA, cardA, "the winning team", level);
        var idxB = TableView.PromptDonate(names, hands, payerB, cardB, "the winning team", level);

        int leader, recipientForA, recipientForB;
        var rankA = cardA.LevelRank(level);
        var rankB = cardB.LevelRank(level);

        if (rankA == rankB)
        {
            leader = TableView.PromptChooseLeader(names, payerA, payerB);
            var swap = TableView.PromptSwapTiedCards(names, recipient1, recipient2, cardA, cardB, level);
            recipientForA = swap ? recipient2 : recipient1;
            recipientForB = swap ? recipient1 : recipient2;
        }
        else if (rankA > rankB)
        {
            leader = payerA;
            recipientForA = recipient1;
            recipientForB = recipient2;
        }
        else
        {
            leader = payerB;
            recipientForA = recipient2;
            recipientForB = recipient1;
        }

        MoveCard(hands, payerA, idxA, recipientForA);
        MoveCard(hands, payerB, idxB, recipientForB);

        var giftIdxA = TableView.PromptReturnGift(names, hands, recipientForA, cardA, level);
        MoveCard(hands, recipientForA, giftIdxA, payerA);

        var giftIdxB = TableView.PromptReturnGift(names, hands, recipientForB, cardB, level);
        MoveCard(hands, recipientForB, giftIdxB, payerB);

        return leader;
    }

    private static void MoveCard(List<List<Card>> hands, int from, int index, int to)
    {
        var card = hands[from][index];
        hands[from].RemoveAt(index);
        hands[to].Add(card);
    }

    private static int CountRedJokers(IEnumerable<Card> cards) => cards.Count(c => c is Joker { Color: JokerColor.Red });

    private static Card HighestNonWild(List<Card> hand, int level) =>
        hand.Where(c => !c.IsWild(level)).OrderByDescending(c => c.LevelRank(level)).First();
}