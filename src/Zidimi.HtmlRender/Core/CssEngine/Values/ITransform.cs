namespace Zidimi.HtmlRender.Core.CssEngine
{
    internal interface ITransform
    {
        TransformMatrix ComputeMatrix();
    }
}