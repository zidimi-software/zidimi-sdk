namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IConditionFunction : IStylesheetNode
    {
        bool Check();
    }
}