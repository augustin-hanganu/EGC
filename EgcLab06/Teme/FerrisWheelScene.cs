// Varianta C: roata panoramică
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// TEMA, varianta C: roata panoramică.
/// Ierarhia: butucul (hub, un pivot fără formă) se rotește și poartă spițele, janta și 8 pivoți de cabină;
/// fiecare pivot poartă o cabină. Pivotul fiecărei cabine se rotește invers față de roată, deci cabina rămâne verticală.
/// Animațiile: viteza reală se apropie lin de cea țintă (formula independentă de FPS), iar tastele 1-8 aduc o cabină
/// la peron cu un Tween pe unghiul roții, pe drumul cel mai scurt. Bonus: cabinele se leagănă ca niște pendule.
/// Tot timpul folosesc doar dt (timpul de joc), deci pauza, scara timpului și blocarea simulată merg și aici.
/// </summary>
public sealed class FerrisWheelScene : Scene
{
    // --- Acțiunile scenei (apar în meniul H) ---------------------------------------------------
    private const string SpeedUp = "viteza țintă mai mare (+10 °/s)";
    private const string SpeedDown = "viteza țintă mai mică (−10 °/s)";
    private const string Stop = "oprește roata (lin)";
    private static readonly string[] DockActions =
        Enumerable.Range(1, 8).Select(n => $"cabina {n} jos, la peron").ToArray();

    // --- Dimensiuni ------------------------------------------------------------------------------
    private const int CabinCount = 8;
    private const float HubHeight = 5.2f;       // înălțimea butucului deasupra podelei
    private const float WheelRadius = 4.0f;     // raza roții (până la centrele cabinelor)
    private const float HangLength = 0.7f;      // cât atârnă cabina sub pivotul ei
    private const float DegreesPerCabin = 360.0f / CabinCount;

    // --- Parametri de mișcare ----------------------------------------------------------------------
    private const float SpeedStep = 10.0f;      // °/s la o apăsare pe săgeată
    private const float MaxTargetSpeed = 60.0f; // °/s
    private const float SpeedSmoothing = 1.5f;  // k din v ← v + (țintă − v)·(1 − e^(−k·dt)); mai mare = mai repede

    private const float SwingStiffness = 30.0f; // K: cât de tare readuce gravitația cabina în jos
    private const float SwingDamping = 3.0f;    // C: frecarea, ca leagănul să se liniștească
    private const float SwingGain = 0.6f;       // cât de mult "simte" cabina accelerația roții
    private const float MaxSwing = 40.0f;       // grade

    // --- Starea ----------------------------------------------------------------------------------------
    private SceneObject _hub = null!;
    private readonly SceneObject[] _cabinPivots = new SceneObject[CabinCount];
    private readonly float[] _swing = new float[CabinCount];        // unghiul de legănare al fiecărei cabine, în grade
    private readonly float[] _swingVelocity = new float[CabinCount];

    private float _angle;           // unghiul roții, în grade
    private float _speed;           // viteza unghiulară reală, °/s
    private float _targetSpeed = 15.0f;
    private float _previousSpeed;
    private float _acceleration;    // °/s², folosită la legănare
    private Tween? _dock;           // animația "adu cabina la peron" (null = roata merge liber)
    private int _dockCabin = -1;

    public override string Name => "roata panoramică";

    public override string Status =>
        _dock != null ? $"peron: cabina {_dockCabin + 1}" : $"roată {_speed:F0}°/s → {_targetSpeed:F0}°/s";

    public override IEnumerable<string> ActionNames =>
        new[] { SpeedUp, SpeedDown, Stop }.Concat(DockActions);

    public override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 5.0f, 17.0f);
        CameraTarget = new Vector3(0.0f, 4.2f, 0.0f);

        // Tastele se leagă DOAR prin acțiuni; restul scenei nu întreabă niciodată de o tastă anume.
        input.Bind(SpeedUp, Keys.Up);
        input.Bind(SpeedDown, Keys.Down);
        input.Bind(Stop, Keys.Space);
        for (int k = 0; k < CabinCount; k++)
        {
            // Cifra de pe rândul de sus și cea de pe tastatura numerică.
            input.Bind(DockActions[k], Keys.D1 + k, Keys.KeyPad1 + k);
        }

        Mesh grid = AddMesh(Shapes.Grid(12, 1.0f, new Color4(0.30f, 0.33f, 0.38f, 1.0f)));
        Mesh cube = AddMesh(Shapes.ShadedCube());
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.0f, 24, 12));

        AddObject("podea", grid);
        BuildSupport(cube);
        BuildWheel(cube, sphere);
    }

    // --- Construirea scenei -----------------------------------------------------------------------------

    /// <summary>Peronul, axul și cele două picioare înclinate (obiecte statice, fără părinte).</summary>
    private void BuildSupport(Mesh cube)
    {
        // Peronul: vârful lui (y = 0,2) coincide cu fundul cabinei când aceasta ajunge jos.
        SceneObject platform = AddObject("peron", cube);
        platform.Transform.Position = new Vector3(0.0f, 0.1f, 0.0f);
        platform.Transform.Scale = new Vector3(3.2f, 0.2f, 1.6f);
        platform.Tint = new Color4(0.6f, 0.55f, 0.5f, 1.0f);

        // Axul roții: un cub lung pe Z, între butuc și picioare.
        SceneObject axle = AddObject("ax", cube);
        axle.Transform.Position = new Vector3(0.0f, HubHeight, -0.5f);
        axle.Transform.Scale = new Vector3(0.16f, 0.16f, 1.3f);
        axle.Tint = new Color4(0.5f, 0.5f, 0.55f, 1.0f);

        // Picioarele merg de la butuc la podea, la ±3 unități. Un cub cu axa lungă pe Y, rotit cu unghiul θ în jurul lui Z,
        // are axa lungă pe direcția (−sin θ, cos θ); cu tan θ = 3 / înălțime ea coincide cu linia sol → butuc.
        float spread = 3.0f;
        float length = MathF.Sqrt(spread * spread + HubHeight * HubHeight);
        float tilt = MathHelper.RadiansToDegrees(MathF.Atan(spread / HubHeight));
        foreach (float side in new[] { -1.0f, 1.0f })
        {
            SceneObject leg = AddObject("picior", cube);
            leg.Transform.Position = new Vector3(side * spread / 2.0f, HubHeight / 2.0f, -1.1f);
            leg.Transform.Scale = new Vector3(0.25f, length, 0.25f);
            leg.Transform.Rotation = new Vector3(0.0f, 0.0f, side * tilt);   // dreapta: +θ, stânga: −θ
            leg.Tint = new Color4(0.45f, 0.5f, 0.6f, 1.0f);
        }
    }

    /// <summary>Roata: un pivot (butucul) cu spițe, jantă și 8 cabine ca descendenți.</summary>
    private void BuildWheel(Mesh cube, Mesh sphere)
    {
        // Butucul nu are formă (Mesh = null): doar poartă rotația roții. Totul de mai jos îi este copil,
        // deci se rotește odată cu el (World = Model · World(părinte)).
        _hub = AddObject("butuc", null);
        _hub.Transform.Position = new Vector3(0.0f, HubHeight, 0.0f);

        SceneObject hubBall = AddObject("capac butuc", sphere, _hub);
        hubBall.Transform.Scale = new Vector3(0.4f);
        hubBall.Tint = new Color4(0.9f, 0.9f, 0.95f, 1.0f);

        // Spițele: câte una spre fiecare cabină. Un cub cu axa lungă pe Y trebuie să arate pe direcția radială
        // (cos a, sin a); rotit cu φ în jurul lui Z, axa lui Y arată spre (−sin φ, cos φ), deci φ = a − 90°.
        // Scalarea neuniformă (subțire și lungă) stă pe forma-copil, nu pe pivot, ca să nu deformeze alți copii.
        for (int k = 0; k < CabinCount; k++)
        {
            float a = k * DegreesPerCabin;
            float rad = MathHelper.DegreesToRadians(a);
            SceneObject spoke = AddObject($"spiță {k + 1}", cube, _hub);
            spoke.Transform.Position = new Vector3(MathF.Cos(rad), MathF.Sin(rad), 0.0f) * (WheelRadius / 2.0f);
            spoke.Transform.Scale = new Vector3(0.08f, WheelRadius, 0.08f);
            spoke.Transform.Rotation = new Vector3(0.0f, 0.0f, a - 90.0f);
            spoke.Tint = new Color4(0.85f, 0.85f, 0.9f, 1.0f);
        }

        // Janta: 24 de segmente drepte, fiecare tangent la cerc. Tangenta în punctul de unghi a este (−sin a, cos a),
        // adică chiar axa Y rotită cu a, deci rotația în jurul lui Z este a.
        const int rimSegments = 24;
        float segmentLength = 2.0f * WheelRadius * MathF.Sin(MathF.PI / rimSegments) * 1.04f;   // 4% în plus: fără goluri
        for (int s = 0; s < rimSegments; s++)
        {
            float a = s * 360.0f / rimSegments;
            float rad = MathHelper.DegreesToRadians(a);
            SceneObject rim = AddObject($"jantă {s}", cube, _hub);
            rim.Transform.Position = new Vector3(MathF.Cos(rad), MathF.Sin(rad), 0.0f) * WheelRadius;
            rim.Transform.Scale = new Vector3(0.12f, segmentLength, 0.12f);
            rim.Transform.Rotation = new Vector3(0.0f, 0.0f, a);
            rim.Tint = new Color4(0.95f, 0.8f, 0.3f, 1.0f);
        }

        // Cabinele. Pivotul stă pe jantă (copilul butucului) și poartă o contra-rotație; cabina atârnă de el.
        for (int k = 0; k < CabinCount; k++)
        {
            float rad = MathHelper.DegreesToRadians(k * DegreesPerCabin);
            SceneObject pivot = AddObject($"pivot cabină {k + 1}", null, _hub);
            pivot.Transform.Position = new Vector3(MathF.Cos(rad), MathF.Sin(rad), 0.0f) * WheelRadius;
            _cabinPivots[k] = pivot;

            SceneObject hanger = AddObject($"agățătoare {k + 1}", cube, pivot);
            hanger.Transform.Position = new Vector3(0.0f, -HangLength / 2.0f, 0.0f);
            hanger.Transform.Scale = new Vector3(0.06f, HangLength, 0.06f);
            hanger.Tint = new Color4(0.8f, 0.8f, 0.85f, 1.0f);

            SceneObject cabin = AddObject($"cabina {k + 1}", cube, pivot);
            cabin.Transform.Position = new Vector3(0.0f, -HangLength - 0.3f, 0.0f);
            cabin.Transform.Scale = new Vector3(0.9f, 0.6f, 0.6f);
            cabin.Tint = ColorUtil.FromHsv(k / (float)CabinCount, 0.65f, 1.0f);
        }
    }

    // --- Actualizarea, la fiecare cadru ---------------------------------------------------------------

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        HandleInput(input);
        AdvanceWheel(dt);
        AdvanceSwing(dt);

        // Aplic starea pe obiecte. Pivotul cabinei = contra-rotația roții + legănarea: roata o rotește cu +unghi,
        // eu adaug −unghi, deci rotația netă a cabinei în lume este doar legănarea (cabina rămâne verticală).
        _hub.Transform.Rotation = new Vector3(0.0f, 0.0f, _angle);
        for (int k = 0; k < CabinCount; k++)
        {
            _cabinPivots[k].Transform.Rotation = new Vector3(0.0f, 0.0f, -_angle + _swing[k]);
        }
    }

    private void HandleInput(Input input)
    {
        if (input.WasPressed(SpeedUp)) ChangeTargetSpeed(+SpeedStep);
        if (input.WasPressed(SpeedDown)) ChangeTargetSpeed(-SpeedStep);

        if (input.WasPressed(Stop))
        {
            // Oprirea este lină: viteza țintă devine 0, iar viteza reală scade exponențial spre ea.
            _dock = null;
            _targetSpeed = 0.0f;
            ConsolePanel.PrintMessage("roata se oprește lin");
        }

        for (int k = 0; k < CabinCount; k++)
        {
            if (input.WasPressed(DockActions[k]))
            {
                StartDock(k);
            }
        }
    }

    private void ChangeTargetSpeed(float delta)
    {
        // O schimbare de viteză anulează aducerea la peron; roata continuă cu viteza pe care o avea.
        _dock = null;
        _targetSpeed = Math.Clamp(_targetSpeed + delta, -MaxTargetSpeed, MaxTargetSpeed);
        ConsolePanel.PrintMessage($"viteza țintă: {_targetSpeed:F0} °/s");
    }

    /// <summary>Pornește un Tween pe unghiul roții, astfel încât cabina <paramref name="cabin"/> să ajungă jos.</summary>
    private void StartDock(int cabin)
    {
        // Cabina k stă pe jantă la unghiul k·45° + unghiul roții. "Jos" înseamnă −90°, deci unghiul țintă
        // al roții este −90° − k·45° (modulo 360°).
        float targetModulo = -90.0f - cabin * DegreesPerCabin;

        // Drumul cel mai scurt: diferența adusă în (−180°, 180°], deci roata nu face niciodată mai mult de jumătate de tur.
        float delta = (targetModulo - _angle) % 360.0f;
        if (delta > 180.0f) delta -= 360.0f;
        else if (delta <= -180.0f) delta += 360.0f;

        // Durata crește cu distanța (cam o secundă la 90°), între 0,5 și 2,5 s; EaseInOut: pornire și oprire line.
        float duration = Math.Clamp(MathF.Abs(delta) / 90.0f, 0.5f, 2.5f);
        _dock = new Tween(new Vector3(_angle, 0.0f, 0.0f), new Vector3(_angle + delta, 0.0f, 0.0f),
                          duration, Easing.EaseInOut);
        _dockCabin = cabin;
        _targetSpeed = 0.0f;
        ConsolePanel.PrintMessage($"cabina {cabin + 1} coboară la peron ({delta:F0}° în {duration:F1} s)");
    }

    private void AdvanceWheel(float dt)
    {
        float oldAngle = _angle;

        if (_dock != null)
        {
            // Aducerea la peron: Tween-ul dă unghiul, iar viteza o deduc din diferența de unghi (o folosesc la legănare
            // și ca roata să continue cu ea dacă anulez Tween-ul).
            _dock.Update(dt);
            _angle = _dock.Value.X;
            if (dt > 0.0f) _speed = (_angle - oldAngle) / dt;

            if (_dock.IsFinished)
            {
                _angle = _dock.To.X % 360.0f;
                _speed = 0.0f;
                _targetSpeed = 0.0f;
                ConsolePanel.PrintMessage($"cabina {_dockCabin + 1} este la peron");
                _dock = null;
            }
        }
        else
        {
            // v ← v + (v_țintă − v) · (1 − e^(−k·dt)). Fracțiunea 1 − e^(−k·dt) face ca după o secundă să se
            // parcurgă aceeași parte din diferență, indiferent de câte cadre au fost (spre deosebire de v += (țintă − v)·c,
            // care depinde de numărul de cadre pe secundă).
            _speed += (_targetSpeed - _speed) * (1.0f - MathF.Exp(-SpeedSmoothing * dt));
            _angle = (_angle + _speed * dt) % 360.0f;
        }

        // Accelerația unghiulară (°/s²) din variația vitezei; cu dt = 0 (pauză) nu o actualizez.
        if (dt > 0.0f)
        {
            _acceleration = (_speed - _previousSpeed) / dt;
            _previousSpeed = _speed;
        }
    }

    /// <summary>
    /// Bonus: fiecare cabină este un pendul amortizat (un resort): s'' = −K·s − C·s' + forță.
    /// Forța vine din accelerația pivotului: componenta lui orizontală este −α·R·sin(ψ), unde ψ este unghiul cabinei
    /// pe roată, iar cabina rămâne în urmă cu α·R·sin(ψ) / L. Integrarea este Euler semi-implicită (întâi viteza).
    /// </summary>
    private void AdvanceSwing(float dt)
    {
        if (dt <= 0.0f) return;

        for (int k = 0; k < CabinCount; k++)
        {
            float psi = MathHelper.DegreesToRadians(k * DegreesPerCabin + _angle);
            float drive = SwingGain * _acceleration * (WheelRadius / HangLength) * MathF.Sin(psi);

            float acceleration = -SwingStiffness * _swing[k] - SwingDamping * _swingVelocity[k] + drive;
            _swingVelocity[k] += acceleration * dt;
            _swing[k] += _swingVelocity[k] * dt;
            _swing[k] = Math.Clamp(_swing[k], -MaxSwing, MaxSwing);
        }
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Roata          : unghi {_angle,7:F1}°   viteză {_speed,6:F1} °/s   țintă {_targetSpeed,6:F1} °/s";
        yield return $"Accelerație    : {_acceleration,7:F1} °/s²   mod: {(_dock != null ? $"peron, cabina {_dockCabin + 1} ({_dock.Progress:P0})" : "liber")}";
        yield return $"Legănare (°)   : {string.Join(" ", _swing.Select(s => s.ToString("F1")))}";
    }
}
