namespace GuandanDemo.Data;

// What a single played hand produces, so the match loop can act on it
// (apply points to the winning team's level, work out who leads next).
public sealed record HandResult(List<int> FinishOrder, int WinnerTeam, string WinType, int Points);

// stupid bih