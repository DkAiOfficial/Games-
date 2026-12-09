namespace MafiaHero.Core
{
    /// <summary>Anything with a cooldown the HUD can display (powers, transformation).</summary>
    public interface ICooldownSource
    {
        float CooldownRemaining { get; }
        float CooldownNormalized { get; }
    }
}
