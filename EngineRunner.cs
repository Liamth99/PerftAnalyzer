using System.Diagnostics;
using System.Text.RegularExpressions;
using Spectre.Console;

namespace PerftAnalyzer;

public partial class EngineRunner : IDisposable
{
    [GeneratedRegex(@"[a-h]\d[a-h]\d[qrbn]?", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking)]
    private partial Regex MoveRegex { get; }

    private readonly Process      _process;
    private readonly StreamWriter _input;
    private readonly StreamReader _output;
    public readonly  string       Name;
    public readonly  string       Authors;

    public EngineRunner(string path)
    {
        _process                                  = new Process();
        _process.StartInfo.FileName               = path;
        _process.StartInfo.UseShellExecute        = false;
        _process.StartInfo.RedirectStandardInput  = true;
        _process.StartInfo.RedirectStandardOutput = true;
        _process.StartInfo.CreateNoWindow         = true;

        _process.Start();

        _input  = _process.StandardInput;
        _output = _process.StandardOutput;

        SendCommand("uci");
        Name = WaitFor("id name").Substring(8);
        Authors = WaitFor("id author").Substring(10);
        WaitFor("uciok");

        SendCommand("isready");
        WaitFor("readyok");

        AnsiConsole.MarkupLine($"[green]{Name}[/] by [green]{Authors}[/] has launched successfully!");
    }

    public void SendCommand(string command)
    {
        _input.WriteLine(command);
        _input.Flush();
        Thread.Sleep(50);
    }

    private string WaitFor(string token)
    {
        string? line;
        while ((line = _output.ReadLine()) is not null)
        {
            if (line.Contains(token))
                return line;
        }

        return string.Empty;
    }

    public Dictionary<string, long> RunPerft(string fen, int depth)
    {
        AnsiConsole.MarkupLine($"Running [yellow]position {fen}[/] to depth of [yellow]{depth}[/] in [green]{Name}[/]...");
        SendCommand($"position {fen}");
        SendCommand($"go perft {depth}");

        var results = new Dictionary<string, long>();

        string? line;
        while ((line = _output.ReadLine()) is not null)
        {
            if (line.StartsWith("Nodes"))
                break;

            if (MoveRegex.Match(line).Success)
            {
                var    parts = line.Split(':');
                string move  = parts[0].Trim();
                long   count = long.Parse(parts[1].Trim());
                results[move] = count;
            }
        }

        return results;
    }

    public void Dispose()
    {
        try
        {
            if (!_process.HasExited)
            {
                _input.WriteLine("quit");
                _input.Flush();
                _process.WaitForExit();
            }
        }
        catch { }

        _process.Dispose();
    }
}