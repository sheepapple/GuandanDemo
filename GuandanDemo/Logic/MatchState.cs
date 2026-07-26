namespace GuandanDemo.Logic;

// Persists across hands within a match. Both teams start at level 2 (rank Two);
// a team wins the match outright the instant its level would reach Ace (14).
public sealed class MatchState
{
    public int[] TeamLevel = { 2, 2 }; // index 0 = Team A (seats 0,2), 1 = Team B (seats 1,3)
    public int? MatchWinnerTeam;
}
