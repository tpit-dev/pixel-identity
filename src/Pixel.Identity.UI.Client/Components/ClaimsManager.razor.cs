using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Pixel.Identity.Shared.ViewModels;

namespace Pixel.Identity.UI.Client.Components
{
    public partial class ClaimsManager : ComponentBase
    {
        [Inject]
        public ISnackbar SnackBar { get; set; }

        [Parameter]
        public IEnumerable<ClaimViewModel> Claims { get; set; }

        [Parameter]
        public EventCallback OnAddItem { get; set; }

        [Parameter]
        public EventCallback<ClaimViewModel> OnDeleteItem { get; set; }
        

        [Parameter]
        public Func<ClaimViewModel, ClaimViewModel, Task<bool>> OnUpdateItem { get; set; }

        private MudTable<ClaimViewModel> _table;


        private ClaimViewModel _selectedClaim;
        private ClaimViewModel _elementBeforeEdit;
        private string _searchString = "";

        void EditItem(ClaimViewModel model)
        {
            _selectedClaim = model;
            _table.SetEditingItem(model);
            BackupItem(model);
        }

        async Task UpdateItemAsync()
        {
            var success = await OnUpdateItem(_elementBeforeEdit, _selectedClaim);
            if(!success)
            {
                ResetItemToOriginalValues(_selectedClaim);
            }    
        }

        void BackupItem(object element)
        {
            if(element is ClaimViewModel beforeEdit)
            {
                _elementBeforeEdit = new()
                {
                    Type = beforeEdit.Type,
                    Value = beforeEdit.Value,
                    IncludeInAccessToken = beforeEdit.IncludeInAccessToken,
                    IncludeInIdentityToken = beforeEdit.IncludeInIdentityToken
                };
            }
           
        }

        void ResetItemToOriginalValues(object element)
        {
            ((ClaimViewModel)element).Type = _elementBeforeEdit.Type;
            ((ClaimViewModel)element).Value = _elementBeforeEdit.Value;
            ((ClaimViewModel)element).IncludeInAccessToken = _elementBeforeEdit.IncludeInAccessToken;
            ((ClaimViewModel)element).IncludeInIdentityToken = _elementBeforeEdit.IncludeInIdentityToken;
        }

        private bool FilterFunc(ClaimViewModel element)
        {
            if (string.IsNullOrWhiteSpace(_searchString))
                return true;
            if (element.Type.Contains(_searchString, StringComparison.OrdinalIgnoreCase))
                return true;
            if (element.Value.Contains(_searchString, StringComparison.OrdinalIgnoreCase))
                return true;
            return false;
        }
    }
}
