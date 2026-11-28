#version 330 core

// P5: paleta cosinus (Inigo Quilez): o singura formula, patru vectori, o infinitate de palete.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform vec3 uA;          // luminozitatea medie a fiecarui canal (r, g, b)
uniform vec3 uB;          // amplitudinea (cat de mult variaza canalul)
uniform vec3 uC;          // frecventa (de cate ori se repeta canalul cand t creste cu 1)
uniform vec3 uD;          // faza (decalajul canalelor intre ele)
uniform float uRepeat;    // de cate ori se repeta paleta de la polul sud la polul nord
uniform float uSpeed;     // viteza de "curgere" a culorilor

out vec4 FragColor;

vec3 palette(float t)
{
    // TODO 7.6 (a): paleta cosinus: culoare(t) = a + b * cos(2 * pi * (c * t + d)).
    // Toti cei patru parametri sunt vec3 (cate o valoare pe canal r, g, b), iar operatiile GLSL cu vec3 se fac pe
    // componente: un singur rand calculeaza trei cosinusuri deodata. 6.2831853 = 2 * pi.
    //
    // INTREBARE (P5): ce vector al paletei (a, b, c sau d) trebuie schimbat ca un canal sa se repete de doua ori
    //                 mai des decat celelalte?
    // RASPUNS: vectorul c (frecventa): c = de cate ori se repeta canalul cand t creste cu 1. Dublez componenta
    //   canalului dorit, de exemplu c = (2.0, 1.0, 1.0) face canalul rosu sa parcurga doua perioade cat celelalte una.
    //   (a este luminozitatea medie, b amplitudinea, d decalajul de faza dintre canale: nu schimba numarul de repetari.)
    return uA + uB * cos(6.2831853 * (uC * t + uD));
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    // TODO 7.6 (b): t creste de la polul sud la polul nord (vUV.y * uRepeat) si curge in timp (uTime * uSpeed).
    //
    // INTREBARE (P5): de ce coboara benzile spre polul sud, desi t creste in timp?
    // RASPUNS: culoarea unui pixel depinde de t-ul LUI: t = vUV.y * uRepeat + uTime * uSpeed. Cand timpul trece, t
    //   creste in fiecare pixel, deci un pixel arata culoarea care, mai devreme, se afla la un v mai MARE
    //   (v' = v + uTime * uSpeed / uRepeat). Cu alte cuvinte, culoarea de la un v mai mare "ajunge" in locul pixelului,
    //   deci modelul se muta spre v mai mic, adica in jos, spre polul sud. Este ca la unde: sin(x + t) se deplaseaza
    //   spre x negativ. Cu minus in loc de plus, benzile ar urca spre polul nord.
    float t = vUV.y * uRepeat + uTime * uSpeed;
    vec3 color = palette(t);
    FragColor = vec4(color * vColor, 1.0);
}
