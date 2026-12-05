# Unstructured P2P Search Simulator

Threaded C# (.NET 8) implementation of **Flooding** and **Random Walk** search algorithms over unstructured peer-to-peer networks, complete with topology validation, hop-by-hop reverse-path replies, CLI/benchmark modes, and a real-time animated Web UI.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Running Tests

```bash
dotnet test
```

## Running the Live Web UI (Animated Graph + Comparison Chart)

```bash
dotnet run --project src/P2PSearch.App
```

Open `http://localhost:5050` in your browser to:
- Load or paste/upload `.cfg`, `.json`, or `.yaml` topologies (and see validation errors on invalid topologies such as `invalid-partitioned.cfg`).
- Click any node on the canvas to toggle it **Online / Offline** in real time.
- Run **Flooding** or **Random Walk** searches with live animated query/reply packets and step-by-step event tracing.
- Compare **Flooding vs. Random Walk** across multiple trials to visualize non-determinism and message counts.

## CLI Mode

```bash
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.cfg n1 r19 6 flooding --trace
dotnet run --project src/P2PSearch.App -- cli topologies/small-12.cfg n1 r19 6 random_walk --runs 5
```

## Benchmark Mode (Tables & CSV for Slides)

```bash
dotnet run --project src/P2PSearch.App -- benchmark --trials 20 --output benchmark-results.csv
```

## Topology Rules Verified on Load

1. **Full connectivity**: Every node must be reachable from every other node (no partitions/islands).
2. **Neighbor bounds**: Every node's neighbor count must be within `[min_neighbors, max_neighbors]`.
3. **Non-empty resources**: Every node must own at least one resource.
4. **No self-loops**: No edge may connect a node to itself.
