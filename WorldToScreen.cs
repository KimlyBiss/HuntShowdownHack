using System;
using System.Drawing;
using System.Numerics;

namespace HuntEspPrototype;

public static class WorldToScreen
{
    public static bool Project(
        Vector3 world,
        GameCamera camera,
        Size screen,
        out PointF result)
    {
        Vector4 clip =
            Vector4.Transform(
                new Vector4(world, 1),
                camera.ViewProjection);

        if (clip.W <= 0.001f)
        {
            result = default;
            return false;
        }

        float x = clip.X / clip.W;
        float y = clip.Y / clip.W;

        if (x < -1 ||
            x > 1 ||
            y < -1 ||
            y > 1)
        {
            result = default;
            return false;
        }

        result = new PointF(
            (x + 1) * 0.5f * screen.Width,
            (1 - y) * 0.5f * screen.Height);

        return true;
    }
}