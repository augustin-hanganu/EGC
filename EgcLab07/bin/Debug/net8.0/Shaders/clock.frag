#version 330 core

// TEMA, varianta A: ceasul analogic, desenat INTEGRAL de acest shader, pe un singur dreptunghi (Quad).
// Tot desenul (cadran, rama, 60 de gradatii, trei ace) este calculat din coordonatele UV;
// din C# vin doar numere (unghiurile acelor, tema zi / noapte, culorile, grosimile).
// Fragmentele din afara cadranului au alfa 0 (materialul este transparent).

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;          // tasta U: afiseaza coordonatele UV (rosu = u, verde = v)

uniform float uHourAngle;      // unghiul acului orar, in grade, de la ora 12, in sensul acelor
uniform float uMinuteAngle;    // la fel, pentru minutar
uniform float uSecondAngle;    // la fel, pentru secundar (sare o data pe secunda)
uniform float uNight;          // tema: 0 = zi, 1 = noapte (tranzitie Tween, 0..1)

uniform vec3 uDayDial;         // culoarea cadranului, ziua
uniform vec3 uNightDial;       // culoarea cadranului, noaptea
uniform vec3 uDayInk;          // culoarea ramei, gradatiilor si acelor, ziua
uniform vec3 uNightInk;        // la fel, noaptea
uniform vec3 uAccent;          // culoarea secundarului si a capacului din centru

uniform vec2 uTickLength;      // x = lungimea gradatiei mici, y = lungimea gradatiei de ora (unitati ale cadranului)
uniform float uHandWidth;      // jumatate din grosimea orarului (minutarul si secundarul sunt mai subtiri)
uniform float uRimWidth;       // grosimea ramei
uniform int uMarkEvery;        // fiecare a n-a gradatie este mai lunga si mai groasa (implicit 5 = orele)

out vec4 FragColor;

const float PI = 3.14159265;
const float DIAL_RADIUS = 0.96;   // raza cadranului; panoul merge pana la 1.0 (loc pentru marginea neteda)

// Acoperirea (0..1) data de o distanta cu semn d (negativa in interior): margine neteda, de ~1 pixel.
float coverage(float d, float aa)
{
    return 1.0 - smoothstep(-aa, aa, d);
}

// Distanta de la punctul p la segmentul a-b (functia "de 4 randuri" din Referinte, distante 2D).
float sdSegment(vec2 p, vec2 a, vec2 b)
{
    vec2 pa = p - a;
    vec2 ba = b - a;
    float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);   // proiectia pe segment, limitata la capete
    return length(pa - ba * h);
}

// Distanta cu semn pana la un dreptunghi centrat in origine, cu jumatatile laturilor halfSize.
float sdBox(vec2 p, vec2 halfSize)
{
    vec2 e = abs(p) - halfSize;
    return length(max(e, 0.0)) + min(max(e.x, e.y), 0.0);
}

// Directia unui ac cu unghiul dat in grade, masurat de la ora 12 in sensul acelor: (sin, cos).
vec2 direction(float degrees)
{
    float a = radians(degrees);
    return vec2(sin(a), cos(a));
}

void main()
{
    // Derivatele (fwidth) se calculeaza inainte de orice ramificatie: cat inseamna un pixel in unitati ale cadranului.
    vec2 p = (vUV - 0.5) * 2.0;            // coordonate in [-1, 1], originea in centrul cadranului
    float aa = fwidth(p.x) * 0.75 + 1e-5;  // jumatatea latimii marginii netede (~1,5 pixeli in total)

    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    float r = length(p);

    // Tema: zi / noapte, amestecata cu uNight (valoare intre 0 si 1, nu un if: tranzitia este lina).
    vec3 dial = mix(uDayDial, uNightDial, uNight);
    vec3 ink = mix(uDayInk, uNightInk, uNight);
    dial *= 1.0 - 0.12 * r * r;            // o usoara umbrire spre margine, ca sa nu para plat

    // 1. Cadranul: un disc. In afara lui alfa = 0.
    float cDisk = coverage(r - DIAL_RADIUS, aa);

    // 2. Rama: un inel la marginea cadranului, de grosime uRimWidth.
    float rimMid = DIAL_RADIUS - 0.5 * uRimWidth;
    float cRim = coverage(abs(r - rimMid) - 0.5 * uRimWidth, aa);

    // 3. Cele 60 de gradatii. atan(x, y) da unghiul de la ora 12 in sensul acelor, in (-PI, PI].
    //    Impart cercul in 60 de sectoare; k = sectorul cel mai apropiat, da = deviatia de la centrul lui.
    float a = atan(p.x, p.y);
    float sector = 2.0 * PI / 60.0;
    float k = round(a / sector);
    float da = a - k * sector;

    // Gradatie "de ora" daca indicele ei (0..59) se imparte la uMarkEvery. mod are mereu rezultat >= 0 in GLSL.
    float index = mod(k, 60.0);
    float major = 1.0 - step(0.5, mod(index, float(max(uMarkEvery, 1))));

    float tickLen = mix(uTickLength.x, uTickLength.y, major);   // gradatiile de ora sunt mai lungi
    float tickHalfWidth = mix(0.006, 0.014, major);             // si mai groase
    float tickOuter = DIAL_RADIUS - uRimWidth - 0.015;
    // Un dreptunghi in coordonate locale: x = distanta laterala fata de raza gradatiei, y = distanta pe raza.
    vec2 local = vec2(r * sin(da), r - (tickOuter - 0.5 * tickLen));
    float cTick = coverage(sdBox(local, vec2(tickHalfWidth, 0.5 * tickLen)), aa);

    // 4. Acele: segmente cu capete rotunjite (distanta pana la segment, minus semigrosimea).
    vec2 hourDir = direction(uHourAngle);
    vec2 minuteDir = direction(uMinuteAngle);
    vec2 secondDir = direction(uSecondAngle);

    float cHour = coverage(sdSegment(p, -0.08 * hourDir, 0.50 * hourDir) - uHandWidth, aa);
    float cMinute = coverage(sdSegment(p, -0.10 * minuteDir, 0.74 * minuteDir) - uHandWidth * 0.7, aa);
    float cSecond = coverage(sdSegment(p, -0.18 * secondDir, 0.86 * secondDir) - uHandWidth * 0.25, aa);

    // 5. Capacul din centru.
    float cCap = coverage(r - 0.055, aa);

    // Compunerea, de jos in sus: cadran, rama, gradatii, ace (secundarul deasupra), capac.
    vec3 color = dial;
    color = mix(color, ink, cRim);
    color = mix(color, ink, cTick);
    color = mix(color, ink, cHour);
    color = mix(color, ink, cMinute);
    color = mix(color, uAccent, cSecond);
    color = mix(color, uAccent, cCap);

    FragColor = vec4(color * vColor, cDisk);
}
