namespace Pulso.App;

internal static class OverlayHover
{
    public static bool Near(Rectangle bounds, float cornerRadius, Point cursor)
    {
        int horizontal = (int)Math.Ceiling(bounds.Width * 0.05);
        int vertical = (int)Math.Ceiling(bounds.Height * 0.05);
        bounds.Inflate(horizontal, vertical);
        return Contains(bounds, cornerRadius + Math.Min(horizontal, vertical), cursor);
    }

    public static bool Contains(Rectangle bounds, float cornerRadius, Point cursor)
    {
        if (!bounds.Contains(cursor))
        {
            return false;
        }

        float radius = Math.Clamp(cornerRadius, 0, Math.Min(bounds.Width, bounds.Height) / 2f);
        float x = cursor.X + 0.5f;
        float y = cursor.Y + 0.5f;
        float nearestX = Math.Clamp(x, bounds.Left + radius, bounds.Right - radius);
        float nearestY = Math.Clamp(y, bounds.Top + radius, bounds.Bottom - radius);
        float differenceX = x - nearestX;
        float differenceY = y - nearestY;
        return differenceX * differenceX + differenceY * differenceY <= radius * radius;
    }
}
