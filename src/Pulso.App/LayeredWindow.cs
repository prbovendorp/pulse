using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Pulso.App;

internal static class LayeredWindow
{
    public static void Update(IntPtr window, Bitmap bitmap, Point location, byte opacity = 255)
    {
        IntPtr screenContext = GetDC(IntPtr.Zero);
        IntPtr memoryContext = CreateCompatibleDC(screenContext);
        IntPtr nativeBitmap = IntPtr.Zero;
        IntPtr previousBitmap = IntPtr.Zero;

        try
        {
            if (screenContext == IntPtr.Zero || memoryContext == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            nativeBitmap = bitmap.GetHbitmap(Color.FromArgb(0));
            previousBitmap = SelectObject(memoryContext, nativeBitmap);
            NativePoint destination = new() { X = location.X, Y = location.Y };
            NativePoint source = new();
            NativeSize size = new() { Width = bitmap.Width, Height = bitmap.Height };
            BlendFunction blend = new()
            {
                BlendOperation = 0,
                SourceConstantAlpha = opacity,
                AlphaFormat = 1
            };

            // Alpha belongs to each pixel: the background is translucent, the text stays opaque.
            if (!UpdateLayeredWindow(window, screenContext, ref destination, ref size,
                    memoryContext, ref source, 0, ref blend, 2))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            if (previousBitmap != IntPtr.Zero)
            {
                SelectObject(memoryContext, previousBitmap);
            }

            if (nativeBitmap != IntPtr.Zero)
            {
                DeleteObject(nativeBitmap);
            }

            if (memoryContext != IntPtr.Zero)
            {
                DeleteDC(memoryContext);
            }

            if (screenContext != IntPtr.Zero)
            {
                ReleaseDC(IntPtr.Zero, screenContext);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    // Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct BlendFunction
    {
        public byte BlendOperation;
        public byte BlendFlags;
        public byte SourceConstantAlpha;
        public byte AlphaFormat;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateLayeredWindow(IntPtr window, IntPtr destinationContext,
        ref NativePoint destination, ref NativeSize size, IntPtr sourceContext,
        ref NativePoint source, uint colorKey, ref BlendFunction blend, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr window, IntPtr context);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr context);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr context, IntPtr item);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr item);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr context);
}
