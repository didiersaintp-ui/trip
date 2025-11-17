using BenchmarkDotNet.Running;
using PerformanceTests.Benchmarks;

namespace PerformanceTests;

public class Program
{
    public static void Main(string[] args)
    {
        var summary = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
