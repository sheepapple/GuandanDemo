namespace GuandanDemo.Data;
using System;
using System.Collections.Generic;
using System.Linq;

public sealed record Hand
{
    public IReadOnlyList<Card> Cards { get; }
    public HandType Type { get; }
    public int Key { get; }
    public bool IsBomb => Type >= HandType.Quadruple;
    
    private Hand(IReadOnlyList<Card> cards, HandType type, int key)
        => (Cards, Type, Key) = (cards, type, key);


    public bool CanBeat(Hand? leading)
    {
        // Starts the round, any valid hand can be played
        if (leading is null) return true;
        
        if (this.IsBomb && !leading.IsBomb) return true;
        if (!this.IsBomb && leading.IsBomb) return false;
        
        // compare bombs
        if (this.IsBomb && leading.IsBomb)
        {
            if (this.Type > leading.Type) return true;
            if (this.Type < leading.Type) return false;
            return (this.Key > leading.Key); // Has to be strictly higher
        }
        
        // If neither are bombs they must be the same type
        if (this.Type != leading.Type) return false;
        return (this.Key > leading.Key);
    }
    /**
     * TryCreate parses a played hand to determine the type of the hand, its scoring key, etc...
     * Then it calls the private constructor if the hand is valid to create the actual hand object
     */
    public static Hand? TryCreate(IReadOnlyList<Card> cards, int level)
    {
        var parsed = Parse(cards, level); // (HandType, int)?
        if (parsed is null) return null;
        return new Hand(cards, parsed.Value.Type, parsed.Value.Key);
    }

    /**
     * Parses a hand of cards to determine:
     * Type: The type of the hand (Pair, Full House etc..)
     * Key: An integer to be used when comparing two hands only of the SAME TYPE
     */
    private static (HandType Type, int Key)? Parse(IReadOnlyList<Card> cards, int level)
    {
        // Split parsing groups by # of cards in played hand

        if (cards.Count == 1)
        {
            // return single and value of card
            return (HandType.Single, cards[0].LevelRank(level));
        }

        if (cards.Count == 2)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Pair, bombCheck.Value);
            return null;
        }

        if (cards.Count == 3)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Triple, bombCheck.Value);
            return null;
        }

        if (cards.Count == 4)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Quadruple, bombCheck.Value);

            // if joker bomb
            if (cards.All(c => c is Joker))
                return (HandType.FourJoker, 67);
            
            return null;
        }

        if (cards.Count == 5)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Quintuple, bombCheck.Value);

            // Check for full house
            var check = CheckFullHouse(cards, level);
            if (check.HasValue)
                return (HandType.FullHouse, check.Value);
            
            // Check for straight
            check = CheckConsecutiveGroups(cards, 1, 5);
            if (check.HasValue)
            {
                // If is straight... maybe straight flush?
                return (AllSameSuit(cards)) ? 
                    (HandType.StraightFlush, check.Value) : (HandType.Straight, check.Value);
            }

            return null;
        }

        if (cards.Count == 6)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Sextuple, bombCheck.Value);

            // check for tube
            var check = CheckConsecutiveGroups(cards, 2, 3);
            if (check.HasValue)
                return (HandType.Tube, check.Value);

            // Check for plate
            check = CheckConsecutiveGroups(cards, 3, 2);
            if (check.HasValue)
                return (HandType.Plate, check.Value);
            return null;
        }

        if (cards.Count == 7)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Septuple, bombCheck.Value);
            return null;
        }
        
        if (cards.Count == 8)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Octuple, bombCheck.Value);
            return null;
        }

        if (cards.Count == 9)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                return (HandType.Nonuple, bombCheck.Value);
            return null;
        }
        
        if (cards.Count == 10)
        {
            var bombCheck = SameRank(cards, level);
            if (bombCheck.HasValue)
                // if you ever manage to trigger this line of code, congrats
                return (HandType.Decuple, bombCheck.Value);
            return null;
        }

        return null;
    }

    // Helper method to easily complute pairs, triples, quadruples, etc...
    private static int? SameRank(IReadOnlyList<Card> cards, int level)
    {
        var r = cards[0].LevelRank(level);
        return cards.All(c => c.LevelRank(level) == r) ? r : null;
    }

    private static bool AllSameSuit(IReadOnlyList<Card> cards)
    {
        var first = (cards[0] as StandardCard)?.Suit;
        if (first is null) return false;
        return cards.All(c => c is StandardCard sc && sc.Suit == first);
    }
    
    private static int? CheckConsecutiveGroups(IReadOnlyList<Card> cards, int size, int count)
    {
        if (cards.Count != size * count) return null;
        if (cards.Any(c => c is Joker)) return null;

        // group cards natural rank, ace treated high first, if fails then checks low
        var groups = cards
            .GroupBy(c => c.NaturalRank())
            .ToDictionary(g => g.Key, g => g.Count());

        if (groups.Count != count) return null; // right number of groups
        if (groups.Values.Any(v => v != size)) return null; // each group exactly the right size
        
        var ranks = groups.Keys.OrderBy(r => r).ToList();
        
        // If ace high
        if (IsConsecutive(ranks))
            // ^1 syntax means one from end, takes the leading cards rank
            return ranks[^1]; // natural rank so QQKKAA or KKKAAA

        // Ace low fallback
        if (ranks.Contains(14))
        {
            var low = ranks.Select(r => r == 14 ? 1 : r).OrderBy(r => r).ToList();
            if (IsConsecutive(low))
                return low[^1]; // AA2233 or AAA222
        }

        // invalid hand
        return null;
    }
    
    // Used to Check straights and consecutive groups
    private static bool IsConsecutive(IReadOnlyList<int> ordered)
    {
        for (int i = 1; i < ordered.Count; i++)
            if (ordered[i] != ordered[i - 1] + 1) return false;
        return true;
    }

    private static int? CheckFullHouse(IReadOnlyList<Card> cards, int level)
    {
        if (cards.Count != 5) return null; // four house ?
        if (cards.Any(c => c is Joker)) return null; 

        var groups = cards
            .GroupBy(c => c.LevelRank(level))
            .Select(g => (Rank: g.Key, Count: g.Count()))
            .ToList();

        if (groups.Count != 2) return null;

        var triple = groups.FirstOrDefault(g => g.Count == 3);
        var pair   = groups.FirstOrDefault(g => g.Count == 2);

        if (triple.Count != 3 || pair.Count != 2) return null;

        return triple.Rank;
    }


}