#version 330 core

// P2: degradeul intre doua culori, dupa o directie data de un unghi.

in vec3 vColor;
in vec2 vUV;

uniform bool uShowUV;     // tasta U: afiseaza coordonatele UV (rosu = u, verde = v)
uniform vec3 uColorA;     // culoarea de la inceputul degradeului
uniform vec3 uColorB;     // culoarea de la sfarsitul degradeului
uniform float uAngle;     // directia degradeului, in grade (0 = de la stanga la dreapta, 90 = de jos in sus)
uniform int uSteps;       // 0 = degrade continuu; n >= 2 = n trepte de culoare

out vec4 FragColor;

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    // TODO 7.3 (a): degradeul dupa directia uAngle (sectiunea 5.2).

    // 1. Directia degradeului, ca vector unitate. Unghiul vine in grade, iar sin/cos cer radiani: radians().
    vec2 dir = vec2(cos(radians(uAngle)), sin(radians(uAngle)));

    // 2. Fractiunea t: proiectez punctul pe directie. Scad 0.5 ca sa ma raportez la centrul panoului
    //    (degradeul se roteste in jurul centrului), apoi adaug 0.5 ca centrul sa aiba t = 0.5.
    //    clamp tine t in [0, 1], altfel mix ar extrapola culorile in colturi.
    float t = clamp(dot(vUV - 0.5, dir) + 0.5, 0.0, 1.0);

    // 3. Treptele (posterizare): t se rotunjeste in jos la una dintre cele n valori.
    //    min(..., n - 1.0) pastreaza ultima treapta pentru t = 1.0 (altfel floor(1.0 * n) = n ar da o treapta in plus).
    //    n este float: conversie explicita, sigura si in GLSL ES.
    if (uSteps >= 2)
    {
        float n = float(uSteps);
        t = min(floor(t * n), n - 1.0) / (n - 1.0);
    }

    // 4. Culoarea: amestecul liniar al celor doua culori (lerp-ul din laboratorul 6).
    vec3 color = mix(uColorA, uColorB, t);

    FragColor = vec4(color * vColor, 1.0);
}
