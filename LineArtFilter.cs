namespace TXT2IMG;

/// <summary>
/// Line Art must be outlines only. Plain grayscale kept the objects filled in with gray, so this keeps only pixels that are
/// darker than their surroundings (the drawn lines) and turns every flat fill, whatever its tone, white. Tiny specks go too.
/// </summary>
public static class LineArtFilter
{
    private const int Block = 17;       // neighbourhood size (pixels)
    private const float Offset = 8f;    // how much darker than the neighbourhood a pixel must be to count as a line
    private const int MinArea = 12;     // smaller dark blobs are noise

    /// <summary>In-place on BGRA bytes: black lines on white, alpha untouched.</summary>
    public static void Apply(byte[] bgra, int width, int height)
    {
        var n = width * height;
        var gray = new float[n];
        for (var i = 0; i < n; i++)
        {
            var o = i * 4;
            gray[i] = 0.299f * bgra[o + 2] + 0.587f * bgra[o + 1] + 0.114f * bgra[o];
        }

        var smooth = GaussianBlur(gray, width, height, 1.0f);
        var sigma = 0.3f * ((Block - 1) * 0.5f - 1f) + 0.8f;   // same sigma OpenCV derives for a 17-pixel window
        var local = GaussianBlur(smooth, width, height, sigma);

        var dark = new bool[n];
        for (var i = 0; i < n; i++) dark[i] = smooth[i] <= local[i] - Offset;

        RemoveSpecks(dark, width, height);

        for (var i = 0; i < n; i++)
        {
            var v = (byte)(dark[i] ? 0 : 255);
            var o = i * 4;
            bgra[o] = v;
            bgra[o + 1] = v;
            bgra[o + 2] = v;
        }
    }

    private static float[] GaussianBlur(float[] src, int w, int h, float sigma)
    {
        var radius = Math.Max(1, (int)MathF.Ceiling(sigma * 3));
        var kernel = new float[radius * 2 + 1];
        float sum = 0;
        for (var i = -radius; i <= radius; i++)
        {
            var v = MathF.Exp(-(i * i) / (2 * sigma * sigma));
            kernel[i + radius] = v;
            sum += v;
        }
        for (var i = 0; i < kernel.Length; i++) kernel[i] /= sum;

        var tmp = new float[src.Length];
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            float acc = 0;
            for (var k = -radius; k <= radius; k++)
                acc += src[y * w + Math.Clamp(x + k, 0, w - 1)] * kernel[k + radius];
            tmp[y * w + x] = acc;
        }

        var dst = new float[src.Length];
        for (var y = 0; y < h; y++)
        for (var x = 0; x < w; x++)
        {
            float acc = 0;
            for (var k = -radius; k <= radius; k++)
                acc += tmp[Math.Clamp(y + k, 0, h - 1) * w + x] * kernel[k + radius];
            dst[y * w + x] = acc;
        }
        return dst;
    }

    /// <summary>8-connected components of dark pixels; components smaller than <see cref="MinArea"/> are cleared.</summary>
    private static void RemoveSpecks(bool[] dark, int w, int h)
    {
        var seen = new bool[dark.Length];
        var stack = new Stack<int>();
        var members = new List<int>();
        for (var start = 0; start < dark.Length; start++)
        {
            if (!dark[start] || seen[start]) continue;
            members.Clear();
            stack.Push(start);
            seen[start] = true;
            while (stack.Count > 0)
            {
                var p = stack.Pop();
                members.Add(p);
                var px = p % w;
                var py = p / w;
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var nx = px + dx;
                    var ny = py + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    var q = ny * w + nx;
                    if (!dark[q] || seen[q]) continue;
                    seen[q] = true;
                    stack.Push(q);
                }
            }
            if (members.Count < MinArea)
                foreach (var m in members) dark[m] = false;
        }
    }
}
