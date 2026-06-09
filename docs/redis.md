# Redis Integration

The core package is provider-agnostic. Redis support lives in `CentralizedHybridCache.StackExchangeRedis`.

Registration:

```csharp
builder.Services.AddCentralizedHybridCacheWithRedis(builder.Configuration);
```

Configuration:

```json
{
  "CentralizedHybridCache": {
    "Redis": {
      "Enabled": true,
      "ConnectionStringName": "Redis",
      "InstanceName": "demo:"
    }
  },
  "ConnectionStrings": {
    "Redis": "localhost:6379"
  }
}
```

Behavior:
- If `Enabled` is `false`, the extension registers only the core HybridCache services.
- If `Enabled` is `true`, a Redis connection string is required.
- Redis provides L2 distributed storage; `HybridCache` still uses an in-process L1 cache first.
