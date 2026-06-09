using Microsoft.Extensions.Options;

namespace CentralizedHybridCache;

public sealed class CentralizedHybridCacheOptionsValidator
    : IValidateOptions<CentralizedHybridCacheOptions>
{
    public ValidateOptionsResult Validate(string? name, CentralizedHybridCacheOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.KeyPrefix))
        {
            return ValidateOptionsResult.Fail("KeyPrefix is required.");
        }

        if (options.MaximumPayloadBytes <= 0)
        {
            return ValidateOptionsResult.Fail("MaximumPayloadBytes must be greater than zero.");
        }

        if (options.MaximumKeyLength <= 0)
        {
            return ValidateOptionsResult.Fail("MaximumKeyLength must be greater than zero.");
        }

        try
        {
            options.DefaultPolicy.Validate();

            foreach (var policy in options.Policies)
            {
                if (string.IsNullOrWhiteSpace(policy.Key))
                {
                    return ValidateOptionsResult.Fail("Policy names cannot be empty.");
                }

                policy.Value.Validate();
            }
        }
        catch (Exception ex)
        {
            return ValidateOptionsResult.Fail(ex.Message);
        }

        return ValidateOptionsResult.Success;
    }
}
