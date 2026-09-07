using System.Collections.Generic;

namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IStylesheetNode : IStyleFormattable
    {
        IEnumerable<IStylesheetNode> Children { get; }
        StylesheetText StylesheetText { get; }
    }
}