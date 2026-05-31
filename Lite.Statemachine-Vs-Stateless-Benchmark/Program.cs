using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using Lite.StateMachine;

namespace LiteVsStatelessBenchmark;

public static class Program
{
    public static async Task Main(string[] args)
    {
        if (args.Any(arg => arg.Equals("--smoke", StringComparison.OrdinalIgnoreCase)))
        {
            await SmokeTest.RunAsync();
            return;
        }

        var summaries = args.Length == 0
            ? [BenchmarkRunner.Run<TenStateTransitionBenchmarks>()]
            : BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

        foreach (var summary in summaries)
        {
            BenchmarkVerdict.Print(summary);
        }
    }
}

[MemoryDiagnoser]
[RankColumn]
[ShortRunJob]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class TenStateTransitionBenchmarks
{
    public const int StateCount = 10;
    public const int TransitionsPerTraversal = StateCount - 1;

    private Lite.StateMachine.StateMachine<WorkflowState> liteMachine = default!;
    private WorkflowState statelessCurrentState;
    private Stateless.StateMachine<WorkflowState, WorkflowTrigger> statelessMachine = default!;

    [GlobalSetup]
    public void GlobalSetup()
    {
        liteMachine = CreateLiteStateMachine();
        statelessMachine = CreateStatelessStateMachine();

        Verify(nameof(LiteStateMachine), RunLiteTraversalAsync().GetAwaiter().GetResult());
        Verify(nameof(Stateless), RunStatelessTraversal());
    }

    [Benchmark(Baseline = true, Description = "Lite.StateMachine")]
    public async Task<WorkflowState> LiteStateMachine()
    {
        return await RunLiteTraversalAsync();
    }

    [Benchmark(Description = "Stateless")]
    public WorkflowState Stateless()
    {
        return RunStatelessTraversal();
    }

    private async Task<WorkflowState> RunLiteTraversalAsync()
    {
        await liteMachine.RunAsync(WorkflowState.State1);
        return liteMachine.Context.CurrentStateId;
    }

    private WorkflowState RunStatelessTraversal()
    {
        statelessCurrentState = WorkflowState.State1;

        for (var i = 0; i < TransitionsPerTraversal; i++)
        {
            statelessMachine.Fire(WorkflowTrigger.Next);
        }

        return statelessCurrentState;
    }

    private Stateless.StateMachine<WorkflowState, WorkflowTrigger> CreateStatelessStateMachine()
    {
        var machine = new Stateless.StateMachine<WorkflowState, WorkflowTrigger>(
            () => statelessCurrentState,
            state => statelessCurrentState = state);

        for (var i = 0; i < TransitionsPerTraversal; i++)
        {
            machine.Configure(Workflow.States[i])
                .Permit(WorkflowTrigger.Next, Workflow.States[i + 1]);
        }

        return machine;
    }

    private static Lite.StateMachine.StateMachine<WorkflowState> CreateLiteStateMachine()
    {
        return new Lite.StateMachine.StateMachine<WorkflowState>()
            .RegisterState<LiteState1>(WorkflowState.State1, WorkflowState.State2)
            .RegisterState<LiteState2>(WorkflowState.State2, WorkflowState.State3)
            .RegisterState<LiteState3>(WorkflowState.State3, WorkflowState.State4)
            .RegisterState<LiteState4>(WorkflowState.State4, WorkflowState.State5)
            .RegisterState<LiteState5>(WorkflowState.State5, WorkflowState.State6)
            .RegisterState<LiteState6>(WorkflowState.State6, WorkflowState.State7)
            .RegisterState<LiteState7>(WorkflowState.State7, WorkflowState.State8)
            .RegisterState<LiteState8>(WorkflowState.State8, WorkflowState.State9)
            .RegisterState<LiteState9>(WorkflowState.State9, WorkflowState.State10)
            .RegisterState<LiteState10>(WorkflowState.State10);
    }

    private static void Verify(string benchmarkName, WorkflowState finalState)
    {
        if (finalState != WorkflowState.State10)
        {
            throw new InvalidOperationException(
                $"{benchmarkName} ended in {finalState}; expected {WorkflowState.State10}.");
        }
    }
}

public enum WorkflowState
{
    State1,
    State2,
    State3,
    State4,
    State5,
    State6,
    State7,
    State8,
    State9,
    State10
}

public enum WorkflowTrigger
{
    Next
}

public static class Workflow
{
    public static readonly WorkflowState[] States =
    [
        WorkflowState.State1,
        WorkflowState.State2,
        WorkflowState.State3,
        WorkflowState.State4,
        WorkflowState.State5,
        WorkflowState.State6,
        WorkflowState.State7,
        WorkflowState.State8,
        WorkflowState.State9,
        WorkflowState.State10
    ];
}

public abstract class LiteBenchmarkState : IState<WorkflowState>
{
    public Task OnEntering(Context<WorkflowState> context)
    {
        return Task.CompletedTask;
    }

    public Task OnEnter(Context<WorkflowState> context)
    {
        context.NextState(Result.Success);
        return Task.CompletedTask;
    }

    public Task OnExit(Context<WorkflowState> context)
    {
        return Task.CompletedTask;
    }
}

public sealed class LiteState1 : LiteBenchmarkState;

public sealed class LiteState2 : LiteBenchmarkState;

public sealed class LiteState3 : LiteBenchmarkState;

public sealed class LiteState4 : LiteBenchmarkState;

public sealed class LiteState5 : LiteBenchmarkState;

public sealed class LiteState6 : LiteBenchmarkState;

public sealed class LiteState7 : LiteBenchmarkState;

public sealed class LiteState8 : LiteBenchmarkState;

public sealed class LiteState9 : LiteBenchmarkState;

public sealed class LiteState10 : LiteBenchmarkState;

public static class SmokeTest
{
    public static async Task RunAsync()
    {
        var benchmarks = new TenStateTransitionBenchmarks();
        benchmarks.GlobalSetup();

        var liteFinalState = await benchmarks.LiteStateMachine();
        var statelessFinalState = benchmarks.Stateless();

        Console.WriteLine($"Lite.StateMachine completed {TenStateTransitionBenchmarks.TransitionsPerTraversal} transitions and ended in {liteFinalState}.");
        Console.WriteLine($"Stateless completed {TenStateTransitionBenchmarks.TransitionsPerTraversal} transitions and ended in {statelessFinalState}.");
    }
}

public static class BenchmarkVerdict
{
    public static void Print(Summary summary)
    {
        var results = summary.Reports
            .Where(report => report.Success && report.ResultStatistics is not null)
            .Select(report => new BenchmarkResult(
                FriendlyName(report.BenchmarkCase.Descriptor.WorkloadMethod.Name),
                report.ResultStatistics!.Mean,
                report.GcStats.GetBytesAllocatedPerOperation(report.BenchmarkCase)))
            .ToArray();

        if (results.Length == 0)
        {
            Console.WriteLine("No successful benchmark results were available for a verdict.");
            return;
        }

        var fastest = results.MinBy(result => result.MeanNanoseconds)!;
        var mostMemoryEfficient = results.MinBy(result => result.AllocatedBytes ?? long.MaxValue)!;

        Console.WriteLine();
        Console.WriteLine("Verdict");
        Console.WriteLine($"Fastest: {fastest.Name} at {FormatDuration(fastest.MeanNanoseconds)} per 10-state traversal.");

        if (mostMemoryEfficient.AllocatedBytes is long bytes)
        {
            Console.WriteLine($"Lowest allocation: {mostMemoryEfficient.Name} at {FormatBytes(bytes)} per traversal.");
        }
        else
        {
            Console.WriteLine("Lowest allocation: unavailable; run with MemoryDiagnoser enabled.");
        }
    }

    private static string FriendlyName(string methodName)
    {
        return methodName switch
        {
            nameof(TenStateTransitionBenchmarks.LiteStateMachine) => "Lite.StateMachine",
            nameof(TenStateTransitionBenchmarks.Stateless) => "Stateless",
            _ => methodName
        };
    }

    private static string FormatDuration(double nanoseconds)
    {
        return nanoseconds >= 1_000
            ? $"{nanoseconds / 1_000:N2} us"
            : $"{nanoseconds:N2} ns";
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1024 * 1024)
        {
            return $"{bytes / 1024d / 1024d:N2} MB";
        }

        if (bytes >= 1024)
        {
            return $"{bytes / 1024d:N2} KB";
        }

        return $"{bytes:N0} B";
    }

    private sealed record BenchmarkResult(
        string Name,
        double MeanNanoseconds,
        long? AllocatedBytes);
}
