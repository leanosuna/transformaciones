using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 3: 3D transformations with 4x4 matrices. The cube's rotation is a
/// quaternion (axis + angle), shown live along with its matrix.
/// </summary>
public class Transform3DScreen : Screen
{
    private Vector3 _pos = new(0f, 0f, 0f);
    private Vector3 _scale = Vector3.One;
    private Vector3 _axis = new(0f, 0f, 1f);
    private float _angle;

    public override string Title => "3D: transformaciones 4x4";

    public override string HelpText =>
        "En 3D todo es igual que en 2D pero con una coordenada más: los puntos son (x, y, z, 1) y las " +
        "matrices pasan a ser 4x4. La ESCALA y la TRASLACIÓN son las mismas ideas con un tercer valor " +
        "en la diagonal y en la columna de traslación. La rotación ya no es una sola matriz: hay tres, " +
        "una por eje (Pitch en X, Yaw en Y, Roll en Z). Para animar se usa la representación de " +
        "QUATERNIONS: Q = (w, x, y, z) = (cos(theta/2), sen(theta/2)·V) con V unitario - un ángulo theta alrededor " +
        "de un único eje. Son 4 floats contra los 16 de la matriz, se concatenan con multiplicación " +
        "(no conmutativa) y evitan el gimbal lock. Acá la rotación del cubo se controla directamente " +
        "con un quaternion: elegí el eje y el ángulo.";

    public Transform3DScreen(Game game) : base(game) { }

    private Quaternion Rotation => Quaternion.CreateFromAxisAngle(
        _axis.LengthSquared() < 0.0001f ? Vector3.UnitZ : Vector3.Normalize(_axis), _angle);

    private Matrix4x4 World()
        => Matrix4x4.CreateTranslation(_pos)
           * Matrix4x4.CreateFromQuaternion(Rotation)
           * Matrix4x4.CreateScale(_scale);

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        Game.DrawGridXZ(10);
        Game.Gizmos.AddAxisLines(5);

        var world = World();
        var r = Matrix4x4.CreateFromQuaternion(Rotation);

        // Local axes of the cube, rotated but not scaled (keeps readable size):
        // anchored at the rendered cube center, tips rotate only the local offset.
        var o = Vector3.Transform(Vector3.Zero, world);
        var ex = o + Vector3.Transform(new Vector3(1.6f, 0f, 0f), r);
        var ey = o + Vector3.Transform(new Vector3(0f, 1.6f, 0f), r);
        var ez = o + Vector3.Transform(new Vector3(0f, 0f, 1.6f), r);
        Game.Gizmos.AddLine(o, ex, new Vector3(1f, 0.2f, 0.2f));
        Game.Gizmos.AddLine(o, ey, new Vector3(0.2f, 1f, 0.2f));
        Game.Gizmos.AddLine(o, ez, new Vector3(0.2f, 0.4f, 1f));

        Game.Gizmos.AddCube(world, new Vector3(0f, 1f, 0.5f));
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
        ImGui.Text("Traslación (posición)");
        Ui.DragFloat("x", ref _pos.X, -5f, 5f);
        Ui.DragFloat("y", ref _pos.Y, -5f, 5f);
        Ui.DragFloat("z", ref _pos.Z, -5f, 5f);

        ImGui.Text("Escalado");
        Ui.DragFloat("sx", ref _scale.X, 0.2f, 4f, 0.02f);
        Ui.DragFloat("sy", ref _scale.Y, 0.2f, 4f, 0.02f);
        Ui.DragFloat("sz", ref _scale.Z, 0.2f, 4f, 0.02f);

        ImGui.Text("Rotación (quaternion): eje + ángulo");
        Ui.DragFloat("ax", ref _axis.X, -1f, 1f, 0.02f);
        Ui.DragFloat("ay", ref _axis.Y, -1f, 1f, 0.02f);
        Ui.DragFloat("az", ref _axis.Z, -1f, 1f, 0.02f);
        Ui.AngleSlider("theta", ref _angle, -180f, 180f);

        ImGui.End();
    }
    }

    private void DrawMatrices()
    {
        if (Ui.BeginPanelBody("Matrices 4x4", 0.72f, 0.06f, 0.27f, 0.53f))
{
        var t = Matrix4x4.CreateTranslation(_pos);
        var s = Matrix4x4.CreateScale(_scale);
        var r = Matrix4x4.CreateFromQuaternion(Rotation);

        Ui.DrawMatrix4x4(t, "Traslación T", Highlight(12, 13, 14));
        Ui.DrawMatrix4x4(s, "Escalado S", Highlight(0, 5, 10));
        Ui.DrawMatrix4x4(r, "Rotación R (desde quaternion)", Highlight(0, 1, 2, 4, 5, 6, 8, 9, 10));
        Ui.DrawMatrix4x4(World(), "Matriz final World = T·R·S");

        ImGui.Separator();
        var q = Rotation;
        Ui.DrawQuaternion(q, "Quaternion Q = (w, x, y, z)");
        var axis = _axis.LengthSquared() < 0.0001f ? Vector3.UnitZ : Vector3.Normalize(_axis);
        ImGui.Text($"w = cos(theta/2) = {Ui.Fmt(MathF.Cos(_angle * 0.5f))}");
        ImGui.Text($"V = ({Ui.Fmt(axis.X)}, {Ui.Fmt(axis.Y)}, {Ui.Fmt(axis.Z)})   |V| = 1");
        ImGui.Text($"sen(theta/2)·V = ({Ui.Fmt(q.X)}, {Ui.Fmt(q.Y)}, {Ui.Fmt(q.Z)})");
        ImGui.Text($"Norma |Q| = {Ui.Fmt(q.Length())}  (siempre 1)");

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
