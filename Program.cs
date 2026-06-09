using flash.Core;
using GregsStack.InputSimulatorStandard;
using OpenCvSharp;
using ScreenCapture.NET;
using System.Diagnostics;
using System.Numerics;
using YuumiBot.Utils;
using static YuumiBot.DebugUtils;

namespace YuumiBot
{
    internal class Program
    {
        private static InputSimulator InputSimulator = new();
        static void Main(string[] args)
        {
            OpenCvSharp.Cv2.GetVersionString().Log("Using OpenCV v");
            Stopwatch sw = new(); sw.Start();
            bool Paused = false;
            Yielder yielder = new Yielder();
            yielder.StartCoroutine(Examples.League.OrbWalk());
            Looper looper = new Looper(false);
            looper.FPSCap = -1;
            looper.OnUpdate += _ =>
            {
                if (InputSimulator.InputDeviceState.IsKeyDown(GregsStack.InputSimulatorStandard.Native.VirtualKeyCode.F5))
                {
                    Console.WriteLine("F5 pressed. quitting...");
                    Environment.Exit(0);
                }

                if (InputSimulator.InputDeviceState.IsKeyDown(GregsStack.InputSimulatorStandard.Native.VirtualKeyCode.F4) && sw.ElapsedMilliseconds > 1000)
                {
                    Console.WriteLine("F4 pressed. paused=" + Paused);
                    Paused = !Paused;
                    sw.Restart();
                }
                if (!Paused) yielder.ProcessCoroutines();
            };
            looper.Start();
        }


    }
}