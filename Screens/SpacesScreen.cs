using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Framework.Maths;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 6: the local -> world -> view -> projection pipeline. Shows the four
/// matrices and visualizes the model in each space.
/// </summary>
public class SpacesScreen : Screen
{
    private static readonly string[] Spaces = { "Local", "World", "View", "Projection" };

    private int _space = 1;
    private Vector3 _pos = new(2f, 0.5f, 0f);
    private float _yaw = MathHelper.ToRad(30f);
    private float _pitch;
    private float _roll;
    private Vector3 _scale = Vector3.One;

    private float _distance = 9f;
    private float _camYaw = MathHelper.ToRad(40f);
    private float _camPitch = MathHelper.ToRad(25f);
    private float _fov = MathHelper.ToRad(60f);
    private float _near = 0.3f;
    private float _far = 25f;

    private static readonly Vector3[] CubeVerts =
    {
        new(-0.75f, -0.75f, -0.75f), new(0.75f, -0.75f, -0.75f), new(0.75f, 0.75f, -0.75f), new(-0.75f, 0.75f, -0.75f),
        new(-0.75f, -0.75f, 0.75f), new(0.75f, -0.75f, 0.75f), new(0.75f, 0.75f, 0.75f), new(-0.75f, 0.75f, 0.75f),
    };

    public override string Title => "Espacios: Local -> World -> View -> Proyección";

    public override string HelpText =>
        "El pipeline completo de un modelo: LOCAL - el modelo vive centrado en el origen, sin ninguna " +
        "matriz (un diseñador modela ahí); WORLD - una matriz por objeto: T·R·S lo ubica en la escena; " +
        "VIEW - una por cámara: redefine todas las coordenadas para que la cámara quede en el origen " +
        "mirando hacia -Z; PROJECTION - depende de la aplicación gráfica (perspectiva u ortográfica) y " +
        "aplasta el frustum al cubo unitario. Cada matriz mueve el modelo de un espacio al siguiente; la " +
        "matriz final es Proj · View · World · Local. Mirá qué pasa con cada espacio: en Local los " +
        "sliders no cambian nada (no se aplican matrices); en World el cubo se ubica en la escena; en " +
        "View el cubo y los ejes quedan relativos a la cámara; en Projection solo queda la cajita " +
        "unitaria con los puntos ya proyectados.";

    public SpacesScreen(Game game) : base(game) { }

    private float Aspect => Game.WindowAspect;

    private Matrix4x4 World
        => Matrix4x4.CreateTranslation(_pos)
           * Matrix4x4.CreateFromYawPitchRoll(_yaw, _pitch, _roll)
           * Matrix4x4.CreateScale(_scale);

    private Vector3 CamPos
        => _distance * new Vector3(
            MathF.Cos(_camPitch) * MathF.Cos(_camYaw),
            MathF.Sin(_camPitch),
            MathF.Cos(_camPitch) * MathF.Sin(_camYaw));

    private Matrix4x4 View => Matrix4x4.CreateLookAt(CamPos, Vector3.Zero, Vector3.UnitY);

    private Matrix4x4 Projection
        => Matrix4x4.CreatePerspectiveFieldOfView(_fov, Aspect, _near, _far);

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        Game.DrawGridXZ(10);
        Game.Gizmos.AddAxisLines(5);

        switch (_space)
        {
            case 0: DrawLocal(); break;
            case 1: DrawWorld(); break;
            case 2: DrawView(); break;
            default: DrawProjection(); break;
        }
    }

    private void DrawLocal()
    {
        Game.Gizmos.AddCube(Matrix4x4.CreateScale(1.5f), new Vector3(0.6f, 0.6f, 0.6f));
        // No world matrix applied: sliders have no effect here.
    }

    private void DrawWorld()
    {
        Game.Gizmos.AddCube(World, new Vector3(0f, 1f, 0.5f));
        DrawCameraFrustum();
    }

    private void DrawView()
    {
        // Everything redefined relative to the camera: camera at origin looking at -Z.
        var m = View * World;
        Game.Gizmos.AddCube(m, new Vector3(0f, 1f, 0.5f));

        var c = new Vector3(0.3f, 0.8f, 1f);
        Game.Gizmos.AddLine(Vector3.Zero, new Vector3(1.2f, 0f, 0f), new Vector3(1f, 0.2f, 0.2f));
        Game.Gizmos.AddLine(Vector3.Zero, new Vector3(0f, 1.2f, 0f), new Vector3(0.2f, 1f, 0.2f));
        Game.Gizmos.AddLine(Vector3.Zero, new Vector3(0f, 0f, -1.2f), new Vector3(0.2f, 0.4f, 1f));
        Game.Gizmos.AddLine(Vector3.Zero, new Vector3(0f, 0f, 1.2f), c); // hacia atrás de la cámara
    }

    private void DrawProjection()
    {
        var c = new Vector3(0.9f, 0.9f, 0.9f);
        var corners = new[]
        {
            new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
            new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f),
        };
        for (int i = 0; i < 4; i++)
        {
            Game.Gizmos.AddLine(corners[i], corners[(i + 1) % 4], c);
            Game.Gizmos.AddLine(corners[i] - Vector3.UnitZ * 2f, corners[(i + 1) % 4] - Vector3.UnitZ * 2f, c);
            Game.Gizmos.AddLine(corners[i], corners[i] - Vector3.UnitZ * 2f, c);
        }

        // Row-vector convention: apply World, then View, then Projection.
        foreach (var v in CubeVerts)
        {
            var vWorld = Vector4.Transform(new Vector4(v, 1f), World);
            var vView = Vector4.Transform(vWorld, View);
            var clip = Vector4.Transform(vView, Projection);
            if (MathF.Abs(clip.W) < 1e-5f) continue;
            var ndc = new Vector3(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W);
            if (ndc.X is < -1.5f or > 1.5f || ndc.Y is < -1.5f or > 1.5f || ndc.Z is < -0.5f or > 1.5f) continue;
            Game.Gizmos.AddSphere(ndc, 0.06f, new Vector3(1f, 0.4f, 0.3f));
        }
    }

    private void DrawCameraFrustum()
    {
        Vector3 pos = CamPos;
        Vector3 forward = Vector3.Normalize(-pos);
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
        Vector3 up = Vector3.Cross(right, forward);

        float hn = MathF.Tan(_fov * 0.5f) * _near;
        float wn = hn * Aspect;
        float hf = MathF.Tan(_fov * 0.5f) * _far;
        float wf = hf * Aspect;

        var nearCenter = pos + forward * _near;
        var farCenter = pos + forward * _far;

        var n = Corners(nearCenter, right, up, wn, hn);
        var f = Corners(farCenter, right, up, wf, hf);

        var c = new Vector3(0.3f, 0.8f, 1f);
        for (int i = 0; i < 4; i++)
        {
            Game.Gizmos.AddLine(n[i], n[(i + 1) % 4], c);
            Game.Gizmos.AddLine(f[i], f[(i + 1) % 4], c);
            Game.Gizmos.AddLine(n[i], f[i], c);
        }
        Game.Gizmos.AddSphere(pos, 0.12f, new Vector3(1f, 1f, 1f));
    }

    private static Vector3[] Corners(Vector3 center, Vector3 right, Vector3 up, float halfW, float halfH)
    {
        var rw = right * halfW;
        var uh = up * halfH;
        return new[]
        {
            center - rw - uh, center + rw - uh, center + rw + uh, center - rw + uh,
        };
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
        if (Ui.BeginPanelBody("Controles", 0.01f, 0.06f, 0.27f, 0.55f))
{
        ImGui.Text("Espacio a visualizar");
        ImGui.Combo("##space", ref _space, Spaces, Spaces.Length);
        ImGui.Separator();

        ImGui.Text("Caja: posición (world)");
        Ui.DragFloat("px", ref _pos.X, -5f, 5f);
        Ui.DragFloat("py", ref _pos.Y, -5f, 5f);
        Ui.DragFloat("pz", ref _pos.Z, -5f, 5f);

        ImGui.Text("Caja: rotación y escala");
        Ui.AngleSlider("Yaw", ref _yaw, -180f, 180f);
        Ui.AngleSlider("Pitch", ref _pitch, -180f, 180f);
        Ui.AngleSlider("Roll", ref _roll, -180f, 180f);
        Ui.DragFloat("Escala", ref _scale.X, 0.2f, 4f, 0.02f);
        _scale.Y = _scale.Z = _scale.X;

        ImGui.Separator();
        ImGui.Text("Cámara (virtual)");
        Ui.DragFloat("Distancia", ref _distance, 3f, 20f, 0.1f);
        Ui.AngleSlider("Yaw", ref _camYaw, 0f, 360f);
        Ui.AngleSlider("Pitch", ref _camPitch, -10f, 80f);
        Ui.AngleSlider("FOV", ref _fov, 20f, 120f);
        Ui.DragFloat("Near", ref _near, 0.05f, 5f, 0.01f, "%.2f");
        Ui.DragFloat("Far", ref _far, 5f, 80f, 0.1f, "%.1f");
        if (_far <= _near + 0.5f) _far = _near + 0.5f;

        ImGui.End();
    }
    }

    private void DrawMatrices()
    {
        if (Ui.BeginPanelBody("Matrices del pipeline", 0.72f, 0.06f, 0.27f, 0.92f))
{
        Ui.DrawMatrix4x4(Matrix4x4.Identity, "Local (no es una matriz: identidad)");
        Ui.DrawMatrix4x4(World, "World (T·R·S - una por objeto)", Highlight(12, 13, 14));
        Ui.DrawMatrix4x4(View, "View (una por cámara)");
        Ui.DrawMatrix4x4(Projection, "Projection (según la app gráfica)");
        Ui.DrawMatrix4x4(Projection * View * World, "Final = Proj · View · World");

        ImGui.Separator();
        ImGui.TextWrapped("World: 1 por objeto a dibujar.  View: 1 por cámara.  " +
                          "Projection: depende de la aplicación gráfica.  Local: espacio donde viven " +
                          "los modelos antes de ser transformados.");

        ImGui.End();
    }
    }

    private static bool[] Highlight(params int[] cells)
    {
        var h = new bool[16];
        foreach (var c in cells) h[c] = true;
        return h;
    }
}
