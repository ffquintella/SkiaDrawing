using System;
using SkiaSharp;

namespace SkiaDrawing
{
    public class Graphics : IDisposable
    {
        private SKCanvas canvas;
        private bool disposed;
        private readonly int baseSaveCount;

        // Example InterpolationMode property and other members...
        private InterpolationMode interpolationMode = InterpolationMode.Default;
        public InterpolationMode InterpolationMode
        {
            get => interpolationMode;
            set => interpolationMode = value;
        }

        private Graphics(SKCanvas skCanvas)
        {
            canvas = skCanvas ?? throw new ArgumentNullException(nameof(skCanvas));
            // Saved so the clip can be reset (Skia clips can only shrink until restored).
            baseSaveCount = canvas.Save();
        }

        public static Graphics FromImage(Bitmap bitmap)
        {
            if (bitmap == null)
                throw new ArgumentNullException(nameof(bitmap));

            SKCanvas skCanvas = new SKCanvas(bitmap.ToSKBitmap());
            return new Graphics(skCanvas);
        }

        #region Clear and Drawing Methods

        public void Clear(Color c)
        {
            CheckDisposed();
            canvas.Clear(c.ToSKColor());
        }

        public void DrawLine(Pen pen, float x1, float y1, float x2, float y2)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            CheckDisposed();

            SKPaint paint = new SKPaint
            {
                Color = pen.Color.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = pen.Width,
                IsAntialias = true
            };

            canvas.DrawLine(x1, y1, x2, y2, paint);
            paint.Dispose();
        }

        public void DrawRectangle(Pen pen, float x, float y, float width, float height)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            CheckDisposed();

            SKPaint paint = new SKPaint
            {
                Color = pen.Color.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = pen.Width,
                IsAntialias = true
            };

            canvas.DrawRect(x, y, width, height, paint);
            paint.Dispose();
        }

        public void FillRectangle(Brush brush, float x, float y, float width, float height)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            CheckDisposed();

            SKPaint paint = new SKPaint
            {
                Color = brush.Color.ToSKColor(),
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            canvas.DrawRect(x, y, width, height, paint);
            paint.Dispose();
        }

        public void DrawEllipse(Pen pen, float x, float y, float width, float height)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            CheckDisposed();

            SKPaint paint = new SKPaint
            {
                Color = pen.Color.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = pen.Width,
                IsAntialias = true
            };

            float cx = x + width / 2f;
            float cy = y + height / 2f;
            float rx = width / 2f;
            float ry = height / 2f;
            canvas.DrawOval(cx, cy, rx, ry, paint);
            paint.Dispose();
        }

        public void FillEllipse(Brush brush, float x, float y, float width, float height)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            CheckDisposed();

            SKPaint paint = new SKPaint
            {
                Color = brush.Color.ToSKColor(),
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };

            float cx = x + width / 2f;
            float cy = y + height / 2f;
            float rx = width / 2f;
            float ry = height / 2f;
            canvas.DrawOval(cx, cy, rx, ry, paint);
            paint.Dispose();
        }

        public void DrawImage(Bitmap image, float x, float y)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            CheckDisposed();

            using var paint = new SKPaint { IsAntialias = true };
            using var skImage = SKImage.FromBitmap(image.ToSKBitmap());

            canvas.DrawImage(skImage, x, y, InterpolationMode.ToSKSamplingOptions(), paint);
        }

        /// <summary>
        /// Draws text with a simple color and textSize.
        /// </summary>
        public void DrawString(string text, float x, float y, Color color, float textSize = 16)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            CheckDisposed();

            using var paint = new SKPaint
            {
                Color = color.ToSKColor(),
                IsAntialias = true
            };
            using var skFont = new SKFont { Size = textSize };

            canvas.DrawText(text, x, y, SKTextAlign.Left, skFont, paint);
        }

        /// <summary>
        /// Draws text with a Font and Brush, at the given location.
        /// </summary>
        public void DrawString(string text, Font font, Brush brush, float x, float y)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            if (font == null) throw new ArgumentNullException(nameof(font));
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            CheckDisposed();

            using (SKFont skFont = font.ToSKFont(96f)) // e.g. 96 DPI
            using (var paint = new SKPaint { Color = brush.Color.ToSKColor(), IsAntialias = true })
            {
                canvas.DrawText(text, x, y, SKTextAlign.Left, skFont, paint);
            }
        }

        #endregion

        #region MeasureString

        /// <summary>
        /// Measures the width and height of the given string using the specified Font.
        /// Returns a SizeF representing the bounding box (in local drawing units).
        /// </summary>
        public SizeF MeasureString(string numerics, Font f)
        {
            if (numerics == null)
                throw new ArgumentNullException(nameof(numerics));
            if (f == null)
                throw new ArgumentNullException(nameof(f));
            CheckDisposed();

            // Create a paint from the Font. Assume 96 DPI or adjust if needed.
            using (SKFont skFont = f.ToSKFont(96f))
            {
                // measure the width of the text
                float width = skFont.MeasureText(numerics);

                // measure the vertical extent via FontMetrics
                SKFontMetrics metrics = skFont.Metrics;
                // The full height can be (metrics.Descent - metrics.Ascent). 
                // 'Leading' is extra spacing, typically for text lines.
                float height = metrics.Descent - metrics.Ascent;

                return new SizeF(width, height);
            }
        }

        #endregion


        #region Paths and Regions

        public void DrawPath(Pen pen, GraphicsPath path)
        {
            if (pen == null) throw new ArgumentNullException(nameof(pen));
            if (path == null) throw new ArgumentNullException(nameof(path));
            CheckDisposed();

            using var paint = new SKPaint
            {
                Color = pen.Color.ToSKColor(),
                Style = SKPaintStyle.Stroke,
                StrokeWidth = pen.Width,
                IsAntialias = true
            };
            using var skPath = path.ToSKPath();
            canvas.DrawPath(skPath, paint);
        }

        public void FillPath(Brush brush, GraphicsPath path)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            if (path == null) throw new ArgumentNullException(nameof(path));
            CheckDisposed();

            using var paint = new SKPaint
            {
                Color = brush.Color.ToSKColor(),
                Style = SKPaintStyle.Fill,
                IsAntialias = true
            };
            using var skPath = path.ToSKPath();
            canvas.DrawPath(skPath, paint);
        }

        public void FillRegion(Brush brush, Region region)
        {
            if (brush == null) throw new ArgumentNullException(nameof(brush));
            if (region == null) throw new ArgumentNullException(nameof(region));
            CheckDisposed();

            using var paint = new SKPaint
            {
                Color = brush.Color.ToSKColor(),
                Style = SKPaintStyle.Fill,
                IsAntialias = false
            };
            using var skPath = region.ToSKPath();
            canvas.DrawPath(skPath, paint);
        }

        // The clip is tracked as a device-space SKRegion (null = no clip) so every CombineMode can be
        // computed; it is re-applied to the canvas after each change.
        private SKRegion deviceClip;

        /// <summary>Combines the clip with the given region (in world coordinates). Default: replace.</summary>
        public void SetClip(Region region, CombineMode combineMode = CombineMode.Replace)
        {
            if (region == null) throw new ArgumentNullException(nameof(region));
            CheckDisposed();
            using var skPath = region.ToSKPath();
            ApplyClip(skPath, combineMode);
        }

        public void SetClip(GraphicsPath path, CombineMode combineMode = CombineMode.Replace)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            CheckDisposed();
            using var skPath = path.ToSKPath();
            ApplyClip(skPath, combineMode);
        }

        public void SetClip(RectangleF rect, CombineMode combineMode = CombineMode.Replace)
        {
            CheckDisposed();
            var builder = new SKPathBuilder();
            builder.AddRect(new SKRect(rect.Left, rect.Top, rect.Right, rect.Bottom), SKPathDirection.Clockwise);
            using var skPath = builder.Detach();
            builder.Dispose();
            ApplyClip(skPath, combineMode);
        }

        public void SetClip(Rectangle rect, CombineMode combineMode = CombineMode.Replace)
            => SetClip(new RectangleF(rect.X, rect.Y, rect.Width, rect.Height), combineMode);

        public void IntersectClip(Region region) => SetClip(region, CombineMode.Intersect);

        public void IntersectClip(RectangleF rect) => SetClip(rect, CombineMode.Intersect);

        public void ExcludeClip(Region region) => SetClip(region, CombineMode.Exclude);

        public void ExcludeClip(RectangleF rect) => SetClip(rect, CombineMode.Exclude);

        public void ExcludeClip(Rectangle rect) => SetClip(rect, CombineMode.Exclude);

        /// <summary>Gets or sets the clip region in world coordinates (infinite when there is no clip).</summary>
        public Region Clip
        {
            get => GetClip();
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                SetClip(value);
            }
        }

        /// <summary>Returns a copy of the current clip as a Region in world coordinates.</summary>
        public Region GetClip()
        {
            CheckDisposed();
            if (deviceClip == null) return new Region();

            var region = Region.FromSKRegion(deviceClip);
            if (!canvas.TotalMatrix.IsIdentity && canvas.TotalMatrix.TryInvert(out SKMatrix inverse))
            {
                using var m = Matrix.FromSKMatrix(inverse);
                region.Transform(m);
            }
            return region;
        }

        /// <summary>Removes any clipping, keeping the current transform.</summary>
        public void ResetClip()
        {
            CheckDisposed();
            deviceClip?.Dispose();
            deviceClip = null;
            RestoreBaseClip();
        }

        private void RestoreBaseClip()
        {
            SKMatrix current = canvas.TotalMatrix;
            canvas.RestoreToCount(baseSaveCount);
            canvas.Save();
            canvas.SetMatrix(current);
        }

        private void ApplyClip(SKPath worldClip, CombineMode mode)
        {
            // Rasterize the new shape in device space.
            using var devicePath = new SKPath(worldClip);
            devicePath.Transform(canvas.TotalMatrix);
            using var big = new SKRegion();
            big.SetRect(new SKRectI(-4194304, -4194304, 4194304, 4194304));
            var shape = new SKRegion();
            shape.SetPath(devicePath, big);

            SKRegion result;
            if (mode == CombineMode.Replace)
            {
                result = shape;
            }
            else
            {
                // A missing clip behaves as an infinite region.
                result = deviceClip != null ? new SKRegion(deviceClip) : new SKRegion(big);
                var op = mode switch
                {
                    CombineMode.Intersect => SKRegionOperation.Intersect,
                    CombineMode.Union => SKRegionOperation.Union,
                    CombineMode.Xor => SKRegionOperation.XOR,
                    CombineMode.Exclude => SKRegionOperation.Difference,
                    CombineMode.Complement => SKRegionOperation.ReverseDifference,
                    _ => throw new ArgumentOutOfRangeException(nameof(mode))
                };
                result.Op(shape, op);
                shape.Dispose();
            }

            deviceClip?.Dispose();
            deviceClip = result;

            RestoreBaseClip();
            canvas.ClipRegion(deviceClip, SKClipOperation.Intersect);
        }

        #endregion

        #region Transforms

        /// <summary>Gets or sets the world transformation as a Matrix (a copy is returned).</summary>
        public Matrix Transform
        {
            get
            {
                CheckDisposed();
                return Matrix.FromSKMatrix(canvas.TotalMatrix);
            }
            set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                CheckDisposed();
                canvas.SetMatrix(value.ToSKMatrix());
            }
        }

        public void MultiplyTransform(Matrix matrix, MatrixOrder order = MatrixOrder.Prepend)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            CheckDisposed();
            using var current = Transform;
            current.Multiply(matrix, order);
            Transform = current;
        }

        public void TranslateTransform(float dx, float dy)
        {
            CheckDisposed();
            canvas.Translate(dx, dy);
        }

        public void ScaleTransform(float sx, float sy)
        {
            CheckDisposed();
            canvas.Scale(sx, sy);
        }

        public void RotateTransform(float degrees)
        {
            CheckDisposed();
            canvas.RotateDegrees(degrees);
        }

        public void ResetTransform()
        {
            CheckDisposed();
            canvas.ResetMatrix();
        }

        #endregion

        #region VisibleClipBounds

        public RectangleF VisibleClipBounds
        {
            get
            {
                CheckDisposed();
                SKRect skRect = canvas.DeviceClipBounds;
                return new RectangleF(skRect.Left, skRect.Top, skRect.Width, skRect.Height);
            }
        }

        #endregion

        #region Disposal

        private void CheckDisposed()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(Graphics));
        }

        public void Dispose()
        {
            if (!disposed)
            {
                deviceClip?.Dispose();
                deviceClip = null;
                canvas.Dispose();
                canvas = null;
                disposed = true;
            }
        }

        #endregion

        public override string ToString()
        {
            return $"Graphics [VisibleClipBounds={VisibleClipBounds}]";
        }
    }
}
