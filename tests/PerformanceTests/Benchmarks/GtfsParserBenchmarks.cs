using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using DataImport.Infrastructure.Parsers;

namespace PerformanceTests.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RunStrategy.Throughput, warmupCount: 3, iterationCount: 10)]
public class GtfsParserBenchmarks
{
    private GtfsParser _parser = null!;
    private string _smallFeedPath = null!;
    private string _mediumFeedPath = null!;
    private string _largeFeedPath = null!;

    [GlobalSetup]
    public void Setup()
    {
        _parser = new GtfsParser();
        var testDataPath = Path.Combine(AppContext.BaseDirectory, "TestData", "GTFS");

        _smallFeedPath = Path.Combine(testDataPath, "small", "stops.txt");
        _mediumFeedPath = Path.Combine(testDataPath, "medium", "stops.txt");
        _largeFeedPath = Path.Combine(testDataPath, "large", "stops_10000.txt");
    }

    [Benchmark(Description = "Parse 100 stops")]
    public async Task ParseSmallGtfsStops()
    {
        await _parser.ParseStopsAsync(_smallFeedPath, CancellationToken.None);
    }

    [Benchmark(Description = "Parse 1,000 stops")]
    public async Task ParseMediumGtfsStops()
    {
        await _parser.ParseStopsAsync(_mediumFeedPath, CancellationToken.None);
    }

    [Benchmark(Description = "Parse 10,000 stops")]
    public async Task ParseLargeGtfsStops()
    {
        await _parser.ParseStopsAsync(_largeFeedPath, CancellationToken.None);
    }

    [Benchmark(Description = "Parse complete GTFS feed (all files)")]
    public async Task ParseCompleteGtfsFeed()
    {
        var completeFeedPath = Path.Combine(AppContext.BaseDirectory, "TestData", "GTFS", "complete");
        await _parser.ParseCompleteFeedAsync(completeFeedPath, CancellationToken.None);
    }

    [Benchmark(Description = "Parse stop_times.txt (large)")]
    public async Task ParseLargeStopTimes()
    {
        var stopTimesPath = Path.Combine(AppContext.BaseDirectory, "TestData", "GTFS", "large", "stop_times_100000.txt");
        await _parser.ParseStopTimesAsync(stopTimesPath, CancellationToken.None);
    }

    [Benchmark(Description = "Parse shapes.txt (1GB)")]
    public async Task ParseVeryLargeShapes()
    {
        var shapesPath = Path.Combine(AppContext.BaseDirectory, "TestData", "GTFS", "xlarge", "shapes_1gb.txt");
        await _parser.ParseShapesAsync(shapesPath, CancellationToken.None);
    }
}
