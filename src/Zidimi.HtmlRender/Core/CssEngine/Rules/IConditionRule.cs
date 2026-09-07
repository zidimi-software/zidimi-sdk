namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IConditionRule : IGroupingRule
    {
        string ConditionText { get; set; }
    }
}