using SkiaSharp;

namespace SkiaDrawing
{
    public static class InterpolationModeExtensions
    {
        /// <summary>
        /// Converts an InterpolationMode to a SkiaSharp SKSamplingOptions.
        /// </summary>
        /// <param name="mode">The InterpolationMode to convert.</param>
        /// <returns>A corresponding SKSamplingOptions.</returns>
        public static SKSamplingOptions ToSKSamplingOptions(this InterpolationMode mode)
        {
            switch (mode)
            {
                case InterpolationMode.Low:
                case InterpolationMode.NearestNeighbor:
                    // Possibly no smoothing
                    return new SKSamplingOptions(SKFilterMode.Nearest, SKMipmapMode.None);

                case InterpolationMode.Bilinear:
                case InterpolationMode.Default:
                    // Basic smoothing
                    return new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);

                case InterpolationMode.Bicubic:
                    // You can choose Medium or High based on preference
                    return new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);

                case InterpolationMode.High:
                case InterpolationMode.HighQualityBilinear:
                case InterpolationMode.HighQualityBicubic:
                    // Highest quality smoothing
                    return new SKSamplingOptions(SKCubicResampler.Mitchell);

                // If not recognized, default to Low
                default:
                    return new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None);
            }
        }
    }
}