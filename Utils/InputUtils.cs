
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
