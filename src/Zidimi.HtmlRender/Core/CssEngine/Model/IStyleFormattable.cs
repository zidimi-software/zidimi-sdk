using System.IO;

namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface IStyleFormattable
    {
        void ToCss(TextWriter writer, IStyleFormatter formatter);
    }
}