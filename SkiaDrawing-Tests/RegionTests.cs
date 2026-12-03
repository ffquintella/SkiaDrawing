using Xunit;
using System;

namespace SkiaDrawing.Tests
{
    public class RegionTests
    {
        [Fact]
        public void NewRegion_IsInfinite()
        {
            using var r = new Region();
            Assert.True(r.IsInfinite());
            Assert.False(r.IsEmpty());
            Assert.True(r.IsVisible(12345, -999));
        }

        [Fact]
        public void RectRegion_BoundsAndHitTest()
        {
            using var r = new Region(new Rectangle(10, 10, 20, 20));
            var b = r.GetBounds();
            Assert.Equal(10, b.X);
            Assert.Equal(20, b.Width);
            Assert.True(r.IsVisible(15, 15));
            Assert.False(r.IsVisible(5, 5));
            Assert.False(r.IsInfinite());
        }

        [Fact]
        public void MakeEmpty_AndMakeInfinite()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            r.MakeEmpty();
            Assert.True(r.IsEmpty());
            r.MakeInfinite();
            Assert.True(r.IsInfinite());
        }

        [Fact]
        public void Union_CoversBothRects()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            r.Union(new Rectangle(20, 0, 10, 10));
            Assert.True(r.IsVisible(5, 5));
            Assert.True(r.IsVisible(25, 5));
            Assert.False(r.IsVisible(15, 5));
        }

        [Fact]
        public void Intersect_KeepsOverlapOnly()
        {
            using var r = new Region(new Rectangle(0, 0, 20, 20));
            r.Intersect(new Rectangle(10, 10, 20, 20));
            var b = r.GetBounds();
            Assert.Equal(10, b.X);
            Assert.Equal(10, b.Width);
            Assert.True(r.IsVisible(15, 15));
            Assert.False(r.IsVisible(5, 5));
        }

        [Fact]
        public void Exclude_CutsHole()
        {
            using var r = new Region(new Rectangle(0, 0, 30, 30));
            r.Exclude(new Rectangle(10, 10, 10, 10));
            Assert.False(r.IsVisible(15, 15));
            Assert.True(r.IsVisible(5, 5));
        }

        [Fact]
        public void Xor_RemovesOverlap()
        {
            using var r = new Region(new Rectangle(0, 0, 20, 20));
            r.Xor(new Rectangle(10, 0, 20, 20));
            Assert.True(r.IsVisible(5, 5));
            Assert.False(r.IsVisible(15, 5));
            Assert.True(r.IsVisible(25, 5));
        }

        [Fact]
        public void Complement_KeepsPartOfArgumentOutsideRegion()
        {
            using var r = new Region(new Rectangle(0, 0, 20, 20));
            r.Complement(new Rectangle(10, 0, 20, 20));
            Assert.False(r.IsVisible(15, 5));
            Assert.True(r.IsVisible(25, 5));
            Assert.False(r.IsVisible(5, 5));
        }

        [Fact]
        public void Combine_WithAnotherRegion()
        {
            using var a = new Region(new Rectangle(0, 0, 10, 10));
            using var b = new Region(new Rectangle(5, 5, 10, 10));
            a.Intersect(b);
            Assert.True(a.IsVisible(7, 7));
            Assert.False(a.IsVisible(2, 2));
            // argument is left untouched
            Assert.True(b.IsVisible(12, 12));
        }

        [Fact]
        public void FromPath_CoversInterior()
        {
            using var path = new GraphicsPath();
            path.AddEllipse(0, 0, 100, 100);
            using var r = new Region(path);
            Assert.True(r.IsVisible(50, 50));
            Assert.False(r.IsVisible(2, 2));
        }

        [Fact]
        public void IsVisible_Rectangle_IntersectionTest()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            Assert.True(r.IsVisible(new Rectangle(5, 5, 20, 20)));
            Assert.False(r.IsVisible(new Rectangle(20, 20, 5, 5)));
        }

        [Fact]
        public void Translate_ShiftsRegion()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            r.Translate(100, 50);
            Assert.True(r.IsVisible(105, 55));
            Assert.False(r.IsVisible(5, 5));
        }

        [Fact]
        public void Transform_ScalesRegion()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            var m = new Matrix();
            m.Scale(2, 2);
            r.Transform(m);
            Assert.True(r.IsVisible(15, 15));
            Assert.False(r.IsVisible(25, 25));
        }

        [Fact]
        public void Clone_IsIndependent_AndEquals()
        {
            using var r = new Region(new Rectangle(0, 0, 10, 10));
            using var c = r.Clone();
            Assert.True(r.Equals(c));
            c.MakeEmpty();
            Assert.False(r.Equals(c));
            Assert.False(r.IsEmpty());
        }

        [Fact]
        public void Disposed_Throws()
        {
            var r = new Region();
            r.Dispose();
            Assert.Throws<ObjectDisposedException>(() => r.IsEmpty());
        }
    }
}
