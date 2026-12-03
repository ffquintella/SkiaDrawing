using System;
using SkiaSharp;

namespace SkiaDrawing
{
    /// <summary>
    /// The interior of a graphics shape composed of rectangles and paths, mimicking
    /// System.Drawing.Region on top of SKRegion.
    /// Regions are integer-pixel based: float coordinates and paths are rasterized to the pixel grid.
    /// </summary>
    public sealed class Region : IDisposable
    {
        // Same extent GDI+ uses for an infinite region.
        private const int InfiniteMin = -4194304;
        private const int InfiniteSize = 8388608;

        private SKRegion region;
        private bool disposed;

        /// <summary>Creates an infinite region.</summary>
        public Region()
        {
            region = CreateInfinite();
        }

        public Region(RectangleF rect)
        {
            region = new SKRegion();
            region.SetRect(ToRectI(rect));
        }

        public Region(Rectangle rect) : this(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height)) { }

        public Region(GraphicsPath path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            region = FromPath(path);
        }

        private Region(SKRegion source)
        {
            region = new SKRegion(source);
        }

        internal static Region FromSKRegion(SKRegion source) => new Region(source);

        #region State

        public void MakeEmpty()
        {
            CheckDisposed();
            region.SetEmpty();
        }

        public void MakeInfinite()
        {
            CheckDisposed();
            region.SetRect(new SKRectI(InfiniteMin, InfiniteMin, InfiniteMin + InfiniteSize, InfiniteMin + InfiniteSize));
        }

        public bool IsEmpty()
        {
            CheckDisposed();
            return region.IsEmpty;
        }

        public bool IsInfinite()
        {
            CheckDisposed();
            var b = region.Bounds;
            return region.IsRect
                && b.Left <= InfiniteMin && b.Top <= InfiniteMin
                && b.Right >= InfiniteMin + InfiniteSize && b.Bottom >= InfiniteMin + InfiniteSize;
        }

        public RectangleF GetBounds()
        {
            CheckDisposed();
            var b = region.Bounds;
            return new RectangleF(b.Left, b.Top, b.Width, b.Height);
        }

        #endregion

        #region Combining

        public void Intersect(RectangleF rect) => Op(ToRegion(rect), SKRegionOperation.Intersect);
        public void Intersect(Rectangle rect) => Op(ToRegion(rect), SKRegionOperation.Intersect);
        public void Intersect(GraphicsPath path) => Op(FromPath(path), SKRegionOperation.Intersect);
        public void Intersect(Region region) => Op(Raw(region), SKRegionOperation.Intersect, false);

        public void Union(RectangleF rect) => Op(ToRegion(rect), SKRegionOperation.Union);
        public void Union(Rectangle rect) => Op(ToRegion(rect), SKRegionOperation.Union);
        public void Union(GraphicsPath path) => Op(FromPath(path), SKRegionOperation.Union);
        public void Union(Region region) => Op(Raw(region), SKRegionOperation.Union, false);

        public void Xor(RectangleF rect) => Op(ToRegion(rect), SKRegionOperation.XOR);
        public void Xor(Rectangle rect) => Op(ToRegion(rect), SKRegionOperation.XOR);
        public void Xor(GraphicsPath path) => Op(FromPath(path), SKRegionOperation.XOR);
        public void Xor(Region region) => Op(Raw(region), SKRegionOperation.XOR, false);

        /// <summary>Removes the given area from this region.</summary>
        public void Exclude(RectangleF rect) => Op(ToRegion(rect), SKRegionOperation.Difference);
        public void Exclude(Rectangle rect) => Op(ToRegion(rect), SKRegionOperation.Difference);
        public void Exclude(GraphicsPath path) => Op(FromPath(path), SKRegionOperation.Difference);
        public void Exclude(Region region) => Op(Raw(region), SKRegionOperation.Difference, false);

        /// <summary>Replaces this region by the part of <paramref name="rect"/> outside of it.</summary>
        public void Complement(RectangleF rect) => Op(ToRegion(rect), SKRegionOperation.ReverseDifference);
        public void Complement(Rectangle rect) => Op(ToRegion(rect), SKRegionOperation.ReverseDifference);
        public void Complement(GraphicsPath path) => Op(FromPath(path), SKRegionOperation.ReverseDifference);
        public void Complement(Region region) => Op(Raw(region), SKRegionOperation.ReverseDifference, false);

        private void Op(SKRegion other, SKRegionOperation op, bool disposeOther = true)
        {
            CheckDisposed();
            try { region.Op(other, op); }
            finally { if (disposeOther) other.Dispose(); }
        }

        private static SKRegion Raw(Region r)
        {
            if (r == null) throw new ArgumentNullException(nameof(r));
            r.CheckDisposed();
            return r.region;
        }

        private static SKRegion ToRegion(RectangleF rect)
        {
            var r = new SKRegion();
            r.SetRect(ToRectI(rect));
            return r;
        }

        private static SKRegion ToRegion(Rectangle rect) => ToRegion(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

        #endregion

        #region Hit testing

        public bool IsVisible(float x, float y)
        {
            CheckDisposed();
            return region.Contains((int)Math.Floor(x), (int)Math.Floor(y));
        }

        public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);

        public bool IsVisible(Point point) => IsVisible(point.X, point.Y);

        /// <summary>Whether any part of the rectangle intersects this region.</summary>
        public bool IsVisible(RectangleF rect)
        {
            CheckDisposed();
            return region.Intersects(ToRectI(rect));
        }

        public bool IsVisible(Rectangle rect) => IsVisible(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

        public bool Equals(Region other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            CheckDisposed();
            other.CheckDisposed();
            // Same area <=> the symmetric difference is empty.
            using var diff = new SKRegion(region);
            diff.Op(other.region, SKRegionOperation.XOR);
            return diff.IsEmpty;
        }

        #endregion

        #region Transforms

        public void Translate(int dx, int dy)
        {
            CheckDisposed();
            region.Translate(dx, dy);
        }

        public void Translate(float dx, float dy) => Translate((int)Math.Round(dx), (int)Math.Round(dy));

        /// <summary>Applies the matrix to the region outline (result is rasterized to the pixel grid).</summary>
        public void Transform(Matrix matrix)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            CheckDisposed();
            using var outline = region.GetBoundaryPath();
            outline.Transform(matrix.ToSKMatrix());
            using var clip = CreateInfinite();
            region.SetPath(outline, clip);
        }

        #endregion

        #region SkiaSharp Interop

        /// <summary>Returns a copy of the underlying SKRegion. The caller owns (and must dispose) it.</summary>
        public SKRegion ToSKRegion()
        {
            CheckDisposed();
            return new SKRegion(region);
        }

        /// <summary>Returns the outline of the region as an SKPath. The caller owns (and must dispose) it.</summary>
        public SKPath ToSKPath()
        {
            CheckDisposed();
            return region.GetBoundaryPath();
        }

        #endregion

        public Region Clone()
        {
            CheckDisposed();
            return new Region(region);
        }

        private static SKRegion CreateInfinite()
        {
            var r = new SKRegion();
            r.SetRect(new SKRectI(InfiniteMin, InfiniteMin, InfiniteMin + InfiniteSize, InfiniteMin + InfiniteSize));
            return r;
        }

        private static SKRegion FromPath(GraphicsPath path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            using var skPath = path.ToSKPath();
            using var clip = CreateInfinite();
            var r = new SKRegion();
            r.SetPath(skPath, clip);
            return r;
        }

        private static SKRectI ToRectI(RectangleF rect)
        {
            return new SKRectI(
                (int)Math.Round(rect.Left), (int)Math.Round(rect.Top),
                (int)Math.Round(rect.Right), (int)Math.Round(rect.Bottom));
        }

        private void CheckDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(Region));
        }

        public void Dispose()
        {
            if (!disposed)
            {
                disposed = true;
                region.Dispose();
            }
        }
    }
}
