namespace Pixel.Identity.Store.Sql.Shared.Stores;

public class ApplicationUserStore : UserStore<ApplicationUser, ApplicationRole, ApplicationDbContext, Guid,
    IdentityUserClaim, IdentityUserRole<Guid>, IdentityUserLogin<Guid>,
    IdentityUserToken<Guid>, IdentityRoleClaim>
{
    public ApplicationUserStore(ApplicationDbContext context, IdentityErrorDescriber describer = null)
        : base(context, describer)
    {
    }

    public override Task<IList<Claim>> GetClaimsAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        return base.GetClaimsAsync(user, cancellationToken);
    }

    protected override IdentityUserClaim CreateUserClaim(ApplicationUser user, Claim claim)
    {
        var userClaim = base.CreateUserClaim(user, claim);
        userClaim.InitializeFromClaim(claim);
        return userClaim;
    }

    public override async Task ReplaceClaimAsync(ApplicationUser user, Claim claim, Claim newClaim,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(claim);
        ArgumentNullException.ThrowIfNull(newClaim);

        var storedClaims = await Context.Set<IdentityUserClaim>()
            .Where(c => c.UserId == user.Id && c.ClaimType == claim.Type && c.ClaimValue == claim.Value)
            .ToListAsync(cancellationToken);

        foreach (var storedClaim in storedClaims)
        {
            storedClaim.InitializeFromClaim(newClaim);
        }

        await Context.SaveChangesAsync(cancellationToken);
    }
}
