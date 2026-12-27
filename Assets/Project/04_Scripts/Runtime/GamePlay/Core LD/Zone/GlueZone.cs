using UnityEngine;

public class GlueZone : Zone
{
    protected override void Enter(Actor actor)
    {
        base.Enter(actor);

        if (actor is PlayerCharacter player && player.GetZoneCount(Type) == 1)
        {
            player.GlueUiEffect(enter: true);
        }
    }

    protected override void Exit(Actor actor)
    {
        base.Exit(actor);

        if (actor is PlayerCharacter player && !player.IsInZone(Type))
        {
            player.GlueUiEffect(enter: false);
        }
    }
}