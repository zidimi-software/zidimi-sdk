namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface ISupportsRule : IConditionRule
    {
        IConditionFunction Condition { get; }
    }
}