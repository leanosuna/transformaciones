using System.Numerics;
using ImGuiNET;
using Phoenix.Framework;
using Phoenix.Framework.Cameras;
using Silk.NET.Input;

namespace Phoenix.Template;

/// <summary>
/// Fixed or user-orbitable camera that always looks at a target point.
/// Used by the 2D screens (orthographic, no orbit) and the 3D screens (perspective, orbit).
/// </summary>
public class OrbitCamera : BaseCamera
{
    private readonly PhoenixGame _game;
    private readonly bool _allowOrbit;
    private readonly bool _allowPan;
    private readonly bool _orthographic;
    private int _lastWheel;

    private float _orbitSpeed = 2.5f;

    public Vector3 Target { get; set; }
    public float Distance { get; set; }

    public OrbitCamera(
        PhoenixGame game,
        Vector3 target,
        float distance,
        float yaw,
        float pitch,
        float fov,
        float nearPlane,
        float farPlane,
        float aspectRatio,
        bool orthographic,
        bool allowOrbit,
        bool allowPan = false)
        : base(target + new Vector3(0, 0, distance), yaw, pitch, fov, nearPlane, farPlane, aspectRatio)
    {
        _game = game;
        _allowOrbit = allowOrbit;
        _allowPan = allowPan;
        _orthographic = orthographic;
        Target = target;
        Distance = distance;
    }

    public override void Update(double deltaTime)
    {
        // Skip orbiting/panning/zooming while the mouse is over an ImGui control
        // or panel (sliders, scrollbars, drags), so interacting with the UI does
        // not also move the camera.
        bool imGuiCapturesMouse = ImGui.GetIO().WantCaptureMouse;

        if (!imGuiCapturesMouse)
        {
            var input = _game.Input;

            if (_allowOrbit)
            {
                if (input.MouseLeftDown())
                {
                    var delta = input.MouseDelta;
                    Yaw += delta.X * _orbitSpeed;
                    Pitch += delta.Y * _orbitSpeed;
                    Pitch = Math.Clamp(Pitch, -1.5f, 1.5f);
                }
            }
            else if (_allowPan && _orthographic)
            {
                // Pan the 2D canvas: the world follows the drag, so dragging
                // right/up moves the canvas right/up. The scale is derived from
                // the current zoom so 1px of mouse == 1px of canvas.
                if (input.MouseLeftDown())
                {
                    // float halfH = MathF.Tan(FOV * 0.5f) * Distance;
                    // float unitsPerPixel = halfH * 2f / _game.WindowHeight;
                    float unitsPerPixel = _orbitSpeed * 10;
                    var delta = input.MouseDelta;
                    Target -= new Vector3(delta.X * unitsPerPixel, -delta.Y * unitsPerPixel, 0f);
                }
            }

            // Wheel zoom works both in 3D (orbit) and in 2D (canvas).
            int wheel = input.MouseWheelValue;
            Distance *= 1f - (wheel - _lastWheel) * 0.1f;
            _lastWheel = wheel;
            Distance = Math.Clamp(Distance, 2f, 80f);
        }
        else
        {
            // Keep the wheel tracking in sync while ImGui consumes it, so the
            // camera does not jump once the mouse leaves a panel.
            _lastWheel = _game.Input.MouseWheelValue;
        }

        // Deterministic view: position computed from target + orbit angles, look-at the target.
        Position = Target + Distance * new Vector3(
            MathF.Cos(Pitch) * MathF.Cos(Yaw),
            MathF.Sin(Pitch),
            MathF.Cos(Pitch) * MathF.Sin(Yaw));

        View = Matrix4x4.CreateLookAt(Position, Target, Vector3.UnitY);

        if (_orthographic)
        {
            float halfH = MathF.Tan(FOV * 0.5f) * Distance;
            float halfW = halfH * AspectRatio;
            Projection = Matrix4x4.CreateOrthographic(halfW * 2f, halfH * 2f, NearPlane, FarPlane);
        }
        else
        {
            Projection = Matrix4x4.CreatePerspectiveFieldOfView(FOV, AspectRatio, NearPlane, FarPlane);
        }
    }
}
