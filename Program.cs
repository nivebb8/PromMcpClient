using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PrometheusClient;

public class McpRequest
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; set; } = "2.0";

    [JsonPropertyName("method")]
    public string Method { get; set; } = "tools/call";

    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("params")]
    public McpParams Params { get; set; } = new();
}

public class McpParams
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("arguments")]
    public Dictionary<string, object>? Arguments { get; set; }
}

public class McpResponse
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("result")]
    public McpResult? Result { get; set; }

    [JsonPropertyName("error")]
    public McpErrorInfo? Error { get; set; }
}

public class McpResult
{
    [JsonPropertyName("content")]
    public List<McpContent>? Content { get; set; }
}

public class McpContent
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}

public class McpErrorInfo
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Prometheus MCP Client");
        Console.WriteLine("====================");
        Console.WriteLine();

        Console.WriteLine("Before using this client, make sure your Prometheus MCP server is running.");
        Console.WriteLine("   To start the server, open another terminal and run:");
        Console.WriteLine("   cd \"c:\\Users\\nive\\CosmicCopilot\\CosmicCopilot\\sources\\dev\\MCP\\Prometheus\"");
        Console.WriteLine("   dotnet run");
        Console.WriteLine();
        
        Console.Write("Enter MCP server URL (press Enter for http://localhost:5000): ");
        var serverUrl = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(serverUrl))
        {
            serverUrl = "http://localhost:5000";
        }

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("Accept", "application/json, text/event-stream");

        Console.WriteLine($"Testing connection to {serverUrl}...");
        try
        {
            await TestConnection(httpClient, serverUrl);
            Console.WriteLine("Connection successful!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Connection failed: {ex.Message}");
            Console.WriteLine("   Please start the MCP server first and try again.");
            return;
        }

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("What would you like to do?");
            Console.WriteLine("1.  Get available metrics");
            Console.WriteLine("2.  Get rules for a specific metric");  
            Console.WriteLine("3.  Query instant metrics for a cluster");
            Console.WriteLine("4.  Query range metrics (time series)");
            Console.WriteLine("5.  Exit");
            Console.WriteLine();

            Console.Write("Choose option (1-5): ");
            var choice = Console.ReadLine();

            try
            {
                switch (choice)
                {
                    case "1":
                        await GetAvailableMetrics(httpClient, serverUrl);
                        break;
                    case "2":
                        await GetMetricRules(httpClient, serverUrl);
                        break;
                    case "3":
                        await QueryInstantMetrics(httpClient, serverUrl);
                        break;
                    case "4":
                        await QueryRangeMetrics(httpClient, serverUrl);
                        break;
                    case "5":
                        Console.WriteLine("Goodbye!");
                        return;
                    default:
                        Console.WriteLine("Invalid choice. Please enter 1-5.");
                        break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            Console.WriteLine();
            Console.WriteLine("Press any key to continue...");
            Console.ReadKey();
        }
    }

    static async Task TestConnection(HttpClient client, string serverUrl)
    {
        var request = new McpRequest
        {
            Params = new McpParams { Name = "GetAvailableMetricsV2" }
        };

        await CallMcp(client, serverUrl, request);
    }

    static async Task GetAvailableMetrics(HttpClient client, string serverUrl)
    {
        Console.WriteLine();
        Console.WriteLine("Getting available metrics from the MCP server...");
        
        var request = new McpRequest
        {
            Params = new McpParams { Name = "GetAvailableMetricsV2" }
        };

        var result = await CallMcp(client, serverUrl, request);
        Console.WriteLine();
        Console.WriteLine("Available Metrics:");
        Console.WriteLine("==================");
        Console.WriteLine(result);
    }

    static async Task GetMetricRules(HttpClient client, string serverUrl)
    {
        Console.WriteLine();
        Console.WriteLine("Get rules for a specific metric");
        Console.WriteLine("   Common metrics: cpu_usage, memory_usage, disk_usage, network_bytes");
        Console.WriteLine();
        
        Console.Write("Enter metric name: ");
        var metricName = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(metricName))
        {
            Console.WriteLine("Metric name cannot be empty.");
            return;
        }

        var request = new McpRequest
        {
            Params = new McpParams 
            { 
                Name = "GetMetricRules",
                Arguments = new Dictionary<string, object> { ["metricName"] = metricName }
            }
        };

        var result = await CallMcp(client, serverUrl, request);
        Console.WriteLine();
        Console.WriteLine($"Rules for metric \"{metricName}\":");
        Console.WriteLine("=================================");
        Console.WriteLine(result);
    }

    static async Task QueryInstantMetrics(HttpClient client, string serverUrl)
    {
        Console.WriteLine();
        Console.WriteLine("Query instant metrics for a cluster");
        
        Console.WriteLine();
        Console.WriteLine("Available clusters:");
        Console.WriteLine("   • cosmic-test-x01-017-nam-westus-aks (Test)");
        Console.WriteLine("   • cosmic-dev-x01-005-nam-eastus-aks (Dev)");
        Console.WriteLine("   • cosmic-prod-x01-001-nam-centralus-aks (Prod NAM)");
        Console.WriteLine("   • cosmic-prod-x01-002-eur-westeurope-aks (Prod EUR)");
        Console.WriteLine();
        
        Console.Write("Enter cluster name: ");
        var clusterName = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(clusterName))
        {
            Console.WriteLine("Cluster name cannot be empty.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Example queries:");
        Console.WriteLine($"   1. up{{cluster=\"{clusterName}\"}}");
        Console.WriteLine($"   2. rate(container_cpu_usage_seconds_total{{cluster=\"{clusterName}\"}}[5m])");
        Console.WriteLine($"   3. container_memory_usage_bytes{{cluster=\"{clusterName}\"}}");
        Console.WriteLine();

        Console.Write("Enter Prometheus query: ");
        var query = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(query))
        {
            Console.WriteLine("Query cannot be empty.");
            return;
        }

        // Handle if user entered a number (referencing the examples)
        if (query == "1")
        {
            query = $"up{{cluster=\"{clusterName}\"}}";
            Console.WriteLine($"Using example query: {query}");
        }
        else if (query == "2")
        {
            query = $"rate(container_cpu_usage_seconds_total{{cluster=\"{clusterName}\"}}[5m])";
            Console.WriteLine($"Using example query: {query}");
        }
        else if (query == "3")
        {
            query = $"container_memory_usage_bytes{{cluster=\"{clusterName}\"}}";
            Console.WriteLine($"Using example query: {query}");
        }

        var request = new McpRequest
        {
            Params = new McpParams 
            { 
                Name = "QueryPrometheusMetrics",
                Arguments = new Dictionary<string, object> 
                { 
                    ["clusterName"] = clusterName,
                    ["query"] = query
                }
            }
        };

        Console.WriteLine();
        Console.WriteLine($"Querying cluster \"{clusterName}\"...");
        Console.WriteLine($"Query: {query}");
        Console.WriteLine("Please wait...");

        var result = await CallMcp(client, serverUrl, request);
        
        Console.WriteLine();
        Console.WriteLine("Results:");
        Console.WriteLine("========");
        
        try
        {
            if (result.StartsWith("{") || result.StartsWith("["))
            {
                var jsonDoc = JsonDocument.Parse(result);
                var formatted = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine(formatted);
            }
            else
            {
                Console.WriteLine(result);
            }
        }
        catch
        {
            Console.WriteLine(result);
        }
    }

    static async Task QueryRangeMetrics(HttpClient client, string serverUrl)
    {
        Console.WriteLine();
        Console.WriteLine("📈 Query range metrics (time series data)");
        
        Console.Write("🏗️  Enter cluster name: ");
        var clusterName = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(clusterName))
        {
            Console.WriteLine("❌ Cluster name cannot be empty.");
            return;
        }

        Console.Write("🔍 Enter Prometheus query: ");
        var query = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(query))
        {
            Console.WriteLine("❌ Query cannot be empty.");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("⏰ Time range setup:");
        Console.WriteLine("   Format: RFC3339 (e.g., 2024-01-01T00:00:00Z)");
        
        var now = DateTime.UtcNow;
        var oneHourAgo = now.AddHours(-1);
        
        Console.WriteLine("   💡 Recent examples:");
        Console.WriteLine($"      1 hour ago: {oneHourAgo:yyyy-MM-ddTHH:mm:ssZ}");
        Console.WriteLine($"      Now: {now:yyyy-MM-ddTHH:mm:ssZ}");
        Console.WriteLine();

        Console.Write("📅 Start time: ");
        var start = Console.ReadLine();
        
        Console.Write("�� End time: ");
        var end = Console.ReadLine();
        
        Console.WriteLine("   💡 Step examples: 30s, 1m, 5m, 15m, 1h");
        Console.Write("⏱️  Step duration: ");
        var step = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(end) || string.IsNullOrWhiteSpace(step))
        {
            Console.WriteLine("❌ All time parameters are required.");
            return;
        }

        var request = new McpRequest
        {
            Params = new McpParams 
            { 
                Name = "QueryPrometheusRangeMetrics",
                Arguments = new Dictionary<string, object> 
                { 
                    ["clusterName"] = clusterName,
                    ["query"] = query,
                    ["start"] = start,
                    ["end"] = end,
                    ["step"] = step
                }
            }
        };

        Console.WriteLine();
        Console.WriteLine($"🚀 Querying range data for cluster \"{clusterName}\"...");
        Console.WriteLine($"📊 Query: {query}");
        Console.WriteLine($"⏰ Range: {start} to {end} (step: {step})");
        Console.WriteLine("⏳ Please wait...");

        var result = await CallMcp(client, serverUrl, request);
        
        Console.WriteLine();
        Console.WriteLine("📈 Time Series Results:");
        Console.WriteLine("======================");
        
        try
        {
            if (result.StartsWith("{") || result.StartsWith("["))
            {
                var jsonDoc = JsonDocument.Parse(result);
                var formatted = JsonSerializer.Serialize(jsonDoc, new JsonSerializerOptions { WriteIndented = true });
                Console.WriteLine(formatted);
            }
            else
            {
                Console.WriteLine(result);
            }
        }
        catch
        {
            Console.WriteLine(result);
        }
    }

    static async Task<string> CallMcp(HttpClient client, string serverUrl, McpRequest request)
    {
        var jsonContent = JsonSerializer.Serialize(request, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });
        
        Console.WriteLine($"Sending request to {serverUrl}/:");
        Console.WriteLine(jsonContent);
        Console.WriteLine();
        
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
        var response = await client.PostAsync($"{serverUrl}/", content);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        Console.WriteLine($"Response status: {response.StatusCode}");
        Console.WriteLine($"Response content: {responseContent}");
        Console.WriteLine();
        
        response.EnsureSuccessStatusCode();
        
        // Handle Server-Sent Events (SSE) format
        string jsonData = responseContent;
        if (responseContent.StartsWith("event:"))
        {
            // Extract JSON from SSE format
            var lines = responseContent.Split('\n');
            var dataLine = lines.FirstOrDefault(line => line.StartsWith("data: "));
            if (dataLine != null)
            {
                jsonData = dataLine.Substring(6); // Remove "data: " prefix
            }
        }
        
        var mcpResponse = JsonSerializer.Deserialize<McpResponse>(jsonData, new JsonSerializerOptions 
        { 
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
        });

        if (mcpResponse?.Error != null)
        {
            return $"MCP Error: {mcpResponse.Error.Message}";
        }

        if (mcpResponse?.Result?.Content?.Count > 0)
        {
            return mcpResponse.Result.Content.First().Text;
        }

        return "No content returned";
    }
}
