# Answers to Technical Questions

## 1. How long did you spend on the coding assignment? What would you add to your solution if you had more time?
I spent approximately **3 to 4 hours** on this assignment. This time was primarily dedicated to setting up a clean architecture, implementing resilient HTTP calls, handling the specific limitations of the third-party APIs (like base currency constraints in the free tier), and writing comprehensive unit tests.

**If I had more time, I would add the following:**
*   **Caching Layer (Redis or In-Memory):** Since cryptocurrency prices and exchange rates don't change every single second and external APIs have rate limits, implementing a caching strategy (e.g., `IMemoryCache` or Distributed Redis Cache) with a sensible TTL (Time-To-Live) would significantly improve performance and prevent 429 Too Many Requests errors.
*   **Advanced Resilience with Polly:** While `IHttpClientFactory` is used, adding explicit Polly policies for Circuit Breaker and Advanced Retries with exponential backoff would make the external API calls even more robust.
*   **Dockerization:** Adding a `Dockerfile` and `docker-compose.yml` to ensure the application runs seamlessly in any environment.
*   **CI/CD Pipeline:** Setting up a basic GitHub Actions workflow to run the unit tests and build the application on every push.

## 2. What was the most useful feature that was added to the latest version of your language of choice?
In **C# 12 (.NET 8)**, one of the most useful and syntactically clean features added is **Primary Constructors** for non-record classes. It significantly reduces boilerplate code when injecting dependencies into services and controllers.

Here is a snippet showing how I would use it (and how it can be applied in this project):

```csharp
// Before C# 12: Standard Dependency Injection
public class CryptoQuoteService : ICryptoQuoteService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<ApiSettings> _apiSettings;

    public CryptoQuoteService(IHttpClientFactory httpClientFactory, IOptions<ApiSettings> apiSettings)
    {
        _httpClientFactory = httpClientFactory;
        _apiSettings = apiSettings;
    }
}

// After C# 12: Using Primary Constructors
public class CryptoQuoteService(IHttpClientFactory httpClientFactory, IOptions<ApiSettings> apiSettings) 
    : ICryptoQuoteService
{
    // httpClientFactory and apiSettings are directly available in the class scope
    public async Task<CryptoQuoteResponse> GetQuoteAsync(string cryptoCode)
    {
        var client = httpClientFactory.CreateClient(HttpClientNames.CoinMarketCap);
        // ... logic
    }
}
```

3. How would you track down a performance issue in production? Have you ever had to do this?
Yes, I have tracked down performance issues in production environments. My approach is systematic:

Observability & APM: I rely on Application Performance Monitoring (APM) tools like Application Insights, Datadog, or Elastic APM. I look for spikes in response times, dependency failures (e.g., slow database queries or slow external API calls), and server metrics (CPU/Memory).

Logs: I check structured logs (using tools like Kibana/Seq and Serilog) filtering by Warning and Error levels or specific TraceIds associated with the degraded endpoints.

.NET CLI Diagnostic Tools: If the issue is a memory leak, high CPU usage, or thread starvation, I use dotnet-counters to monitor runtime metrics live, and dotnet-dump or dotnet-trace to capture memory dumps and profile the application to pinpoint the exact method causing the bottleneck.

4. What was the latest technical book you have read or tech conference you have been to? What did you learn?
The latest book I revisited is "Designing Data-Intensive Applications" by Martin Kleppmann.
It reinforced my understanding of distributed systems, specifically the trade-offs between consistency and availability (CAP theorem), handling eventual consistency, and how to properly design partitioning and replication in databases to ensure high scalability without compromising data integrity.

5. What do you think about this technical assessment?
I found this technical assessment highly practical and well-structured. Unlike purely algorithmic assignments (like LeetCode puzzles), this task accurately reflects the day-to-day challenges of a backend developer: integrating with third-party APIs, handling data transformations, ensuring security via configurations, and adhering to clean code practices. It provides a great canvas to demonstrate architectural thinking.

6. Please, describe yourself using JSON.
```JSON
{
  "developer": {
    "name": "AmirHossein",
    "role": ".NET Software Engineer",
    "characteristics": [
      "Problem Solver",
      "Clean Code Advocate",
      "Continuous Learner",
      "Detail-Oriented"
    ],
    "core_competencies": {
      "language": "C#",
      "framework": ".NET Core / .NET 8",
      "architecture": ["REST API", "Microservices", "Clean Architecture"],
      "testing": ["xUnit", "Moq"]
    },
    "isReadyForNewChallenges": true,
    "coffeeConsumptionPerDay": 3
  }
}
```
