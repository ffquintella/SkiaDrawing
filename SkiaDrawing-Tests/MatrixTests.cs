using Xunit;
using System;

namespace SkiaDrawing.Tests
{
    public class MatrixTests
    {
        private static void AssertPoint(float x, float y, PointF p)
        {
            Assert.Equal(x, p.X, 3);
            Assert.Equal(y, p.Y, 3);
        }

        [Fact]
        public void NewMatrix_IsIdentity()
        {
            var m = new Matrix();
            Assert.True(m.IsIdentity);
            Assert.Equal(new float[] { 1, 0, 0, 1, 0, 0 }, m.Elements);
        }

        [Fact]
        public void Translate_MovesPoints()
        {
            var m = new Matrix();
            m.Translate(5, 7);
            var pts = new[] { new PointF(1, 2) };
            m.TransformPoints(pts);
            AssertPoint(6, 9, pts[0]);
        }

        [Fact]
        public void TransformVectors_IgnoresTranslation()
        {
            var m = new Matrix();
            m.Translate(5, 7);
            var pts = new[] { new PointF(1, 2) };
            m.TransformVectors(pts);
            AssertPoint(1, 2, pts[0]);
        }

        [Fact]
        public void Rotate90_MapsXAxisToYAxis()
        {
            var m = new Matrix();
            m.Rotate(90);
            var pts = new[] { new PointF(1, 0) };
            m.TransformPoints(pts);
            AssertPoint(0, 1, pts[0]);
        }

        [Fact]
        public void RotateAt_KeepsCenterFixed()
        {
            var m = new Matrix();
            m.RotateAt(45, new PointF(10, 10));
            var pts = new[] { new PointF(10, 10) };
            m.TransformPoints(pts);
            AssertPoint(10, 10, pts[0]);
        }

        [Fact]
        public void PrependVsAppend_DifferInOrder()
        {
            // Prepend: translate happens first in the point's journey is scale-then-translate order reversed.
            var prepend = new Matrix();
            prepend.Scale(2, 2);
            prepend.Translate(10, 0, MatrixOrder.Prepend);   // translate, then scale
            var p1 = new[] { new PointF(0, 0) };
            prepend.TransformPoints(p1);
            AssertPoint(20, 0, p1[0]);

            var append = new Matrix();
            append.Scale(2, 2);
            append.Translate(10, 0, MatrixOrder.Append);     // scale, then translate
            var p2 = new[] { new PointF(0, 0) };
            append.TransformPoints(p2);
            AssertPoint(10, 0, p2[0]);
        }

        [Fact]
        public void Multiply_Append_AppliesOtherAfter()
        {
            var a = new Matrix(); a.Scale(2, 2);
            var b = new Matrix(); b.Translate(3, 0);
            a.Multiply(b, MatrixOrder.Append);
            var pts = new[] { new PointF(1, 1) };
            a.TransformPoints(pts);
            AssertPoint(5, 2, pts[0]);
        }

        [Fact]
        public void Shear_SkewsPoints()
        {
            var m = new Matrix();
            m.Shear(1, 0);
            var pts = new[] { new PointF(0, 2) };
            m.TransformPoints(pts);
            AssertPoint(2, 2, pts[0]);
        }

        [Fact]
        public void Invert_RoundTripsPoints()
        {
            var m = new Matrix();
            m.Translate(4, -3);
            m.Rotate(30);
            m.Scale(2, 3);
            var inv = m.Clone();
            inv.Invert();

            var pts = new[] { new PointF(7, 11) };
            m.TransformPoints(pts);
            inv.TransformPoints(pts);
            AssertPoint(7, 11, pts[0]);
        }

        [Fact]
        public void Invert_SingularMatrix_Throws()
        {
            var m = new Matrix(0, 0, 0, 0, 0, 0);
            Assert.False(m.IsInvertible);
            Assert.Throws<ArgumentException>(() => m.Invert());
        }

        [Fact]
        public void Reset_RestoresIdentity()
        {
            var m = new Matrix();
            m.Rotate(10);
            m.Reset();
            Assert.True(m.IsIdentity);
        }

        [Fact]
        public void Clone_AndEquals()
        {
            var m = new Matrix(1, 2, 3, 4, 5, 6);
            var c = m.Clone();
            Assert.Equal(m, c);
            c.Translate(1, 1);
            Assert.NotEqual(m, c);
        }

        [Fact]
        public void ToSKMatrix_RoundTrips()
        {
            var m = new Matrix(1, 2, 3, 4, 5, 6);
            var sk = m.ToSKMatrix();
            Assert.Equal(m, Matrix.FromSKMatrix(sk));
            // Same mapping as Skia
            var mapped = sk.MapPoint(1, 1);
            var pts = new[] { new PointF(1, 1) };
            m.TransformPoints(pts);
            AssertPoint(mapped.X, mapped.Y, pts[0]);
        }

        [Fact]
        public void RectToParallelogramCtor_MapsCorners()
        {
            var m = new Matrix(new RectangleF(0, 0, 10, 10),
                new[] { new PointF(5, 5), new PointF(25, 5), new PointF(5, 15) });
            var pts = new[] { new PointF(10, 10) };
            m.TransformPoints(pts);
            AssertPoint(25, 15, pts[0]);
        }
    }
}
