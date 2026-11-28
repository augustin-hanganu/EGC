#version 330 core

// P4: un disc cu margine neteda si unde concentrice animate.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;           // timpul de joc, in secunde (se opreste in pauza)
uniform vec2 uCenter;          // centrul discului, in coordonate UV
uniform float uRadius;         // raza discului, in coordonate UV
uniform float uSoftness;       // latimea marginii netede
uniform float uFrequency;      // cate unde pe unitatea de distanta
uniform float uSpeed;          // viteza undelor
uniform vec3 uColorInside;     // culoarea undelor
uniform vec3 uColorOutside;    // culoarea din afara discului

out vec4 FragColor;

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    // Distanta fragmentului fata de centrul discului (0 in centru, ~0.5 la marginea panoului).
    float d = distance(vUV, uCenter);

    // TODO 7.5 (a): discul (sectiunea 6.2). inside = 1 in interior, 0 in afara.
    // Varianta cu margine DURA (am incercat-o prima): float inside = step(d, uRadius);
    //   fiecare pixel e complet in disc sau complet in afara, deci marginea are trepte (aliasing).
    // Varianta cu margine NEteda: smoothstep trece de la 0 la 1 pe latimea 2 * uSoftness, in jurul razei.
    //   smoothstep este 0 sub e0 si 1 peste e1, deci scad din 1 ca sa obtin 1 in interior (d mic).
    //   uSoftness trebuie sa fie strict pozitiv (minimul parametrului este 0.001): cu e0 >= e1 rezultatul este nedefinit.
    float inside = 1.0 - smoothstep(uRadius - uSoftness, uRadius + uSoftness, d);

    // TODO 7.5 (b): undele (sectiunea 6.3): o sinusoida a distantei, deplasata in timp, adusa din [-1, 1] in [0, 1].
    // uTime este timpul de JOC (se opreste in pauza). 6.2831853 = 2 * pi: o perioada completa pe unitatea (d * uFrequency).
    //
    // INTREBARE (P4): ce se schimba daca inlocuiesc d * uFrequency - uTime * ... cu d * uFrequency + uTime * ...?
    // RASPUNS: o creasta a undei este acolo unde argumentul sinusului este constant. Cu minus, cand uTime creste,
    //   d trebuie sa creasca si el ca argumentul sa ramana la fel, deci crestele se departeaza de centru (undele
    //   "pleaca" din centru). Cu plus, d trebuie sa SCADA pe masura ce trece timpul, deci crestele se apropie de centru
    //   (undele "vin" spre centru). Forma inelelor ramane aceeasi, se inverseaza doar sensul miscarii.
    //
    // INTREBARE (P4, partea a doua): dar daca inlocuiesc distance(vUV, uCenter) cu abs(vUV.x - uCenter.x)?
    // RASPUNS: abs(vUV.x - uCenter.x) este distanta pana la dreapta verticala x = uCenter.x, nu pana la un punct.
    //   Punctele cu aceeasi valoare nu mai formeaza cercuri, ci doua drepte verticale (una in stanga, una in dreapta).
    //   Discul devine o BANDA verticala (|x - cx| < raza) pe toata inaltimea panoului, iar inelele devin dungi
    //   verticale simetrice fata de centru, care se departeaza de el lateral. Distanta nu mai depinde de vUV.y.
    float wave = 0.5 + 0.5 * sin(6.2831853 * (d * uFrequency - uTime * uSpeed * 0.25));

    vec3 ringColor = mix(uColorInside * 0.35, uColorInside, wave);
    vec3 color = mix(uColorOutside, ringColor, inside);
    FragColor = vec4(color * vColor, 1.0);
}
