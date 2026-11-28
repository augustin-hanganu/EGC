using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// NOU: o pistă de cadre-cheie (secțiunea 4): o listă de valori-cheie, la intervale EGALE de timp
/// (SecondsPerKey). Între două chei valoarea se interpolează. După ultima cheie pista revine
/// la prima și o ia de la capăt (bucla se închide singură).
/// </summary>
public sealed class KeyframeTrack
{
    private readonly List<Vector3> _keys = new();

    /// <summary>Timpul dintre două chei consecutive, în secunde.</summary>
    public float SecondsPerKey { get; }

    /// <summary>Easing-ul aplicat între două chei (implicit liniar).</summary>
    public EasingFunction Ease = Easing.Linear;

    public KeyframeTrack(float secondsPerKey)
    {
        SecondsPerKey = MathF.Max(secondsPerKey, 0.001f);
    }

    public int Count => _keys.Count;
    public IReadOnlyList<Vector3> Keys => _keys;

    /// <summary>Durata unui tur complet (inclusiv drumul de la ultima cheie înapoi la prima).</summary>
    public float Duration => _keys.Count * SecondsPerKey;

    /// <summary>Adaugă o cheie la sfârșitul pistei.</summary>
    public KeyframeTrack Add(Vector3 value)
    {
        _keys.Add(value);
        return this;   // permite scrierea în lanț: track.Add(...).Add(...)
    }

    public void Clear() => _keys.Clear();

    /// <summary>Valoarea pistei la momentul <paramref name="time"/> (în secunde).</summary>
    public Vector3 Sample(float time)
    {
        if (_keys.Count == 0) return Vector3.Zero;
        if (_keys.Count == 1) return _keys[0];

        // TODO 6.3 (secțiunea 4.2).
        // 1. Câte intervale de timp au trecut. Cu % aduc poziția în [0, Count), deci după ultima cheie
        //    o iau de la capăt (bucla). Dacă time ar fi negativ, % ar da un rezultat negativ, de aceea îl corectez.
        float position = time / SecondsPerKey % _keys.Count;
        if (position < 0.0f) position += _keys.Count;

        // 2. Între ce chei sunt: partea întreagă = cheia de plecare, partea fracționară = fracțiunea parcursă.
        //    Min protejează împotriva rotunjirii float-ului (position ar putea ajunge exact la Count).
        int i = Math.Min((int)MathF.Floor(position), _keys.Count - 1);
        float u = position - i;

        // 3. Cheia următoare este (i + 1) % Count: după ultima urmează din nou prima, deci bucla se închide singură.
        //    Easing-ul se aplică pe u (fracțiunea dintre DOUĂ chei), nu pe timpul întregii piste.
        int next = (i + 1) % _keys.Count;
        return Vector3.Lerp(_keys[i], _keys[next], Ease(u));
    }
}
