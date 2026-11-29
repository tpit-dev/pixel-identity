namespace Pixel.Identity.Store.Sql.Shared.Models;

/// <summary>
/// IdentityRoleClaim with <see cref="Guid"/> as the Identifier type
/// </summary>
public class IdentityRoleClaim : IdentityRoleClaim<Guid>
{
    /// <summary>
    /// Additional properties associated with this claim
    /// </summary>
    public virtual string Properties { get; set; }

    /// <summary>
    /// constructor
    /// </summary>
    public IdentityRoleClaim()
    {
    }

    /// <inheritdoc/>  
    public override Claim ToClaim()
    {
        var claim = base.ToClaim();

        if (string.IsNullOrWhiteSpace(Properties))
        {
            return claim;
        }

        var trimmed = Properties.Trim('[', ']');
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return claim;
        }

        var entries = trimmed.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            var unquoted = entry.Trim('"');
            var colonIndex = unquoted.IndexOf(':');
            if (colonIndex > 0)
            {
                var key = unquoted[..colonIndex];
                var value = unquoted[(colonIndex + 1)..];
                claim.Properties[key] = value;
            }
        }

        return claim;
    }
    /// <inheritdoc/>  
    public override void InitializeFromClaim(Claim claim)
    {
        base.InitializeFromClaim(claim);

        if (claim.Properties.Count == 0)
        {
            Properties = "[]";
            return;
        }

        var formatted = claim.Properties.Select(p => $"\"{p.Key}:{p.Value}\"");
        Properties = $"[{string.Join(",", formatted)}]";
    }
}
