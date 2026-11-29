namespace Pixel.Identity.Core
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class IdentityDefaultUiAttribute : Attribute
    {
        public IdentityDefaultUiAttribute(Type implementationTemplate)
        {
            Template = implementationTemplate;
        }

        public Type Template { get; }
    }
}
