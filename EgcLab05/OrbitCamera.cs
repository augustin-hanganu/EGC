using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// TEMA: camera orbită. Privește mereu spre o țintă și se mișcă pe o sferă în jurul ei,
/// ca în editoarele 3D. Poziția pe sferă = distanța (raza) + două unghiuri:
/// azimutul (în jurul axei Y, ca yaw) și elevația (deasupra planului orizontal, ca pitch).
/// </summary>
public class OrbitCamera : Camera
{
    // --- Starea camerei -----------------------------------------------------------

    /// <summary>Punctul spre care privește camera.</summary>
    public Vector3 Target { get; private set; }

    /// <summary>Distanța de la cameră la țintă (raza sferei), între MinDistance și MaxDistance.</summary>
    public float Distance { get; private set; }

    /// <summary>Azimutul, în grade: unghiul în jurul axei Y.</summary>
    public float Azimuth { get; private set; }

    /// <summary>Elevația, în grade: unghiul deasupra planului orizontal. Limitată la ±MaxElevation.</summary>
    public float Elevation { get; private set; }

    // --- Parametri -------------------------------------------------------------------

    public const float MaxElevation = 89.0f;   // același motiv ca la pitch: la ±90° "sus" ar fi paralel cu privirea
    public const float MinDistance = 2.0f;     // mai aproape de atât aș intra în obiectele din centru
    public const float MaxDistance = 40.0f;    // mai departe și scena din jur iese din planul far (100)
    public float DragSensitivity = 0.3f;       // grade pe pixel, cu clic stânga ținut
    public float ArrowSpeed = 90.0f;           // grade pe secundă, cu săgețile
    public float ZoomFactor = 0.1f;            // cât se schimbă distanța (în procente) la un pas al rotiței
    public float MoveSpeed = 3.0f;             // bonus: viteza țintei cu W A S D (unități pe secundă)
    public float SprintFactor = 2.5f;          // bonus: Shift stânga

    private static readonly Vector3 WorldUp = Vector3.UnitY;
    private static readonly Vector3 StartTarget = new(0.0f, 1.0f, -3.0f);
    private const float StartDistance = 12.0f;
    private const float StartAzimuth = 90.0f;      // camera pe +Z, privind spre -Z, ca la FPS
    private const float StartElevation = 25.0f;

    public OrbitCamera()
    {
        Reset();
    }

    public override string Name => "orbită";

    /// <summary>
    /// Poziția = țintă + distanță · (cos el · cos az, sin el, cos el · sin az):
    /// aceeași structură ca la formula lui front de la camera FPS.
    /// </summary>
    public override Vector3 Position
    {
        get
        {
            float az = MathHelper.DegreesToRadians(Azimuth);
            float el = MathHelper.DegreesToRadians(Elevation);
            var offset = new Vector3(
                MathF.Cos(el) * MathF.Cos(az),
                MathF.Sin(el),
                MathF.Cos(el) * MathF.Sin(az));
            return Target + Distance * offset;
        }
    }

    /// <summary>Direcția privirii: de la cameră spre țintă.</summary>
    public override Vector3 Front => Vector3.Normalize(Target - Position);

    /// <summary>Camera stă în Position și privește spre țintă; "sus" este axa Y a lumii.</summary>
    public override Matrix4 ViewMatrix => Matrix4.LookAt(Position, Target, WorldUp);

    public override void Update(KeyboardState keyboard, MouseState mouse, Vector2 mouseDelta, float dt)
    {
        // 1. Clic stânga ținut + mouse: rotesc camera în jurul țintei.
        //    Fără clic ignor mișcarea mouse-ului, altfel camera s-ar roti la orice mișcare.
        //    Semnele sunt alese ca imaginea să se miște după mouse (ca și cum aș trage scena).
        if (mouse.IsButtonDown(MouseButton.Left))
        {
            Azimuth += mouseDelta.X * DragSensitivity;
            Elevation += mouseDelta.Y * DragSensitivity;   // Y pe ecran crește în jos
        }

        // 2. Săgețile rotesc camera de la tastatură; înmulțesc cu dt ca viteza să nu depindă de FPS.
        float arrow = ArrowSpeed * dt;
        if (keyboard.IsKeyDown(Keys.Right)) Azimuth += arrow;
        if (keyboard.IsKeyDown(Keys.Left)) Azimuth -= arrow;
        if (keyboard.IsKeyDown(Keys.Up)) Elevation += arrow;
        if (keyboard.IsKeyDown(Keys.Down)) Elevation -= arrow;

        // Elevația se limitează la ±89°, din același motiv ca pitch-ul (secțiunea 5.3).
        Elevation = Math.Clamp(Elevation, -MaxElevation, MaxElevation);
        // Azimutul îl țin în (-180°, 180°], doar ca să nu crească la infinit (nu schimbă imaginea).
        Azimuth = WrapAngle(Azimuth);

        // 3. Rotița schimbă DISTANȚA, nu FOV-ul. Folosesc o schimbare procentuală,
        //    ca zoom-ul să fie la fel de "fin" aproape și departe de țintă.
        if (mouse.ScrollDelta.Y != 0.0f)
        {
            Distance *= 1.0f - mouse.ScrollDelta.Y * ZoomFactor;
            Distance = Math.Clamp(Distance, MinDistance, MaxDistance);
        }

        // 4. Bonus: W A S D mută ținta în planul orizontal (camera o urmează, fiindcă Position depinde de Target).
        Vector3 forward = Front;
        forward.Y = 0.0f;                       // mă deplasez doar pe orizontală
        if (forward.LengthSquared > 1e-6f)
        {
            forward.Normalize();
        }
        Vector3 right = Vector3.Cross(forward, WorldUp);   // deja orizontal și unitate

        Vector3 move = Vector3.Zero;
        if (keyboard.IsKeyDown(Keys.W)) move += forward;
        if (keyboard.IsKeyDown(Keys.S)) move -= forward;
        if (keyboard.IsKeyDown(Keys.D)) move += right;
        if (keyboard.IsKeyDown(Keys.A)) move -= right;

        if (move.LengthSquared > 0.0f)
        {
            move.Normalize();                   // pe diagonală nu merg mai repede
            float speed = MoveSpeed * (keyboard.IsKeyDown(Keys.LeftShift) ? SprintFactor : 1.0f);
            Target += move * speed * dt;
        }
    }

    /// <summary>
    /// Bonus (FPS -> orbită, fără "salt"): ținta devine punctul aflat la <paramref name="distance"/>
    /// în fața camerei FPS, iar unghiurile se calculează din vectorul unitar țintă -> cameră, o = -front.
    /// </summary>
    public void SetFromView(Vector3 position, Vector3 front, float distance)
    {
        Vector3 f = Vector3.Normalize(front);
        Distance = Math.Clamp(distance, MinDistance, MaxDistance);
        Target = position + f * Distance;

        // Camera este în Target + Distance · o, deci o = -front (țintă -> cameră).
        // Inversez formula poziției: elevația = asin(o.y), azimutul = atan2(o.z, o.x).
        Vector3 o = -f;
        Elevation = MathHelper.RadiansToDegrees(MathF.Asin(Math.Clamp(o.Y, -1.0f, 1.0f)));
        Azimuth = MathHelper.RadiansToDegrees(MathF.Atan2(o.Z, o.X));
        Elevation = Math.Clamp(Elevation, -MaxElevation, MaxElevation);
    }

    public override void Reset()
    {
        Target = StartTarget;
        Distance = StartDistance;
        Azimuth = StartAzimuth;
        Elevation = StartElevation;
        FieldOfView = 60.0f;
    }

    public override IEnumerable<string> Describe()
    {
        Vector3 p = Position;
        yield return $"Țintă          : ({Target.X,6:F2}, {Target.Y,6:F2}, {Target.Z,6:F2})";
        yield return $"Distanță       : {Distance,6:F2}";
        yield return $"Azimut / elev. : {Azimuth,7:F1}° / {Elevation,6:F1}°";
        yield return $"Poziție        : ({p.X,6:F2}, {p.Y,6:F2}, {p.Z,6:F2})";
    }

    /// <summary>Aduce un unghi în intervalul (-180°, 180°].</summary>
    private static float WrapAngle(float degrees)
    {
        degrees %= 360.0f;
        if (degrees > 180.0f) degrees -= 360.0f;
        if (degrees <= -180.0f) degrees += 360.0f;
        return degrees;
    }
}
