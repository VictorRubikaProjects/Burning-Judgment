using Event_Bus;

public readonly struct OnGameStateUpdate : IEvent
{
    public readonly GameService.GameState NewState;
    public readonly GameService.GameState OldState;

    public OnGameStateUpdate(GameService.GameState newState, GameService.GameState oldState)
    {
        NewState = newState;
        OldState = oldState;
    }
}