
using flash.Core;
using OpenCvSharp;
using System.Collections;
using System.Diagnostics;

namespace YuumiBot.Examples
{
    public static partial class League
    {
        private const string imagesPath = "../../../images/";
        private static Mat IMG_EnemyCharHP = LoadImage(imagesPath + "/league_hp_enemy_big.png");
        public static IEnumerator OrbWalk(float atqspeed = 3.3f)
        {
            atqspeed = 1 / atqspeed;
            Initialize();

            Stopwatch stopwatch = new();
            while (true)
            {
                stopwatch.Restart();

                var capture = CaptureGame();

                var enemy = ImageUtils.ImageSearch2(IMG_EnemyCharHP, capture);
                //capture.DrawRect(rect, new(0,0,255)).Show();
                if (enemy == OpenCvSharp.Rect.Empty) continue;

                capture.Dispose();

                var enemy_real = ToRealRect(enemy);
                var enemy_model = enemy_real.Add(new OpenCvSharp.Point(40, 100));

                stopwatch.Stop();

                float wastedTime = (float)stopwatch.ElapsedMilliseconds / 1000;
                float halfAnimation = atqspeed / 2 - wastedTime;

                wastedTime.Log();

                var mousePos = Mouse.Position;
                Mouse.MoveMouseToRect(enemy_model);
                Keyboard.KeyPress(GregsStack.InputSimulatorStandard.Native.VirtualKeyCode.VK_A);
                Mouse.LeftButtonClick();
                yield return new flash.Core.WaitForSeconds(0.01f);
                Mouse.MoveMouseTo(mousePos.X, mousePos.Y);
                yield return new flash.Core.WaitForSeconds(atqspeed / 2);
                Mouse.RightButtonClick();

                if (halfAnimation > 0)
                    yield return new flash.Core.WaitForSeconds(halfAnimation);

                // in lol : an AA = animation (which takes 1/AA time) = at 0.5 of it, the "Hit" damage is dealt
                // if u move before the 0.5, the auto is cancelled.
                // PS: attacks can appear slow, not bc of bug but bc of opencv perf + threshold(found it or not) + urPcPerf +..
            }
        }

        private static Mat IMG_playBTN = LoadImage(imagesPath + "/client_play_button.png");
        private static Mat IMG_trainBTN = LoadImage(imagesPath + "/client_training_button.png");
        private static Mat IMG_practiseBTN = LoadImage(imagesPath + "/client_practiseTool_button.png");
        private static Mat IMG_confirmBTN = LoadImage(imagesPath + "/client_confirm_button.png");
        private static Mat IMG_startGameBTN = LoadImage(imagesPath + "/client_startGame_button.png");
        public static IEnumerator StartGameFromClient()
        {
            Initialize();
            var capture = CaptureClient();
            var btn = ImageUtils.ImageSearch2(IMG_playBTN, capture);
            if (btn == OpenCvSharp.Rect.Empty) yield return null;
            capture.Dispose();
            var btn_real = ToRealRect(btn, false);
            Mouse.MoveMouseToRect(btn_real).LeftButtonClick();

            yield return new WaitForSeconds(1f);

            capture = CaptureClient();
            btn = ImageUtils.ImageSearch2(IMG_trainBTN, capture);
            if (btn == OpenCvSharp.Rect.Empty) yield return null;
            capture.Dispose();
            btn_real = ToRealRect(btn, false);
            Mouse.MoveMouseToRect(btn_real).LeftButtonClick();

            yield return new WaitForSeconds(1f);

            capture = CaptureClient();
            btn = ImageUtils.ImageSearch2(IMG_practiseBTN, capture);
            if (btn == OpenCvSharp.Rect.Empty) yield return null;
            capture.Dispose();
            btn_real = ToRealRect(btn, false);
            Mouse.MoveMouseToRect(btn_real).LeftButtonClick();

            yield return new WaitForSeconds(1f);

            capture = CaptureClient();
            btn = ImageUtils.ImageSearch2(IMG_confirmBTN, capture);
            if (btn == OpenCvSharp.Rect.Empty) yield return null;
            capture.Dispose();
            btn_real = ToRealRect(btn, false);
            Mouse.MoveMouseToRect(btn_real).LeftButtonClick();

            yield return new WaitForSeconds(1f);

            capture = CaptureClient();
            btn = ImageUtils.ImageSearch2(IMG_startGameBTN, capture);
            if (btn == OpenCvSharp.Rect.Empty) yield return null;
            capture.Dispose();
            btn_real = ToRealRect(btn, false);
            Mouse.MoveMouseToRect(btn_real).LeftButtonClick();

        }

        private static Mat Show(this Mat img)
        {
            Cv2.ImShow("werewr", img); Cv2.WaitKey(0);
            return img;
        }
    }
}
