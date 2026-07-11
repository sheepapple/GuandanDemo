using GuandanDemo.Data;

namespace GuandanDemo.Logic;

public static class GameState
{
    
    // 27 cards each
    public static List<List<Card>> Deal(List<Card> deck, int level)
    {
        var hands = new List<List<Card>> { new(), new(), new(), new() };
        for (int i = 0; i < deck.Count; i++)
            hands[i % 4].Add(deck[i]);

        // sort each hand low -> high in LEVEL order (accounts for power card)
        foreach (var hand in hands)
            hand.Sort((a, b) => a.LevelRank(level).CompareTo(b.LevelRank(level)));

        return hands;
    }
}