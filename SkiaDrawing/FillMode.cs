namespace SkiaDrawing
{
    /// <summary>
    /// Specifies how the interior of a closed path is filled (System.Drawing.Drawing2D.FillMode).
    /// </summary>
    public enum FillMode
    {
        /// <summary>Even-odd fill rule.</summary>
        Alternate = 0,

        /// <summary>Non-zero winding fill rule.</summary>
        Winding = 1
    }
}
