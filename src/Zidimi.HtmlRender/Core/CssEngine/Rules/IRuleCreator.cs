namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IRuleCreator
    {
        IRule AddNewRule(RuleType ruleType);
    }
}