# PerftDebugger

Recursively compares perft results between your engine and Stockfish to quickly isolate move generation bugs.

### How it works
- Runs `go perft <depth>` on both engines.
- Compares node counts move-by-move.
- If a mismatch is found, it automatically appends the failing move to the search path and searches one level deeper.
- Repeats until the exact failing position is isolated.

### Usage
  `./PerftDebugger <testBotPath> <depth> <uci position>`

### Arguments
```
<testBotPath>   Path to your UCI-compatible test engine executable
<depth>         Depth to run perft at (integer > 0)
<uci position>  Any valid UCI position string
                (everything after depth is passed directly to the engine)
```

### Examples
```
./PerftDebugger /home/username/projects/ChessBot/cmake-build-debug/ChessBot3 startpos
./PerftDebugger ../../cmake-build-debug/ChessBot 4 startpos moves e2e4
./PerftDebugger ./ChessBot 5 fen rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1
```

### Output
 - Green: Matching node counts
 - Yellow: Node mismatch (will recurse into this move)
 - Red: Missing move or critical root error

### Requirements
  - Stockfish must be installed and accessible as "stockfish" or "stockfish.exe" in PATH.
  - Both engines must support UCI.
  - Should work on any platform but only tested on Linux.

### Output Example

Below is an example of my bot failing. Following the moves, we can see that the black king is trying to move into check, and therefore I know a move generation isn't handling king safety correctly.

<img src="images/fail_example.png">