/// <summary>The parts of a match. After Initialization, each turn goes through the rest in order.</summary>
public enum GamePhase
{
    /// <summary>Both players draw their opening hands, and the first player is chosen at random.</summary>
    Initialization,
    /// <summary>The player whose turn it is draws a card.</summary>
    Draw,
    /// <summary>The player can play cards, but not attack, until they press the action button.</summary>
    FirstMain,
    /// <summary>
    /// The start of combat. The player can attack the other player with creatures, or take attackers back
    /// to the bench, until they press the action button. Skipped when they have no creature to attack with.
    /// </summary>
    DeclareAttackers,
    /// <summary>
    /// The target player can declare defenders, or take them back to the bench, until they press the
    /// action button. Without attackers, the rest of combat is skipped.
    /// </summary>
    DeclareDefenders,
    /// <summary>
    /// The attackers attack one at a time, from left to right. Each damages its defender, or the target
    /// player if it has none. Then the attackers and defenders go back to their own benches.
    /// </summary>
    Damage,
    /// <summary>The player can play cards, but not attack, until they press the action button.</summary>
    SecondMain,
    /// <summary>The turn passes to the other player.</summary>
    End
}

public static class GamePhaseExtensions
{
    /// <summary>Whether cards can be played in this phase, and the action button ends it.</summary>
    public static bool IsMain(this GamePhase phase) => phase == GamePhase.FirstMain || phase == GamePhase.SecondMain;
}
