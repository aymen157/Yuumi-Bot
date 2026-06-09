

using OpenCvSharp;
using static YuumiBot.DebugUtils;

namespace YuumiBot
{
    public static partial class ImageUtils
    {
        /// <summary>
        /// pixel-by-pixel comparison Template Matching.
        /// Searches Template image inside a source image.
        /// </summary>
        /// <param name="smallImage">Template image. eg a button image</param>
        /// <param name="bigImage">Source Image. eg a screen image</param>
        /// <param name="tolerance">Tolerance, the lower the more picky</param>
        /// <returns>Location of the small image</returns>
        public static Rectangle ImageSearch(Image<Rgb24> smallImage, Image<Rgb24> bigImage)
        {
            var smallWidth = smallImage.Width;
            var smallHeight = smallImage.Height;

            var bigWidth = bigImage.Width;
            var bigHeight = bigImage.Height;

            // Loop through the pixels in the big image to find a match with the small image
            for (int y = 0; y <= bigHeight - smallHeight; y++)
            {
                for (int x = 0; x <= bigWidth - smallWidth; x++)
                {
                    // Check if the current portion of the big image matches the small image
                    bool match = true;
                    for (int j = 0; j < smallHeight; j++)
                    {
                        for (int i = 0; i < smallWidth; i++)
                        {
                            var smallPixel = smallImage[i, j];
                            var bigPixel = bigImage[x + i, y + j];

                            // Compare the RGB values of the pixels
                            if (smallPixel != bigPixel)
                            {
                                match = false;
                                break;
                            }
                        }

                        if (!match)
                        {
                            break;
                        }
                    }

                    // If there is a match, return the location as a rectangle
                    if (match)
                    {
                        return new Rectangle(x, y, smallWidth, smallHeight);
                    }
                }
            }

            // Return an empty rectangle if no match is found
            return Rectangle.Empty;
        }



        /*public static List<Rectangle> ImageSearchMultiple(Image<Rgb24> smallImage, Image<Rgb24> bigImage, double tolerance = 0.28)
        {
            int smallWidth = smallImage.Width;
            int smallHeight = smallImage.Height;
            int bigWidth = bigImage.Width;
            int bigHeight = bigImage.Height;

            int searchWidth = bigWidth - smallWidth + 1;
            int searchHeight = bigHeight - smallHeight + 1;

            List<Rectangle> locations = new List<Rectangle>();
            int margin = (int)(255.0 * tolerance);

            bool matchFound = true;

            for (int y = 0; y < searchHeight; y++)
            {
                for (int x = 0; x < searchWidth; x++)
                {
                    matchFound = true;

                    // Look for the small picture.
                    for (int i = 0; i < smallHeight; i++)
                    {
                        for (int j = 0; j < smallWidth; j++)
                        {
                            Rgb24 smallPixel = smallImage[j, i];
                            Rgb24 bigPixel = bigImage[x + j, y + i];

                            // With tolerance: bigPixel value should be between margins.
                            if (bigPixel.R < smallPixel.R - margin || bigPixel.R > smallPixel.R + margin ||
                                bigPixel.G < smallPixel.G - margin || bigPixel.G > smallPixel.G + margin ||
                                bigPixel.B < smallPixel.B - margin || bigPixel.B > smallPixel.B + margin)
                            {
                                matchFound = false;
                                break;
                            }
                        }

                        if (!matchFound)
                            break;
                    }

                    // If match found, add the location to the list.
                    if (matchFound)
                    {
                        Rectangle location = new Rectangle(x, y, smallWidth, smallHeight);
                        locations.Add(location);
                    }
                }
            }

            return locations;
        }*/

        public static HashSet<Rectangle> ImageSearchMultiple(Image<Rgb24> smallImage, Image<Rgb24> bigImage, double tolerance = 0.28)
        {
            int smallWidth = smallImage.Width;
            int smallHeight = smallImage.Height;
            int bigWidth = bigImage.Width;
            int bigHeight = bigImage.Height;

            int searchWidth = bigWidth - smallWidth + 1;
            int searchHeight = bigHeight - smallHeight + 1;

            HashSet<Rectangle> locations = new HashSet<Rectangle>();
            int margin = (int)(255.0 * tolerance);

            Parallel.For(0, searchHeight, y =>
            {
                for (int x = 0; x < searchWidth; x++)
                {
                    bool matchFound = true;
                    int startX = x;
                    int endX = x + smallWidth;
                    int startY = y;
                    int endY = y + smallHeight;

                    // Pre-calculate small pixels outside the inner loops.
                    Rgb24[,] smallPixels = new Rgb24[smallWidth, smallHeight];
                    for (int i = 0; i < smallHeight; i++)
                    {
                        for (int j = 0; j < smallWidth; j++)
                        {
                            smallPixels[j, i] = smallImage[j, i];
                        }
                    }

                    // Look for the small picture.
                    for (int i = startY; i < endY; i++)
                    {
                        for (int j = startX; j < endX; j++)
                        {
                            Rgb24 bigPixel = bigImage[j, i];
                            Rgb24 smallPixel = smallPixels[j - startX, i - startY];

                            // With tolerance: bigPixel value should be between margins.
                            if (bigPixel.R < smallPixel.R - margin || bigPixel.R > smallPixel.R + margin ||
                                bigPixel.G < smallPixel.G - margin || bigPixel.G > smallPixel.G + margin ||
                                bigPixel.B < smallPixel.B - margin || bigPixel.B > smallPixel.B + margin)
                            {
                                matchFound = false;
                                break;
                            }
                        }

                        if (!matchFound)
                            break;
                    }

                    // If match found, add the location to the set.
                    if (matchFound)
                    {
                        Rectangle location = new Rectangle(startX, startY, smallWidth, smallHeight);
                        lock (locations)
                        {
                            locations.Add(location);
                        }
                    }
                }
            });

            return locations;
        }

    }

    public static partial class ImageUtils
    {

        static bool _tdcnn_inited = false;
        const string _tdcnn_path = @"F:\datascience\pre-trained models\OpenCV.TextDetectorCNN\";
        static TextDetectorCNN? _tdcnn;
        public static OpenCvSharp.Rect[] TextDetection(Mat image, float treshold=0.6f)
        {
            List<Rect> rects = new List<Rect>();
            if (!_tdcnn_inited)
            {
                _tdcnn_inited = true;
                _tdcnn = OpenCvSharp.TextDetectorCNN.Create(_tdcnn_path + "textbox.prototxt", _tdcnn_path + "TextBoxes_icdar13.caffemodel");
            }

            QuickBenchmark.Start(out var b);
            _tdcnn!.Detect(image, out var bbox, out var confidence);
            b.Stop();
            for(int i=0; i<bbox.Length; i++) 
            {
                var rect = bbox[i];
                var conf = confidence[i].Log();
                if(conf > treshold)
                    rects.Add(rect);
            }
            return rects.ToArray();
        }

        public static OpenCvSharp.Rect ImageSearch2(Mat smallImage, Mat bigImage, double threshold = 0.7)
        {
            if (smallImage.Channels() != 3 || bigImage.Channels() != 3)
            {
                throw new ArgumentException("Both smallImage and bigImage should have 3 channels for RGB images.");
            }

            if (smallImage.Width > bigImage.Width || smallImage.Height > bigImage.Height)
            {
                throw new ArgumentException("smallImage dimensions should be smaller or equal to bigImage dimensions.");
            }

            QuickBenchmark.Start(out var b);
            using (var result = new Mat(bigImage.Rows - smallImage.Rows + 1, bigImage.Cols - smallImage.Cols + 1, MatType.CV_32F))
            {
                Cv2.MatchTemplate(bigImage, smallImage, result, TemplateMatchModes.CCorrNormed); // CCorrNormed >> faster than CCoeffNormed

                // Get the location of the best match
                Cv2.MinMaxLoc(result, out _, out var maxVal, out _, out var maxLoc);

                Console.WriteLine("[CV-Accuracy] " + maxVal + ", threshold: " + threshold + "took: " + b.Stop(false).Milliseconds + "ms");

                // If the best score exceeds the threshold, return the location as a rectangle
                if (maxVal >= threshold)
                {
                    var smallWidth = smallImage.Width;
                    var smallHeight = smallImage.Height;

                    return new OpenCvSharp.Rect(maxLoc.X, maxLoc.Y, smallWidth, smallHeight);
                }
                else
                {
                    // Return an empty rectangle if no match is found
                    return OpenCvSharp.Rect.Empty;
                }
            }
        }


        public static OpenCvSharp.Rect ImageSearch2Gray(Mat smallImage, Mat bigImage, double threshold = .7)
        {
            // Convert the small and big images to grayscale
            using (var smallGray = new Mat())
            using (var bigGray = new Mat())
            using (Mat result = new Mat(bigImage.Rows - smallImage.Rows + 1, bigImage.Cols - smallImage.Cols + 1, MatType.CV_32FC1))
            {
                Cv2.CvtColor(smallImage, smallGray, ColorConversionCodes.BGR2GRAY);
                Cv2.CvtColor(bigImage, bigGray, ColorConversionCodes.BGR2GRAY);


                // Perform template matching with NCC
                Cv2.MatchTemplate(bigGray, smallGray, result, TemplateMatchModes.CCoeffNormed);

                // Get the location of the best match
                Cv2.MinMaxLoc(result, out _, out var maxVal, out _, out var maxLoc);

                // Define a threshold for the similarity score
                // Adjust this threshold based on your requirements
                //var threshold = 0.7;

                Console.WriteLine("[CV-Accuracy] " + maxVal + ", treshold: " + threshold);

                // If the best score exceeds the threshold, return the location as a rectangle
                if (maxVal >= threshold)
                {
                    var smallWidth = smallImage.Width;
                    var smallHeight = smallImage.Height;

                    return new OpenCvSharp.Rect(maxLoc.X, maxLoc.Y, smallWidth, smallHeight);
                }
                else
                {
                    // Return an empty rectangle if no match is found
                    return OpenCvSharp.Rect.Empty;
                }
            }
        }
    }
}
