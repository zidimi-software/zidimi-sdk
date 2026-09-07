namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface ICharsetRule : IRule
    {
        string CharacterSet { get; set; }
    }
}