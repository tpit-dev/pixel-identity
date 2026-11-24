using System.Collections.Generic;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.Shared.Request
{
    public class AddUserRolesRequest
    {
        public string UserName { get; set; } = string.Empty;

        public List<UserRoleViewModel> RolesToAdd { get; set; } = [];

        public AddUserRolesRequest()
        {

        }

        public AddUserRolesRequest(string userName, IEnumerable<UserRoleViewModel> rolesToAdd)
        {
            UserName = userName;
            RolesToAdd.AddRange(rolesToAdd);
        }

    }
}
