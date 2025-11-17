using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using RoutingService.Domain.Services;
using RoutingService.Infrastructure.Algorithms;

namespace PerformanceTests.Benchmarks;

[MemoryDiagnoser]
[SimpleJob(RunStrategy.Throughput, warmupCount: 3, iterationCount: 10)]
public class RoutingAlgorithmBenchmarks
{
    private IRoutingAlgorithm _dijkstraAlgorithm = null!;
    private IRoutingAlgorithm _aStarAlgorithm = null!;
    private IRoutingAlgorithm _connectionScanAlgorithm = null!;
    private Graph _smallGraph = null!;
    private Graph _mediumGraph = null!;
    private Graph _largeGraph = null!;

    [GlobalSetup]
    public void Setup()
    {
        _dijkstraAlgorithm = new DijkstraAlgorithm();
        _aStarAlgorithm = new AStarAlgorithm();
        _connectionScanAlgorithm = new ConnectionScanAlgorithm();

        // Create graphs of different sizes
        _smallGraph = CreateGraph(100, 400);      // 100 nodes, 400 edges
        _mediumGraph = CreateGraph(1000, 4000);   // 1,000 nodes, 4,000 edges
        _largeGraph = CreateGraph(10000, 40000);  // 10,000 nodes, 40,000 edges
    }

    [Benchmark(Description = "Dijkstra - Small graph (100 nodes)")]
    public async Task Dijkstra_SmallGraph()
    {
        var origin = _smallGraph.Nodes.First();
        var destination = _smallGraph.Nodes.Last();
        await _dijkstraAlgorithm.FindShortestPathAsync(origin, destination, _smallGraph, CancellationToken.None);
    }

    [Benchmark(Description = "Dijkstra - Medium graph (1,000 nodes)")]
    public async Task Dijkstra_MediumGraph()
    {
        var origin = _mediumGraph.Nodes.First();
        var destination = _mediumGraph.Nodes.Last();
        await _dijkstraAlgorithm.FindShortestPathAsync(origin, destination, _mediumGraph, CancellationToken.None);
    }

    [Benchmark(Description = "Dijkstra - Large graph (10,000 nodes)")]
    public async Task Dijkstra_LargeGraph()
    {
        var origin = _largeGraph.Nodes.First();
        var destination = _largeGraph.Nodes.Last();
        await _dijkstraAlgorithm.FindShortestPathAsync(origin, destination, _largeGraph, CancellationToken.None);
    }

    [Benchmark(Description = "A* - Small graph (100 nodes)")]
    public async Task AStar_SmallGraph()
    {
        var origin = _smallGraph.Nodes.First();
        var destination = _smallGraph.Nodes.Last();
        await _aStarAlgorithm.FindShortestPathAsync(origin, destination, _smallGraph, CancellationToken.None);
    }

    [Benchmark(Description = "A* - Medium graph (1,000 nodes)")]
    public async Task AStar_MediumGraph()
    {
        var origin = _mediumGraph.Nodes.First();
        var destination = _mediumGraph.Nodes.Last();
        await _aStarAlgorithm.FindShortestPathAsync(origin, destination, _mediumGraph, CancellationToken.None);
    }

    [Benchmark(Description = "A* - Large graph (10,000 nodes)")]
    public async Task AStar_LargeGraph()
    {
        var origin = _largeGraph.Nodes.First();
        var destination = _largeGraph.Nodes.Last();
        await _aStarAlgorithm.FindShortestPathAsync(origin, destination, _largeGraph, CancellationToken.None);
    }

    [Benchmark(Description = "Connection Scan - Medium graph")]
    public async Task ConnectionScan_MediumGraph()
    {
        var origin = _mediumGraph.Nodes.First();
        var destination = _mediumGraph.Nodes.Last();
        await _connectionScanAlgorithm.FindShortestPathAsync(origin, destination, _mediumGraph, CancellationToken.None);
    }

    [Benchmark(Description = "Multi-criteria routing (fastest + cheapest)")]
    public async Task MultiCriteriaRouting()
    {
        var origin = _mediumGraph.Nodes.First();
        var destination = _mediumGraph.Nodes.Last();
        var criteria = new RoutingCriteria
        {
            OptimizeFor = new[] { "time", "cost" },
            Weights = new Dictionary<string, double> { { "time", 0.7 }, { "cost", 0.3 } }
        };
        await _aStarAlgorithm.FindMultiCriteriaPathAsync(origin, destination, _mediumGraph, criteria, CancellationToken.None);
    }

    [Benchmark(Description = "Routing with accessibility constraints")]
    public async Task RoutingWithAccessibility()
    {
        var origin = _mediumGraph.Nodes.First();
        var destination = _mediumGraph.Nodes.Last();
        var constraints = new RoutingConstraints
        {
            RequireWheelchairAccessible = true,
            MaxTransfers = 2
        };
        await _aStarAlgorithm.FindPathWithConstraintsAsync(origin, destination, _mediumGraph, constraints, CancellationToken.None);
    }

    private Graph CreateGraph(int nodeCount, int edgeCount)
    {
        var graph = new Graph();
        var random = new Random(42); // Fixed seed for reproducibility

        // Create nodes
        for (int i = 0; i < nodeCount; i++)
        {
            var node = new Node
            {
                Id = $"node_{i}",
                Latitude = 48.8566 + (random.NextDouble() - 0.5) * 0.1,
                Longitude = 2.3522 + (random.NextDouble() - 0.5) * 0.1
            };
            graph.AddNode(node);
        }

        // Create edges
        for (int i = 0; i < edgeCount; i++)
        {
            var fromNode = graph.Nodes[random.Next(nodeCount)];
            var toNode = graph.Nodes[random.Next(nodeCount)];
            if (fromNode != toNode)
            {
                var edge = new Edge
                {
                    From = fromNode,
                    To = toNode,
                    Weight = random.Next(1, 100),
                    Distance = random.Next(100, 10000)
                };
                graph.AddEdge(edge);
            }
        }

        return graph;
    }
}
