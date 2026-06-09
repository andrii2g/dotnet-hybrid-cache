# Cache Key Guidelines

Use `ICacheKeyBuilder` for every application key. `CacheKey` is an opaque value object and business code should not construct keys directly.

Rules:
- Use `FromParts(...)` for stable internal identifiers such as entity ids, versions, and scopes.
- Use `FromUserInput(...)` when a key contains uncontrolled user input such as search text or category names.
- Keep scopes explicit. Prefer shapes like `products:by-id:{id}` over generic keys such as `item:{id}`.
- Rely on the configured `KeyPrefix` to isolate one app or deployment from another.
- Do not depend on the exact serialized key format in application code.

Examples:

```csharp
var byId = keys.FromParts("products", "by-id", productId);
var byCategory = keys.FromUserInput("products:by-category", category, "page", page);
```
