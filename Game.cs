using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Framework.Maths;
using Phoenix.Template.Helpers;
using Phoenix.Template.Screens;
using Silk.NET.Input;

namespace Phoenix.Template;

public class Game : PhoenixGame
{
    private static readonly string[] ShortTitles = { "2D", "Composición", "3D", "Rotaciones", "Proyección", "Espacios" };

    private readonly List<Screen> _screens = new();
    private int _current;
    private OrbitCamera _cam2d = default!;
    private OrbitCamera _cam3d = default!;

    public OrbitCamera Cam2D => _cam2d;
    public OrbitCamera Cam3D => _cam3d;

    public float WindowAspect => WindowWidth / (float)WindowHeight;
    public float WindowWidthPx => WindowWidth;
    public float WindowHeightPx => WindowHeight;

    protected override void Initialize()
    {
        _cam2d = new OrbitCamera(
            this, Vector3.Zero, 10f, MathHelper.PiOver2, 0f, MathHelper.PiOver2,
            0.1f, 100f, WindowAspect, orthographic: true, allowOrbit: false, allowPan: true);

        _cam3d = new OrbitCamera(
            this, Vector3.Zero, 11f, -MathF.PI / 4f, 0.5f, MathHelper.PiOver2,
            0.1f, 200f, WindowAspect, orthographic: false, allowOrbit: true);

        Input.SetMouseMode(CursorMode.Normal);
        Camera = _cam2d;

        Gizmos.Enabled = true;

        _screens.Add(new Transform2DScreen(this));
        _screens.Add(new CompositionScreen(this));
        _screens.Add(new Transform3DScreen(this));
        _screens.Add(new RotationsScreen(this));
        _screens.Add(new ProjectionScreen(this));
        _screens.Add(new SpacesScreen(this));

        _screens[0].OnEnter();
        SetCameraFor(_screens[0]);
    }

    protected override void Update(double deltaTime)
    {
        if (Input.KeyDownOnce(Key.Escape))
            Stop();

        bool uiCapturesKeyboard = ImGui.GetIO().WantCaptureKeyboard;
        if (!uiCapturesKeyboard)
        {
            for (int i = 0; i < _screens.Count; i++)
            {
                if (Input.KeyDownOnce(Key.Number1 + i))
                    SetScreen(i);
            }
        }

        _cam2d.Update(deltaTime);
        _cam3d.Update(deltaTime);
        _screens[_current].Update(deltaTime);
    }

    protected override void Render(double deltaTime)
    {
        Graphics.SetClearColor(new Vector4(0.09f, 0.1f, 0.13f, 1f));
        Graphics.ClearRenderTarget();
        Graphics.SetDepthTest(true);

        _screens[_current].Render(deltaTime);
    }

    protected override void RenderUI()
    {
        // Use the Cascadia Mono font Phoenix already loads by default (ImGui's
        // built-in font lacks Greek letters, so theta/phi would render as '?').
        // Note: UI.LoadDefaultFont() must NOT be called again - it rebuilds the
        // font atlas and crashes ImGui's font stack (SIGSEGV in PopFont).
        // bool fontPushed = Ui.PushDefaultFont(UI);
        UI.SetFontSize(18);
        DrawTopBar();
        _screens[_current].RenderUI();
        // if (fontPushed) Ui.PopDefaultFont();
    }

    private void DrawTopBar()
    {
        var vp = ImGui.GetMainViewport().Size;
        ImGui.SetNextWindowPos(Vector2.Zero);
        ImGui.SetNextWindowSize(new Vector2(vp.X, 34f));
        bool topBarOpen = ImGui.Begin("##topbar",
            ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize |
            ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar);
        if (topBarOpen)
        {
            ImGui.Text("Transformaciones · Clase 2   |");
            ImGui.SameLine();
            for (int i = 0; i < _screens.Count; i++)
            {
                bool selected = i == _current;
                if (selected) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.25f, 0.5f, 0.85f, 1f));
                if (ImGui.Button($"{i + 1}. {ShortTitles[i]}") && !selected)
                    SetScreen(i);
                if (selected) ImGui.PopStyleColor();
                ImGui.SameLine();
            }
            ImGui.Text($"   {_screens[_current].Title}   (1-6 para cambiar, Esc sale)");
        }
        ImGui.End();
    }

    private void SetScreen(int index)
    {
        if (index == _current) return;
        _screens[_current].OnExit();
        _current = index;
        _screens[_current].OnEnter();
        SetCameraFor(_screens[_current]);
    }

    private void SetCameraFor(Screen screen)
        => Camera = screen.Uses2DCamera ? _cam2d : _cam3d;

    protected override void OnWindowResize(Vector2 size)
    {
        // Resize events can arrive before Initialize() (cameras not created yet).
        if (_cam2d is null || _cam3d is null) return;
        float aspect = size.X / size.Y;
        _cam2d.AspectRatio = aspect;
        _cam3d.AspectRatio = aspect;
    }

    protected override void OnClose()
    {
    }

    /// <summary>Shared grid on the XZ plane used by the 3D screens.</summary>
    public void DrawGridXZ(int extent)
    {
        var c = new Vector3(0.2f);
        for (int i = -extent; i <= extent; i++)
        {
            Gizmos.AddLine(new Vector3(i, 0, -extent), new Vector3(i, 0, extent), c);
            Gizmos.AddLine(new Vector3(-extent, 0, i), new Vector3(extent, 0, i), c);
        }
    }
}
