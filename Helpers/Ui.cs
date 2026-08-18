using System.Globalization;
using System.Numerics;
using ImGuiNET;
using Phoenix.Framework.Maths;
using Phoenix.Framework.Rendering.GUI;

namespace Phoenix.Template.Helpers;

/// <summary>
/// Small helpers for ImGui panels, matrix rendering and sliders.
/// All visible strings are in Spanish (educational app), code identifiers in English.
/// </summary>
public static class Ui
{
    public static readonly Vector4 Highlight = new(0.35f, 0.85f, 0.95f, 1f);
    public static readonly Vector4 Warn = new(1f, 0.5f, 0.3f, 1f);

    // --- Fonts ------------------------------------------------------------

    /// <summary>
    /// Pushes the Cascadia Mono font that Phoenix already loaded by default
    /// (sizes 10-100). Calling UI.LoadDefaultFont() again would rebuild the
    /// font atlas and crash ImGui's font stack, so we reach into the loaded
    /// font table instead. Returns false if the font could not be resolved.
    /// </summary>
    public static bool PushDefaultFont(UI ui, int size = 15)
    {
        try
        {
            var field = typeof(UI).GetField("_fonts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var dict = field?.GetValue(ui) as Dictionary<int, ImFontPtr>;
            if (dict is not null && dict.TryGetValue(size, out var ptr))
            {
                ImGui.PushFont(ptr);
                return true;
            }
        }
        catch
        {
            // Fall back to ImGui's built-in font.
        }
        return false;
    }

    public static void PopDefaultFont() => ImGui.PopFont();

    // --- Panel management -------------------------------------------------

    public static void BeginPanel(string title, float relX, float relY, float relW, float relH)
    {
        var vp = ImGui.GetMainViewport().Size;
        ImGui.SetNextWindowPos(new Vector2(vp.X * relX, vp.Y * relY), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(vp.X * relW, vp.Y * relH), ImGuiCond.Always);
    }

    public static bool BeginPanelBody(string title, float relX, float relY, float relW, float relH)
    {
        BeginPanel(title, relX, relY, relW, relH);
        return ImGui.Begin(title,
            ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoCollapse);
    }

    /// <summary>Must be called after a BeginPanelBody that returned true.</summary>
    public static void EndPanel() => ImGui.End();

    // --- Matrix rendering -------------------------------------------------

    /// <summary>Draws a rows x cols matrix as aligned monospace text. highlight[i] colors cell i.</summary>
    public static void DrawMatrix(float[] m, int rows, int cols, string title, bool[]? highlight = null)
    {
        ImGui.TextDisabled(title);
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int i = r * cols + c;
                if (i >= m.Length) break;
                string s = Fmt(m[i]).PadLeft(9);
                bool hl = highlight is not null && i < highlight.Length && highlight[i];
                if (hl) ImGui.TextColored(Highlight, s);
                else ImGui.Text(s);
                if (c < cols - 1) ImGui.SameLine();
            }
        }
        ImGui.Spacing();
    }

    public static void DrawMatrix3x3(Matrix4x4 m, string title, bool[]? highlight = null)
    {
        float[] v =
        {
            m.M11, m.M12, m.M13,
            m.M21, m.M22, m.M23,
            m.M31, m.M32, m.M33,
        };
        DrawMatrix(v, 3, 3, title, highlight);
    }

    public static void DrawMatrix4x4(Matrix4x4 m, string title, bool[]? highlight = null)
    {
        float[] v =
        {
            m.M11, m.M12, m.M13, m.M14,
            m.M21, m.M22, m.M23, m.M24,
            m.M31, m.M32, m.M33, m.M34,
            m.M41, m.M42, m.M43, m.M44,
        };
        DrawMatrix(v, 4, 4, title, highlight);
    }

    /// <summary>Draws a 4x4 matrix given in the visual (row-major) layout of the class slides.</summary>
    public static void DrawMatrix4x4RowMajor(float[] rowMajor, string title, bool[]? highlight = null)
        => DrawMatrix(rowMajor, 4, 4, title, highlight);

    public static void DrawVector2(Vector2 v, string title, bool highlight = false)
    {
        ImGui.TextDisabled(title);
        string s = $"[{Fmt(v.X).PadLeft(6)}, {Fmt(v.Y).PadLeft(6)}]";
        if (highlight) ImGui.TextColored(Highlight, s);
        else ImGui.Text(s);
        ImGui.Spacing();
    }

    public static void DrawQuaternion(Quaternion q, string title)
    {
        ImGui.TextDisabled(title);
        ImGui.Text($"w: {Fmt(q.W)}   x: {Fmt(q.X)}   y: {Fmt(q.Y)}   z: {Fmt(q.Z)}");
        ImGui.Spacing();
    }

    // --- Widgets ----------------------------------------------------------

    /// <summary>Angle slider working in degrees but storing radians.</summary>
    public static void AngleSlider(string label, ref float radians, float minDeg = -180f, float maxDeg = 180f)
    {
        float deg = MathHelper.ToDeg(radians);
        if (ImGui.SliderFloat(label, ref deg, minDeg, maxDeg, "%.1f°"))
            radians = MathHelper.ToRad(deg);
    }

    public static void DragFloat(string label, ref float value, float min, float max, float speed = 0.05f, string format = "%.2f")
        => ImGui.DragFloat(label, ref value, speed, min, max, format);

    public static string Fmt(float f) => f == 0f ? "0" : f.ToString("0.###", CultureInfo.InvariantCulture);
}
