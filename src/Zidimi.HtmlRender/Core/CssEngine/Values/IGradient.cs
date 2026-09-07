using System.Collections.Generic;

namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IGradient : IImageSource
    {
        IEnumerable<GradientStop> Stops { get; }
        bool IsRepeating { get; }
    }
}