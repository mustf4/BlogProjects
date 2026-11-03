using System.Text.Json;
using System.Text.Json.Nodes;

// A PreToolUse hook: the tool call arrives as JSON on standard input.
// Exit code 0 lets the call proceed; exit code 2 blocks it and returns standard error to the agent.
JsonNode? input = JsonNode.Parse(Console.In.ReadToEnd());
string session = input?["session_id"]?.GetValue<string>() ?? "";
string tool = input?["tool_name"]?.GetValue<string>() ?? "";
string command = input?["tool_input"]?["command"]?.GetValue<string>() ?? "";

string logFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgentAudit");
Directory.CreateDirectory(logFolder);
File.AppendAllText(Path.Combine(logFolder, "audit.jsonl"),
    JsonSerializer.Serialize(new { at = DateTimeOffset.UtcNow, session, tool, command }) + Environment.NewLine);

// A guard rail against honest mistakes, not a security boundary.
if (command.Contains("push --force", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Force pushes need a human. Ask the user to run this command.");
    return 2;
}
return 0;
