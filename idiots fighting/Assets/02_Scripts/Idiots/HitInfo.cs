
public enum HitStrength
{
    Light,
    Medium,
    Launch,
    Ultimate
}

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

public interface IHittable
{
    void ReceiveHit(HitInfo hit);
}

public interface IWinner
{
    void Win();
}

public interface IDefeat
{
    void Defeat();
}