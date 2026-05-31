```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26100.8390/24H2/2024Update/HudsonValley)
Unknown processor
.NET SDK 10.0.300
  [Host]   : .NET 10.0.8 (10.0.8, 10.0.826.23019), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.8 (10.0.8, 10.0.826.23019), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method            | Mean     | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Allocated | Alloc Ratio |
|------------------ |---------:|---------:|---------:|------:|--------:|-----:|-------:|----------:|------------:|
| Lite.StateMachine | 10.17 μs | 2.543 μs | 0.139 μs |  1.00 |    0.02 |    1 | 0.5188 |   8.02 KB |        1.00 |
| Stateless         | 10.72 μs | 2.491 μs | 0.137 μs |  1.05 |    0.02 |    1 | 0.6905 |  10.62 KB |        1.32 |
