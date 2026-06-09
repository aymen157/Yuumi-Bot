
using OpenCvSharp;
using ScreenCapture.NET;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace YuumiBot
{
    public static partial class ImageUtils
    {
        public static Mat CaptureZoneToImage2(this ICaptureZone zone)
        {
            int width = zone.Width;
            int height = zone.Height;
            Mat image = new Mat(height, width, MatType.CV_8UC3); //use CV_8UC4 for 4 channels (aka alpha too)
            lock (zone.Buffer)
            {
                int stride = zone.Stride;

                Span<byte> data = new(zone.Buffer);

                // Iterate all rows of the image
                for (int y = 0; y < zone.Height; y++)
                {
                    // Select the actual data of the row
                    Span<byte> row = data.Slice(y * stride, stride);

                    // Iterate all pixels
                    for (int x = 0; x < row.Length; x += zone.BytesPerPixel)
                    {
                        // Data is in BGRA format for the DX11ScreenCapture
                        byte b = row[x];
                        byte g = row[x + 1];
                        byte r = row[x + 2];
                        byte a = row[x + 3];
                        image.Set(y, x / zone.BytesPerPixel, new Vec3b(b, g, r));
                    }
                }
            }
            return image;
        }
        public static Image CaptureZoneToImage(this CaptureZone zone)
        {
            lock (zone.Buffer)
            {
                int stride = zone.Stride;
                Span<byte> data = new(zone.Buffer);

                // Create a new ImageSharp image with the same dimensions as the fullscreen image
                Image<Rgba32> image = new Image<Rgba32>(zone.Width, zone.Height);

                for (int y = 0; y < zone.Height; y++)
                {
                    Span<byte> row = data.Slice(y * stride, stride);

                    for (int x = 0; x < row.Length; x += zone.BytesPerPixel)
                    {
                        byte b = row[x];
                        byte g = row[x + 1];
                        byte r = row[x + 2];
                        byte a = row[x + 3];

                        // Set the pixel color in the ImageSharp image
                        image[x / zone.BytesPerPixel, y] = new Rgba32(r, g, b, a);
                    }
                }
                return image;
            }
        }
        public static Mat ImageSharpToMat<TPixel>(this Image<TPixel> image) where TPixel : unmanaged, IPixel<TPixel>
        {
            using (var memoryStream = new MemoryStream())
            {
                // Save the ImageSharp image to the memory stream as PNG
                image.Save(memoryStream, new SixLabors.ImageSharp.Formats.Png.PngEncoder());

                // Rewind the memory stream to the beginning
                memoryStream.Seek(0, SeekOrigin.Begin);

                // Read the memory stream into a byte array
                byte[] imageBytes = memoryStream.ToArray();

                // Load the byte array into an OpenCvSharp Mat object
                Mat mat = Cv2.ImDecode(imageBytes, ImreadModes.Color);

                // Convert BGR to RGB if needed
                //Cv2.CvtColor(mat, mat, ColorConversionCodes.BGR2RGB);

                return mat;
            }
        }
    }
}
