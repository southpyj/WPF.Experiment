namespace WPF.Experiment.Generator.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
    public sealed class XamlResourceKeyAttribute : Attribute
    {
        public string[] Values { get; }

        public XamlResourceKeyAttribute(params string[] values)
        {
            Values = values ?? Array.Empty<string>();
        }
    }
}
