using PerftAnalyzer;
using Spectre.Console;

try
{
    string stockfishPath = OperatingSystem.IsWindows() ? "stockfish.exe" : "stockfish";

    string testBotPath = Path.GetFullPath(args[0]);

    if (args.Length < 3)
    {
        AnsiConsole.MarkupLine(
            "[red]Usage:[/] ./PerftDebugger <testBotPath> <depth> <uci position>");
        return 1;
    }

    if (!File.Exists(testBotPath))
    {
        AnsiConsole.MarkupLine($"[red]Engine not found:[/] {testBotPath}");
        return 1;
    }

    if (!int.TryParse(args[1], out int depth) || depth <= 0)
    {
        AnsiConsole.MarkupLine("[red]Depth must be a positive integer.[/]");
        return 1;
    }

    string fen = string.Join(" ", args.Skip(2));

    using var stockfishEngine = new EngineRunner(stockfishPath);
    using var testBotEngine   = new EngineRunner(testBotPath);

    bool   errorFound        = false;
    bool   requiresSearching = true;
    string search            = fen.Contains("moves") ? "" : " moves";

    Style rStyle = new (background: Color.Red,    foreground: Color.Black);
    Style yStyle = new (background: Color.Yellow, foreground: Color.Black);
    Style gStyle = new (background: Color.Green,  foreground: Color.Black);

    while (!errorFound && requiresSearching)
    {
        bool searchAdded = false;
        requiresSearching = false;

        var stockfishResults = stockfishEngine.RunPerft(fen + search, depth);
        var testBotResults = testBotEngine.RunPerft(fen + search, depth);

        var table = new Table()
                   .Title($"position {fen + search}")
                   .Caption($"go perft {depth}")
                   .AddColumn("Move")
                   .AddColumn(testBotEngine.Name)
                   .AddColumn(stockfishEngine.Name)
                   .DoubleBorder();

        var moves = testBotResults.Keys.Concat(stockfishResults.Keys).Distinct().ToArray();

        foreach (string move in moves.Order())
        {
            string wNodes;
            string sNodes;

            if (!testBotResults.TryGetValue(move, out var wRes))
            {
                AnsiConsole.MarkupLine($"[red]Missing move in {testBotEngine.Name}:[/] {move}");
                wNodes = "-";
            }
            else
            {
                wNodes = wRes.ToString("N0");
            }

            if (!stockfishResults.TryGetValue(move, out var sRes))
            {
                AnsiConsole.MarkupLine($"[red]Extra move in {testBotEngine.Name}:[/] {move}");
                sNodes = "-";
            }
            else
            {
                sNodes = sRes.ToString("N0");
            }

            Style style;

            if (wNodes is "-" || sNodes is "-")
            {
                errorFound = true;
                style      = rStyle;
            }
            else if (wNodes != sNodes)
            {
                if (!searchAdded)
                {
                    search            += $" {move}";
                    searchAdded       =  true;
                    requiresSearching =  true;
                }
                style = yStyle;
            }
            else
                style = gStyle;

            table.AddRow(new Text(move, style), new Text(wNodes, style), new Text(sNodes, sNodes == "-" ? rStyle : gStyle));
        }

        var wSum = testBotResults.Sum(x => x.Value);
        var sSum = stockfishResults.Sum(x => x.Value);

        table.Columns[0].Footer = new Text("Total");
        table.Columns[1].Footer = new Text(wSum.ToString("N0"), wSum == sSum ? gStyle : rStyle);
        table.Columns[2].Footer = new Text(sSum.ToString("N0"), gStyle);

        AnsiConsole.Write(table);

        if (errorFound)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[red]Root issue found at:[/] [black on red]{fen + search}[/]");
            return 1;
        }
        if(requiresSearching)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine($"[red]Invalid nodes found, deeper search required:[/]");
            depth--;
        }
        else
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[black on green]No issues found![/]");
            return 0;
        }
    }
}
catch (Exception ex)
{
    AnsiConsole.WriteException(ex);
}

return 0;