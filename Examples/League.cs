
using GregsStack.InputSimulatorStandard;
using OpenCvSharp;
using ScreenCapture.NET;
using System.Diagnostics;
using System.Numerics;
using YuumiBot.Utils;

namespace YuumiBot.Examples
{
    public static partial class League
    {

        public const string ClientProcessName = "LeagueClientUX"; // <--- do not modify , Riot Constants.
        public const string ClientHostProcessName = "LeagueClient"; // <--- do not modify , Riot Constants.
        public const string GameProcessName = "League of Legends"; // <--- do not modify , Riot Constants.
        public const string ClientExecutablePath = @"League of Legends\LeagueClient.exe"; // <--- do not modify , Riot Constants.
        public const string LeagueGameconfigPath = @"League of Legends\Config\game.cfg"; // <--- do not modify , Riot Constants.
        public const string LeagueKeyconfigPath = @"League of Legends\Config\input.ini"; // <--- do not modify , Riot Constants.
        public const string LeaguePersistedSettingsPath = @"League of Legends\Config\PersistedSettings.json"; // <--- do not modify , Riot Constants.
        public enum EntityType
        {
            Character,
            Minion,
            ScuttleCrab,
            Chickens,
            Wolves,
            RedBuff,
            BlueBuff,
            Drake,
            Baron
        }
        public enum TeamType
        {
            Ally,
            Enemy
        }
        public enum ChampionType
        {
            Teemo,
            Kaisa
        }
        public enum Skin
        {

        }


        public static Process? ClientProcess;
        public static Process? GameProcess;
        private static bool isInited = false;
        private static float scaleFactor = .4f; // <--- shouldnt be very small or the template-finding will be inconsistent
        private static MouseSimulator Mouse;
        private static KeyboardSimulator Keyboard;
        public static void Initialize()
        {
            if (isInited)
                return;
            isInited = true;

            //ClientProcess = WindowsUtils.GetProcessByName(ClientProcessName).GetMainWindow().Log("Found client process: ");
            GameProcess = WindowsUtils.GetProcessByName(GameProcessName).GetMainWindow().Log("Found game process: ");

            Mouse = new();
            Keyboard = new();
        }

        public static Rect ToRealRect(Rect rect, bool isGame = true)
        {
            float s = 1 / scaleFactor;
            Vector4 bounds = isGame ? GameProcess.GetBounds() : ClientProcess.GetBounds();
            return new((int)(rect.X * s + bounds.X), (int)(rect.Y * s + bounds.Y),
                (int)(rect.Width * s), (int)(rect.Height * s));
        }
        public static Mat LoadImage(string filename) => Cv2.ImRead(filename, ImreadModes.Color).Scale(scaleFactor); //+0.1f cuz they already small
        public static Mat CaptureClient() => CaptureFirstScreen(ClientProcess.BringToFront().GetBounds()).CaptureZoneToImage2().Scale(scaleFactor);
        public static Mat CaptureGame() => CaptureFirstScreen(GameProcess.BringToFront().GetBounds()).CaptureZoneToImage2().Scale(scaleFactor);

        private static IScreenCaptureService screenCaptureService = new DX11ScreenCaptureService();
        private static IEnumerable<GraphicsCard> graphicsCards = screenCaptureService.GetGraphicsCards();
        private static IEnumerable<Display> displays = screenCaptureService.GetDisplays(graphicsCards.First());
        private static IScreenCapture screenCapture = screenCaptureService.GetScreenCapture(displays.First());
        private static CaptureZone CaptureFirstScreen(Vector4? bounds = null)
        {
            if(screenCapture == null)
            {
                Console.WriteLine("error creating the screencapture.");
            }
            else
            {
                Console.WriteLine(graphicsCards.First().Name);
            }

            CaptureZone zone;
            if (bounds is null)
            {
                zone = screenCapture.RegisterCaptureZone(0, 0, screenCapture.Display.Width, screenCapture.Display.Height);

                if(zone == null)
                {
                    Console.WriteLine("error creating capture zone at: {0},{1},{2},{3}", 0, 0, screenCapture.Display.Width, screenCapture.Display.Height);
                }
            }
            else
            {
                Vector4 realBounds = new(bounds.Value.X, bounds.Value.Y, bounds.Value.Z, bounds.Value.W);
                zone = screenCapture.RegisterCaptureZone((int)realBounds.X, (int)realBounds.Y, (int)realBounds.Z, (int)realBounds.W);
            }

            bool success = screenCapture.CaptureScreen();
            while (!success)
                success = screenCapture.CaptureScreen();

            // prevent mem leak
            screenCapture.Dispose();
            screenCaptureService.Dispose();
            screenCaptureService = new DX11ScreenCaptureService();
            graphicsCards = screenCaptureService.GetGraphicsCards();
            displays = screenCaptureService.GetDisplays(graphicsCards.First());
            screenCapture = screenCaptureService.GetScreenCapture(displays.First());

            return zone;
        }
    }
}
