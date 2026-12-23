namespace Passway.Integration.Tests;

public sealed class ImpatientClock : TimeProvider
{
    public TimeSpan LastWait { get; private set; }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        LastWait = dueTime;
        return base.CreateTimer(callback, state, TimeSpan.FromMilliseconds(100), period);
    }
}
