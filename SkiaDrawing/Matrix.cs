using System;
using SkiaSharp;

namespace SkiaDrawing
{
    /// <summary>
    /// A 3x3 affine transformation matrix, mimicking System.Drawing.Drawing2D.Matrix.
    /// Uses the GDI+ row-vector convention:
    /// x' = x*M11 + y*M21 + Dx ; y' = x*M12 + y*M22 + Dy.
    /// </summary>
    public sealed class Matrix : IDisposable, IEquatable<Matrix>
    {
        private float m11, m12, m21, m22, dx, dy;

        /// <summary>Creates an identity matrix.</summary>
        public Matrix() : this(1f, 0f, 0f, 1f, 0f, 0f) { }

        public Matrix(float m11, float m12, float m21, float m22, float dx, float dy)
        {
            this.m11 = m11; this.m12 = m12;
            this.m21 = m21; this.m22 = m22;
            this.dx = dx; this.dy = dy;
        }

        /// <summary>Creates a matrix that maps <paramref name="rect"/> onto the three points
        /// (top-left, top-right, bottom-left) of a parallelogram.</summary>
        public Matrix(RectangleF rect, PointF[] plgpts)
        {
            if (plgpts == null) throw new ArgumentNullException(nameof(plgpts));
            if (plgpts.Length != 3) throw new ArgumentException("Exactly three points are required.", nameof(plgpts));
            if (rect.Width == 0f || rect.Height == 0f)
                throw new ArgumentException("The rectangle must not be empty.", nameof(rect));

            m11 = (plgpts[1].X - plgpts[0].X) / rect.Width;
            m12 = (plgpts[1].Y - plgpts[0].Y) / rect.Width;
            m21 = (plgpts[2].X - plgpts[0].X) / rect.Height;
            m22 = (plgpts[2].Y - plgpts[0].Y) / rect.Height;
            dx = plgpts[0].X - rect.X * m11 - rect.Y * m21;
            dy = plgpts[0].Y - rect.X * m12 - rect.Y * m22;
        }

        #region Properties

        /// <summary>The six elements {M11, M12, M21, M22, Dx, Dy}.</summary>
        public float[] Elements => new[] { m11, m12, m21, m22, dx, dy };

        public float OffsetX => dx;
        public float OffsetY => dy;

        public bool IsIdentity => m11 == 1f && m12 == 0f && m21 == 0f && m22 == 1f && dx == 0f && dy == 0f;

        public bool IsInvertible
        {
            get
            {
                float det = Determinant;
                return det != 0f && !float.IsNaN(det) && !float.IsInfinity(det);
            }
        }

        private float Determinant => m11 * m22 - m12 * m21;

        #endregion

        #region Operations

        public void Reset()
        {
            m11 = 1f; m12 = 0f; m21 = 0f; m22 = 1f; dx = 0f; dy = 0f;
        }

        /// <summary>Multiplies this matrix by <paramref name="matrix"/>.</summary>
        public void Multiply(Matrix matrix, MatrixOrder order = MatrixOrder.Prepend)
        {
            if (matrix == null) throw new ArgumentNullException(nameof(matrix));
            Apply(matrix.m11, matrix.m12, matrix.m21, matrix.m22, matrix.dx, matrix.dy, order);
        }

        public void Translate(float offsetX, float offsetY, MatrixOrder order = MatrixOrder.Prepend)
            => Apply(1f, 0f, 0f, 1f, offsetX, offsetY, order);

        public void Scale(float scaleX, float scaleY, MatrixOrder order = MatrixOrder.Prepend)
            => Apply(scaleX, 0f, 0f, scaleY, 0f, 0f, order);

        /// <summary>Rotates by <paramref name="angle"/> degrees (clockwise on a y-down surface).</summary>
        public void Rotate(float angle, MatrixOrder order = MatrixOrder.Prepend)
        {
            double rad = angle * Math.PI / 180.0;
            float cos = (float)Math.Cos(rad);
            float sin = (float)Math.Sin(rad);
            Apply(cos, sin, -sin, cos, 0f, 0f, order);
        }

        public void RotateAt(float angle, PointF point, MatrixOrder order = MatrixOrder.Prepend)
        {
            if (order == MatrixOrder.Prepend)
            {
                Translate(point.X, point.Y, MatrixOrder.Prepend);
                Rotate(angle, MatrixOrder.Prepend);
                Translate(-point.X, -point.Y, MatrixOrder.Prepend);
            }
            else
            {
                Translate(-point.X, -point.Y, MatrixOrder.Append);
                Rotate(angle, MatrixOrder.Append);
                Translate(point.X, point.Y, MatrixOrder.Append);
            }
        }

        public void Shear(float shearX, float shearY, MatrixOrder order = MatrixOrder.Prepend)
            => Apply(1f, shearY, shearX, 1f, 0f, 0f, order);

        /// <summary>Inverts this matrix. Throws if it is not invertible.</summary>
        public void Invert()
        {
            if (!IsInvertible)
                throw new ArgumentException("The matrix is not invertible.");

            float det = Determinant;
            float n11 = m22 / det;
            float n12 = -m12 / det;
            float n21 = -m21 / det;
            float n22 = m11 / det;
            float ndx = (m21 * dy - m22 * dx) / det;
            float ndy = (m12 * dx - m11 * dy) / det;
            m11 = n11; m12 = n12; m21 = n21; m22 = n22; dx = ndx; dy = ndy;
        }

        /// <summary>Applies this matrix to the points (including translation).</summary>
        public void TransformPoints(PointF[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                float x = pts[i].X, y = pts[i].Y;
                pts[i] = new PointF(x * m11 + y * m21 + dx, x * m12 + y * m22 + dy);
            }
        }

        /// <summary>Applies this matrix to the vectors (translation is ignored).</summary>
        public void TransformVectors(PointF[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                float x = pts[i].X, y = pts[i].Y;
                pts[i] = new PointF(x * m11 + y * m21, x * m12 + y * m22);
            }
        }

        public void TransformPoints(Point[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                float x = pts[i].X, y = pts[i].Y;
                pts[i] = new Point((int)Math.Round(x * m11 + y * m21 + dx), (int)Math.Round(x * m12 + y * m22 + dy));
            }
        }

        public void VectorTransformPoints(Point[] pts)
        {
            if (pts == null) throw new ArgumentNullException(nameof(pts));
            for (int i = 0; i < pts.Length; i++)
            {
                float x = pts[i].X, y = pts[i].Y;
                pts[i] = new Point((int)Math.Round(x * m11 + y * m21), (int)Math.Round(x * m12 + y * m22));
            }
        }

        // Prepend: this = op * this ; Append: this = this * op (row-vector convention:
        // the left-most matrix is applied first).
        private void Apply(float a11, float a12, float a21, float a22, float adx, float ady, MatrixOrder order)
        {
            float l11, l12, l21, l22, ldx, ldy, r11, r12, r21, r22, rdx, rdy;
            if (order == MatrixOrder.Prepend)
            {
                l11 = a11; l12 = a12; l21 = a21; l22 = a22; ldx = adx; ldy = ady;
                r11 = m11; r12 = m12; r21 = m21; r22 = m22; rdx = dx; rdy = dy;
            }
            else
            {
                l11 = m11; l12 = m12; l21 = m21; l22 = m22; ldx = dx; ldy = dy;
                r11 = a11; r12 = a12; r21 = a21; r22 = a22; rdx = adx; rdy = ady;
            }

            m11 = l11 * r11 + l12 * r21;
            m12 = l11 * r12 + l12 * r22;
            m21 = l21 * r11 + l22 * r21;
            m22 = l21 * r12 + l22 * r22;
            dx = ldx * r11 + ldy * r21 + rdx;
            dy = ldx * r12 + ldy * r22 + rdy;
        }

        #endregion

        #region SkiaSharp Interop

        public SKMatrix ToSKMatrix() => new SKMatrix
        {
            ScaleX = m11, SkewX = m21, TransX = dx,
            SkewY = m12, ScaleY = m22, TransY = dy,
            Persp0 = 0f, Persp1 = 0f, Persp2 = 1f
        };

        public static Matrix FromSKMatrix(SKMatrix m)
            => new Matrix(m.ScaleX, m.SkewY, m.SkewX, m.ScaleY, m.TransX, m.TransY);

        #endregion

        public Matrix Clone() => new Matrix(m11, m12, m21, m22, dx, dy);

        public void Dispose()
        {
            // No unmanaged resources to release.
        }

        public bool Equals(Matrix other)
            => other != null && m11 == other.m11 && m12 == other.m12 && m21 == other.m21
               && m22 == other.m22 && dx == other.dx && dy == other.dy;

        public override bool Equals(object obj) => Equals(obj as Matrix);

        public override int GetHashCode() => HashCode.Combine(m11, m12, m21, m22, dx, dy);

        public override string ToString() => $"Matrix [{m11}, {m12}, {m21}, {m22}, {dx}, {dy}]";
    }
}
