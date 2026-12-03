using Xunit;
using System;

namespace SkiaDrawing.Tests
{
    public class GraphicsPathTests
    {
        [Fact]
        public void NewPath_IsEmpty()
        {
            using var p = new GraphicsPath();
            Assert.Equal(0, p.PointCount);
            Assert.Equal(FillMode.Alternate, p.FillMode);
        }

        [Fact]
        public void AddRectangle_BoundsMatch()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(10, 20, 30, 40));
            var b = p.GetBounds();
            Assert.Equal(10, b.X, 3);
            Assert.Equal(20, b.Y, 3);
            Assert.Equal(30, b.Width, 3);
            Assert.Equal(40, b.Height, 3);
        }

        [Fact]
        public void AddEllipse_IsVisible_InsideOnly()
        {
            using var p = new GraphicsPath();
            p.AddEllipse(0, 0, 100, 100);
            Assert.True(p.IsVisible(50, 50));
            Assert.False(p.IsVisible(2, 2)); // corner outside the circle
        }

        [Fact]
        public void AddLine_ThenAddLine_ConnectsSegments()
        {
            using var p = new GraphicsPath();
            p.AddLine(0, 0, 10, 0);
            p.AddLine(20, 0, 20, 10); // connected via implicit line to (20,0)
            Assert.Equal(4, p.PointCount);
        }

        [Fact]
        public void StartFigure_BreaksConnection()
        {
            using var p = new GraphicsPath();
            p.AddLine(0, 0, 10, 0);
            p.StartFigure();
            p.AddLine(20, 0, 20, 10);
            // move+line, move+line
            Assert.Equal(4, p.PointCount);
            var pts = p.PathPoints;
            Assert.Equal(new PointF(20, 0), pts[2]);
        }

        [Fact]
        public void AddPolygon_FillsInterior()
        {
            using var p = new GraphicsPath();
            p.AddPolygon(new[] { new PointF(0, 0), new PointF(100, 0), new PointF(0, 100) });
            Assert.True(p.IsVisible(10, 10));
            Assert.False(p.IsVisible(90, 90));
        }

        [Fact]
        public void AddPolygon_TooFewPoints_Throws()
        {
            using var p = new GraphicsPath();
            Assert.Throws<ArgumentException>(() => p.AddPolygon(new[] { new PointF(0, 0), new PointF(1, 1) }));
        }

        [Fact]
        public void AddArc_ProducesBoundsWithinOval()
        {
            using var p = new GraphicsPath();
            p.AddArc(0, 0, 100, 100, 0, 90); // right-bottom quarter
            var b = p.GetBounds();
            Assert.Equal(50, b.X, 1);
            Assert.Equal(50, b.Y, 1);
            Assert.Equal(50, b.Width, 1);
            Assert.Equal(50, b.Height, 1);
        }

        [Fact]
        public void FillMode_Alternate_LeavesHoleInNestedRects()
        {
            using var p = new GraphicsPath(FillMode.Alternate);
            p.AddRectangle(new RectangleF(0, 0, 100, 100));
            p.AddRectangle(new RectangleF(25, 25, 50, 50));
            Assert.False(p.IsVisible(50, 50));
            Assert.True(p.IsVisible(10, 10));
        }

        [Fact]
        public void FillMode_Winding_FillsNestedSameDirectionRects()
        {
            using var p = new GraphicsPath(FillMode.Winding);
            p.AddRectangle(new RectangleF(0, 0, 100, 100));
            p.AddRectangle(new RectangleF(25, 25, 50, 50));
            Assert.True(p.IsVisible(50, 50));
        }

        [Fact]
        public void Transform_TranslatesPath()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            var m = new Matrix();
            m.Translate(100, 50);
            p.Transform(m);
            var b = p.GetBounds();
            Assert.Equal(100, b.X, 3);
            Assert.Equal(50, b.Y, 3);
        }

        [Fact]
        public void IsOutlineVisible_DetectsStrokeAndNotInterior()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(10, 10, 80, 80));
            using var pen = new Pen(Color.Black, 4);
            Assert.True(p.IsOutlineVisible(10, 50, pen));
            Assert.False(p.IsOutlineVisible(50, 50, pen));
        }

        [Fact]
        public void Clone_IsIndependent()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            using var c = p.Clone();
            c.AddRectangle(new RectangleF(50, 50, 10, 10));
            Assert.True(c.PointCount > p.PointCount);
        }

        [Fact]
        public void AddPath_AppendsPoints()
        {
            using var a = new GraphicsPath();
            a.AddRectangle(new RectangleF(0, 0, 10, 10));
            using var b = new GraphicsPath();
            b.AddEllipse(20, 20, 10, 10);
            int before = a.PointCount;
            a.AddPath(b, false);
            Assert.True(a.PointCount > before);
        }

        [Fact]
        public void CloseAllFigures_ClosesOpenFigures()
        {
            using var p = new GraphicsPath();
            p.AddLine(0, 0, 100, 0);
            p.AddLine(100, 0, 100, 100);
            p.CloseAllFigures();
            // Closed triangle: interior is hit-testable.
            Assert.True(p.IsVisible(80, 20));
        }

        [Fact]
        public void Reset_ClearsPath()
        {
            using var p = new GraphicsPath(FillMode.Winding);
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            p.Reset();
            Assert.Equal(0, p.PointCount);
            Assert.Equal(FillMode.Alternate, p.FillMode);
        }

        [Fact]
        public void AddCurve_PassesThroughPoints_AndBoundsCoverThem()
        {
            using var p = new GraphicsPath();
            p.AddCurve(new[] { new PointF(0, 0), new PointF(50, 40), new PointF(100, 0) });
            var pts = p.PathPoints;
            Assert.Equal(new PointF(0, 0), pts[0]);
            Assert.Equal(new PointF(100, 0), pts[^1]);
            Assert.Contains(new PointF(50, 40), pts);
            Assert.True(p.GetBounds().Height > 0);
        }

        [Fact]
        public void AddClosedCurve_IsFillable()
        {
            using var p = new GraphicsPath();
            p.AddClosedCurve(new[] { new PointF(10, 10), new PointF(90, 10), new PointF(90, 90), new PointF(10, 90) });
            Assert.True(p.IsVisible(50, 50));
            Assert.False(p.IsVisible(0, 0));
        }

        [Fact]
        public void AddBeziers_RequiresValidCount()
        {
            using var p = new GraphicsPath();
            Assert.Throws<ArgumentException>(() => p.AddBeziers(new[] { new PointF(0, 0), new PointF(1, 1), new PointF(2, 2) }));
            p.AddBeziers(new[] { new PointF(0, 0), new PointF(10, 0), new PointF(20, 10), new PointF(30, 10) });
            Assert.Equal(4, p.PointCount);
        }

        [Fact]
        public void AddPie_ContainsCenterSideOnly()
        {
            using var p = new GraphicsPath();
            p.AddPie(0, 0, 100, 100, 0, 90); // bottom-right quadrant wedge
            Assert.True(p.IsVisible(70, 70));
            Assert.False(p.IsVisible(20, 20));
        }

        [Fact]
        public void AddString_ProducesOutline()
        {
            using var p = new GraphicsPath();
            using var font = new Font("Arial", 24f);
            p.AddString("A", font, new PointF(10, 10));
            Assert.True(p.PointCount > 0);
            var b = p.GetBounds();
            Assert.True(b.Width > 0 && b.Height > 0);
            Assert.True(b.Y >= 9f);
        }

        [Fact]
        public void Flatten_RemovesCurves_AndKeepsShape()
        {
            using var p = new GraphicsPath();
            p.AddEllipse(0, 0, 100, 100);
            p.Flatten(null, 0.1f);
            Assert.True(p.PointCount > 12);
            Assert.True(p.IsVisible(50, 50));
            Assert.False(p.IsVisible(2, 2));
            var b = p.GetBounds();
            Assert.Equal(100, b.Width, 0);
        }

        [Fact]
        public void Widen_ProducesOutlineWithHole()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(10, 10, 80, 80));
            using var pen = new Pen(Color.Black, 6);
            p.Widen(pen);
            Assert.True(p.IsVisible(10, 50));   // on the stroke
            Assert.False(p.IsVisible(50, 50));  // interior is empty
        }

        [Fact]
        public void Warp_ThreePoints_AppliesAffine()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            // Map to a rect shifted by (100,100) and scaled x2
            p.Warp(new[] { new PointF(100, 100), new PointF(120, 100), new PointF(100, 120) }, new RectangleF(0, 0, 10, 10));
            var b = p.GetBounds();
            Assert.Equal(100, b.X, 2);
            Assert.Equal(100, b.Y, 2);
            Assert.Equal(20, b.Width, 2);
            Assert.Equal(20, b.Height, 2);
        }

        [Fact]
        public void Warp_FourPoints_Perspective_MapsCorners()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            var dest = new[] { new PointF(0, 0), new PointF(100, 20), new PointF(0, 100), new PointF(100, 80) };
            p.Warp(dest, new RectangleF(0, 0, 10, 10), null, WarpMode.Perspective);
            var pts = p.PathPoints;
            foreach (var d in dest)
                Assert.Contains(pts, q => System.Math.Abs(q.X - d.X) < 0.01f && System.Math.Abs(q.Y - d.Y) < 0.01f);
        }

        [Fact]
        public void Warp_FourPoints_Bilinear_MapsCorners()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(0, 0, 10, 10));
            var dest = new[] { new PointF(0, 0), new PointF(100, 20), new PointF(0, 100), new PointF(100, 80) };
            p.Warp(dest, new RectangleF(0, 0, 10, 10), null, WarpMode.Bilinear);
            var pts = p.PathPoints;
            foreach (var d in dest)
                Assert.Contains(pts, q => System.Math.Abs(q.X - d.X) < 0.01f && System.Math.Abs(q.Y - d.Y) < 0.01f);
        }

        [Fact]
        public void Warp_InvalidPointCount_Throws()
        {
            using var p = new GraphicsPath();
            Assert.Throws<ArgumentException>(() => p.Warp(new[] { new PointF(0, 0), new PointF(1, 1) }, new RectangleF(0, 0, 1, 1)));
        }

        [Fact]
        public void Reverse_FlipsPointOrder()
        {
            using var p = new GraphicsPath();
            p.AddLine(0, 0, 10, 5);
            p.Reverse();
            var pts = p.PathPoints;
            Assert.Equal(new PointF(10, 5), pts[0]);
            Assert.Equal(new PointF(0, 0), pts[^1]);
        }

        [Fact]
        public void GetLastPoint_ReturnsEnd_AndThrowsWhenEmpty()
        {
            using var p = new GraphicsPath();
            Assert.Throws<InvalidOperationException>(() => p.GetLastPoint());
            p.AddLine(0, 0, 7, 9);
            Assert.Equal(new PointF(7, 9), p.GetLastPoint());
        }

        [Fact]
        public void GetBounds_WithPenAndMatrix_IncludesStroke()
        {
            using var p = new GraphicsPath();
            p.AddRectangle(new RectangleF(10, 10, 20, 20));
            using var pen = new Pen(Color.Black, 4);
            var b = p.GetBounds(null, pen);
            Assert.Equal(8, b.X, 1);
            Assert.Equal(24, b.Width, 1);

            var m = new Matrix(); m.Translate(100, 0);
            Assert.Equal(110, p.GetBounds(m).X, 2);
        }

        [Fact]
        public void Disposed_Throws()
        {
            var p = new GraphicsPath();
            p.Dispose();
            Assert.Throws<ObjectDisposedException>(() => p.AddRectangle(new RectangleF(0, 0, 1, 1)));
        }
    }
}
