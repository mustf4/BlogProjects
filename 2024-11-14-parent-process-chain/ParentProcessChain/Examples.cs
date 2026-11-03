// The policy example from the article, wrapped in a method so that it compiles. The statement itself is unchanged.
internal static class Examples
{
    public static ChainPolicy PayrollPolicy()
    {
        ChainPolicy policy = new ChainPolicy(
        [
            new LaunchRule("payroll-export.exe",
                [new AncestorRequirement("ContosoPayroll.exe", "Contoso Ltd.")]),

            new LaunchRule("db-maintenance.exe",
                [new AncestorRequirement("ContosoOpsAgent.exe", "Contoso Ltd."),
                 new AncestorRequirement("ContosoScheduler.exe", "Contoso Ltd.")],
                MaxDepth: 2),
        ]);
        return policy;
    }
}
