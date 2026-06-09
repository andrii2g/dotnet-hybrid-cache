# Invalidation

This library supports both key invalidation and logical tag invalidation.

Use:
- `RemoveAsync(key)` when a single cached entry is stale.
- `RemoveByTagAsync(tag)` when one logical slice changed.
- `RemoveByTagsAsync(tags)` when a mutation affects multiple slices.
- `RemoveAllAsync()` for broad administrative resets.

Notes:
- Tag invalidation is logical. It does not physically delete every matching entry immediately.
- In multi-instance deployments, invalidating in one process does not instantly evict in-memory entries in another process.
- Keep L1 expirations shorter than total expirations to reduce stale windows across instances.
