using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Pixel.Identity.Core.Conventions
{
    public class IdentityPageModelConvention<TUser, TKey> : IPageApplicationModelConvention
        where TUser : class
        where TKey : IEquatable<TKey>
    {
        public void Apply(PageApplicationModel model)
        {
            var defaultUiAttribute = model.ModelType.GetCustomAttribute<IdentityDefaultUiAttribute>();
            if (defaultUiAttribute == null)
            {
                return;
            }

            ValidateTemplate(defaultUiAttribute.Template);
            var templateInstance = defaultUiAttribute.Template.MakeGenericType(typeof(TUser), typeof(TKey));
            model.ModelType = templateInstance.GetTypeInfo();
        }

        private static void ValidateTemplate(Type template)
        {
            if (template.IsAbstract || !template.IsGenericTypeDefinition)
            {
                throw new InvalidOperationException("Implementation type can't be abstract or non generic.");
            }
            var genericArguments = template.GetGenericArguments();
            if (genericArguments.Length != 2)
            {
                throw new InvalidOperationException("Implementation type contains wrong generic arity.");
            }
        }
    }
}
