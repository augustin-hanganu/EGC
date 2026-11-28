namespace Egc;

/// <summary>Funcție de easing: primește progresul t ∈ [0, 1] și întoarce progresul "modelat".</summary>
public delegate float EasingFunction(float t);

/// <summary>
/// NOU: funcțiile de easing (secțiunea 3). Toate pornesc din 0 și ajung în 1, deci animația
/// începe și se termină în aceleași puncte; diferă doar viteza pe drum.
/// </summary>
public static class Easing
{
    /// <summary>Interpolarea liniară: a pentru t = 0, b pentru t = 1, mijlocul pentru t = 0.5.</summary>
    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    /// <summary>Viteză constantă.</summary>
    public static float Linear(float t) => t;

    /// <summary>Pornește încet și accelerează. Exemplu complet.</summary>
    public static float EaseIn(float t) => t * t;

    /// <summary>Pornește repede și frânează la sosire.</summary>
    public static float EaseOut(float t)
    {
        // TODO 6.2 (a): 1 − (1 − t)², adică EaseIn "întoarsă": viteza e mare la început (curba urcă abrupt)
        // și scade spre 0 la t = 1, deci obiectul frânează la sosire.
        float inverse = 1.0f - t;
        return 1.0f - inverse * inverse;
    }

    /// <summary>Pornește încet, accelerează, apoi frânează la sosire.</summary>
    public static float EaseInOut(float t)
    {
        // TODO 6.2 (a): t² · (3 − 2t) (smoothstep). Viteza este mică la ambele capete și maximă la mijloc;
        // verificare: pentru t = 0 → 0, t = 0,5 → 0,5, t = 1 → 1.
        return t * t * (3.0f - 2.0f * t);
    }

    /// <summary>Toate funcțiile, cu nume (pentru scena laboratorului și pentru meniuri).</summary>
    public static readonly (string Name, EasingFunction Function)[] All =
    {
        ("Linear", Linear),
        ("EaseIn", EaseIn),
        ("EaseOut", EaseOut),
        ("EaseInOut", EaseInOut),
    };
}
