using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Framework.Maths;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 5: from 3D model to screen. Draws a view frustum and the live
/// projection matrix (perspective vs orthogonal), plus NDC visualization.
/// </summary>
public class ProjectionScreen : Screen
{
    private float _distance = 8f;
    private float _camYaw = MathHelper.ToRad(45f);
    private float _camPitch = MathHelper.ToRad(20f);
    private float _fov = MathHelper.ToRad(60f);
    private float _near = 0.5f;
    private float _far = 30f;
    private int _mode; // 0 = perspective, 1 = orthogonal
    private bool _showNdc = true;

    private static readonly Vector3[] CubeVerts =
    {
        new(-0.75f, -0.75f, -0.75f), new(0.75f, -0.75f, -0.75f), new(0.75f, 0.75f, -0.75f), new(-0.75f, 0.75f, -0.75f),
        new(-0.75f, -0.75f, 0.75f), new(0.75f, -0.75f, 0.75f), new(0.75f, 0.75f, 0.75f), new(-0.75f, 0.75f, 0.75f),
    };

    private static readonly (int, int)[] CubeEdges =
    {
        (0, 1), (1, 2), (2, 3), (3, 0), (4, 5), (5, 6), (6, 7), (7, 4), (0, 4), (1, 5), (2, 6), (3, 7),
    };

    public override string Title => "Proyección: del 3D a la pantalla";

    public override string HelpText =>
        "Todo modelo lógico (R³) debe llegar a la pantalla (R²): F: R³ -> R². Lo más simple es la " +
        "proyección ORTOGONAL: eliminar la coordenada z (las paralelas siguen paralelas, pero se pierde " +
        "la profundidad - sirve para planos técnicos). La PERSPECTIVA es más realista: lo lejano se ve " +
        "más chico y las paralelas convergen en el punto de fuga. Su forma simple P' = (x/z, y/z) usa la " +
        "distancia z al ojo: ?qué problemas tiene? !DIVISIÓN POR CERO si z = 0! La solución es definir " +
        "un FRUSTUM (pirámide truncada) con 6 parámetros: posición, lookAt, FOV, aspect ratio, near y " +
        "far. El near plane evita la división por cero. Después se NORMALIZA al cubo unitario " +
        "(xs, ys en [-1, 1], zs en [0, 1]) usando coordenadas homogéneas con w = z, y todo eso queda " +
        "escrito en una sola MATRIZ DE PROYECCIÓN M_proj. Al final, la cámara son dos matrices: " +
        "Vista x Proyección.";

    public ProjectionScreen(Game game) : base(game) { }

    private Vector3 CamPos
        => _distance * new Vector3(
            MathF.Cos(_camPitch) * MathF.Cos(_camYaw),
            MathF.Sin(_camPitch),
            MathF.Cos(_camPitch) * MathF.Sin(_camYaw));

    private float Aspect => Game.WindowAspect;

    private float HalfHNear => MathF.Tan(_fov * 0.5f) * _near;
    private float HalfWNear => HalfHNear * Aspect;
    private float HalfHFar => MathF.Tan(_fov * 0.5f) * _far;
    private float HalfWFar => HalfHFar * Aspect;

    private Matrix4x4 View => Matrix4x4.CreateLookAt(CamPos, Vector3.Zero, Vector3.UnitY);

    private Matrix4x4 Projection => _mode == 0
        ? Matrix4x4.CreatePerspectiveFieldOfView(_fov, Aspect, _near, _far)
        : Matrix4x4.CreateOrthographic(HalfWNear * 2f, HalfHNear * 2f, _near, _far);

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        Game.DrawGridXZ(10);
        Game.Gizmos.AddAxisLines(5);

        Game.Gizmos.AddCube(Matrix4x4.CreateScale(1.5f), new Vector3(0f, 1f, 0.5f));

        DrawFrustum();
        if (_showNdc) DrawNdc();
    }

    private void DrawFrustum()
    {
        Vector3 pos = CamPos;
        Vector3 forward = Vector3.Normalize(-pos);
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        Vector3 up = Vector3.Cross(right, forward);

        var nearCenter = pos + forward * _near;
        var farCenter = pos + forward * _far;

        float hn = HalfHNear, wn = HalfWNear;
        float hf = _mode == 0 ? HalfHFar : HalfHNear;
        float wf = _mode == 0 ? HalfWFar : HalfWNear;

        Vector3[] near = Corners(nearCenter, right, up, wn, hn);
        Vector3[] far = Corners(farCenter, right, up, wf, hf);

        var c = new Vector3(0.3f, 0.8f, 1f);
        for (int i = 0; i < 4; i++)
        {
            Game.Gizmos.AddLine(near[i], near[(i + 1) % 4], c);
            Game.Gizmos.AddLine(far[i], far[(i + 1) % 4], c);
            Game.Gizmos.AddLine(near[i], far[i], c);
        }

        // Eye point.
        Game.Gizmos.AddSphere(pos, 0.12f, new Vector3(1f, 1f, 1f));
    }

    private static Vector3[] Corners(Vector3 center, Vector3 right, Vector3 up, float halfW, float halfH)
    {
        var rw = right * halfW;
        var uh = up * halfH;
        return new[]
        {
            center - rw - uh,
            center + rw - uh,
            center + rw + uh,
            center - rw + uh,
        };
    }

    private void DrawNdc()
    {
        var c = new Vector3(0.9f, 0.9f, 0.9f);
        var corners = Corners(Vector3.Zero, Vector3.UnitX, Vector3.UnitY, 1f, 1f);
        for (int i = 0; i < 4; i++)
        {
            Game.Gizmos.AddLine(corners[i], corners[(i + 1) % 4], c);
            Game.Gizmos.AddLine(corners[i] - Vector3.UnitZ * 2f, corners[(i + 1) % 4] - Vector3.UnitZ * 2f, c);
            Game.Gizmos.AddLine(corners[i], corners[i] - Vector3.UnitZ * 2f, c);
        }

        // Row-vector convention: apply View first, then Projection.
        var view = View;
        foreach (var v in CubeVerts)
        {
            var vView = Vector4.Transform(new Vector4(v, 1f), view);
            var clip = Vector4.Transform(vView, Projection);
            if (MathF.Abs(clip.W) < 1e-5f) continue;
            var ndc = new Vector3(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W);
            if (ndc.X is < -1.5f or > 1.5f || ndc.Y is < -1.5f or > 1.5f || ndc.Z is < -0.5f or > 1.5f) continue;
            Game.Gizmos.AddSphere(ndc, 0.06f, new Vector3(1f, 0.4f, 0.3f));
        }
    }

    // --- UI ---------------------------------------------------------------

    public override void RenderUI()
    {
        DrawControls();
        DrawMatrices();
        DrawHelpPanel();
    }

    private void DrawControls()
    {
        if (Ui.BeginPanelBody("Parámetros del frustum", 0.01f, 0.06f, 0.27f, 0.55f))
{
        ImGui.RadioButton("Perspectiva", ref _mode, 0);
        ImGui.SameLine();
        ImGui.RadioButton("Ortogonal", ref _mode, 1);
        ImGui.Checkbox("Ver cubo NDC (rojo) y cajita unitaria", ref _showNdc);
        ImGui.Separator();

        ImGui.Text("Posición de la cámara (eye)");
        Ui.DragFloat("Distancia", ref _distance, 3f, 20f, 0.1f);
        Ui.AngleSlider("Yaw (órbita)", ref _camYaw, 0f, 360f);
        Ui.AngleSlider("Pitch (altura)", ref _camPitch, -10f, 80f);

        ImGui.Text("Parámetros de proyección");
        Ui.AngleSlider("FOV", ref _fov, 20f, 120f);
        Ui.DragFloat("Near plane (Zn)", ref _near, 0.05f, 5f, 0.01f, "%.2f");
        Ui.DragFloat("Far plane (Zf)", ref _far, 5f, 80f, 0.1f, "%.1f");
        if (_far <= _near + 0.5f) _far = _near + 0.5f;

        ImGui.End();
    }
    }

    private void DrawMatrices()
    {
        if (Ui.BeginPanelBody("Matriz de proyección", 0.72f, 0.06f, 0.27f, 0.92f))
{
        if (_mode == 0)
        {
            float zn = _near, zf = _far;
            float dx = HalfWNear * 2f, dy = HalfHNear * 2f;
            // Visual layout of the class slide (row-major as presented):
            float[] m =
            {
                2f * zn / dx, 0f, 0f, 0f,
                0f, 2f * zn / dy, 0f, 0f,
                0f, 0f, zf / (zf - zn), 1f,
                0f, 0f, -zf * zn / (zf - zn), 0f,
            };
            Ui.DrawMatrix4x4RowMajor(m, "M_proj (perspectiva)", Highlight(0, 5, 10, 11, 14));
            ImGui.TextWrapped("DX y DY son el ancho y alto del near plane: " +
                              $"DX = {Ui.Fmt(HalfWNear * 2f)}, DY = {Ui.Fmt(HalfHNear * 2f)}");
        }
        else
        {
            var m = Projection;
            float[] v =
            {
                m.M11, 0f, 0f, 0f,
                0f, m.M22, 0f, 0f,
                0f, 0f, m.M33, 0f,
                0f, 0f, m.M43, 1f,
            };
            Ui.DrawMatrix4x4RowMajor(v, "M_proj (ortogonal)", Highlight(0, 5, 10, 14));
            ImGui.TextWrapped("Ortogonal: se descarta la profundidad (las paralelas siguen paralelas).");
        }

        ImGui.Separator();
        DrawProjectedPoint();

        ImGui.End();
    }
    }

    private void DrawProjectedPoint()
    {
        ImGui.TextWrapped("Punto del cubo transformado por Proj·View·World (división de perspectiva):");

        // Pick the cube vertex nearest to the camera.
        var view = View;
        Vector3 chosen = CubeVerts[0];
        float best = float.NegativeInfinity;
        foreach (var v in CubeVerts)
        {
            var w = Vector4.Transform(new Vector4(v, 1f), view);
            if (w.Z > best) { best = w.Z; chosen = v; }
        }

        var vw = Vector4.Transform(new Vector4(chosen, 1f), view);
        var clip = Vector4.Transform(vw, Projection);
        ImGui.Text($"P world  = ({Ui.Fmt(chosen.X)}, {Ui.Fmt(chosen.Y)}, {Ui.Fmt(chosen.Z)})");
        ImGui.Text($"P view   = ({Ui.Fmt(vw.X)}, {Ui.Fmt(vw.Y)}, {Ui.Fmt(vw.Z)})   <- z = distancia al ojo");

        if (MathF.Abs(clip.W) < 1e-4f)
        {
            ImGui.TextColored(Ui.Warn, "! !División por cero! (z = 0). Por eso existe el near plane.");
            return;
        }

        float invW = 1f / clip.W;
        var ndc = new Vector3(clip.X * invW, clip.Y * invW, clip.Z * invW);
        ImGui.Text($"clip     = ({Ui.Fmt(clip.X)}, {Ui.Fmt(clip.Y)}, {Ui.Fmt(clip.Z)}, {Ui.Fmt(clip.W)})");
        ImGui.Text($"NDC      = ({Ui.Fmt(ndc.X)}, {Ui.Fmt(ndc.Y)}, {Ui.Fmt(ndc.Z)})  <- cubo unitario");
        float sx = (ndc.X + 1f) * 0.5f * Game.WindowWidthPx;
        float sy = (1f - ndc.Y) * 0.5f * Game.WindowHeightPx;
        ImGui.Text($"Pantalla = ({Ui.Fmt(sx)}, {Ui.Fmt(sy)}) px   ({Game.WindowWidthPx}x{Game.WindowHeightPx})");
    }

    private static bool[] Highlight(params int[] cells)
    {
        var h = new bool[16];
        foreach (var c in cells) h[c] = true;
        return h;
    }
}
