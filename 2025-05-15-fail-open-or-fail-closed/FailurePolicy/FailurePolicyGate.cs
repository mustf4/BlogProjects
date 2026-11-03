public enum FailureMode { FailOpen, FailClosed }

public interface IAuditLog
{
    void Record(DateTimeOffset at, string decision, string subject, string outcome, string reason);
}

// Each decision declares how it behaves when the component that normally makes it is unavailable.
public sealed class FailurePolicyGate(IReadOnlyDictionary<string, FailureMode> modes, IAuditLog audit, TimeProvider time)
{
    public bool Decide(string decision, string subject, Func<bool> evaluate)
    {
        try
        {
            return evaluate();
        }
        catch (Exception ex)
        {
            // A decision without a declared mode fails closed, so a missing entry shows up in testing, not in an incident.
            FailureMode mode = modes.GetValueOrDefault(decision, FailureMode.FailClosed);
            bool allowed = mode == FailureMode.FailOpen;
            audit.Record(time.GetUtcNow(), decision, subject, allowed ? "allowed (fail-open)" : "blocked (fail-closed)", ex.Message);
            return allowed;
        }
    }
}
