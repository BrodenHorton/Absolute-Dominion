/// <summary>The parts of a match. After Initialization, each turn goes through the rest in order.</summary>
public enum GamePhase
{
    /// <summary>Both players draw their opening hands, and the first player is chosen at random.</summary>
    Initialization,
    /// <summary>The player whose turn it is draws a card.</summary>
    Draw,
    /// <summary>The player can play cards and attack the other player with creatures, until they press the action button.</summary>
    FirstMain,
    /// <summary>Attacking creatures go back to their own bench.</summary>
    Combat,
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
