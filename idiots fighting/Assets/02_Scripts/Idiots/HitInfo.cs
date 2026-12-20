// Small shared "vocabulary" that the attacker and the one being hit both understand.
// This file has no MonoBehaviour, so you do NOT put it on any GameObject. Just keep it in your Assets folder.

// How hard an attack hits. The one being hit decides which reaction animation to play.
//   Light    -> Hurt Light (on the ground)   / Hurt Air (in the air)
//   Medium   -> Hurt Medium (on the ground)  / Fling (in the air)
//   Launch   -> always Fling
//   Ultimate -> always Fling, and it also goes straight through a block
public enum HitStrength
{
    Light,
    Medium,
    Launch,
    Ultimate
}

// The "message" an attack sends to whoever it hits.
public struct HitInfo
{
    public HitStrength strength;
    public int pushDirection; // +1 = push to the right, -1 = push to the left

    public HitInfo(HitStrength strength, int pushDirection)
    {
        this.strength = strength;
        this.pushDirection = pushDirection;
    }
}

// Anything that can be hit implements this (Jeung, Luka, the training dummy...).
public interface IHittable
{
    void ReceiveHit(HitInfo hit);
}

// Implemented by fighters that can win. A fighter who is defeated calls Win() on his opponent.
public interface IWinner
{
    void Win();
}

public interface IDefeat
{
    void Defeat();
}