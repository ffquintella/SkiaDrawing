namespace SkiaDrawing
{
    /// <summary>
    /// Specifies how different clipping regions can be combined (System.Drawing.Drawing2D.CombineMode).
    /// </summary>
    public enum CombineMode
    {
        /// <summary>The existing region is replaced by the new region.</summary>
        Replace = 0,

        /// <summary>The two regions are combined by taking their intersection.</summary>
        Intersect = 1,

        /// <summary>The two regions are combined by taking the union of both.</summary>
        Union = 2,

        /// <summary>The two regions are combined by taking only the areas enclosed by one or the other, but not both.</summary>
        Xor = 3,

        /// <summary>The existing region is replaced by the portion of itself that is outside of the new region.</summary>
        Exclude = 4,

        /// <summary>The existing region is replaced by the portion of the new region that is outside of the existing region.</summary>
        Complement = 5
    }
}
