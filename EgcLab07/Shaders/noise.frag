#version 330 core

// P6* (facultativ): zgomotul "valoare" (value noise) si marmura.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;
uniform float uTime;
uniform vec3 uColorA;        // culoarea de baza a marmurei
uniform vec3 uColorB;        // culoarea vinelor
uniform float uScale;        // marimea "granulelor" zgomotului
uniform float uTurbulence;   // cat de mult deformeaza zgomotul vinele

out vec4 FragColor;

// Un numar pseudo-aleator in [0, 1), acelasi de fiecare data pentru acelasi punct p.
float hash(vec2 p)
{
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

// Zgomotul: valori aleatoare in colturile unei grile, interpolate lin intre ele.
float valueNoise(vec2 p)
{
    // TODO 7.7 (a): zgomotul valoare (sectiunea 7.2).
    vec2 i = floor(p);   // indicele celulei
    vec2 f = fract(p);   // pozitia in celula, in [0, 1)

    // Valorile "aleatoare" din cele patru colturi ale celulei. Vecinii folosesc aceleasi colturi comune, deci
    // valorile se potrivesc la marginea dintre celule (nu apar salturi).
    float a = hash(i);
    float b = hash(i + vec2(1.0, 0.0));
    float c = hash(i + vec2(0.0, 1.0));
    float d = hash(i + vec2(1.0, 1.0));

    // Curba f * f * (3 - 2f) este EaseInOut din laboratorul 6: interpolarea porneste si se opreste lin,
    // deci derivata este 0 la marginile celulei si nu se vad muchii intre celule.
    vec2 u = f * f * (3.0 - 2.0 * f);

    // Interpolare bilineara: pe x intre colturile de jos (a, b) si de sus (c, d), apoi pe y intre rezultate.
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

// "Fractal Brownian motion": 5 straturi (octave) de zgomot, fiecare de doua ori mai fin si mai slab.
float fbm(vec2 p)
{
    float sum = 0.0;
    float amplitude = 0.5;
    for (int i = 0; i < 5; i++)
    {
        sum += amplitude * valueNoise(p);
        p *= 2.0;
        amplitude *= 0.5;
    }
    return sum;
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec2 p = vUV * uScale + vec2(uTime * 0.05, 0.0);

    // TODO 7.7 (b): marmura = dungi sinusoidale deformate de zgomot.
    // Cu uTurbulence = 0 raman dungi drepte (sin(p.x * 3)); fbm(p) muta fiecare punct al dungilor, deci vinele
    // devin ondulate si, la valori mari, incalcite.
    float veins = 0.5 + 0.5 * sin(p.x * 3.0 + uTurbulence * fbm(p));
    // 1 - veins este 1 exact pe linia vinei; ridicat la puterea 3, valorile mici se micsoreaza mai repede,
    // deci raman vine subtiri si intense.
    float m = pow(1.0 - veins, 3.0);
    vec3 color = mix(uColorA, uColorB, m);
    FragColor = vec4(color * vColor, 1.0);
}
