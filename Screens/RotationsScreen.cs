using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Framework.Maths;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 4: Euler angles vs quaternions. Two cubes show the same rotation; the
/// Euler matrices expose the gimbal lock when two local axes align.
/// </summary>
public class RotationsScreen : Screen
{
    private float _pitch;
    private float _yaw;
    private float _roll;
    private bool _autoRotate;
    private bool _eulerEnabled = true;
    private bool _quatEnabled = true;

    public override string Title => "Rotaciones: Euler vs Quaternions";

    public override string HelpText =>
        "Con ángulos de EULER (pitch, yaw, roll) puede aparecer el GIMBAL LOCK: cuando dos ejes de " +
        "rotación quedan alineados se pierde un grado de libertad y hay rotaciones muy difíciles de " +
        "expresar, o que se pueden lograr por más de un camino (la representación deja de ser unívoca). " +
        "Probá el preset: con yaw = 90°, el eje local X del cubo queda alineado con el eje Z del mundo " +
        "- el 'roll' ya no gira alrededor de su propio eje. Los QUATERNIONS resuelven esto: una rotación " +
        "es un punto sobre la esfera de radio 1 en 4D: Q = (cos theta, sen theta·V); se concatenan multiplicando " +
        "(no conmutativo), son 4 floats contra los 16 de la matriz y se convierten a matriz cuando hace " +
        "falta. Historia: Hamilton, cruzando el puente de Brougham en Dublín (1843), descubrió que con " +
        "cuaternas (un real + tres imaginarios i, j, k) se podía multiplicar. Los dos cubos muestran la " +
        "MISMA rotación; la diferencia es la representación.";

    public RotationsScreen(Game game) : base(game) { }

    private Quaternion QuatRotation => Quaternion.CreateFromYawPitchRoll(_yaw, _pitch, _roll);

    // Euler uses the same order as Quaternion.CreateFromYawPitchRoll: Ry(yaw)·Rx(pitch)·Rz(roll).
    private Matrix4x4 EulerMatrix =>
        Matrix4x4.CreateRotationY(_yaw) * Matrix4x4.CreateRotationX(_pitch) * Matrix4x4.CreateRotationZ(_roll);

    private static Matrix4x4 CubeWorld(float x, Matrix4x4 rot)
        => Matrix4x4.CreateTranslation(x, 0f, 0f) * rot * Matrix4x4.CreateScale(1.4f);

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        Game.DrawGridXZ(10);
        Game.Gizmos.AddAxisLines(5);
        
        var rotE = EulerMatrix;
        var rotQ = Matrix4x4.CreateFromQuaternion(QuatRotation);

        DrawCubeWithAxes(-4f, rotE, new Vector3(1f, 0.3f, 0.3f), _eulerEnabled);
        DrawCubeWithAxes(4f, rotQ, new Vector3(0.3f, 1f, 0.5f), _quatEnabled);
    }

    private void DrawCubeWithAxes(float x, Matrix4x4 rot, Vector3 color, bool visible)
    {
        if (!visible) return;
        var world = CubeWorld(x, rot);
        Game.Gizmos.AddCube(world, color);

        // Local axes anchored at the rendered cube center; rotate only the offset.
        var o = Vector3.Transform(Vector3.Zero, world);
        var ex = o + Vector3.Transform(new Vector3(1.6f, 0f, 0f), rot);
        var ey = o + Vector3.Transform(new Vector3(0f, 1.6f, 0f), rot);
        var ez = o + Vector3.Transform(new Vector3(0f, 0f, 1.6f), rot);
        Game.Gizmos.AddLine(o, ex, new Vector3(1f, 0.2f, 0.2f));
        Game.Gizmos.AddLine(o, ey, new Vector3(0.2f, 1f, 0.2f));
        Game.Gizmos.AddLine(o, ez, new Vector3(0.2f, 0.4f, 1f));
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
        ImGui.Text("Ángulos de Euler (pitch, yaw, roll)");
        Ui.AngleSlider("Pitch (eje X)", ref _pitch, -180f, 180f);
        Ui.AngleSlider("Yaw   (eje Y)", ref _yaw, -180f, 180f);
        Ui.AngleSlider("Roll  (eje Z)", ref _roll, -180f, 180f);

        if (ImGui.Button("Preset Gimbal Lock: yaw = 90°"))
        {
            _yaw = MathHelper.ToRad(90f);
            _pitch = 0f;
            _roll = 0f;
        }
        ImGui.SameLine();
        if (ImGui.Button("Resetear")) { _yaw = 0f; _pitch = 0f; _roll = 0f; }

        ImGui.Checkbox("Auto rotar (yaw)", ref _autoRotate);
        ImGui.Checkbox("Mostrar cubo Euler (izquierda)", ref _eulerEnabled);
        ImGui.Checkbox("Mostrar cubo Quaternion (derecha)", ref _quatEnabled);

        ImGui.End();
    }
    }

    public override void Update(double deltaTime)
    {
        if (_autoRotate) _yaw += (float)deltaTime * 0.5f;
    }

    private void DrawMatrices()
    {
        if (Ui.BeginPanelBody("Matrices de rotación 4x4", 0.72f, 0.06f, 0.27f, 0.92f))
{
        bool aligned = GimbalAligned();
        if (aligned)
            ImGui.TextColored(Ui.Warn, "! Ejes alineados: se perdió un grado de libertad (Gimbal Lock).");
        else
            ImGui.TextWrapped("Los ejes locales X y Z del cubo están desacoplados.");

        var px = Matrix4x4.CreateRotationX(_pitch);
        var py = Matrix4x4.CreateRotationY(_yaw);
        var pz = Matrix4x4.CreateRotationZ(_roll);

        Ui.DrawMatrix4x4(px, "Pitch - eje X", Highlight(5, 6, 9, 10));
        Ui.DrawMatrix4x4(py, "Yaw - eje Y", Highlight(0, 2, 8, 10));
        Ui.DrawMatrix4x4(pz, "Roll - eje Z", Highlight(0, 1, 4, 5));
        Ui.DrawMatrix4x4(EulerMatrix, "Composición Euler: Ry·Rx·Rz");
        Ui.DrawMatrix4x4(Matrix4x4.CreateFromQuaternion(QuatRotation), "Matriz del Quaternion");

        ImGui.Separator();
        var q = QuatRotation;
        Ui.DrawQuaternion(q, "Quaternion Q (misma rotación)");
        ImGui.Text($"|Q| = {Ui.Fmt(q.Length())}   (norma 1)");

        ImGui.End();
    }
    }

    /// <summary>True when the cube's local X axis is aligned with the world Z axis (yaw ≈ +-90°).</summary>
    private bool GimbalAligned()
    {
        var ex = Vector3.Transform(Vector3.UnitX, EulerMatrix);
        return MathF.Abs(Vector3.Dot(Vector3.Normalize(ex), Vector3.UnitZ)) > 0.999f;
    }

    private static bool[] Highlight(params int[] cells)
    {
        var h = new bool[16];
        foreach (var c in cells) h[c] = true;
        return h;
    }
}
