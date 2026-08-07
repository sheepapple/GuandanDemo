using GuandanDemo.Data;
using GuandanDemo.Logic;

namespace GuandanDemo.Generation;

public static class GenerateDeck
{
    // Generates a new deck to be used each major round,
    // with the enum updated to score the high card above Ace

    public static List<Card> Generate()
    {
        var deck = new List<Card>(108); // 54 card deck x2 = 108 cards

        // Add 2 copies of each suit for each rank
        for (int copy = 0; copy < 2; copy++)
        {
            foreach (Suit suit in Enum.GetValues<Suit>())
            foreach (Rank rank in Enum.GetValues<Rank>())
                deck.Add(new StandardCard(rank, suit));
        }
        
        // Add the jokers
        for (int copy = 0; copy < 2; copy++)
        {
            deck.Add(new Joker(JokerColor.Red));
            deck.Add(new Joker(JokerColor.Black));
        }

        return deck;
    }
    
    // Fisher–Yates shuffle, in place
    public static void Shuffle(List<Card> deck, Random rng)
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }
}