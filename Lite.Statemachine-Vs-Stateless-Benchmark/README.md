# Lite.StateMachine vs Stateless Benchmark

This .NET 10 console app compares the transition cost of `Lite.StateMachine` and `Stateless` across the same 10-state workflow:

```text
State1 -> State2 -> State3 -> State4 -> State5 -> State6 -> State7 -> State8 -> State9 -> State10
```

One benchmark operation is a complete traversal of those 10 states, which performs 9 transitions.

## Packages

- `Lite.StateMachine` 2.3.0
- `Stateless` 5.20.1
- `BenchmarkDotNet` 0.15.8

## Run

From this directory:

```powershell
dotnet run -c Release
```

Smoke-test the state paths without running the full benchmark:

```powershell
dotnet run -c Release -- --smoke
```

## Latest Local Result

Command:

```powershell
dotnet run --project .\outputs\LiteVsStatelessBenchmark\LiteVsStatelessBenchmark.csproj -c Release
```

Environment:

- BenchmarkDotNet v0.15.8
- .NET SDK 10.0.300
- Runtime .NET 10.0.8
- Windows 11 24H2

| Method | Mean | Gen0 | Allocated | Result |
| --- | ---: | ---: | ---: | --- |
| Lite.StateMachine | 10.17 us | 0.5188 | 8.02 KB | Fastest and lowest allocation in this run |
| Stateless | 10.72 us | 0.6905 | 10.62 KB | 1.05x mean time, 1.32x allocation vs Lite |

For this short-run benchmark, `Lite.StateMachine` was faster by mean time and more memory-efficient by allocated bytes per traversal.
