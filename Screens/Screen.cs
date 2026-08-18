using ImGuiNET;
using Phoenix.Template.Helpers;

namespace Phoenix.Template.Screens;

/// <summary>Base class for every teaching screen (tab).</summary>
public abstract class Screen
{
    protected readonly Game Game;

    /// <summary>Spanish title shown on the tab bar.</summary>
    public abstract string Title { get; }

    /// <summary>Spanish explanatory text drawn in the bottom panel.</summary>
    public abstract string HelpText { get; }

    /// <summary>2D screens use the fixed orthographic camera; 3D screens the orbit camera.</summary>
    public virtual bool Uses2DCamera => false;

    protected Screen(Game game) => Game = game;

    public virtual void OnEnter() { }
    public virtual void OnExit() { }
    public virtual void Update(double deltaTime) { }
    public virtual void Render(double deltaTime) { }
    public virtual void RenderUI() { }

    protected void DrawHelpPanel()
    {
        if (Ui.BeginPanelBody("Conceptos de la clase", 0.01f, 0.74f, 0.68f, 0.24f))
        {
            ImGui.TextWrapped(HelpText);
            ImGui.End();
        }
    }
}
