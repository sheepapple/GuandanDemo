# Multi-Round Play — Feature Plan

Tracks the work to take the engine from "plays exactly one hand" to "plays a
full match across many hands," with per-team levels, tribute, and a
starting-leader determined by the previous hand's result.

## Scope

**In scope now:**
- Persistent team levels across hands (both teams start at level 2).
- Scoring: 1-2 win = 3 points, 1-3 win = 2 points, 1-4 win = 1 point
  (already computed in `GameLoop.Run`, just not carried anywhere yet).
- Tribute/donation exchange between hands (see below).
- Starting-leader determination for hand 2+, based on tribute.
- Match ends the instant a team's level would be promoted to Ace — that team
  wins the match outright. No hand is ever played at level Ace.

**Explicitly out of scope for this cycle** (tracked separately, don't build now):
- Wild-card substitution in `Hand.Parse` (existing README item, untouched).
- All Ace-level special rules: 1-2/1-3-required-to-win, three-unsuccessful-
  attempts demotion, all-aces-finish demotion. None of these can trigger
  because the match ends the moment Ace would be reached.

## Flow

**Match setup (once):** `TeamLevel = {2, 2}`, `level = 2`, `leader` = random
seat. No tribute before hand 1.

**Per hand, repeated until the match ends:**

1. Generate + shuffle a deck, deal 27 cards to each seat at the current `level`.
2. **If this isn't hand 1**, resolve who leads from `lastResult.FinishOrder`
   (no card exchange yet — that's the deferred tribute slice below):
   - If exactly **one** seat is missing from `FinishOrder` (the 1-3 / 1-4
     case — a single player never emptied their hand), that seat leads
     automatically.
   - If **two** seats are missing (the 1-2 case — the losing team occupies
     both 3rd and 4th, and neither ever finished so their relative order is
     unknown), prompt the table to choose which of the two leads.
3. Play the hand: the existing trick-taking loop, starting from `leader` at
   `level`, until one team empties both hands. Produces a `HandResult`.
4. `TeamLevel[result.WinnerTeam] += result.Points`.
5. **If `TeamLevel[result.WinnerTeam] >= 14` (Ace):** match over, that team
   wins. Stop — no hand is played at level Ace.
6. Otherwise: `level = TeamLevel[result.WinnerTeam]` (the winner is now the
   declarer team setting next hand's level), `lastResult = result`, go to 1.

**Deferred:** the tribute card exchange (reveal highest card, cancellation
via red jokers, return gift) described under "House rules" below is not
part of this slice — leader resolution above stands in for it for now.

## House rules for this game (deviations from the reference rules called out)

1. **Scoring amounts are 3/2/1, not the official 4/2/1.** Already matches
   the numbers in `GameLoop.Run` today — no change needed there, just needs
   to be *applied* to a persistent level instead of discarded after one hand.

2. **Tribute — who pays:**
   - **1-2 win:** both losers pay. Each reveals their highest non-wild
     single card. Unless cancelled (see below), the higher card goes to the
     hand's 1st-place finisher and the lower card to the 2nd-place finisher.
     The loser who paid the **higher** card leads the next hand.
     - **Tie (equal rank):** no "higher" card exists, so both leader and
       card assignment are ambiguous by rank alone. The two *winners*
       decide between themselves who takes which of the two cards; the two
       *losers* decide between themselves who leads. (This needs a UI
       prompt for both pairs to make a choice — not automatic.)
   - **1-3 / 1-4 win:** the single previous-hand **last-place finisher**
     pays their highest non-wild single card to the 1st-place finisher.
     Note the well-known quirk this inherits from the source rules: in a
     1-4 win, last place is actually the *winning* team's own partner, so
     the "payer" isn't always a loser. The tribute payer leads the next hand.

3. **Cancelling tribute ("rebel"):** if the tribute-owing player(s)
   collectively hold both red jokers (either split one-each in the 1-2 case,
   or a single player holding both), tribute is cancelled entirely.
   - Confirmed: when cancelled, **the previous hand's 1st-place finisher
     leads** the next hand (this applies to both the solo case and the 1-2
     case — no "losing team chooses" mechanic).

4. **Return gift:** every player who pays tribute gets a card back from
   whoever received their tribute. Confirmed this applies uniformly,
   including both winners in a 1-2 win. Constraints on the returned card:
   - Rank 10 or lower.
   - Not a wild card.
   - Must be a different card than the tribute card just received.

5. **Ace as the finish line:** once a team's level would be promoted to
   Ace, the match ends immediately and that team wins. No level-Ace hand is
   ever dealt.

## Architecture changes

Today `GameLoop.Run()` is one big imperative method that deals once, plays
one hand, prints results, and returns. It needs to become a loop over hands
with state that survives between them.

- **`MatchState`** (new, `Logic/`): the state that persists across hands.
  - `TeamLevel` — `int[2]`, both start at 2.
  - `MatchWinnerTeam` — `int?`, set once a team is promoted to Ace; drives
    the outer loop's exit condition.
- **`HandResult`** (new, `Data/` or `Logic/`): what a played hand produces —
  `FinishOrder`, `WinnerTeam`, `WinType`, `Points`. `GameLoop.Run`'s tail end
  already computes all of these locally; this just gives them a name so they
  can be passed between hands.
- **`GameLoop.PlayHand(names, hands, level, startingLeader) -> HandResult`**:
  extracted from the current trick-taking `while (!roundOver)` loop plus the
  results computation. It takes **already-dealt** hands rather than dealing
  itself, because tribute needs to move cards between hands *before* play
  starts. `Run()` becomes the outer loop: deal → (tribute, if hand 2+) →
  `PlayHand` → apply points → check Ace → repeat.
- **Tribute step** (new, runs in `Run()` between deal and `PlayHand`):
  - Helper: "highest non-wild single card in a hand" (skip wild cards when
    scanning).
  - Helper: "does this seat/pair of seats collectively hold both red
    jokers."
  - **Not automatic** — even though eligibility (must-donate vs. can-rebel)
    is computed by the engine, the affected player(s) must explicitly act
    each hotseat turn, mirroring `TakeTurn`'s "show state → validate typed
    selection" pattern rather than silently moving cards:
    - Must-donate: prompt shows `"You must give your highest card to
      <recipient>. Your highest card is: <card>."` Player types
      `donate <index>`; engine validates it's the required card.
    - Can-rebel: prompt shows `"You can rebel! You hold both red jokers."`
      Player types `rebel <indices>` to reveal the joker(s).
    - 1-2 case: rebel eligibility is a *team* condition (checked across
      both payers' hands before either prompt fires — one partner might
      hold a single red joker each). If eligible, both payers get the
      rebel prompt in their own hotseat turn; otherwise both get the
      individual must-donate prompt.
  - Recipient(s) then pick a return-gift card (rank ≤10, non-wild,
    different from what they got) — same explicit-selection pattern.
    This needs a new interactive step in `TableView`, similar in shape to
    the existing `TakeTurn` prompt loop.
  - Output: the resulting starting leader for the next `PlayHand` call.
- **Match-end check**: after applying `Points` to `TeamLevel[WinnerTeam]`,
  if the new level would be ≥ 14 (Ace), clamp and stop the loop — declare
  that team the match winner instead of starting another hand.

## Task checklist

**Current slice** (score, level, and leader determination — no card exchange yet):
- [ ] `MatchState` model with per-team level, starts both at 2
- [ ] `HandResult` record (`FinishOrder`, `WinnerTeam`, `WinType`, `Points`)
- [ ] Extract `GameLoop.Run`'s single-hand body into `PlayHand(names, hands, level, startingLeader) -> HandResult`
- [ ] Outer loop in `Run()`: deal → resolve leader → `PlayHand` → apply points → check Ace → repeat
- [ ] Leader resolution: the seat missing from `FinishOrder` leads automatically (1-3/1-4 case); if the
      losing team occupies both 3rd and 4th (1-2 case, two seats missing), prompt the table for which of
      the two leads
- [ ] Match-end / status display: level shown per hand, match-winner banner at Ace

**Deferred to a later slice** (tribute card exchange — no code yet):
- [ ] Tribute helpers: highest non-wild single card, red-joker-holding check (solo + pair)
- [ ] Tribute resolution logic for 1-2 win (higher/lower split, cancellation, equal-rank tie-break)
- [ ] Tribute resolution logic for 1-3 / 1-4 win (single payer, cancellation)
- [ ] Return-gift selection (rank ≤10, non-wild, distinct from tribute card)
- [ ] Console UI for tribute reveal + return-gift picking (extend `TableView`)
- [ ] Update `README.md` checklist to point at this doc / mark items done

## Notes / assumptions to revisit later

- Assumed hand 1 keeps its current random-leader behavior (`rng.Next(4)`)
  since the real "draw the face-up card" mechanic is out of scope here.
- The 1-4 win tribute quirk (payer can be on the winning team) is kept as-is
  per the reference rules since nothing you said contradicts it — flag if
  you'd rather simplify to "the actual losing team always pays."