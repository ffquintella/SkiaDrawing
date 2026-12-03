using Xunit;
using SkiaSharp;

namespace SkiaDrawing.Tests
{
    public class GraphicsPathRegionDrawingTests
    {
        private static Bitmap NewWhite()
        {
            var bmp = new Bitmap(100, 100);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(Color.White);
            return bmp;
        }

        private static bool IsRed(SKColor c) => c.Red > 200 && c.Green < 50 && c.Blue < 50;

        [Fact]
        public void FillPath_PaintsInteriorOnly()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            using (var path = new GraphicsPath())
            {
                path.AddRectangle(new RectangleF(10, 10, 30, 30));
                g.FillPath(new SolidBrush(Color.Red), path);
            }
            Assert.True(IsRed(bmp.GetPixel(20, 20)));
            Assert.False(IsRed(bmp.GetPixel(60, 60)));
        }

        [Fact]
        public void DrawPath_StrokesOutline()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            using (var path = new GraphicsPath())
            {
                path.AddRectangle(new RectangleF(10, 10, 60, 60));
                g.DrawPath(new Pen(Color.Red, 4), path);
            }
            Assert.True(IsRed(bmp.GetPixel(10, 40)));
            Assert.False(IsRed(bmp.GetPixel(40, 40)));
        }

        [Fact]
        public void FillRegion_PaintsRegionArea()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            using (var region = new Region(new Rectangle(10, 10, 30, 30)))
            {
                g.FillRegion(new SolidBrush(Color.Red), region);
            }
            Assert.True(IsRed(bmp.GetPixel(20, 20)));
            Assert.False(IsRed(bmp.GetPixel(60, 60)));
        }

        [Fact]
        public void SetClip_Region_RestrictsDrawing()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            using (var region = new Region(new Rectangle(0, 0, 50, 100)))
            {
                g.SetClip(region);
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 100, 100);
            }
            Assert.True(IsRed(bmp.GetPixel(25, 50)));
            Assert.False(IsRed(bmp.GetPixel(75, 50)));
        }

        [Fact]
        public void ResetClip_RemovesClip()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            {
                g.SetClip(new Rectangle(0, 0, 10, 10));
                g.ResetClip();
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 100, 100);
            }
            Assert.True(IsRed(bmp.GetPixel(75, 50)));
        }

        [Fact]
        public void SetClip_Replace_ReplacesPreviousClip()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            {
                g.SetClip(new Rectangle(0, 0, 10, 10));
                g.SetClip(new Rectangle(50, 50, 40, 40)); // replaces, not intersects
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 100, 100);
            }
            Assert.True(IsRed(bmp.GetPixel(60, 60)));
            Assert.False(IsRed(bmp.GetPixel(5, 5)));
        }

        [Fact]
        public void SetClip_Exclude_CutsHole()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            {
                g.SetClip(new Rectangle(40, 40, 20, 20), CombineMode.Exclude);
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 100, 100);
            }
            Assert.False(IsRed(bmp.GetPixel(50, 50)));
            Assert.True(IsRed(bmp.GetPixel(10, 10)));
        }

        [Fact]
        public void Transform_Property_AffectsDrawing_AndRoundTrips()
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            {
                var m = new Matrix();
                m.Translate(50, 50);
                g.Transform = m;
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 10, 10);

                var back = g.Transform;
                Assert.Equal(50f, back.OffsetX, 3);
                Assert.Equal(50f, back.OffsetY, 3);
            }
            Assert.True(IsRed(bmp.GetPixel(55, 55)));
            Assert.False(IsRed(bmp.GetPixel(5, 5)));
        }

        [Fact]
        public void ResetClip_KeepsTransform()
        {
            using var bmp = NewWhite();
            using var g = Graphics.FromImage(bmp);
            g.TranslateTransform(10, 20);
            g.SetClip(new Rectangle(0, 0, 5, 5));
            g.ResetClip();
            Assert.Equal(10f, g.Transform.OffsetX, 3);
            Assert.Equal(20f, g.Transform.OffsetY, 3);
        }

        private static Bitmap FillWithClip(System.Action<Graphics> setup)
        {
            var bmp = NewWhite();
            using (var g = Graphics.FromImage(bmp))
            {
                setup(g);
                g.FillRectangle(new SolidBrush(Color.Red), 0, 0, 100, 100);
            }
            return bmp;
        }

        [Fact]
        public void SetClip_Union_CoversBothAreas()
        {
            var bmp = FillWithClip(g =>
            {
                g.SetClip(new Rectangle(0, 0, 20, 20));
                g.SetClip(new Rectangle(60, 60, 20, 20), CombineMode.Union);
            });
            Assert.True(IsRed(bmp.GetPixel(10, 10)));
            Assert.True(IsRed(bmp.GetPixel(70, 70)));
            Assert.False(IsRed(bmp.GetPixel(40, 40)));
        }

        [Fact]
        public void SetClip_Xor_RemovesOverlap()
        {
            var bmp = FillWithClip(g =>
            {
                g.SetClip(new Rectangle(0, 0, 40, 40));
                g.SetClip(new Rectangle(20, 20, 40, 40), CombineMode.Xor);
            });
            Assert.True(IsRed(bmp.GetPixel(10, 10)));
            Assert.False(IsRed(bmp.GetPixel(30, 30)));
            Assert.True(IsRed(bmp.GetPixel(50, 50)));
        }

        [Fact]
        public void SetClip_Complement_KeepsNewOutsideOld()
        {
            var bmp = FillWithClip(g =>
            {
                g.SetClip(new Rectangle(0, 0, 40, 40));
                g.SetClip(new Rectangle(20, 20, 40, 40), CombineMode.Complement);
            });
            Assert.False(IsRed(bmp.GetPixel(10, 10)));
            Assert.False(IsRed(bmp.GetPixel(30, 30)));
            Assert.True(IsRed(bmp.GetPixel(50, 50)));
        }

        [Fact]
        public void SetClip_Intersect_AfterTransform_UsesWorldCoordinates()
        {
            var bmp = FillWithClip(g =>
            {
                g.TranslateTransform(50, 50);
                g.SetClip(new Rectangle(0, 0, 20, 20)); // device (50..70)
                g.ResetTransform();
            });
            Assert.True(IsRed(bmp.GetPixel(60, 60)));
            Assert.False(IsRed(bmp.GetPixel(10, 10)));
        }

        [Fact]
        public void GetClip_NoClip_IsInfinite()
        {
            using var bmp = NewWhite();
            using var g = Graphics.FromImage(bmp);
            using var clip = g.GetClip();
            Assert.True(clip.IsInfinite());
        }

        [Fact]
        public void GetClip_ReturnsWorldCoordinates()
        {
            using var bmp = NewWhite();
            using var g = Graphics.FromImage(bmp);
            g.TranslateTransform(50, 50);
            g.SetClip(new Rectangle(0, 0, 20, 20));
            using var clip = g.Clip;
            var b = clip.GetBounds();
            Assert.Equal(0, b.X, 1);
            Assert.Equal(20, b.Width, 1);
            Assert.True(clip.IsVisible(10, 10));
        }

        [Fact]
        public void ExcludeClip_CutsHole()
        {
            var bmp = FillWithClip(g => g.ExcludeClip(new Rectangle(40, 40, 20, 20)));
            Assert.False(IsRed(bmp.GetPixel(50, 50)));
            Assert.True(IsRed(bmp.GetPixel(10, 10)));
        }
    }
}
