// ---------------------------------------------------------------------------
// OrdersClient - a tiny console app that CONSUMES the NuGet package
// "OrdersApi.Contracts" (published to GitHub Packages by the producer repo).
//
// Note: there is NO "class Customer" / "class Order" in this project.
// CustomerDto, OrderDto, CreateCustomerRequest, CreateOrderRequest and
// OrderStatus all come from the package. That is the point of sharing a package:
// client and server always agree on the shape of the data.
// ---------------------------------------------------------------------------
using System.Net.Http.Json;
using System.Text.Json;
using OrdersApi.Contracts; // <-- types from the NuGet package

// Base URL: 1st command-line argument, else env var ORDERS_API_URL, else the live demo API.
var baseUrl = args.Length > 0 ? args[0]
    : Environment.GetEnvironmentVariable("ORDERS_API_URL")
      ?? "https://dw200-orders-dotnet-1be2.azurewebsites.net";

// Web defaults = camelCase property names (matches the API's JSON).
// OrderStatus is serialized as a string because the package puts
// [JsonConverter(typeof(JsonStringEnumConverter))] on the enum.
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

using var http = new HttpClient { BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/") };

try
{
    Console.WriteLine($"=== Orders API client ===  ({baseUrl})");

    // 1) Health check -------------------------------------------------------
    Console.WriteLine("\n--- 1. GET /health ---");
    var health = await http.GetAsync("health");
    health.EnsureSuccessStatusCode(); // throws on 4xx/5xx -> caught below -> exit code 1
    Console.WriteLine($"Status: {(int)health.StatusCode} {health.StatusCode}");

    // 2) List customers -----------------------------------------------------
    Console.WriteLine("\n--- 2. GET /api/customers ---");
    var customers = await http.GetFromJsonAsync<List<CustomerDto>>("api/customers", json) ?? [];
    Console.WriteLine($"{"Id",4}  {"Name",-30} Email");
    foreach (var c in customers)
        Console.WriteLine($"{c.Id,4}  {c.Name,-30} {c.Email}");
    Console.WriteLine($"({customers.Count} customers)");

    // 3) Create a customer (unique name/email using a timestamp) -------------
    Console.WriteLine("\n--- 3. POST /api/customers ---");
    var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
    var newCustomer = new CreateCustomerRequest($"Demo Client {stamp}", $"demo.client.{stamp}@example.com");
    var resp = await http.PostAsJsonAsync("api/customers", newCustomer, json);
    resp.EnsureSuccessStatusCode();
    var customer = await resp.Content.ReadFromJsonAsync<CustomerDto>(json)
                   ?? throw new InvalidOperationException("Empty customer response");
    Console.WriteLine($"Created customer #{customer.Id}: {customer.Name} <{customer.Email}>");

    // 4) Create an order for that customer ----------------------------------
    Console.WriteLine("\n--- 4. POST /api/orders ---");
    var newOrder = new CreateOrderRequest(customer.Id, "Training Laptop", 2, 49.99m);
    resp = await http.PostAsJsonAsync("api/orders", newOrder, json);
    resp.EnsureSuccessStatusCode();
    var order = await resp.Content.ReadFromJsonAsync<OrderDto>(json)
                ?? throw new InvalidOperationException("Empty order response");
    Console.WriteLine($"Created order #{order.Id}: {order.Quantity} x {order.Product} = {order.Total:0.00} ({order.Status})");

    // 5) List the customer's orders -----------------------------------------
    Console.WriteLine($"\n--- 5. GET /api/customers/{customer.Id}/orders ---");
    var orders = await http.GetFromJsonAsync<List<OrderDto>>($"api/customers/{customer.Id}/orders", json) ?? [];
    Console.WriteLine($"{"Id",4}  {"Product",-20} {"Qty",3} {"Unit",8} {"Total",9}  Status");
    foreach (var o in orders)
        Console.WriteLine($"{o.Id,4}  {o.Product,-20} {o.Quantity,3} {o.UnitPrice,8:0.00} {o.Total,9:0.00}  {o.Status}");

    Console.WriteLine("\nDone - all calls succeeded.");
    return 0;
}
catch (Exception ex)
{
    // Any failure -> message on stderr and a non-zero exit code (so CI turns red).
    Console.Error.WriteLine($"\nFAILED: {ex.Message}");
    return 1;
}
