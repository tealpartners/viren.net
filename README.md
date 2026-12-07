[![Build status](https://tealpartners.visualstudio.com/Viren.Net%20Client/_apis/build/status/Viren.Net-CI)](https://tealpartners.visualstudio.com/Viren.Net%20Client/_build/latest?definitionId=76)
# Viren.NET
.NET client for the Viren API 

## Packages
| Package                                        | Version  |
| ---------------------------------------------- | ---------|
| Viren.Core                                     | [![NuGet version](https://badge.fury.io/nu/Viren.Core.svg)](https://badge.fury.io/nu/Viren.Core)|
| Viren.Execution                                | [![NuGet version](https://badge.fury.io/nu/Viren.Execution.svg)](https://badge.fury.io/nu/Viren.Execution) |
| Viren.Execution.Extensions.DependencyInjection | [![NuGet version](https://badge.fury.io/nu/Viren.Execution.Extensions.DependencyInjection.svg)](https://badge.fury.io/nu/Viren.Execution.Extensions.DependencyInjection) |







## Examples
### Viren namespaces and alias
```csharp
using Viren.Execution;
using Environment = Viren.Core.Enums.Environment;
```

### Creating a client
```csharp
var clientSecret = "";
var environment = Environment.Production;
var httpClient = VirenHttpClientFactory.Create(clientSecret, environment);
var executionClient = new ExecutionClient(httpClient);
```

### Retrying failed requests
Retries are disabled by default. Call `WithRetry()` on the options to opt in with the default settings:
```csharp
var options = new VirenExecutionOptions().UseProduction(clientSecret).WithRetry();
var httpClient = VirenHttpClientFactory.Create(options);

// or with dependency injection
services.AddVirenExecution(o => o.UseProduction(clientSecret).WithRetry());
```
Pass a `VirenRetryOptions` to change the settings:
```csharp
var options = new VirenExecutionOptions().UseProduction(clientSecret).WithRetry(new VirenRetryOptions
{
    MaxRetries = 3,                         // default 3
    BaseDelay = TimeSpan.FromSeconds(1),    // default 1s
    MaxDelay = TimeSpan.FromSeconds(30)     // default 30s
});
```
The shorthand overloads accept retry options as well:
```csharp
var httpClient = VirenHttpClientFactory.Create(clientSecret, Environment.Production, new VirenRetryOptions());
services.AddVirenExecution(Environment.Production, clientSecret, new VirenRetryOptions());
```
Network failures, the status codes 408, 429, 500, 502, 503 and 504, and the Cloudflare status codes 520 to 527 are retried with exponential backoff (1s, 2s, 4s, ... with the default `BaseDelay`, capped at `MaxDelay`).
A `Retry-After` header is honoured; if it asks to wait longer than `MaxDelay`, the response is returned without retrying.
Note that `HttpClient.Timeout` (100 seconds by default) applies to all attempts together, not to each attempt.

### Execute calculation
```csharp
var request = new ExecuteCalculationRequest()
{
    Project = "Project",
    Model = "Model",
    Version = 1,
    Revision = null,
    Root = new Dictionary<string, object>
    {
        { "Input", 5 }
    },
    EntryPoint = "RootBlock",

    // Optionally specify an identifier to mark multiple calls as part of a single user session
    ClientSessionId = "my-session-identifier"
};
var calculation = client.Calculation.Execute(request);
calculation.Wait();
return calculation.Result.Result;
```


### Get tables from model
```csharp
var request = new GetLookupTablesRequest()
{
    Project = "Project",
    Model = "Model",
    Version = 1,
    Revision = null,
    GlobalIds = new []{"CarTable", "WageTable"}
};
var tables = client.Model.GetTables(request);
tables.Wait();
return tables.Result.Result;
```
            
