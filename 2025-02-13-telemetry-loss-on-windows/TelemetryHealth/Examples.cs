using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;

// IEtwConsumer is not from the article: it stands in for the agent's event pipeline.
internal interface IEtwConsumer
{
    void OnEtwEvent(TraceEvent e);
}

internal static class Examples
{
    // The session setup from the article, wrapped in a method so that it compiles. The statements themselves are unchanged.
    public static TraceEventSession StartProcessSession(IEtwConsumer pipeline)
    {
        TraceEventSession session = new TraceEventSession("ByteSavant-Agent")
        {
            BufferSizeMB = 64,      // larger buffers absorb bursts; size them from measurements, not guesses
            StopOnDispose = true,
        };
        session.EnableProvider("Microsoft-Windows-Kernel-Process", TraceEventLevel.Informational, matchAnyKeywords: 0x10);   // process events
        session.Source.Dynamic.All += pipeline.OnEtwEvent;
        _ = Task.Run(() => session.Source.Process());   // blocks until the session stops
        return session;
    }
}
