//augustin.hanganu@student.usv.ro
using Egc;

// Program.cs conține DOAR inițializarea aplicației:
// creăm fereastra (clasa Game) și pornim bucla principală.
using var game = new Game(800, 600, "EGC – Laborator 05");
game.Run();



//Raspunsuri Intrebari

/*
 * # EGC – Laborator 05: răspunsuri la întrebări

## P1. Proiecția în perspectivă și FOV
- Formula: `hFOV = 2 · atan( tan(vFOV / 2) · aspect )`
- 800 × 600 → aspect = 4/3, vFOV = 60°: `hFOV = 2 · atan(tan 30° · 1,333) = 2 · atan(0,770) ≈ 75,2°`
- **Se lățește fereastra → care unghi se schimbă?** Se schimbă **hFOV** (crește). vFOV rămâne 60°, fiindcă este parametrul pe care îl primește `CreatePerspectiveFieldOfView`; aspectul crește, deci pe orizontală încape mai mult din scenă.
- La 10° (teleobiectiv) încape o porțiune îngustă, obiectele par mari; la 120° (grandangular) încape mult, obiectele par mici, iar marginile se întind.

## P2. Testul de adâncime
- **De ce se strică imaginea la Z, înainte de TODO 5.2?** Testul pornește, dar bufferul de adâncime nu este șters. Valorile rămase din cadrul trecut rămân în buffer, iar regula `GL_LESS` respinge orice fragment care nu e strict mai aproape decât ce e memorat. Imaginea „îngheață” sau rămâne doar fundalul; obiectele care se mișcă apar doar unde sunt mai aproape decât în cadrul anterior.
- Soluția: `GL.Clear(ColorBufferBit | DepthBufferBit)` la fiecare cadru.
- Cub: +X roșu, −X cyan, +Y verde, −Y magenta, +Z albastru, −Z galben. Cu C pornit nicio față nu dispare.

## P3. Sfera UV (32 felii, 16 benzi)
- Vârfuri: `(slices + 1) · (stacks + 1) = 33 · 17 =` **561**
- Triunghiuri: `slices · stacks · 2 = 32 · 16 · 2 =` **1024**
- **Câte nu se văd și de ce?** **64** (32 la fiecare pol). Rândul de vârfuri de la pol are raza paralelei `R · cos(±90°) = 0`, deci toate cad în același punct. În fiecare celulă de lângă pol, un triunghi are două vârfuri identice (la polul sud `bottomLeft = bottomRight`, la nord `topLeft = topRight`): arie zero, nu se rasterizează nimic.
- (În plus, cu C pornit, aproximativ jumătate din restul triunghiurilor sunt văzute din spate și sunt eliminate. Asta nu schimbă imaginea.)

## P4. MaxPitch = 90 (experiment)
La pitch = ±90°, `front ≈ (0, ±1, 0)` este paralel cu `worldUp`, deci `right = front × worldUp` ≈ vectorul nul (în float `cos 90°` nu e exact 0, rămâne un vector foarte mic). Normalizarea unui vector atât de mic dă o direcție instabilă (sau NaN dacă e exact 0): imaginea se răstoarnă sau se rotește haotic la o mișcare mică a mouse-ului. De aceea `MaxPitch = 89`. Fenomenul e înrudit cu gimbal lock.

## P5. Deplasarea
- În modul mers, `forward = normalize((front.x, 0, front.z))` → W nu urcă și nu coboară, înălțimea rămâne 1.70.
- `move` se normalizează → pe diagonală (W + D) viteza nu crește.
- `position += move · viteză · dt` → viteza (3 u/s, ×2,5 cu Shift) nu depinde de FPS; se poate verifica cu L (VSync oprit).

## Temă: camera orbită
- `OrbitCamera.cs`: țintă, distanță, azimut, elevație; `Position = țintă + distanță · (cos el · cos az, sin el, cos el · sin az)`; `View = LookAt(Position, țintă, (0,1,0))`.
- Comenzi: clic stânga + mouse și săgețile rotesc; rotița schimbă distanța (2 … 40); elevația ±89°.
- V comută între camere (cursor normal la orbită, captiv la FPS), cu ignorarea primei deplasări a mouse-ului.
- Bonus: comutare fără salt (ținta la 5 unități în fața FPS; `elevație = asin(o.y)`, `azimut = atan2(o.z, o.x)`, `o = −front`; invers: `pitch = asin(front.y)`, `yaw = atan2(front.z, front.x)`). Al doilea bonus: W A S D mută ținta pe orizontală.
*/