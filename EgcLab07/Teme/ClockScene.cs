// Varianta A: ceasul
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// TEMA, varianta A: ceasul analogic. Tot desenul (cadran, rama, 60 de gradații, trei ace) este calculat de
/// fragment shader-ul clock.frag, pe un singur dreptunghi (Quad). C# calculează doar valori și le trimite ca uniforme:
/// unghiurile acelor (din timpul de joc), tema zi / noapte (un Tween pe uNight), culorile și grosimile.
/// Secundarul „sare” o dată pe secundă, cu o mișcare scurtă EaseOut. Space trece lin între tema de zi și cea de noapte.
/// Toate animațiile folosesc doar dt (timpul de joc): pauza, scara timpului și blocarea simulată merg și aici.
/// </summary>
public sealed class ClockScene : Scene
{
    private const string ToggleTheme = "ceas: tema zi / noapte (lin)";

    private const float SecondJumpDuration = 0.25f;   // cât durează „săritura” secundarului, în secunde
    private const float ThemeDuration = 1.2f;         // cât durează trecerea zi <-> noapte

    private Material _clock = null!;

    // Tranziția zi / noapte: un Tween pe Vector3, din care folosesc doar componenta X (valoarea lui uNight).
    private Tween _night = null!;
    private bool _isNight;

    // Ora simulată, în secunde de la miezul nopții. O pornesc de la ora sistemului și o fac să curgă cu dt
    // (timpul de joc), nu cu ceasul real: în pauză ceasul stă, la [ încetinește, la ] merge mai repede.
    private double _seconds;

    private float _hourAngle, _minuteAngle, _secondAngle;   // grade, de la ora 12, în sensul acelor

    public override string Name => "ceas";

    public override IEnumerable<string> ActionNames => new[] { ToggleTheme };

    public override string Status => $"{TimeText()} | {(_isNight ? "noapte" : "zi")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 2.2f, 7.0f);
        CameraTarget = new Vector3(0.0f, 2.2f, 0.0f);

        // Tasta se leagă DOAR prin acțiune; restul scenei nu citește niciodată direct din KeyboardState.
        input.Bind(ToggleTheme, Keys.Space);

        Mesh quad = AddMesh(Shapes.Quad(3.6f, 3.6f));
        Mesh cube = AddMesh(Shapes.ShadedCube());

        // Un perete în spatele ceasului: se vede prin colțurile transparente ale dreptunghiului.
        SceneObject wall = AddObject("perete", cube);
        wall.Transform.Position = new Vector3(0.0f, 2.2f, -0.12f);
        wall.Transform.Scale = new Vector3(4.6f, 4.6f, 0.1f);
        wall.Tint = new Color4(0.38f, 0.42f, 0.52f, 1.0f);

        // Materialul ceasului. Param = uniformă reglabilă cu săgețile (↑ ↓ alegere, ← → valoare).
        _clock = AddMaterial("ceas", "procedural.vert", "clock.frag")
            .Param("uHandWidth", 0.01f, 0.05f, 0.028f)    // float
            .Param("uRimWidth", 0.02f, 0.15f, 0.06f)      // float
            .Param("uMarkEvery", 1, 15, 5);               // int: fiecare a n-a gradație este „de ora”
        _clock.Transparent = true;                        // în afara cadranului alfa = 0: se vede peretele

        // Culorile temelor (vec3), mărimea gradațiilor (vec2). Valorile care se schimbă (unghiurile, uNight)
        // se trimit la fiecare cadru, în Update.
        _clock.Uniforms.Set("uDayDial", new Vector3(0.96f, 0.94f, 0.88f));
        _clock.Uniforms.Set("uNightDial", new Vector3(0.06f, 0.08f, 0.15f));
        _clock.Uniforms.Set("uDayInk", new Vector3(0.12f, 0.13f, 0.18f));
        _clock.Uniforms.Set("uNightInk", new Vector3(0.85f, 0.88f, 0.96f));
        _clock.Uniforms.Set("uAccent", new Vector3(0.90f, 0.20f, 0.15f));
        _clock.Uniforms.Set("uTickLength", new Vector2(0.05f, 0.11f));

        AddObject("ceas", quad, _clock).Transform.Position = new Vector3(0.0f, 2.2f, 0.0f);

        _night = new Tween(Vector3.Zero, Vector3.Zero, ThemeDuration, Easing.EaseInOut);
        _seconds = DateTime.Now.TimeOfDay.TotalSeconds;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Ora curge cu timpul de joc (double: pe parcursul unei zile precizia lui float ar fi prea mică).
        _seconds += dt;

        // Space pornește tranziția: tween-ul pleacă din valoarea curentă spre 0 (zi) sau 1 (noapte),
        // deci o apăsare în timpul tranziției o inversează lin, fără salt.
        if (input.WasPressed(ToggleTheme))
        {
            _isNight = !_isNight;
            _night.GoTo(new Vector3(_isNight ? 1.0f : 0.0f, 0.0f, 0.0f), ThemeDuration);
            ConsolePanel.PrintMessage($"tema: {(_isNight ? "noapte" : "zi")}");
        }
        _night.Update(dt);

        // Unghiurile acelor, din ora simulată. Orarul face un tur în 12 h (43200 s), minutarul într-o oră.
        double day = _seconds % 86400.0;
        _hourAngle = (float)(day % 43200.0 / 43200.0 * 360.0);
        _minuteAngle = (float)(day % 3600.0 / 3600.0 * 360.0);

        // Secundarul: stă pe o secundă întreagă, iar la fiecare secundă nouă „sare” spre următoarea poziție în
        // SecondJumpDuration secunde, cu EaseOut (pornește repede, frânează la capăt). La frac = 0 unghiul este
        // chiar capătul săriturii anterioare, deci mișcarea este continuă.
        double whole = Math.Floor(day);
        float frac = (float)(day - whole);
        float jump = Easing.EaseOut(MathF.Min(frac / SecondJumpDuration, 1.0f));
        _secondAngle = (float)(whole % 60.0 + jump) * 6.0f;   // 360° / 60 s = 6° pe secundă

        // Trimit valorile care se schimbă, LA FIECARE CADRU (Set doar le reține; Apply le trimite la desenare).
        _clock.Uniforms.Set("uHourAngle", _hourAngle);
        _clock.Uniforms.Set("uMinuteAngle", _minuteAngle);
        _clock.Uniforms.Set("uSecondAngle", _secondAngle);
        _clock.Uniforms.Set("uNight", _night.Value.X);
    }

    private string TimeText()
    {
        TimeSpan t = TimeSpan.FromSeconds(_seconds % 86400.0);
        return $"{t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Ora simulată   : {TimeText()}   tema: {(_isNight ? "noapte" : "zi")}   uNight = {_night.Value.X:F2}";
        yield return $"Unghiurile acelor: oră {_hourAngle:F1}°   minut {_minuteAngle:F1}°   secundă {_secondAngle:F1}°";
    }
}
