using System;
using SkiaSharp;

namespace SkiaDrawing
{
    /// <summary>
    /// A series of connected lines and curves, mimicking System.Drawing.Drawing2D.GraphicsPath
    /// on top of SKPath.
    /// </summary>
    public sealed class GraphicsPath : IDisposable
    {
        private SKPathBuilder path;
        private bool disposed;
        private bool startNewFigure = true;

        public GraphicsPath() : this(FillMode.Alternate) { }

        public GraphicsPath(FillMode fillMode)
        {
            path = new SKPathBuilder();
            FillMode = fillMode;
        }

        private GraphicsPath(SKPath source, bool startNewFigure)
        {
            path = new SKPathBuilder(source) { FillType = source.FillType };
            this.startNewFigure = startNewFigure;
        }

        public FillMode FillMode
        {
            get { CheckDisposed(); return path.FillType == SKPathFillType.Winding ? FillMode.Winding : FillMode.Alternate; }
            set { CheckDisposed(); path.FillType = value == FillMode.Winding ? SKPathFillType.Winding : SKPathFillType.EvenOdd; }
        }

        public int PointCount { get { CheckDisposed(); using var s = Snap(); return s.PointCount; } }

        public PointF[] PathPoints
        {
            get
            {
                CheckDisposed();
                using var snap = Snap();
                var pts = snap.Points;
                var result = new PointF[pts.Length];
                for (int i = 0; i < pts.Length; i++)
                    result[i] = new PointF(pts[i].X, pts[i].Y);
                return result;
            }
        }

        #region Adding figures

        public void StartFigure()
        {
            CheckDisposed();
            startNewFigure = true;
        }

        /// <summary>Closes the current figure and starts a new one.</summary>
        public void CloseFigure()
        {
            CheckDisposed();
            if (!startNewFigure)
                path.Close();
            startNewFigure = true;
        }

        /// <summary>Closes all open figures.</summary>
        public void CloseAllFigures()
        {
            CheckDisposed();
            using var snap = Snap();
            SetFrom(CloseEveryContour(snap));
            startNewFigure = true;
        }

        private static SKPath CloseEveryContour(SKPath src)
        {
            var result = new SKPathBuilder { FillType = src.FillType };
            using var iter = src.CreateIterator(false);
            var pts = new SKPoint[4];
            bool open = false;
            SKPathVerb verb;
            while ((verb = iter.Next(pts)) != SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        if (open) result.Close();
                        result.MoveTo(pts[0]); open = true; break;
                    case SKPathVerb.Line: result.LineTo(pts[1]); break;
                    case SKPathVerb.Quad: result.QuadTo(pts[1], pts[2]); break;
                    case SKPathVerb.Conic: result.ConicTo(pts[1], pts[2], iter.ConicWeight()); break;
                    case SKPathVerb.Cubic: result.CubicTo(pts[1], pts[2], pts[3]); break;
                    case SKPathVerb.Close: result.Close(); open = false; break;
                }
            }
            if (open) result.Close();
            var built = result.Detach();
            result.Dispose();
            return built;
        }

        public void AddLine(float x1, float y1, float x2, float y2)
        {
            CheckDisposed();
            ConnectTo(x1, y1);
            path.LineTo(x2, y2);
        }

        public void AddLine(PointF pt1, PointF pt2) => AddLine(pt1.X, pt1.Y, pt2.X, pt2.Y);

        public void AddLines(PointF[] points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (points.Length == 0) throw new ArgumentException("At least one point is required.", nameof(points));
            CheckDisposed();
            ConnectTo(points[0].X, points[0].Y);
            for (int i = 1; i < points.Length; i++)
                path.LineTo(points[i].X, points[i].Y);
        }

        public void AddRectangle(RectangleF rect)
        {
            CheckDisposed();
            path.AddRect(new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom));
            startNewFigure = true;
        }

        public void AddRectangle(Rectangle rect) => AddRectangle(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

        public void AddEllipse(RectangleF rect)
        {
            CheckDisposed();
            path.AddOval(new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom));
            startNewFigure = true;
        }

        public void AddEllipse(float x, float y, float width, float height) => AddEllipse(new RectangleF(x, y, width, height));

        public void AddEllipse(Rectangle rect) => AddEllipse(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height));

        /// <summary>Adds an arc. Angles are in degrees, measured clockwise from the x-axis.</summary>
        public void AddArc(RectangleF rect, float startAngle, float sweepAngle)
        {
            CheckDisposed();
            var oval = new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
            path.ArcTo(oval, startAngle, sweepAngle, startNewFigure);
            startNewFigure = false;
        }

        public void AddArc(float x, float y, float width, float height, float startAngle, float sweepAngle)
            => AddArc(new RectangleF(x, y, width, height), startAngle, sweepAngle);

        public void AddBezier(PointF pt1, PointF pt2, PointF pt3, PointF pt4)
        {
            CheckDisposed();
            ConnectTo(pt1.X, pt1.Y);
            path.CubicTo(pt2.X, pt2.Y, pt3.X, pt3.Y, pt4.X, pt4.Y);
        }

        public void AddPolygon(PointF[] points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (points.Length < 3) throw new ArgumentException("A polygon needs at least three points.", nameof(points));
            CheckDisposed();
            path.AddPoly(ToSKPoints(points), true);
            startNewFigure = true;
        }

        public void AddPolygon(Point[] points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            var f = new PointF[points.Length];
            for (int i = 0; i < points.Length; i++) f[i] = new PointF(points[i].X, points[i].Y);
            AddPolygon(f);
        }

        /// <summary>Appends another path to this one.</summary>
        public void AddPath(GraphicsPath addingPath, bool connect)
        {
            if (addingPath == null) throw new ArgumentNullException(nameof(addingPath));
            CheckDisposed();
            addingPath.CheckDisposed();
            using (var other = addingPath.Snap())
                path.AddPath(other, connect ? SKPathAddMode.Extend : SKPathAddMode.Append);
            startNewFigure = addingPath.startNewFigure;
        }

        #endregion


        #region More figures

        public void AddBeziers(PointF[] points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (points.Length < 4 || (points.Length - 1) % 3 != 0)
                throw new ArgumentException("Bezier points must be 3n+1 (n >= 1).", nameof(points));
            CheckDisposed();
            ConnectTo(points[0].X, points[0].Y);
            for (int i = 1; i < points.Length; i += 3)
                path.CubicTo(points[i].X, points[i].Y, points[i + 1].X, points[i + 1].Y, points[i + 2].X, points[i + 2].Y);
        }

        public void AddRectangles(RectangleF[] rects)
        {
            if (rects == null) throw new ArgumentNullException(nameof(rects));
            foreach (var r in rects) AddRectangle(r);
        }

        /// <summary>Adds a pie (an arc closed through the ellipse center).</summary>
        public void AddPie(RectangleF rect, float startAngle, float sweepAngle)
        {
            CheckDisposed();
            var oval = new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom);
            path.MoveTo(oval.MidX, oval.MidY);
            path.ArcTo(oval, startAngle, sweepAngle, false);
            path.Close();
            startNewFigure = true;
        }

        public void AddPie(float x, float y, float width, float height, float startAngle, float sweepAngle)
            => AddPie(new RectangleF(x, y, width, height), startAngle, sweepAngle);

        /// <summary>Adds an open cardinal spline through the points (default tension 0.5).</summary>
        public void AddCurve(PointF[] points, float tension = 0.5f)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (points.Length < 2) throw new ArgumentException("At least two points are required.", nameof(points));
            CheckDisposed();
            ConnectTo(points[0].X, points[0].Y);
            int n = points.Length;
            for (int i = 0; i < n - 1; i++)
            {
                var p0 = points[Math.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Math.Min(i + 2, n - 1)];
                AppendCardinalSegment(p0, p1, p2, p3, tension);
            }
        }

        /// <summary>Adds a closed cardinal spline through the points.</summary>
        public void AddClosedCurve(PointF[] points, float tension = 0.5f)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            if (points.Length < 3) throw new ArgumentException("At least three points are required.", nameof(points));
            CheckDisposed();
            startNewFigure = true;
            ConnectTo(points[0].X, points[0].Y);
            int n = points.Length;
            for (int i = 0; i < n; i++)
            {
                AppendCardinalSegment(points[(i - 1 + n) % n], points[i], points[(i + 1) % n], points[(i + 2) % n], tension);
            }
            path.Close();
            startNewFigure = true;
        }

        // Cardinal spline segment p1->p2 as a cubic Bezier (GDI+ convention: control = tension * (neighbour difference) / 3 ... scaled by tension).
        private void AppendCardinalSegment(PointF p0, PointF p1, PointF p2, PointF p3, float tension)
        {
            float k = tension / 3f * 2f; // tension 0.5 => Catmull-Rom (1/6 * 2)
            float c1x = p1.X + k * (p2.X - p0.X) / 2f;
            float c1y = p1.Y + k * (p2.Y - p0.Y) / 2f;
            float c2x = p2.X - k * (p3.X - p1.X) / 2f;
            float c2y = p2.Y - k * (p3.Y - p1.Y) / 2f;
            path.CubicTo(c1x, c1y, c2x, c2y, p2.X, p2.Y);
        }

        /// <summary>Adds the outline of <paramref name="text"/> drawn with <paramref name="font"/>;
        /// <paramref name="origin"/> is the top-left of the text.</summary>
        public void AddString(string text, Font font, PointF origin)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (font == null) throw new ArgumentNullException(nameof(font));
            CheckDisposed();
            using var skFont = font.ToSKFont(96f);
            float baseline = origin.Y - skFont.Metrics.Ascent;
            using var textPath = skFont.GetTextPath(text, new SKPoint(origin.X, baseline));
            if (textPath == null) return;
            path.AddPath(textPath, SKPathAddMode.Append);
            startNewFigure = true;
        }

        #endregion

        #region Flatten, Widen, Warp, Reverse

        /// <summary>Converts all curves into line segments within <paramref name="flatness"/> units.</summary>
        public void Flatten(Matrix matrix = null, float flatness = 0.25f)
        {
            CheckDisposed();
            if (flatness <= 0f) flatness = 0.25f;
            if (matrix != null) TransformInPlace(matrix);
            SetFrom(MapFlattened(null, flatness));
        }

        /// <summary>Replaces the path with its outline when stroked with <paramref name="pen"/>.</summary>
        public void Widen(Pen pen, Matrix matrix = null, float flatness = 0.25f)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            CheckDisposed();
            if (PointCount == 0) return;
            if (matrix != null) TransformInPlace(matrix);
            using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = pen.Width };
            using var snap = Snap();
            using var outline = paint.GetFillPath(snap);
            if (outline == null) return;
            SetFrom(outline);
            path.FillType = SKPathFillType.Winding;
        }

        /// <summary>Warps the path: three destination points define a parallelogram, four a quadrilateral
        /// (top-left, top-right, bottom-left, bottom-right).</summary>
        public void Warp(PointF[] destPoints, RectangleF srcRect, Matrix matrix = null,
                         WarpMode warpMode = WarpMode.Perspective, float flatness = 0.25f)
        {
            if (destPoints == null) throw new ArgumentNullException(nameof(destPoints));
            if (destPoints.Length != 3 && destPoints.Length != 4)
                throw new ArgumentException("Three or four destination points are required.", nameof(destPoints));
            if (srcRect.Width == 0f || srcRect.Height == 0f)
                throw new ArgumentException("The source rectangle must not be empty.", nameof(srcRect));
            CheckDisposed();
            if (flatness <= 0f) flatness = 0.25f;
            if (matrix != null) TransformInPlace(matrix);

            PointF tl = destPoints[0], tr = destPoints[1], bl = destPoints[2];
            PointF br = destPoints.Length == 4 ? destPoints[3] : new PointF(tr.X + bl.X - tl.X, tr.Y + bl.Y - tl.Y);

            Func<SKPoint, SKPoint> map;
            if (destPoints.Length == 4 && warpMode == WarpMode.Perspective)
            {
                var h = UnitSquareToQuad(tl, tr, br, bl);
                map = pt =>
                {
                    float u = (pt.X - srcRect.X) / srcRect.Width;
                    float v = (pt.Y - srcRect.Y) / srcRect.Height;
                    float w = h[6] * u + h[7] * v + 1f;
                    return new SKPoint((h[0] * u + h[1] * v + h[2]) / w, (h[3] * u + h[4] * v + h[5]) / w);
                };
            }
            else
            {
                // Affine for 3 points, bilinear for 4 points + Bilinear (identical formula for a parallelogram).
                map = pt =>
                {
                    float u = (pt.X - srcRect.X) / srcRect.Width;
                    float v = (pt.Y - srcRect.Y) / srcRect.Height;
                    float x = (1 - u) * (1 - v) * tl.X + u * (1 - v) * tr.X + (1 - u) * v * bl.X + u * v * br.X;
                    float y = (1 - u) * (1 - v) * tl.Y + u * (1 - v) * tr.Y + (1 - u) * v * bl.Y + u * v * br.Y;
                    return new SKPoint(x, y);
                };
            }

            SetFrom(MapFlattened(map, flatness));
        }

        // Projective mapping of the unit square (0,0)(1,0)(1,1)(0,1) to the quad p0,p1,p2,p3 (Heckbert).
        private static float[] UnitSquareToQuad(PointF p0, PointF p1, PointF p2, PointF p3)
        {
            float dx1 = p1.X - p2.X, dx2 = p3.X - p2.X, dx3 = p0.X - p1.X + p2.X - p3.X;
            float dy1 = p1.Y - p2.Y, dy2 = p3.Y - p2.Y, dy3 = p0.Y - p1.Y + p2.Y - p3.Y;
            float g, h;
            if (dx3 == 0f && dy3 == 0f) { g = 0f; h = 0f; }
            else
            {
                float det = dx1 * dy2 - dx2 * dy1;
                g = (dx3 * dy2 - dx2 * dy3) / det;
                h = (dx1 * dy3 - dx3 * dy1) / det;
            }
            return new[]
            {
                p1.X - p0.X + g * p1.X, p3.X - p0.X + h * p3.X, p0.X,
                p1.Y - p0.Y + g * p1.Y, p3.Y - p0.Y + h * p3.Y, p0.Y,
                g, h
            };
        }

        /// <summary>Reverses the order of the points of the path.</summary>
        public void Reverse()
        {
            CheckDisposed();
            using var snap = Snap();
            var reversed = new SKPathBuilder { FillType = path.FillType };
            reversed.ReverseAddPath(snap);
            SetFrom(reversed.Detach());
            reversed.Dispose();
        }

        /// <summary>Gets the last point of the path.</summary>
        public PointF GetLastPoint()
        {
            CheckDisposed();
            using var snap = Snap();
            if (snap.PointCount == 0) throw new InvalidOperationException("The path is empty.");
            return new PointF(snap.LastPoint.X, snap.LastPoint.Y);
        }

        /// <summary>Gets the bounds including the stroke of <paramref name="pen"/> and a transform.</summary>
        public RectangleF GetBounds(Matrix matrix, Pen pen = null)
        {
            CheckDisposed();
            using var copy = Snap();
            if (pen != null)
            {
                using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = pen.Width };
                using var outline = paint.GetFillPath(copy);
                if (outline != null) return BoundsOf(outline, matrix);
            }
            return BoundsOf(copy, matrix);
        }

        private static RectangleF BoundsOf(SKPath p, Matrix matrix)
        {
            if (p.PointCount == 0) return new RectangleF();
            using var moved = new SKPath();
            if (matrix != null)
            {
                var m = matrix.ToSKMatrix();
                p.Transform(in m, moved);
                p = moved;
            }
            var b = p.TightBounds;
            return new RectangleF(b.Left, b.Top, b.Width, b.Height);
        }

        // Immutable snapshot of the current geometry; the caller disposes it.
        private SKPath Snap() => path.Snapshot();

        // Replaces the builder content with the given path (the caller keeps ownership of it).
        private void SetFrom(SKPath replacement)
        {
            var fill = replacement.FillType;
            path.Dispose();
            path = new SKPathBuilder(replacement) { FillType = fill };
        }

        private void TransformInPlace(Matrix matrix)
        {
            var m = matrix.ToSKMatrix();
            using var snap = Snap();
            using var moved = new SKPath();
            snap.Transform(in m, moved);
            SetFrom(moved);
        }

        // Rebuilds the path with every curve subdivided into lines, optionally mapping each point.
        private SKPath MapFlattened(Func<SKPoint, SKPoint> map, float flatness)
        {
            var result = new SKPathBuilder { FillType = path.FillType };
            Func<SKPoint, SKPoint> m = map ?? (pt => pt);
            using var snapshot = Snap();
            using var iter = snapshot.CreateIterator(false);
            var pts = new SKPoint[4];
            SKPoint start = default, last = default;
            SKPathVerb verb;
            while ((verb = iter.Next(pts)) != SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        start = last = pts[0];
                        result.MoveTo(m(pts[0]));
                        break;
                    case SKPathVerb.Line:
                        result.LineTo(m(pts[1]));
                        last = pts[1];
                        break;
                    case SKPathVerb.Quad:
                        FlattenCubic(result, m, last, Lerp(last, pts[1], 2f / 3f), Lerp(pts[2], pts[1], 2f / 3f), pts[2], flatness);
                        last = pts[2];
                        break;
                    case SKPathVerb.Conic:
                    {
                        var quads = SKPath.ConvertConicToQuads(pts[0], pts[1], pts[2], iter.ConicWeight(), 2);
                        for (int i = 1; i + 1 < quads.Length; i += 2)
                        {
                            var q0 = quads[i - 1];
                            FlattenCubic(result, m, q0, Lerp(q0, quads[i], 2f / 3f), Lerp(quads[i + 1], quads[i], 2f / 3f), quads[i + 1], flatness);
                        }
                        last = pts[2];
                        break;
                    }
                    case SKPathVerb.Cubic:
                        FlattenCubic(result, m, last, pts[1], pts[2], pts[3], flatness);
                        last = pts[3];
                        break;
                    case SKPathVerb.Close:
                        result.Close();
                        last = start;
                        break;
                }
            }
            var built = result.Detach();
            result.Dispose();
            return built;
        }

        private static SKPoint Lerp(SKPoint a, SKPoint b, float t)
            => new SKPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        private static void FlattenCubic(SKPathBuilder target, Func<SKPoint, SKPoint> map,
                                         SKPoint p0, SKPoint p1, SKPoint p2, SKPoint p3, float flatness)
        {
            // Segment count from the second-difference bound: n = ceil(sqrt( sqrt(dd) / (8*flatness)*... )).
            float ddx = Math.Max(Math.Abs(p0.X - 2 * p1.X + p2.X), Math.Abs(p1.X - 2 * p2.X + p3.X));
            float ddy = Math.Max(Math.Abs(p0.Y - 2 * p1.Y + p2.Y), Math.Abs(p1.Y - 2 * p2.Y + p3.Y));
            float dd = (float)Math.Sqrt(ddx * ddx + ddy * ddy);
            int n = (int)Math.Ceiling(Math.Sqrt(0.75f * dd / flatness));
            n = Math.Clamp(n, 1, 200);
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n, u = 1f - t;
                float x = u * u * u * p0.X + 3 * u * u * t * p1.X + 3 * u * t * t * p2.X + t * t * t * p3.X;
                float y = u * u * u * p0.Y + 3 * u * u * t * p1.Y + 3 * u * t * t * p2.Y + t * t * t * p3.Y;
                target.LineTo(map(new SKPoint(x, y)));
            }
        }

        #endregion

        #region Queries and transforms

        /// <summary>Gets the tight bounds of the path.</summary>
        public RectangleF GetBounds()
        {
            CheckDisposed();
            using var snap = Snap();
            if (snap.PointCount == 0) return new RectangleF();
            SKRect b = snap.TightBounds;
            return new RectangleF(b.Left, b.Top, b.Width, b.Height);
        }

        /// <summary>Whether the point is inside the filled area of the path.</summary>
        public bool IsVisible(float x, float y)
        {
            CheckDisposed();
            using var snap = Snap();
            return snap.Contains(x, y);
        }

        public bool IsVisible(PointF point) => IsVisible(point.X, point.Y);

        /// <summary>Whether the point lies on the outline of the path when stroked with <paramref name="pen"/>.</summary>
        public bool IsOutlineVisible(float x, float y, Pen pen)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            CheckDisposed();
            using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = pen.Width };
            using var snap = Snap();
            using var outline = paint.GetFillPath(snap);
            return outline != null && outline.Contains(x, y);
        }

        public bool IsOutlineVisible(PointF point, Pen pen) => IsOutlineVisible(point.X, point.Y, pen);

        public void Transform(Matrix matrix)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            CheckDisposed();
            TransformInPlace(matrix);
        }

        /// <summary>Removes all points and resets the fill mode to Alternate.</summary>
        public void Reset()
        {
            CheckDisposed();
            path.Reset();
            path.FillType = SKPathFillType.EvenOdd;
            startNewFigure = true;
        }

        public GraphicsPath Clone()
        {
            CheckDisposed();
            using var snap = Snap();
            return new GraphicsPath(snap, startNewFigure);
        }

        #endregion

        #region SkiaSharp Interop

        /// <summary>Returns a copy of the underlying SKPath. The caller owns (and must dispose) it.</summary>
        public SKPath ToSKPath()
        {
            CheckDisposed();
            return Snap();
        }

        #endregion

        // GDI+ semantics: a new segment is connected to the previous one unless a figure was
        // just started (or the path is empty).
        private void ConnectTo(float x, float y)
        {
            if (startNewFigure)
            {
                path.MoveTo(x, y);
            }
            else
            {
                using var snap = Snap();
                if (snap.PointCount == 0)
                    path.MoveTo(x, y);
                else if (snap.LastPoint.X != x || snap.LastPoint.Y != y)
                    path.LineTo(x, y);
            }
            startNewFigure = false;
        }

        private static SKPoint[] ToSKPoints(PointF[] pts)
        {
            var r = new SKPoint[pts.Length];
            for (int i = 0; i < pts.Length; i++) r[i] = new SKPoint(pts[i].X, pts[i].Y);
            return r;
        }

        private void CheckDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(GraphicsPath));
        }

        public void Dispose()
        {
            if (!disposed)
            {
                disposed = true;
                path.Dispose();
            }
        }
    }
}
