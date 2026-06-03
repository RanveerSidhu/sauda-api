using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace GALerp_API.Security
{
    // Dynamic policy provider: every "policy" string is treated as permission claim name
    public class DynamicPermissionPolicyProvider : DefaultAuthorizationPolicyProvider
    {
        public DynamicPermissionPolicyProvider(IOptions<AuthorizationOptions> options)
            : base(options)
        {
        }

        public override Task<AuthorizationPolicy> GetPolicyAsync(string policyName)
        {
            // Build a policy that requires claim "Permissions" with value == policyName
            var policy = new AuthorizationPolicyBuilder()
                .RequireClaim("Permissions", policyName)
                .Build();

            return Task.FromResult(policy);
        }
    }
}
