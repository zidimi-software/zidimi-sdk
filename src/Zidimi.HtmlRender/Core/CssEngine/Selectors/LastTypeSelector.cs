namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal sealed class LastTypeSelector : ChildSelector
    {
        public LastTypeSelector()
            : base(PseudoClassNames.NthLastOfType)
        {
        }
    }
}