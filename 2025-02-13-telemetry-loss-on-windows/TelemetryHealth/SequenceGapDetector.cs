public sealed class SequenceGapDetector
{
    private Guid _session;
    private ulong _next;

    public long Missed { get; private set; }
    public int Restarts { get; private set; }

    // Every message carries the driver's session ID (new on each load) and a sequence number.
    public void Observe(Guid session, ulong sequence)
    {
        if (session == _session && sequence > _next)
            Missed += (long)(sequence - _next);
        else if (session != _session && _session != Guid.Empty)
            Restarts++;   // the driver was reloaded; what happened in between is unknown

        if (session != _session || sequence >= _next)
        {
            _session = session;
            _next = sequence + 1;
        }
    }
}
