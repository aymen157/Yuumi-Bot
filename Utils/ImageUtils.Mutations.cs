using OpenCvSharp;

namespace YuumiBot.Utils
{
    public static partial class ImageUtils
    {
        public static Image<TPixel> DrawRect<TPixel>(this Image<TPixel> image, Rectangle rect, TPixel color, int strokeWidth = 1)
                where TPixel : unmanaged, IPixel<TPixel>
        {
            var left = rect.Left;
            var right = rect.Right;
            var top = rect.Top;
            var bottom = rect.Bottom;

            for (int x = left; x < right; x++)
            {
                for (int i = 0; i < strokeWidth; i++)
                {
                    image[x, top + i] = color; // Top line
                    image[x, bottom - 1 - i] = color; // Bottom line
                }
            }

            for (int y = top; y < bottom; y++)
            {
                for (int i = 0; i < strokeWidth; i++)
                {
                    image[left + i, y] = color; // Left line
                    image[right - 1 - i, y] = color; // Right line
                }
            }

            return image;
        }
        public static Image<TPixel> Scale<TPixel>(this Image<TPixel> image, float scale)
                where TPixel : unmanaged, IPixel<TPixel>
        {
            int width = (int)(image.Width * scale);
            int height = (int)(image.Height * scale);
            image.Mutate(x => x.Resize(width, height));
            return image;
        }


        public static Mat DrawRect(this Mat image, Rect rect, Scalar color, int strokeWidth = 1)
        {
            Cv2.Rectangle(image, rect, color, strokeWidth);
            return image;
        }
        public static Mat Scale(this Mat image, float scale, bool dispose = true)
        {
            int newWidth = (int)(image.Width * scale);
            int newHeight = (int)(image.Height * scale);
            Mat scaledImage = new Mat();
            Cv2.Resize(image, scaledImage, new OpenCvSharp.Size(newWidth, newHeight), 0, 0, InterpolationFlags.Linear);
            if (dispose)
                image.Dispose();
            return scaledImage;
        }
    }
}
