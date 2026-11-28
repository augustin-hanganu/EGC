namespace Egc;

/// <summary>
/// NOU: ceasul aplicației (secțiunea 2). Primește la fiecare cadru timpul REAL scurs
/// (args.Time din OnUpdateFrame) și calculează timpul de JOC (DeltaTime, TotalTime),
/// pe care îl folosesc animațiile: poate fi pus pe pauză, încetinit sau accelerat.
/// </summary>
public sealed class Clock
{
    /// <summary>Cel mai mare pas de timp acceptat, în secunde (vezi secțiunea 2.2).</summary>
    public const float MaxDelta = 0.1f;

    public const float MinScale = 0.125f;
    public const float MaxScale = 4.0f;

    /// <summary>Timpul real scurs de la cadrul anterior, în secunde (nemodificat).</summary>
    public float RealDeltaTime { get; private set; }

    /// <summary>Timpul de joc scurs de la cadrul anterior: limitat, scalat, 0 în pauză.</summary>
    public float DeltaTime { get; private set; }

    /// <summary>Timpul de joc total, în secunde (se oprește în pauză).</summary>
    public double TotalTime { get; private set; }

    /// <summary>Scara timpului: 1 = normal, 0.5 = de două ori mai încet, 2 = de două ori mai repede.</summary>
    public float TimeScale { get; private set; } = 1.0f;

    public bool Paused { get; set; }

    /// <summary>Apelată O DATĂ pe cadru, la începutul lui Game.OnUpdateFrame.</summary>
    public void Tick(double realSeconds)
    {
        RealDeltaTime = (float)realSeconds;

        // TODO 6.1: timpul de joc.
        // 1. Limitez pasul real la MaxDelta. După o blocare (fereastra trasă cu mouse-ul, un fișier mare
        //    încărcat) primesc un Δt de ~0,5 s; nu vreau ca jocul să facă dintr-odată un salt de 0,5 s.
        float limited = MathF.Min(RealDeltaTime, MaxDelta);

        // 2. În pauză pasul de joc este 0 (nimic nu se mișcă), altfel pasul limitat × scara timpului.
        //    Doar aici se întâmplă pauza și slow motion-ul; toate animațiile primesc DeltaTime, deci li se aplică automat.
        DeltaTime = Paused ? 0.0f : limited * TimeScale;

        // ÎNTREBARE (P1): ce s-ar întâmpla cu un obiect care cade sub gravitație, dacă pasul nu ar fi limitat?
        // RĂSPUNS: după o blocare de 0,5 s, integrarea ar face dintr-un singur pas v ← v − g·dt și y ← y + v·dt cu dt = 0,5 s.
        //   Viteza ar crește brusc cu g·0,5 (cu g = 20, +10 u/s dintr-odată), iar poziția ar avansa cu v·0,5, adică
        //   obiectul ar sări mulți metri într-un singur cadru. La viteze mari ar putea trece prin podea sau prin
        //   un perete fără să-l "atingă" (nu se testează decât poziția de la sfârșitul pasului), iar mișcarea
        //   s-ar zmuci. Cu MaxDelta = 0,1 s, după blocare jocul "pierde" puțin timp, dar rămâne coerent.

        TotalTime += DeltaTime;
    }

    /// <summary>Înmulțește scara timpului cu <paramref name="factor"/> (de exemplu 2 sau 0.5), între limite.</summary>
    public void ChangeScale(float factor)
    {
        TimeScale = Math.Clamp(TimeScale * factor, MinScale, MaxScale);
    }

    public void ResetScale() => TimeScale = 1.0f;
}
