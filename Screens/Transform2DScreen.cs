using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 1: translation, scaling and rotation of a 2D triangle, with live 3x3
/// homogeneous matrices matching the class slides.
/// </summary>
public class Transform2DScreen : Screen
{
    private static readonly Vector2[] BaseTriangle = { new(1f, 1f), new(3f, 5f), new(6f, 5.1f) };

    private float _tx = 1f;
    private float _ty = 2f;
    private float _sx = 1f;
    private float _sy = 1f;
    private float _angle;
    private bool _useT = true;
    private bool _useS = true;
    private bool _useR = true;

    public override bool Uses2DCamera => true;

    public override string Title => "2D: Traslación · Escalado · Rotación";

    public override string HelpText =>
        "Todo objeto 3D se representa con triángulos: tres puntos en el espacio. En 2D un punto es un " +
        "vector (x, y), y las tres transformaciones básicas son: TRASLACIÓN (sumar un desplazamiento), " +
        "ESCALADO (multiplicar cada coordenada por un factor) y ROTACIÓN (girar un ángulo alrededor del " +
        "origen). La rotación se deduce con coordenadas polares: P = (r, phi) y al girar theta queda P' = (r, phi + theta); " +
        "desarrollando con identidades trigonométricas aparece R(theta) = [cos(theta) -sen(theta) ; sen(theta) cos(theta)]. " +
        "El problema: traslación es una SUMA, pero escala y rotación son MULTIPLICACIONES. Con " +
        "COORDENADAS HOMOGÉNEAS agregamos un 1 extra al punto (x, y, 1) y TODAS las transformaciones " +
        "pasan a ser multiplicaciones de matrices 3x3, componibles en una sola M = T·R·S. " +
        "Mové los sliders y mirá cómo cambia cada matriz en vivo.";

    public Transform2DScreen(Game game) : base(game) { }

    private Matrix4x4 ScaleM => Matrix4x4.CreateScale(_sx, _sy, 1f);
    private Matrix4x4 RotM => Matrix4x4.CreateRotationZ(_angle);
    private Matrix4x4 TransM => Matrix4x4.CreateTranslation(_tx, _ty, 0f);

    private Matrix4x4 Composite()
    {
        Matrix4x4 m = Matrix4x4.Identity;
        if (_useS) m = ScaleM * m;
        if (_useR) m = RotM * m;
        if (_useT) m = TransM * m;
        return m;
    }

    private static Vector2 TransformPoint(Vector2 p, Matrix4x4 m)
    {
        var r = Vector4.Transform(new Vector4(p.X, p.Y, 0f, 1f), m);
        return new Vector2(r.X, r.Y);
    }

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        DrawGrid();
        Game.Gizmos.AddAxisLines(8);

        DrawTriangle(BaseTriangle, Vector3.One);

        var m = Composite();
        var pts = new Vector2[3];
        for (int i = 0; i < 3; i++) pts[i] = TransformPoint(BaseTriangle[i], m);

        var g = new Vector3(0.55f, 0.55f, 0.55f);
        foreach (var p in pts)
            Game.Gizmos.AddLine(Vector3.Zero, new Vector3(p.X, p.Y, 0f), g);

        DrawTriangle(pts, new Vector3(0f, 1f, 0.5f));
    }

    private void DrawGrid()
    {
        var c = new Vector3(0.2f);
        for (int i = -8; i <= 8; i++)
        {
            Game.Gizmos.AddLine(new Vector3(i, -8, 0), new Vector3(i, 8, 0), c);
            Game.Gizmos.AddLine(new Vector3(-8, i, 0), new Vector3(8, i, 0), c);
        }
    }

    private void DrawTriangle(Vector2[] pts, Vector3 color)
    {
        for (int i = 0; i < 3; i++)
        {
            var a = new Vector3(pts[i].X, pts[i].Y, 0f);
            var b = new Vector3(pts[(i + 1) % 3].X, pts[(i + 1) % 3].Y, 0f);
            Game.Gizmos.AddLine(a, b, color);
            Game.Gizmos.AddSphere(a, 0.09f, color);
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
        if (Ui.BeginPanelBody("Controles", 0.01f, 0.06f, 0.27f, 0.55f))
{
        ImGui.Checkbox("Aplicar traslación (T)", ref _useT);
        ImGui.Checkbox("Aplicar escalado (S)", ref _useS);
        ImGui.Checkbox("Aplicar rotación (R)", ref _useR);
        ImGui.Separator();

        ImGui.Text("Traslación (tx, ty)");
        Ui.DragFloat("tx", ref _tx, -5f, 5f);
        Ui.DragFloat("ty", ref _ty, -5f, 5f);

        ImGui.Text("Escalado (sx, sy)");
        Ui.DragFloat("sx", ref _sx, 0.1f, 4f, 0.02f);
        Ui.DragFloat("sy", ref _sy, 0.1f, 4f, 0.02f);

        ImGui.Text("Rotación (theta)");
        Ui.AngleSlider("theta", ref _angle, -180f, 180f);

        ImGui.End();
    }
    }

    private void DrawMatrices()
    {
        if (!Ui.BeginPanelBody("Matrices (coordenadas homogéneas)", 0.72f, 0.06f, 0.27f, 0.92f)) return;

        var m = Composite();

        Ui.DrawMatrix(Homogeneous3x3(TransM), 3, 3, "Traslación T", Highlight(2, 5));
        Ui.DrawMatrix(Homogeneous3x3(ScaleM), 3, 3, "Escalado S", Highlight(0, 4));
        Ui.DrawMatrix(Homogeneous3x3(RotM), 3, 3, "Rotación R(theta)", Highlight(0, 1, 3, 4));
        Ui.DrawMatrix(Homogeneous3x3(m), 3, 3, "Matriz final M = T·R·S");

        ImGui.Separator();
        ImGui.Text("P' = M · P   (puntos transformados)");
        for (int i = 0; i < 3; i++)
        {
            var p = TransformPoint(BaseTriangle[i], m);
            Ui.DrawVector2(p, $"P{i + 1}'  de  P{i + 1}({Ui.Fmt(BaseTriangle[i].X)}, {Ui.Fmt(BaseTriangle[i].Y)})", true);
        }

        ImGui.End();
    }

    /// <summary>Builds the visual 3x3 homogeneous layout used by the class slides: [a b tx; c d ty; 0 0 1].</summary>
    private static float[] Homogeneous3x3(Matrix4x4 m)
        => new[] { m.M11, m.M12, m.M41, m.M21, m.M22, m.M42, 0f, 0f, 1f };

    private static bool[] Highlight(params int[] cells)
    {
        var h = new bool[9];
        foreach (var c in cells) h[c] = true;
        return h;
    }
}
