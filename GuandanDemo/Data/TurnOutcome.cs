namespace GuandanDemo.Data;

// Outcome of a single turn. Produced by the controller's TakeTurn, consumed by Run.
// Carries only what Run needs; mutating the hand is done inside TakeTurn.
//   Passed = the player declined (only legal when there is a standing play).
//   Played = a legal play; TakeTurn has already removed the cards from the hand.
public abstract record TurnOutcome;
public sealed record Passed : TurnOutcome;
public sealed record Played(Hand Hand) : TurnOutcome;
