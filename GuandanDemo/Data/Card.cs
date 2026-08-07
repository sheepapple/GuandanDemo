namespace GuandanDemo.Data;

public abstract record Card;
public sealed record StandardCard(Rank Rank, Suit Suit) : Card;
public sealed record Joker(JokerColor Color) : Card;

public sealed record WildCard(Card BaseCard, Rank AssignedRank, Suit AssignedSuit) : Card;

public static class CardExtensions
{
    public static bool isWildCard(this Card card, int level) => card switch
    {
        StandardCard c when (int) c.Rank == level && c.Suit == Suit.Hearts => true,
            _ => false
    };
    
    public static int NaturalRank(this Card card) => card switch
    {
        WildCard w => (int)w.AssignedRank,
        StandardCard c => (int)c.Rank,
        Joker => throw new InvalidOperationException(
            "Jokers have no natural rank — they cannot appear in a run."),
        _ => throw new ArgumentOutOfRangeException(nameof(card))
    };

    public static int LevelRank(this Card card, int level) => card switch
    {
        WildCard w => (int)w.AssignedRank,
        StandardCard c when (int)c.Rank == level => 15,   // level card: above ace, below black joker
        StandardCard c => (int)c.Rank,                    // 2..14 in natural position
        Joker { Color: JokerColor.Black } => 16,
        Joker { Color: JokerColor.Red }   => 17,
        _ => throw new ArgumentOutOfRangeException(nameof(card))
    };
}