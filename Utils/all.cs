
using System.Collections;
using System.Diagnostics;

namespace YuumiBot
{
    public static partial class DebugUtils
    {
        public static T? LogIfNull<T>(this T? obj, string str, bool throwException = true)
        {
            if (obj == null)
            {
                if (throwException)
                    throw new NullReferenceException(str);
                else
                    Console.WriteLine(str);
            }
            return obj;
        }
        public static T DumpToConsole<T>(this T o)
        {
            Console.WriteLine(ObjectDumper.Dump(o));
            return o;
        }

        public static T Log<T>(this T o, string prefix)
        {
            return Log(o, _ => prefix + _);
        }
        public static T Log<T>(this T o)
        {
            return Log(o, _ => _);
        }
        public static T Log<T>(this T o, Func<string?, string?> preprocessor)
        {
            string? str;
            if (o is IEnumerable e)
            {
                str = "[";
                foreach (var elem in e)
                {
                    str += elem is null ? "null" : elem.ToString() + ", ";
                }
                str += "]";
            }
            else if (o is null)
            {
                str = "null";
            }
            else
            {
                str = o.ToString();
            }

            Console.WriteLine(preprocessor(str));

            return o;
        }
        public class QuickBenchmark
        {
            /// <summary>
            /// Benchmark an operation
            /// </summary>
            public static event Action Now
            {
                add
                {
                    Start(out var b);
                    value.Invoke();
                    b.Stop();
                }
                remove
                {

                }
            }
            private Stopwatch stopwatch = new Stopwatch();
            private string? Name;
            public static void Start(out QuickBenchmark benchmark, string? name = null)
            {
                var b = new QuickBenchmark();
                b.stopwatch.Restart();
                b.Name = name;
                benchmark = b;
            }
            public void Restart() => stopwatch.Restart();
            public TimeSpan Stop(bool log = true)
            {
                stopwatch.Stop();
                var n = Name is null ? "" : "-" + Name;
                if (log)
                    Console.WriteLine($"[benchmark{n}] took " + stopwatch.ElapsedMilliseconds + "ms");
                return stopwatch.Elapsed;
            }

        }
    }
}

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
using SixLabors.ImageSharp.Formats.Png;
using System.Diagnostics;

using Image = SixLabors.ImageSharp.Image;

namespace YuumiBot
{
    public static partial class ImageUtils
    {
        private readonly static string TEMP_PATH = Path.GetTempPath() + "/yuumibot/";
        public enum PreviewMethod
        {
            OSDefaultViewer,
            Web
        }
        const string HTMLSource = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        html, body {{
            margin: 0;
            padding: 0;
            height: 100%;
        }}
        
        body {{
            display: flex;
            justify-content: center;
            align-items: center;
        }}
        
        img {{
            max-width: 100%;
            max-height: 100%;
        }}
    </style>
</head>
<body>
    <img src=""___SOURCE___"" alt=""Preview Image"">
</body>
</html>
";

        /// <summary>
        /// Opens the image in a window
        /// </summary>
        /// <param name="image"></param>
        public static Image<TPixel> PreviewImage<TPixel>(this Image<TPixel> image, PreviewMethod method = PreviewMethod.OSDefaultViewer)
            where TPixel : unmanaged, IPixel<TPixel>
        {
            CreateTempDir();
            switch (method)
            {
                case PreviewMethod.Web:
                    {
                        string base64 = ImageToBase64(image);
                        //OpenUrl(base64);
                        string src = $"data:image/png;base64,{base64}";
                        OpenHTML(HTMLSource.Replace("___SOURCE___", src));
                        break;
                    }
                default:
                    {
                        Process.Start(new ProcessStartInfo { FileName = SaveTempImage(image), UseShellExecute = true });
                        break;
                    }
            }
            return image;
        }
        /*public static void PreviewImages(params Image[] images)
        {
            for (var i = 0; i < images.Length; i++)
            {
                PreviewImage(images[i], PreviewMethod.OSDefaultViewer);
            }
        }*/

        private static void CreateTempDir()
        {
            if (!Directory.Exists(TEMP_PATH))
                System.IO.Directory.CreateDirectory(TEMP_PATH);
        }
        private static string SaveTempImage(this Image image)
        {
            if (image == null)
            {
                throw new NullReferenceException("Previewed image cannot be null");
            }

            var tempPath = TEMP_PATH + Guid.NewGuid().ToString() + "." + "png";

            image.Save(tempPath, new PngEncoder());
            return tempPath;
        }

        private static void OpenUrl(string url)
        {
            //System.Diagnostics.Process.Start(Url); //doesnt work for base64
            const string browser =
                                    //"explorer.exe";
                                    //@"C:\Program Files\Google\Chrome\Application\chrome.exe";
                                    "msedge.exe";
            try
            {
                Process.Start(new ProcessStartInfo(browser)
                {
                    UseShellExecute = true,
                    Arguments = url
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to open in browser: {ex.Message}");
            }
        }
        // Opens the provided HTML content in the default browser
        private static void OpenHTML(string htmlContent)
        {
            string tempFilePath = $"{TEMP_PATH}/{Guid.NewGuid().ToString()}.html";
            File.WriteAllText(tempFilePath, htmlContent, System.Text.Encoding.UTF8);
            var url = Path.GetFullPath(tempFilePath);
            OpenUrl(url);
            // Delete the temporary file
            //if (System.IO.File.Exists(tempFilePath)) System.IO.File.Delete(tempFilePath);
        }
        private static string ImageToBase64(Image image)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                image.Save(ms, PngFormat.Instance);
                byte[] imageBytes = ms.ToArray();
                string base64String = Convert.ToBase64String(imageBytes);
                return base64String;
            }
        }
    }
}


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

using GregsStack.InputSimulatorStandard;

namespace YuumiBot
{
    public static class InputUtils
    {
        public static IMouseSimulator MoveMouseToRect(this MouseSimulator mouseSimulator, OpenCvSharp.Rect rect)
        {
            return mouseSimulator.MoveMouseTo(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        }
    }
}
using System.Numerics;
using System.Runtime.InteropServices;

namespace YuumiBot
{
    public static partial class WindowsUtils
    {
        [DllImport("user32.dll")]
        static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);
        [StructLayout(LayoutKind.Sequential)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x20)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 0x20)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        // from https://stackoverflow.com/a/53836927
        // from https://stackoverflow.com/a/53836927
        public static Vector2 GetScreenSize()
        {
            const int ENUM_CURRENT_SETTINGS = -1;

            DEVMODE devMode = default;
            devMode.dmSize = (short)Marshal.SizeOf(devMode);
            EnumDisplaySettings(null, ENUM_CURRENT_SETTINGS, ref devMode);

            return new Vector2(devMode.dmPelsWidth, devMode.dmPelsHeight);
        }
    }
}


using System.Diagnostics;
using System.Management;
using System.Numerics;
using System.Runtime.InteropServices;

namespace YuumiBot
{
    public static partial class WindowsUtils
    {

        #region DllImports
        private const int SW_SHOWNORMAL = 1;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetForegroundWindow();
        #endregion

        /// <summary>
        /// Focuses process's main window
        /// </summary>
        public static Process BringToFront(this Process p)
        {
            if (p == default(Process))
            {
                throw new NullReferenceException("Process cannot be null");
            }
            ShowWindow(p.MainWindowHandle, SW_SHOWNORMAL);
            SetForegroundWindow(p.MainWindowHandle); //inconsistent, can run later. cuz not same thread.
            while (GetForegroundWindow() != p.MainWindowHandle) // so we freeze this thread
            {
                Thread.Sleep(10);
            }
            return p;
        }


        #region DllImports
        /// <summary>
        /// Helper class containing User32 API functions
        /// </summary>
        private class User32
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct RECT
            {
                public int Left;
                public int Top;
                public int Right;
                public int Bottom;
            }

            [DllImport("user32.dll")]
            public static extern IntPtr GetDesktopWindow();
            [DllImport("user32.dll")]
            public static extern IntPtr GetWindowDC(IntPtr hWnd);
            [DllImport("user32.dll")]
            public static extern IntPtr ReleaseDC(IntPtr hWnd, IntPtr hDC);
            [DllImport("user32.dll")]
            public static extern IntPtr GetWindowRect(IntPtr hWnd, ref RECT rect);
        }
        #endregion

        // NOT HANDLE but mainWindowHandle
        // CAREFUL, minimized windows will return wrong values (x = -32000, y = -32000) etc...
        public static Vector4 GetBounds(this Process process)
        {
            var rect = new User32.RECT();
            User32.GetWindowRect(process.MainWindowHandle, ref rect);
            var bounds = new Vector4(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            return bounds;
        }


        // from http://intellitect.com/enumerating-process-getprocesses-fails-on-vista/
        private static Process[] GetAccessibleProcesses() //cuz system process will deny acess
        {
            Process[] processes = Process.GetProcesses().Where(p =>
            {
                bool hasException = false;
                try { IntPtr x = p.Handle; }
                catch { hasException = true; }
                return !hasException;
            }).ToArray();
            return processes;
        }
        public static Process GetMainWindow(this Process p)
        {
            if (p.MainWindowHandle == IntPtr.Zero)
                throw new Exception("Process " + p.ProcessName + " has no main window.");

            return GetAccessibleProcesses().Single(x => x.MainWindowHandle == p.MainWindowHandle);
        }
        public static Process GetGUIWindow(this Process p)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Finds process by EXACT name
        /// Dont confuse "Name" with "Title"
        /// PS : to know "Name" in windows, go to task_manager => details. dont include format (".exe")
        /// </summary>
        public static Process[] GetProcessesByName(string name)
        {
            var process = Process.GetProcessesByName(name);
            return process;
        }
        public static Process GetProcessByName(string name)
        {
            var p = GetProcessesByName(name).FirstOrDefault();
            if (p is null)
                throw new Exception("No running process called " + name + ".");
            return p;
        }
        /// <summary>
        /// Finds process by name (or closest name)
        /// </summary>
        // example : FindProcessesByName("League of Legends").FirstOrDefault();
        // Dont confuse "Name" with "Title"
        public static Process[] FindProcessesByName(string title)
        {
            var match = new List<Process>();
            var allProcesses = Process.GetProcesses();
            foreach (var process in allProcesses)
            {
                var contains = process.ProcessName.Contains(title);
                if (contains)
                {
                    match.Add(process);
                }
            }
            return match.ToArray();
        }

        public static IList<Process> GetChildProcesses(this Process process)
        {
            return new ManagementObjectSearcher(
                    $"Select * From Win32_Process Where ParentProcessID={process.Id}")
                .Get()
                .Cast<ManagementObject>()
                .Select(mo =>
                    Process.GetProcessById(Convert.ToInt32(mo["ProcessID"])))
                .ToList();
        }

        // from https://stackoverflow.com/a/2336322
        #region FindParentProcess
        /*private static string FindIndexedProcessName(int pid)
        {
            var processName = Process.GetProcessById(pid).ProcessName;
            var processesByName = Process.GetProcessesByName(processName);
            string processIndexdName = null;

            for (var index = 0; index < processesByName.Length; index++)
            {
                processIndexdName = index == 0 ? processName : processName + "#" + index;
                var processId = new PerformanceCounter("Process", "ID Process", processIndexdName);
                if ((int)processId.NextValue() == pid)
                {
                    return processIndexdName;
                }
            }

            return processIndexdName;
        }

        private static Process FindPidFromIndexedProcessName(string indexedProcessName)
        {
            var parentId = new PerformanceCounter("Process", "Creating Process ID", indexedProcessName);
            return Process.GetProcessById((int)parentId.NextValue());
        }

        public static Process Parent(this Process process)
        {
            return FindPidFromIndexedProcessName(FindIndexedProcessName(process.Id));
        }*/
        #endregion

    }
}
