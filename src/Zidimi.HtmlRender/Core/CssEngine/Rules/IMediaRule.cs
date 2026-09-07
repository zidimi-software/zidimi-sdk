namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IMediaRule : IConditionRule
    {
        MediaList Media { get; }
    }
}