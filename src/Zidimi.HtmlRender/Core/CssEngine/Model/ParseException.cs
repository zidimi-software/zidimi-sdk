using System;

namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal class ParseException : Exception
    {
        public ParseException(string message) : base(message)
        {
        }
    }
}