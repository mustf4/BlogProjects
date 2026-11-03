public static class DriverProtocol
{
    // The service supports the current protocol and the one before it,
    // so the service and the driver can be updated in either order.
    public const int Current = 4;
    public const int OldestSupported = 3;

    public static int Negotiate(int driverMinimum, int driverMaximum)
    {
        int version = Math.Min(Current, driverMaximum);
        if (version < Math.Max(OldestSupported, driverMinimum))
            throw new NotSupportedException(
                $"No common protocol: service supports {OldestSupported}-{Current}, driver {driverMinimum}-{driverMaximum}.");
        return version;
    }
}
