using System.Collections.Generic;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request
{
    public class RemoveUserRolesRequest
    {
        public string UserName { get; set; } = string.Empty;

        public List<UserRoleViewModel> RolesToRemove { get; set; } = [];

        public RemoveUserRolesRequest()
        {

        }
        public RemoveUserRolesRequest(string userName, IEnumerable<UserRoleViewModel> rolesToRemove)
        {
            UserName = userName;
            RolesToRemove.AddRange(rolesToRemove);
        }

    }
}
