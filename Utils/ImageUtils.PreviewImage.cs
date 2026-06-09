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
