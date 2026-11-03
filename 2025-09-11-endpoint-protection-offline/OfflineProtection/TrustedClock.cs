public interface ITimeFloorStore
{
    // Persisted in the protected data folder. A real product writes it at most every few minutes.
    DateTimeOffset Floor { get; set; }
}

public sealed class TrustedClock(TimeProvider time, ITimeFloorStore store)
{
    // Never earlier than the latest time the agent has good reason to believe.
    public DateTimeOffset Now
    {
        get
        {
            DateTimeOffset local = time.GetUtcNow();
            if (local < store.Floor)
                return store.Floor;   // the clock went backwards; that must not extend anything's lifetime
            store.Floor = local;
            return local;
        }
    }

    // Times from signed server data, such as a policy's issue time, are trustworthy lower bounds.
    public void Observe(DateTimeOffset signedServerTime)
    {
        if (signedServerTime > store.Floor)
            store.Floor = signedServerTime;
    }
}
