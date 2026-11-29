using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using MongoDB.Bson;

namespace Pixel.Identity.Store.Mongo.Models
{
    /// <summary>
    /// IdentityUserClaim with <see cref="ObjectId"/> as the Identifier type
    /// </summary>
    public class IdentityUserClaim : IdentityUserClaim<ObjectId>
    {
        /// <summary>
        /// Additional properties associated with this claim
        /// </summary>
        public List<string> Properties { get; set; } = new();

        /// <inheritdoc/>  
        public override Claim ToClaim()
        {
            var claim = base.ToClaim();
            foreach (var permission in Properties)
            {
                var keyValue = permission.Split(':');
                claim.Properties.Add(keyValue[0], keyValue[1]);
            }
            return claim;
        }

        /// <inheritdoc/>  
        public override void InitializeFromClaim(Claim claim)
        {
            ClaimType = claim.Type;
            ClaimValue = claim.Value;
            Properties.Clear();
            foreach (var (key, value) in claim.Properties)
            {
                Properties.Add($"{key}:{value}");
            }
        }
    }
}
