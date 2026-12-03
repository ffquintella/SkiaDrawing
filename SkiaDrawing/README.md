# SkiaDrawing

This is an implementation of the methods of System.Drawing in SkiaSharp. It is a work in progress and is not yet complete. The goal is to provide a drop-in replacement for System.Drawing that uses SkiaSharp for rendering.


## Requirements

- .NET 10 or .NET 11 (`net10.0`, `net11.0`)
- SkiaSharp 4.x (installed automatically as a dependency)

## Migrating from 1.x

Version 2.0 dropped `net8.0` and moved to SkiaSharp 4, which changed some public APIs:

- `InterpolationMode.ToSKFilterQuality()` is now `ToSKSamplingOptions()`.
- `Font.ToSKPaint()` is now `Font.ToSKFont()`.
- `StringFormat.ApplyTo(SKPaint, ...)` is now `ApplyTo(SKFont, ...)` and returns the `SKTextAlign` to use.

## Usage

To use this library, you need to add a reference to the SkiaDrawing project in your project. Then, you can use the SkiaDrawing namespace in your code.

It is meant to be a drop-in replacement for System.Drawing, so you can use it in the same way. For example, you can create a new bitmap like this:

```csharp

using SkiaDrawing;

Bitmap bitmap = new Bitmap(100, 100);

```

You can then use the Graphics class to draw on the bitmap:

```csharp

using (Graphics g = Graphics.FromImage(bitmap))
{
    g.Clear(Color.White);
    g.DrawLine(Pens.Black, 0, 0, 100, 100);
}

```

You can also use the Graphics class to draw on a control:

```csharp

using (Graphics g = e.Graphics)
{
    g.Clear(Color.White);
    g.DrawLine(Pens.Black, 0, 0, 100, 100);
}

```

## Supported Features

The following features are currently supported:

- Bitmap
- Color
- Graphics
- Pen
- Brush
- Font
- StringFormat
- Rectangle
- Point
- Size
- Image
- ImageFormat
- Matrix
- GraphicsPath
- Region (integer-pixel based; paths and float rectangles are rasterized to the pixel grid)

`GraphicsPath` also supports curves (`AddCurve`, `AddClosedCurve`, `AddBeziers`), `AddPie`, `AddString`,
`Flatten`, `Widen`, `Warp` (perspective and bilinear), `Reverse` and `GetBounds(Matrix, Pen)`.

`Graphics` supports `Transform`, `MultiplyTransform`, `DrawPath`, `FillPath`, `FillRegion`, `SetClip`
(every `CombineMode`), `IntersectClip`, `ExcludeClip`, `Clip`/`GetClip` and `ResetClip`. The clip is
rasterized to the pixel grid (no anti-aliased clip edges).

## No intended features
- ScreenCapture

## Building and publishing

A `Makefile` wraps the common tasks (run `make help` to list them):

```bash
make test      # build and run the unit tests
make pack      # create artifacts/SkiaDrawing.<version>.nupkg
make publish   # push to nuget.org (requires NUGET_API_KEY in the environment)
make tag       # create and push the Releases/<version> git tag
```
