# HandPong3D — Milestones

Regla del proyecto: un milestone = una mecánica. No se avanza al siguiente
sin compilar, revisar Blueprints guardados y probar en PIE. Cada milestone
indica qué clases de `ARCHITECTURE.md` toca y qué queda explícitamente fuera.

Convención de "siguiente paso" (aplica a todos los milestones): el diseño de
cada milestone, una vez aprobado, pasa a `gameplay-programmer` (si el
alcance es principalmente C++: nuevas clases, lógica de reglas, componentes)
y/o a `unreal-editor-specialist` (si el alcance es principalmente edición de
nivel, Blueprints, materiales, Enhanced Input assets, montages, Niagara,
UMG). Cuando un milestone mezcla ambos, el orden es: primero
`gameplay-programmer` crea/compila las clases C++ necesarias, después
`unreal-editor-specialist` crea los assets/Blueprints que las usan. **Nunca
en paralelo sobre el mismo milestone**, para respetar la regla de no
escritura simultánea desde dos agentes.

---

## 1. Nivel y arena

**Alcance:** geometría de la pista, límites visuales de la mitad de cada
jugador, cámara fija elevada, iluminación básica, `PlayerStart` para el
jugador humano.

**Clases/assets de ARCHITECTURE.md:** ninguna clase C++ nueva. Solo
composición de nivel en `L_HP_Prototype.umap`: mallas de suelo/muros
(`M_HP_Court` como material provisional), un `ACameraActor` (o Blueprint
`BP_HP_FixedCamera`) con auto-activación de vista para el jugador 0,
`PlayerStart`.

**Queda fuera explícitamente:** cualquier clase de gameplay (`AHPGameMode`,
`AHPBall`, `AHPGoalVolume`, personajes), Enhanced Input, física de pelota,
marcador. El `GameMode` del mapa puede seguir siendo el de plantilla en este
punto; se sustituye en el Milestone 2.

---

## 2. Clases base

**Alcance:** crear los esqueletos C++ de **todas** las clases previstas
(compilan, con campos y firmas mínimas, sin lógica de comportamiento
completa) y sus Blueprints contenedores mínimos. Establecer
`HandPong3D/HP` como carpeta de código y configurar el `Build.cs`. Fijar
`Game Mode Override` de `L_HP_Prototype` a `BP_HP_GameMode`.

**Clases/assets de ARCHITECTURE.md:** `HPTypes.h`, `UHPMatchSettings` (+
`DA_HP_MatchSettings.uasset` con valores placeholder), `AHPGameMode`,
`AHPGameState`, `AHPPlayerCharacter` (con `UHPZoneMovementComponent` y
`UHPHitComponent` como subobjetos ya creados pero sin lógica real todavía),
`AHPBall`, `AHPGoalVolume`, `AHPAIController`, `UHPHitWindowNotifyState`.
Blueprints: `BP_HP_GameMode`, `BP_HP_Character_Blue`, `BP_HP_Character_Red`,
`BP_HP_Ball`, `BP_HP_AIController`.

**Queda fuera explícitamente:** movimiento real, input, física de pelota,
golpe, puntuación, IA, animación, HUD. El objetivo único es que el proyecto
compile con la estructura de clases correcta y el mapa cargue con
`BP_HP_GameMode` sin errores.

---

## 3. Movimiento e input

**Alcance:** movimiento lateral real del jugador humano dentro de su mitad,
con la restricción dura de no cruzar X=0.

**Clases/assets de ARCHITECTURE.md:** `UHPZoneMovementComponent` (lógica
completa de `TryMove`/clamp), `AHPPlayerCharacter::RequestMove` y
`SetupPlayerInputComponent` (solo el binding de movimiento), assets
`IMC_HP_Gameplay.uasset`, `IA_HP_Move.uasset` (Axis1D o Axis2D con swizzle,
según se decida en implementación).

**Queda fuera explícitamente:** `IA_HP_Hit` y todo lo relacionado con el
golpe (se crea en el Milestone 5, no antes, para no mezclar dos mecánicas).
`AHPBall` sigue sin existir en el mundo de forma jugable. La IA/segundo
personaje no se instancia todavía.

---

## 4. Pelota

**Alcance:** la pelota como objeto autónomo: aparece, se mueve en línea
recta de forma determinista (integración manual, sin física simulada), se
puede resetear y relanzar. Verificable de forma aislada (sin reglas de
puntuación todavía).

**Clases/assets de ARCHITECTURE.md:** `AHPBall` completo (`Tick`,
`ApplyHit` con parámetros de prueba, `ResetToServePosition`, `LaunchServe`),
`BP_HP_Ball.uasset`.

**Queda fuera explícitamente:** `AHPGoalVolume` (aún no detecta salida de
pista), `AHPGameMode` no orquesta todavía el ciclo de saque/punto (puede
spawnear la pelota para pruebas visuales, pero sin timer de ronda real, que
llega en el Milestone 6). No hay golpe manual todavía: cualquier prueba de
`ApplyHit` en este milestone es solo para validar la física manual, no la
regla de ventana.

---

## 5. Golpe manual

**Alcance:** el jugador humano pulsa el botón, se reproduce la animación de
golpe, y si el momento/alcance son correctos, la pelota es devuelta.

**Clases/assets de ARCHITECTURE.md:** `UHPHitComponent` completo (ventana,
alcance, margen, consumo único por ventana, timer de seguridad),
`UHPHitWindowNotifyState` completo, `AHPPlayerCharacter::RequestHit` y el
resto del binding de input, `IA_HP_Hit.uasset`, montages placeholder
`AM_HP_Hit_Manny`/`AM_HP_Hit_Quinn` (animación provisional, se refina en el
Milestone 8) con el notify colocado. `AHPGameMode` amplía su wiring de
Milestone 2 para llamar `HitComponent->SetBall(Ball)` en el personaje
humano.

**Queda fuera explícitamente:** IA (el lado Red sigue sin controlador ni
posesión activa; puede existir como personaje inerte solo si se necesita
para pruebas visuales de alcance, pero no se juega). Puntuación real y
saque orquestado (Milestone 6). Animación final (Milestone 8).

---

## 6. Puntuación y saque

**Alcance:** detección de salida de pista (fondo y laterales), marcador,
condición de victoria a 7, fase de saque con pausa y reinicio de posiciones.

**Clases/assets de ARCHITECTURE.md:** `AHPGoalVolume` completo (con las dos
instancias `BP_HP_GoalVolume_Blue`/`Red` colocadas y escaladas en el nivel
para cubrir fondo + laterales de cada mitad), `AHPGameState` completo
(`AddPoint`, `SetPhase`, delegates), `AHPGameMode` completo en su rol de
árbitro (timer de saque, reset de Ball y Characters, comprobación de
victoria, `EndMatch()`).

**Queda fuera explícitamente:** IA (todavía puede probarse en un solo
sentido: dejar que la pelota llegue sin defensa al lado Red para verificar
que Blue anota). HUD visual del marcador (Milestone 9) — la verificación de
este milestone se hace con logs/print de depuración, no con UI final.

---

## 7. Rival IA

**Alcance:** el personaje Red pasa a estar controlado por IA: sigue la
pelota lateralmente dentro de su mitad y decide cuándo golpear, con
parámetros de dificultad configurables.

**Clases/assets de ARCHITECTURE.md:** `AHPAIController` completo,
`BP_HP_AIController.uasset` (con variantes de dificultad si se desea, ej.
`BP_HP_AIController_Normal`), ampliación de `AHPGameMode` para spawnear el
personaje Red vía `SpawnActorDeferred` + `SpawnActor<AHPAIController>` +
`Possess` + inyección de `Ball` en el `AIController` y en el `HitComponent`
del personaje Red.

**Queda fuera explícitamente:** cualquier mejora de animación de la IA más
allá de lo que ya reproduce el `HitMontage` compartido (Milestone 8). HUD
(Milestone 9). Ajuste fino de dificultad más allá de los parámetros ya
definidos en `UHPMatchSettings` (el balance fino de esos números es
iteración posterior, no un milestone nuevo).

---

## 8. Animación

**Alcance:** sustituir montages/anim placeholder por las animaciones finales
de Manny/Quinn, ajustar el notify de ventana de golpe al fotograma real de
contacto, locomoción lateral (blend idle/move si se decide necesaria).

**Clases/assets de ARCHITECTURE.md:** `UHPHitWindowNotifyState` (solo ajuste
fino de timing dentro del asset, no cambio de lógica C++, salvo si se decide
endurecer el timer de seguridad visto en el Milestone 5), `AM_HP_Hit_Manny`,
`AM_HP_Hit_Quinn` (versión final), `ABP_HP_Character` (Anim Blueprint,
blend de locomoción lateral).

**Queda fuera explícitamente:** cualquier cambio a `UHPHitComponent` o
`UHPZoneMovementComponent` más allá de lo ya implementado (sus reglas no
cambian, solo la presentación que las viste). HUD, arte de entorno, audio.

---

## 9. HUD

**Alcance:** marcador visible en pantalla, indicación de fase de saque/fin
de partida.

**Clases/assets de ARCHITECTURE.md:** ninguna clase C++ nueva —
`AHPGameState::OnScoreChanged`/`OnPhaseChanged`/`OnMatchEnded` ya existen
desde el Milestone 6. Se crean `WBP_HP_HUD.uasset` y `BP_HP_HUD.uasset`
(Blueprint hijo de `AHUD` que añade el widget al viewport), y se asigna
`AHPGameMode::HUDClass = BP_HP_HUD`.

**Queda fuera explícitamente:** menú principal (Milestone 11), animaciones
de personajes, arte/audio de entorno.

---

## 10. Arte, audio y efectos

**Alcance:** materiales finales, mallas definitivas, sonido de golpe/punto,
partículas (estela de pelota, impacto de golpe).

**Clases/assets de ARCHITECTURE.md:** ninguna clase C++ nueva. Se conectan
como oyentes Blueprint de delegates ya existentes:
`UHPHitComponent::OnHitRequested`/`OnBallReturned`,
`AHPGoalVolume::OnBallOutOfBounds`, `AHPGameState::OnMatchEnded`. Assets:
`MI_HP_Blue`, `MI_HP_Red`, `MI_HP_Ball`, `M_HP_Court`, `NS_HP_BallTrail`,
`NS_HP_HitImpact`, SoundCues/MetaSounds en `Audio/`.

**Queda fuera explícitamente:** cualquier cambio de reglas o de clases C++.
Este milestone es puramente de presentación; si durante el trabajo se
detecta que falta un delegate para enganchar un efecto, eso es una vuelta al
milestone correspondiente (5, 6 u 8), no un cambio silencioso aquí.

---

## 11. Menú y empaquetado

**Alcance:** menú principal (jugar/salir), transición al mapa de juego,
configuración de empaquetado para Windows.

**Clases/assets de ARCHITECTURE.md:** ninguna clase C++ nueva.
`WBP_HP_MainMenu.uasset`, un nivel de menú simple (con `GameMode` genérico
del motor, sin reglas), llamada a `OpenLevel`/`UGameplayStatics::OpenLevel`
hacia `L_HP_Prototype`. Ajustes de `Project Settings` (Packaging, Maps &
Modes si se decide que el mapa de arranque pase a ser el menú en vez de
`L_HP_Prototype` — cambio que se documenta explícitamente en
`DefaultEngine.ini` si ocurre).

**Queda fuera explícitamente:** cualquier mecánica de juego nueva, opciones
de dificultad seleccionables en menú (fuera de alcance v1 según el GDD §8),
selección de personaje distinta a Manny/Quinn.
