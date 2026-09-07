namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal sealed class FirstTypeSelector : ChildSelector
    {
        public FirstTypeSelector()
            : base(PseudoClassNames.NthOfType)
        {
        }
    }
}