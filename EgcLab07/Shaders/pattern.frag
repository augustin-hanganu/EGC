#version 330 core

// P3: modele repetitive. Coordonatele UV se inmultesc cu uScale, deci pe panou
// incap uScale "celule"; fiecare functie intoarce 0 (culoarea A) sau 1 (culoarea B).

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform vec3 uColorA;
uniform vec3 uColorB;
uniform int uPattern;       // 0 = dungi, 1 = tabla de sah, 2 = grila
uniform float uScale;       // cate celule pe latura panoului
uniform float uLineWidth;   // grosimea liniilor grilei, ca fractiune din celula

out vec4 FragColor;

// Dungi verticale: jumatate din fiecare celula A, jumatate B.
float stripes(vec2 p)
{
    // TODO 7.4 (a): fract(p.x) este pozitia in celula, in [0, 1), la fel in toate celulele.
    // step(0.5, x) da 0 sub 0.5 si 1 de la 0.5 in sus: prima jumatate A, a doua B.
    //
    // INTREBARE (P3): cu uScale = 20 si dungile active, de ce unele dungi par mai groase decat altele?
    // RASPUNS: step() are o margine DURA: fiecare pixel este fie complet A, fie complet B, dupa cum centrul
    //   lui cade in prima sau in a doua jumatate a celulei. Cu uScale = 20, o jumatate de celula are doar cativa pixeli
    //   (de exemplu 4,6 pixeli pe un panou de ~185 pixeli latime), deci latimea nu este un numar intreg de pixeli.
    //   Marginile dungilor cad la pozitii diferite in interiorul pixelilor, asa ca unele dungi ocupa 4 pixeli, altele
    //   5, iar ochiul le vede inegale (aliasing, uneori si modele moire). Este aceeasi problema ca la marginea
    //   discului din sectiunea 6.2. Solutia: margine neteda, cu smoothstep pe o latime de ~1 pixel (fwidth(p.x)).
    return step(0.5, fract(p.x));
}

// Tabla de sah: celulele alterneaza pe ambele axe.
float checker(vec2 p)
{
    // TODO 7.4 (b): floor(p) = indicii celulei (coloana, randul). Suma lor este para sau impara;
    // mod(suma, 2.0) da 0 sau 1, deci celulele vecine au mereu valori diferite (tabla de sah).
    // In GLSL mod are semnul impartitorului (mod(-1.0, 2.0) = 1.0), deci merge corect si pentru indici negativi.
    return mod(floor(p.x) + floor(p.y), 2.0);
}

// Grila: linii subtiri la marginea stanga si la marginea de jos a fiecarei celule.
float gridLines(vec2 p)
{
    // TODO 7.4 (c): f = pozitia in celula. Punctul este pe o linie daca f.x < uLineWidth SAU f.y < uLineWidth.
    // step(uLineWidth, f.x) este 1 in afara liniei verticale si 0 pe ea (la fel pentru y). Produsul lor este 1 doar
    // in afara AMBELOR linii, deci 1 - produs este 1 pe orice linie. Fara if: o singura formula aritmetica,
    // mai simpla pentru placa video decat o ramificatie.
    vec2 f = fract(p);
    return 1.0 - step(uLineWidth, f.x) * step(uLineWidth, f.y);
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = vUV * uScale;
    float m;
    if (uPattern == 0)
        m = stripes(p);
    else if (uPattern == 1)
        m = checker(p);
    else
        m = gridLines(p);

    vec3 color = mix(uColorA, uColorB, m);
    FragColor = vec4(color * vColor, 1.0);
}
