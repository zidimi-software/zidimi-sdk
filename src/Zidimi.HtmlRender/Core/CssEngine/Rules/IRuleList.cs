using System.Collections.Generic;

namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IRuleList : IEnumerable<IRule>
    {
        IRule this[int index] { get; }
        int Length { get; }
    }
}