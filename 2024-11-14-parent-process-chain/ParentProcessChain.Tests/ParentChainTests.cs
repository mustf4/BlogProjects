using Microsoft.Extensions.Time.Testing;
using Xunit;

public class ParentChainTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2024, 11, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly ChainPolicy _policy = new(
    [
        new LaunchRule("payroll-export.exe", [new AncestorRequirement("ContosoPayroll.exe", "Contoso Ltd.")]),
    ]);

    private ProcessRecord Start(ProcessTable table, int id, int parentId, string path, string publisher)
    {
        _time.Advance(TimeSpan.FromSeconds(1));
        return table.OnStarted(new ProcessInfo(new(id, _time.GetUtcNow()), path, publisher), parentId);
    }

    [Fact]
    public void Allows_the_program_when_its_launcher_is_two_levels_up()
    {
        ProcessTable table = new ProcessTable(_time);
        Start(table, 100, 4, @"C:\Windows\explorer.exe", "Microsoft Windows");
        Start(table, 200, 100, @"C:\Program Files\Contoso\ContosoPayroll.exe", "Contoso Ltd.");
        Start(table, 300, 200, @"C:\Windows\System32\cmd.exe", "Microsoft Windows");
        ProcessRecord export = Start(table, 400, 300, @"C:\Program Files\Contoso\payroll-export.exe", "Contoso Ltd.");

        Assert.Equal(LaunchVerdict.Allow, _policy.Evaluate(export).Verdict);
    }

    [Fact]
    public void Blocks_the_same_program_started_by_anything_else()
    {
        ProcessTable table = new ProcessTable(_time);
        Start(table, 100, 4, @"C:\Windows\explorer.exe", "Microsoft Windows");
        Start(table, 200, 100, @"C:\Program Files\Fabrikam\Viewer.exe", "Fabrikam, Inc.");
        ProcessRecord export = Start(table, 300, 200, @"C:\Program Files\Contoso\payroll-export.exe", "Contoso Ltd.");

        Assert.Equal(LaunchVerdict.Block, _policy.Evaluate(export).Verdict);
    }

    [Fact]
    public void Keeps_the_chain_after_the_launcher_has_exited()
    {
        ProcessTable table = new ProcessTable(_time);
        Start(table, 200, 4, @"C:\Program Files\Contoso\ContosoPayroll.exe", "Contoso Ltd.");
        Start(table, 300, 200, @"C:\Windows\System32\cmd.exe", "Microsoft Windows");
        table.OnExited(200);
        _time.Advance(TimeSpan.FromMinutes(10));

        ProcessRecord export = Start(table, 400, 300, @"C:\Program Files\Contoso\payroll-export.exe", "Contoso Ltd.");

        Assert.Equal(LaunchVerdict.Allow, _policy.Evaluate(export).Verdict);
    }

    [Fact]
    public void Ignores_a_parent_ID_that_now_belongs_to_a_newer_process()
    {
        ProcessTable table = new ProcessTable(_time);
        ProcessInfo child = new ProcessInfo(new(400, _time.GetUtcNow()), @"C:\Program Files\Contoso\payroll-export.exe", "Contoso Ltd.");
        Start(table, 200, 4, @"C:\Program Files\Contoso\ContosoPayroll.exe", "Contoso Ltd.");   // starts after the child

        ProcessRecord export = table.OnStarted(child, parentProcessId: 200);

        Assert.Empty(export.Ancestors);
    }
}
