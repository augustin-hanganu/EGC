using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Camera FPS (first-person): orientarea vine din două unghiuri Euler, yaw și pitch,
/// controlate cu mouse-ul; deplasarea se face cu W A S D.
/// În modul "mers" (implicit) camera rămâne la înălțimea ochilor; în modul "zbor liber"
/// (free-fly, tasta G) se deplasează pe direcția privirii.
/// </summary>
public class FpsCamera : Camera
{
    // --- Starea camerei ---------------------------------------------------------

    private Vector3 _position;
    public override Vector3 Position => _position;

    /// <summary>Girația (yaw), în grade: rotația stânga-dreapta, în jurul axei Y. -90° = privire spre -Z.</summary>
    public float Yaw { get; private set; }

    /// <summary>Tangajul (pitch), în grade: rotația sus-jos. Limitat la ±MaxPitch.</summary>
    public float Pitch { get; private set; }

    /// <summary>Zbor liber (true) sau mers pe sol (false). Comutat cu tasta G (facultativ, TODO 5.7).</summary>
    public bool FreeFly { get; set; }

    // Baza camerei: trei vectori unitate, perpendiculari doi câte doi (secțiunea 5).
    private Vector3 _front = -Vector3.UnitZ;
    private Vector3 _right = Vector3.UnitX;
    private Vector3 _up = Vector3.UnitY;

    public override Vector3 Front => _front;

    // --- Parametri ----------------------------------------------------------------

    public const float MaxPitch = 89.0f;               // grade; de ce nu 90, vezi secțiunea 5.3
    public float MoveSpeed = 3.0f;                     // unități de lume pe secundă
    public float SprintFactor = 2.5f;                  // Shift ținut apăsat
    public float MouseSensitivity = 0.1f;              // grade pe pixel
    public float FovStep = 2.0f;                       // grade pentru un pas al rotiței

    private static readonly Vector3 WorldUp = Vector3.UnitY;
    private static readonly Vector3 StartPosition = new(0.0f, 1.7f, 6.0f);   // 1,7 m = înălțimea ochilor
    private const float StartYaw = -90.0f;
    private const float StartPitch = 0.0f;

    public FpsCamera()
    {
        Reset();
    }

    public override string Name => FreeFly ? "FPS – zbor liber" : "FPS – mers";

    /// <summary>Matricea view: camera aflată în Position privește spre punctul Position + Front.</summary>
    public override Matrix4 ViewMatrix =>
        Matrix4.LookAt(_position, _position + _front, _up);

    public override void Update(KeyboardState keyboard, MouseState mouse, Vector2 mouseDelta, float dt)
    {
        // --- 1. Orientarea: mouse-ul modifică yaw și pitch -------------------------

        // TODO 5.5 (a): mișcarea pe orizontală (X) rotește privirea stânga-dreapta (yaw).
        Yaw += mouseDelta.X * MouseSensitivity;
        // Pe ecran Y crește în jos, dar pitch pozitiv înseamnă privire în sus, deci scad.
        // Dacă aș aduna, sus și jos ar fi inversate.
        Pitch -= mouseDelta.Y * MouseSensitivity;
        // Limitez pitch-ul ca front să nu devină paralel cu WorldUp (secțiunea 5.3),
        // altfel produsul vectorial front × worldUp ar fi aproape zero și imaginea s-ar răsturna.
        Pitch = Math.Clamp(Pitch, -MaxPitch, MaxPitch);

        UpdateVectors();

        // --- 2. FOV: rotița mouse-ului --------------------------------------------

        // TODO 5.1 (c): rotița în sus (ScrollDelta.Y > 0) micșorează FOV-ul (efect de zoom),
        // de aceea trimit lui ChangeFov valoarea cu semn schimbat. ChangeFov păstrează
        // singură FOV-ul între MinFov și MaxFov.
        if (mouse.ScrollDelta.Y != 0.0f)
        {
            ChangeFov(-mouse.ScrollDelta.Y * FovStep);
        }

        // --- 3. Deplasarea: W A S D ---------------------------------------------------

        // TODO 5.6 + 5.7: deplasarea cu W A S D.
        // (1) Direcția "înainte". În zbor liber (TODO 5.7) este chiar _front; în modul mers
        //     o proiectez pe planul orizontal (y = 0) și o renormalizez, ca să nu intru în
        //     podea când privesc în jos și apăs W.
        Vector3 forward = _front;
        if (!FreeFly)
        {
            forward = new Vector3(_front.X, 0.0f, _front.Z);
            // Cu pitch limitat la ±89° lungimea nu e zero, dar verific oricum înainte să împart.
            if (forward.LengthSquared > 1e-6f)
            {
                forward.Normalize();
            }
        }

        // (2) Adun direcțiile tastelor apăsate. _right este deja orizontal, fiindcă
        //     right = front × worldUp are mereu componenta y = 0.
        Vector3 move = Vector3.Zero;
        if (keyboard.IsKeyDown(Keys.W)) move += forward;
        if (keyboard.IsKeyDown(Keys.S)) move -= forward;
        if (keyboard.IsKeyDown(Keys.D)) move += _right;
        if (keyboard.IsKeyDown(Keys.A)) move -= _right;

        // TODO 5.7: doar în zbor liber, Space urcă și Ctrl stânga coboară pe axa Y a lumii.
        if (FreeFly)
        {
            if (keyboard.IsKeyDown(Keys.Space)) move += WorldUp;
            if (keyboard.IsKeyDown(Keys.LeftControl)) move -= WorldUp;
        }

        // (3) Normalizez suma. Fără asta, W + D ar însuma doi vectori unitate (lungime ≈ 1,41)
        //     și pe diagonală aș merge mai repede. Verific lungimea ca să nu normalizez vectorul nul.
        if (move.LengthSquared > 0.0f)
        {
            move.Normalize();

            // (4) Poziția crește cu direcție · viteză · dt. Înmulțirea cu dt (secunde) face ca
            //     distanța pe secundă să fie aceeași la 30 sau la 300 de cadre pe secundă.
            float speed = MoveSpeed;
            if (keyboard.IsKeyDown(Keys.LeftShift))
            {
                speed *= SprintFactor;
            }
            _position += move * speed * dt;
        }
    }

    /// <summary>
    /// Recalculează baza camerei din yaw și pitch (unghiuri Euler -> vector de direcție).
    /// </summary>
    private void UpdateVectors()
    {
        // TODO 5.5 (b): funcțiile trigonometrice cer radiani, iar yaw și pitch sunt în grade.
        float yaw = MathHelper.DegreesToRadians(Yaw);
        float pitch = MathHelper.DegreesToRadians(Pitch);

        // Formula din secțiunea 5.2. La yaw = -90° și pitch = 0° rezultă (0, 0, -1): privesc spre -Z.
        _front = Vector3.Normalize(new Vector3(
            MathF.Cos(yaw) * MathF.Cos(pitch),
            MathF.Sin(pitch),
            MathF.Sin(yaw) * MathF.Cos(pitch)));

        // right este perpendicular pe front și pe worldUp; up este perpendicular pe right și pe front.
        // Așa cei trei vectori rămân unitate și perpendiculari doi câte doi.
        _right = Vector3.Normalize(Vector3.Cross(_front, WorldUp));
        _up = Vector3.Normalize(Vector3.Cross(_right, _front));
    }

    /// <summary>
    /// Folosită la comutarea de la camera orbită (bonus temă): așază camera în <paramref name="position"/>,
    /// cu privirea spre <paramref name="direction"/>, calculând yaw și pitch din formulele inverse.
    /// </summary>
    public void PlaceAt(Vector3 position, Vector3 direction)
    {
        _position = position;
        Vector3 d = Vector3.Normalize(direction);

        // Inversul formulei front = (cos y · cos p, sin p, sin y · cos p):
        // pitch = asin(front.y), yaw = atan2(front.z, front.x).
        Pitch = MathHelper.RadiansToDegrees(MathF.Asin(Math.Clamp(d.Y, -1.0f, 1.0f)));
        Yaw = MathHelper.RadiansToDegrees(MathF.Atan2(d.Z, d.X));
        Pitch = Math.Clamp(Pitch, -MaxPitch, MaxPitch);

        UpdateVectors();
    }

    public override void Reset()
    {
        _position = StartPosition;
        Yaw = StartYaw;
        Pitch = StartPitch;
        FieldOfView = 60.0f;
        UpdateVectors();
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Poziție        : ({_position.X,6:F2}, {_position.Y,6:F2}, {_position.Z,6:F2})";
        yield return $"Yaw / pitch    : {NormalizeAngle(Yaw),7:F1}° / {Pitch,6:F1}°";
        yield return $"Front          : ({_front.X,6:F2}, {_front.Y,6:F2}, {_front.Z,6:F2})";
        yield return $"Right          : ({_right.X,6:F2}, {_right.Y,6:F2}, {_right.Z,6:F2})";
        yield return $"Up             : ({_up.X,6:F2}, {_up.Y,6:F2}, {_up.Z,6:F2})";
    }

    /// <summary>Aduce un unghi în intervalul (-180°, 180°] (doar pentru afișare).</summary>
    private static float NormalizeAngle(float degrees)
    {
        degrees %= 360.0f;
        if (degrees > 180.0f) degrees -= 360.0f;
        if (degrees <= -180.0f) degrees += 360.0f;
        return degrees;
    }
}
