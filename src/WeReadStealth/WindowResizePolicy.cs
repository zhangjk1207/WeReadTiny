using System.Drawing;

namespace WeReadStealth
{
    internal static class WindowResizePolicy
    {
        internal static int GetHit(Point clientPoint, Size clientSize, int borderWidth)
        {
            bool left = clientPoint.X <= borderWidth;
            bool right = clientPoint.X >= clientSize.Width - borderWidth;
            bool top = clientPoint.Y <= borderWidth;
            bool bottom = clientPoint.Y >= clientSize.Height - borderWidth;

            if (left && top) return NativeMethods.HtTopLeft;
            if (right && top) return NativeMethods.HtTopRight;
            if (left && bottom) return NativeMethods.HtBottomLeft;
            if (right && bottom) return NativeMethods.HtBottomRight;
            if (left) return NativeMethods.HtLeft;
            if (right) return NativeMethods.HtRight;
            if (top) return NativeMethods.HtTop;
            if (bottom) return NativeMethods.HtBottom;
            return NativeMethods.HtClient;
        }
    }
}
