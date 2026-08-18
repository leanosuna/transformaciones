using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>
/// Tab 2: composition of 2D transformations. Shows intermediate shapes and
/// proves matrix multiplication is not commutative (R·S vs S·R).
/// </summary>
public class CompositionScreen : Screen
{
    private static readonly Vector2[] BaseTriangle = { new(1f, 1f), new(3f, 5f), new(6f, 5.1f) };

    private static readonly string[] Orders =
    {
        "Escalar -> Rotar           (M = R·S)",
        "Rotar -> Escalar           (M = S·R)",
        "Escalar -> Rotar -> Trasladar (M = T·R·S)",
        "Rotar -> Escalar -> Trasladar (M = T·S·R)",
        "Trasladar -> Rotar -> Escalar (M = S·R·T)",
        "Trasladar -> Escalar -> Rotar (M = R·S·T)",
    };

    private int _order;
    private bool _compare = true;
    private float _tx = 2f;
    private float _ty = 1f;
    private float _sx = 1.5f;
    private float _sy = 1.2f;
    private float _angle;

    public override bool Uses2DCamera => true;

    public override string Title => "Composición: el orden importa";

    public override string HelpText =>
        "Al componer transformaciones se multiplican las matrices en el orden en que se aplican: " +
        "M = T·R·S significa primero escalar, después rotar y al final trasladar (sobre el punto se aplica " +
        "de derecha a izquierda: M·p = T(R(S·p))). La multiplicación de matrices NO es conmutativa: " +
        "R·S != S·R. Escalar y después rotar no da lo mismo que rotar y después escalar, porque en un caso " +
        "la escala queda 'contaminada' por la rotación. Activá la comparación y mirá el triángulo naranja " +
        "del orden opuesto. Regla práctica de la clase: primero ESCALA, después ROTA, al final TRASLADA. " +
        "Pensalo geométricamente: si primero movés y después rotás, el objeto gira alrededor de su nueva " +
        "posición y no del origen.";

    public CompositionScreen(Game game) : base(game) { }

    private Matrix4x4 ScaleM => Matrix4x4.CreateScale(_sx, _sy, 1f);
    private Matrix4x4 RotM => Matrix4x4.CreateRotationZ(_angle);
    private Matrix4x4 TransM => Matrix4x4.CreateTranslation(_tx, _ty, 0f);

    /// <summary>Ordered list of the individual matrices for the selected order, its step names, and the final composition.</summary>
    private (List<Matrix4x4> mats, List<string> names, Matrix4x4 final) Chain()
    {
        var mats = new List<Matrix4x4>();
        var names = new List<string>();
        switch (_order)
        {
            case 0:
                mats.Add(ScaleM); names.Add("Escalado S");
                mats.Add(RotM); names.Add("Rotación R");
                break;
            case 1:
                mats.Add(RotM); names.Add("Rotación R");
                mats.Add(ScaleM); names.Add("Escalado S");
                break;
            case 2:
                mats.Add(ScaleM); names.Add("Escalado S");
                mats.Add(RotM); names.Add("Rotación R");
                mats.Add(TransM); names.Add("Traslación T");
                break;
            case 3:
                mats.Add(RotM); names.Add("Rotación R");
                mats.Add(ScaleM); names.Add("Escalado S");
                mats.Add(TransM); names.Add("Traslación T");
                break;
            case 4:
                mats.Add(TransM); names.Add("Traslación T");
                mats.Add(RotM); names.Add("Rotación R");
                mats.Add(ScaleM); names.Add("Escalado S");
                break;
            default:
                mats.Add(TransM); names.Add("Traslación T");
                mats.Add(ScaleM); names.Add("Escalado S");
                mats.Add(RotM); names.Add("Rotación R");
                break;
        }

        Matrix4x4 final = Matrix4x4.Identity;
        foreach (var m in mats) final = m * final;
        return (mats, names, final);
    }

    /// <summary>Composition of the selected order with the first two transforms swapped (for comparison).</summary>
    private Matrix4x4 OppositeOrder()
    {
        // Same matrices, first two applied in reverse order.
        var (mats, _, _) = Chain();
        if (mats.Count >= 2) (mats[0], mats[1]) = (mats[1], mats[0]);
        Matrix4x4 final = Matrix4x4.Identity;
        foreach (var m in mats) final = m * final;
        return final;
    }

    private static Vector2 TransformPoint(Vector2 p, Matrix4x4 m)
    {
        var r = Vector4.Transform(new Vector4(p.X, p.Y, 0f, 1f), m);
        return new Vector2(r.X, r.Y);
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

    // --- Rendering --------------------------------------------------------

    public override void Render(double deltaTime)
    {
        DrawGrid();
        Game.Gizmos.AddAxisLines(8);

        DrawTriangle(BaseTriangle, Vector3.One);

        var (mats, _, final) = Chain();
        var color = new Vector3(0.4f, 0.8f, 1f);
        Vector2[] prev = BaseTriangle;
        for (int i = 0; i < mats.Count; i++)
        {
            var pts = new Vector2[3];
            for (int k = 0; k < 3; k++) pts[k] = TransformPoint(prev[k], mats[i]);
            prev = pts;
            DrawTriangle(pts, color);
            color = new Vector3(0.2f, 1f, 0.4f);
        }

        if (_compare && mats.Count >= 2)
        {
            var opp = OppositeOrder();
            var pts = new Vector2[3];
            for (int k = 0; k < 3; k++) pts[k] = TransformPoint(BaseTriangle[k], opp);
            DrawTriangle(pts, new Vector3(1f, 0.6f, 0.2f));
        }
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
        ImGui.Text("Orden de aplicación");
        ImGui.Combo("##order", ref _order, Orders, Orders.Length);
        ImGui.Checkbox("Comparar con el orden opuesto (naranja)", ref _compare);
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
        if (Ui.BeginPanelBody("Matrices de la composición", 0.72f, 0.06f, 0.27f, 0.92f))
{
        var (mats, names, final) = Chain();

        ImGui.TextWrapped("Se multiplican de derecha a izquierda sobre el punto:");
        for (int i = 0; i < mats.Count; i++)
            Ui.DrawMatrix(Homogeneous3x3(mats[i]), 3, 3, $"Paso {i + 1}: {names[i]}");

        Ui.DrawMatrix(Homogeneous3x3(final), 3, 3, "Matriz final M");
        ImGui.TextWrapped("Si el resultado no conmuta, la matriz final del orden opuesto es distinta.");

        ImGui.End();
    }
    }

    private static float[] Homogeneous3x3(Matrix4x4 m)
        => new[] { m.M11, m.M12, m.M41, m.M21, m.M22, m.M42, 0f, 0f, 1f };
}
