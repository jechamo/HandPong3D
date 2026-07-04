# HandPong3D — Arquitectura Técnica

Estado verificado del proyecto (base de este documento):
- UE 5.8, módulo `HandPong3D` (Source/HandPong3D/HandPong3D.Build.cs) ya depende de
  `EnhancedInput`, `AIModule`, `UMG`, `Slate`, `StateTreeModule`, `GameplayStateTreeModule`.
  No es necesario añadir dependencias nuevas para lo descrito aquí.
- No existe ningún archivo fuente con prefijo `HP` todavía. Las clases `HandPong3DCharacter`,
  `HandPong3DGameMode`, `HandPong3DPlayerController` y las carpetas `Variant_Combat`,
  `Variant_SideScrolling`, `Variant_Platforming` son contenido de plantilla de Epic: no se
  tocan, no se heredan de ellas, no se referencian.
- `Content/_HandPong/` existe con subcarpetas vacías: `AI, Animations, Audio, Ball, Blueprints,
  Characters, Data, Input, Maps, Materials, UI, VFX`. `L_HP_Prototype.umap` ya existe en la
  raíz de `Content/_HandPong/` (no en `Maps/`) y está configurado como `GameDefaultMap` y
  `EditorStartupMap` en `DefaultEngine.ini`. No se debe mover ese `.umap`.
- `GlobalDefaultGameMode` en `DefaultEngine.ini` sigue apuntando a
  `BP_ThirdPersonGameMode` (plantilla). Esto se corrige en **World Settings de
  `L_HP_Prototype`** (Game Mode Override), no cambiando el valor global, para no afectar
  otros mapas de plantilla que puedan seguir abriéndose.

## 1. Principio de separación C++ / Blueprint

Regla del proyecto (CLAUDE.md + skill `handpong-workflow`): C++ contiene reglas
deterministas; Blueprint contiene composición visual y configuración de datos.

**En C++ (Source/HandPong3D/HP/):**
- Movimiento restringido por zona (no cruzar X=0, clamp de Y).
- Validación de golpe (ventana temporal + alcance espacial + margen de impacto).
- Movimiento y trayectoria de la pelota (sin simulación física, integración manual).
- Marcador, fases de ronda, condición de victoria a 7.
- Saque y reinicio (orquestación, no la animación del saque).
- Predicción y dificultad de la IA (qué decide moverse/golpear y cuándo).
- Definición del punto de contacto de la ventana de golpe vía `UAnimNotifyState`
  (el notify es C++; el montage y su timeline son Blueprint/asset).

**En Blueprint / assets (Content/_HandPong/):**
- Mallas, materiales, Manny/Quinn, variantes visuales por equipo (`BP_HP_Character_Blue`,
  `BP_HP_Character_Red`).
- Cámara fija (Actor de cámara colocado en el nivel, sin lógica).
- Animation Montages, Anim Blueprints, colocación de notifies dentro del montage.
- Widgets (`WBP_HP_HUD`, menú).
- Niagara, sonidos.
- Valores de balance concretos (instancia de DataAsset, ver §2).
- Composición del nivel: pista, volúmenes de gol colocados/escalados, PlayerStart.

Ninguna clase C++ prevista necesita Behavior Tree, Blackboard, NavMesh ni AI
Perception: la IA es un seguimiento lateral determinista con parámetros de
dificultad, no un agente que navega o percibe. Añadir esa maquinaria sería
complejidad no justificada por el diseño (verificado contra la skill
`ue-ai-navigation`: sus patrones son para pathfinding/percepción, que este
juego no tiene).

## 2. Tipos y datos compartidos (sin lógica)

### `HPTypes.h`
Header de solo enums, sin includes de clases de gameplay. Cualquier clase puede
incluirlo sin crear dependencias.

```cpp
UENUM(BlueprintType)
enum class EHPTeamSide : uint8
{
    Blue, // X negativo, jugador humano
    Red   // X positivo, IA
};

UENUM(BlueprintType)
enum class EHPRoundPhase : uint8
{
    WaitingToStart,
    Serving,
    InPlay,
    MatchOver
};
```

### `UHPMatchSettings` (UDataAsset)
Contenedor único de todos los valores "configurable para balance" del GDD
§10. Vive en C++ para que el tipo de dato sea fuerte, pero la **instancia**
(`DA_HP_MatchSettings.uasset` en `Content/_HandPong/Data/`) la edita diseño sin
tocar código.

```cpp
UCLASS(BlueprintType)
class UHPMatchSettings : public UDataAsset
{
    GENERATED_BODY()
public:
    UPROPERTY(EditDefaultsOnly, Category="Ball")      float BallSpeed = 900.f;
    UPROPERTY(EditDefaultsOnly, Category="Ball")      float ImpactMarginX = 60.f;
    UPROPERTY(EditDefaultsOnly, Category="Hit")       float HitWindowDurationRef = 0.18f;
    UPROPERTY(EditDefaultsOnly, Category="Hit")       float HandReachRadius = 90.f;
    UPROPERTY(EditDefaultsOnly, Category="Movement")  float LateralMoveSpeed = 600.f;
    UPROPERTY(EditDefaultsOnly, Category="Movement")  float PlayableHalfWidthY = 400.f;
    UPROPERTY(EditDefaultsOnly, Category="AI")        float AIReactionDelay = 0.15f;
    UPROPERTY(EditDefaultsOnly, Category="AI")        float AIAimErrorY = 40.f;
    UPROPERTY(EditDefaultsOnly, Category="AI")        float AITrackingSpeedMultiplier = 0.9f;
    UPROPERTY(EditDefaultsOnly, Category="Match")     float ServePauseDuration = 1.2f;
};
```

`HitWindowDurationRef` es un valor de referencia para que diseño/animación
sepa cuánto debe medir la franja del `UHPHitWindowNotifyState` dentro del
montage; la autoridad real de la ventana la marca el notify sobre la
animación (ver §3.7), no un timer propio del componente, para mantener la
sincronía "golpe ↔ animación" que pide el GDD.

## 3. Clases y responsabilidades

### 3.1 `AHPGameMode` (extiende `AGameMode`, no `AGameModeBase`)
Usamos `AGameMode` (no `AGameModeBase`) porque su máquina de estados de
partida (`WaitingToStart → InProgress → WaitingPostMatch`) y los hooks
`ReadyToStartMatch`/`ReadyToEndMatch` encajan de forma nativa con "el punto
que llega a 7 debe resolverse completo antes de declarar fin".

Responsabilidades (raíz de composición; es la única clase con permiso para
depender de casi todas las demás — ver §6):
- `DefaultPawnClass = AHPPlayerCharacter` (equipo Blue, vía `PlayerStart`).
- En `BeginPlay`/`PostLogin`: hace *dependency injection* explícita en vez de
  que cada clase busque referencias por su cuenta:
  - `SpawnActorDeferred<AHPBall>` → `FinishSpawning`.
  - `SpawnActorDeferred<AHPPlayerCharacter>` para el equipo Red, con
    `TeamSide = Red` fijado antes de `FinishSpawning` (para que
    `BeginPlay` del personaje ya vea su equipo).
  - `SpawnActor<AHPAIController>` → `Controller->Possess(RedCharacter)`.
  - `AIController->SetBallReference(Ball)`.
  - `BlueCharacter->GetHitComponent()->SetBall(Ball)` y
    `RedCharacter->GetHitComponent()->SetBall(Ball)`.
- Posee la única referencia a `UHPMatchSettings` (`EditDefaultsOnly` en el
  Blueprint hijo `BP_HP_GameMode`) y reparte los valores relevantes a Ball,
  personajes y AIController en el momento de la inyección anterior.
- Orquesta la ronda: temporizador de saque (`FTimerHandle`), llamada a
  `Ball->ResetToServePosition()` / `Ball->LaunchServe(...)`.
- Es el único suscriptor de `AHPGoalVolume::OnBallOutOfBounds`. Traduce ese
  evento en `GameState->AddPoint(...)`.
- Comprueba la condición de victoria y llama a `EndMatch()` (API de
  `AGameMode`) cuando corresponde — de forma explícita tras marcar el punto,
  no confiando en un polling implícito del motor.
- Nunca es referenciado por ninguna otra clase de gameplay (Ball, GoalVolume,
  GameState, Character no lo incluyen). Esto es intencional: si `GameMode`
  desapareciera de la compilación, ninguna otra clase dejaría de compilar.

### 3.2 `AHPGameState` (extiende `AGameStateBase`)
Almacén pasivo de datos de partida, sin lógica de decisión. Es el único
"contrato de lectura" para HUD/Blueprint.

```cpp
UPROPERTY(BlueprintReadOnly) int32 BlueScore = 0;
UPROPERTY(BlueprintReadOnly) int32 RedScore  = 0;
UPROPERTY(BlueprintReadOnly) EHPRoundPhase CurrentPhase = EHPRoundPhase::WaitingToStart;

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FHPOnScoreChanged, int32, BlueScore, int32, RedScore);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FHPOnPhaseChanged, EHPRoundPhase, NewPhase);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FHPOnMatchEnded, EHPTeamSide, Winner);

UPROPERTY(BlueprintAssignable) FHPOnScoreChanged OnScoreChanged;
UPROPERTY(BlueprintAssignable) FHPOnPhaseChanged OnPhaseChanged;
UPROPERTY(BlueprintAssignable) FHPOnMatchEnded   OnMatchEnded;

void AddPoint(EHPTeamSide Side); // solo GameMode la llama
void SetPhase(EHPRoundPhase NewPhase); // solo GameMode la llama
```
No incluye `AHPGameMode.h`, `AHPBall.h`, ni `AHPPlayerCharacter.h`. Es un nodo
hoja consumido por GameMode (escritura) y por Blueprint/HUD (lectura vía
delegates `BlueprintAssignable`), sin dependencias salientes de gameplay.

### 3.3 `AHPPlayerCharacter` (extiende `ACharacter`)
**Una sola clase C++ para ambos bandos.** La diferencia Blue/Red es de
presentación (malla Manny/Quinn, material) y de un dato (`TeamSide`), nunca de
comportamiento: así el humano y la IA ejercitan exactamente el mismo camino de
código de reglas (ver §4).

```cpp
UPROPERTY(EditAnywhere, BlueprintReadOnly) EHPTeamSide TeamSide = EHPTeamSide::Blue;
UPROPERTY(VisibleAnywhere) TObjectPtr<UHPZoneMovementComponent> ZoneMovement;
UPROPERTY(VisibleAnywhere) TObjectPtr<UHPHitComponent> HitComp;
UPROPERTY(EditDefaultsOnly, Category="Animation") TObjectPtr<UAnimMontage> HitMontage;
UPROPERTY(EditDefaultsOnly, Category="Animation") FName HandSocketName = "hand_r_socket";

// Enhanced Input assets (asignados en BP_HP_Character_*)
UPROPERTY(EditDefaultsOnly, Category="Input") TObjectPtr<UInputMappingContext> DefaultMappingContext;
UPROPERTY(EditDefaultsOnly, Category="Input") TObjectPtr<UInputAction> MoveAction;
UPROPERTY(EditDefaultsOnly, Category="Input") TObjectPtr<UInputAction> HitAction;

// API pública única, usada tanto por Input humano como por AHPAIController
void RequestMove(float AxisValue);
void RequestHit();
FVector GetHandSocketLocation() const; // GetMesh()->GetSocketLocation(HandSocketName)
```

- `BeginPlay`: si `Controller` es un `APlayerController` local
  (`IsLocallyControlled()`), añade `DefaultMappingContext` vía
  `UEnhancedInputLocalPlayerSubsystem`. Si el controlador es
  `AHPAIController`, **no** se añade ningún mapping context — evita que la
  instancia Red reciba input de teclado/mando.
- `SetupPlayerInputComponent`: enlaza `MoveAction` (Triggered) →
  `RequestMove`, `HitAction` (Started) → `RequestHit`. Solo se ejecuta de
  forma efectiva cuando hay un `PlayerController` humano detrás; en la
  instancia IA este método sigue existiendo pero no se conecta ningún
  binding real porque no hay `InputComponent` de un `PlayerController`.
- `RequestMove` delega en `ZoneMovement->TryMove(AxisValue, DeltaTime)`.
- `RequestHit` delega en `HitComp->RequestHit()`.
- `PostInitializeComponents`: se suscribe a `HitComp->OnHitRequested` para
  llamar `PlayAnimMontage(HitMontage)` — la reproducción de la animación es
  presentación, pero se dispara desde una regla (pulsación válida), así que
  vive en el Character (que sí conoce `USkeletalMeshComponent`), no en el
  componente de reglas.
- No incluye `AHPGameMode.h`, `AHPGoalVolume.h`, `AHPAIController.h`,
  `AHPGameState.h`. Sí incluye `AHPHitComponent.h` y
  `AHPZoneMovementComponent.h` (los posee) — su única dependencia de
  gameplay "hacia afuera" es indirecta, a través de `HitComponent`, que a su
  vez conoce `AHPBall`.

No se crea `AHPPlayerController`: la lista de clases de CLAUDE.md no la
prevé y `APlayerController` base es suficiente porque el mapping context se
añade desde el Character (verificado como patrón válido en la skill
`ue-input-system`: "Add via subsystem in BeginPlay/after Possess").
No se crea `AHPPlayerState`: el marcador es único de partida (no por
conexión), vive en `AHPGameState`.

### 3.4 `UHPZoneMovementComponent` (extiende `UActorComponent`)
Nueva clase, permitida explícitamente por el encargo ("componente de
movimiento restringido a zona"). Aísla la regla dura "no cruzar X=0, clamp de
Y" en una sola pieza testeable, independiente de si quien la invoca es input
humano o decisión de IA.

```cpp
UPROPERTY(EditAnywhere) float HalfWidthY = 400.f;   // desde UHPMatchSettings
float FixedX = 0.f;                                  // fijado por Character en BeginPlay según TeamSide
float MoveSpeed = 600.f;

void TryMove(float AxisValue, float DeltaTime);
void ResetToSpawnY();
```
`TryMove` calcula `NewY = Clamp(CurrentY + AxisValue * MoveSpeed * DeltaTime, -HalfWidthY, HalfWidthY)`
y aplica `SetActorLocation` solo en Y, reforzando `X = FixedX` en cada
llamada (defensa adicional contra cualquier código futuro que intente mover
X). No conoce `AHPBall`, `AHPGameMode` ni ninguna otra clase de gameplay.

### 3.5 `UHPHitComponent` (extiende `UActorComponent`)
Nueva instancia de la clase ya prevista en CLAUDE.md. Contiene toda la regla
de "momento correcto" (proximidad temporal + espacial + margen de impacto).

```cpp
UPROPERTY(EditAnywhere) float HandReachRadius = 90.f;
UPROPERTY(EditAnywhere) float ImpactMarginX = 60.f;
TWeakObjectPtr<AHPBall> BallRef;
bool bWindowOpen = false;
bool bConsumedThisWindow = false;

DECLARE_DYNAMIC_MULTICAST_DELEGATE(FHPOnHitRequested);
DECLARE_DYNAMIC_MULTICAST_DELEGATE(FHPOnBallReturned);
UPROPERTY(BlueprintAssignable) FHPOnHitRequested OnHitRequested;
UPROPERTY(BlueprintAssignable) FHPOnBallReturned OnBallReturned;

void SetBall(AHPBall* Ball);
void RequestHit();     // dispara OnHitRequested; no valida nada por sí solo
void OpenWindow();     // llamado por UHPHitWindowNotifyState::NotifyBegin
void CloseWindow();    // llamado por NotifyEnd, o por un timer de seguridad
// TickComponent: solo se habilita mientras bWindowOpen == true
```
- `RequestHit()` únicamente notifica "se pidió un golpe" (para que el
  Character reproduzca el montage); **no** decide si afecta a la pelota.
- La decisión real ocurre en `TickComponent`, y solo mientras `bWindowOpen`
  (activado por el notify de animación, nunca por un timer propio del
  componente — así se garantiza la sincronía golpe/animación pedida por el
  GDD). El tick del componente se activa/desactiva en `OpenWindow`/
  `CloseWindow` para no gastar ciclo de CPU fuera de la ventana.
- Mientras la ventana está abierta: si `Distance(GetOwner<ACharacter>()->
  GetMesh()->GetSocketLocation(HandSocket), BallRef->GetActorLocation()) <=
  HandReachRadius` y la pelota está dentro del margen de impacto en X del
  lado del propietario, y `!bConsumedThisWindow`, llama a
  `BallRef->ApplyHit(...)`, marca `bConsumedThisWindow = true` y difunde
  `OnBallReturned` (para VFX/SFX en Blueprint).
- Seguridad: un timer de respaldo (duración = `HitWindowDurationRef *
  margen`) fuerza `CloseWindow()` si `NotifyEnd` no llega nunca (montage
  interrumpido) — caso límite documentado en §7.
- Su única dependencia de gameplay es `AHPBall` (llamada a `ApplyHit`). No
  conoce `AHPGameMode`, `AHPGameState`, `AHPGoalVolume`, `AHPAIController`.

### 3.6 `AHPBall` (extiende `AActor`)
Sin `SetSimulatePhysics(true)`, sin Chaos rigid body: cumple explícitamente
"no usar física impredecible para la lógica principal de la pelota". El
movimiento es integración manual determinista en `Tick`.

```cpp
UPROPERTY(VisibleAnywhere) TObjectPtr<UStaticMeshComponent> Mesh; // colisión Query-only, sin bloqueo
FVector Velocity = FVector::ZeroVector;
float Speed = 900.f; // desde UHPMatchSettings

void ApplyHit(const FVector& Direction, float NewSpeed);
void ResetToServePosition(); // (0,0,140), Velocity = 0
void LaunchServe(const FVector& Direction);
virtual void Tick(float DeltaTime) override; // Location += Velocity * DeltaTime
```
No incluye `AHPPlayerCharacter.h`, `AHPGameMode.h`, `AHPGoalVolume.h`,
`AHPGameState.h`. Su colisión (`UStaticMeshComponent`) está en modo
`QueryOnly`/`Overlap` únicamente para que `AHPGoalVolume` pueda detectarla
por overlap; no genera eventos de física.

### 3.7 `UHPHitWindowNotifyState` (extiende `UAnimNotifyState`)
Se coloca dentro del `AM_HP_Hit_*` (montage, asset de animación) en el
fotograma exacto de contacto de la mano. Vive en C++ porque decide *cuándo*
es válido el golpe (regla), aunque su posición temporal la fija animación
(asset).

```cpp
virtual void NotifyBegin(USkeletalMeshComponent* MeshComp, UAnimSequenceBase*, float, const FAnimNotifyEventReference&) override;
virtual void NotifyEnd(USkeletalMeshComponent* MeshComp, UAnimSequenceBase*, const FAnimNotifyEventReference&) override;
```
Resuelve `MeshComp->GetOwner()` → `Cast<AHPPlayerCharacter>` → llama
`GetHitComponent()->OpenWindow()` / `CloseWindow()`. Es una dependencia de
un solo sentido (`NotifyState → Character`); el Character no incluye este
header (solo lo referencia el asset de animación, fuera de la compilación
C++), así que no hay ciclo.

### 3.8 `AHPGoalVolume` (extiende `AActor`)
Volumen de disparo (trigger), sin lógica de decisión de marcador — solo
detecta y notifica.

```cpp
UPROPERTY(VisibleAnywhere) TObjectPtr<UBoxComponent> Box; // Overlap-only
UPROPERTY(EditAnywhere) EHPTeamSide HalfCovered; // qué mitad protege este volumen

DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FHPOnBallOutOfBounds, EHPTeamSide, HalfThatFailed);
UPROPERTY(BlueprintAssignable) FHPOnBallOutOfBounds OnBallOutOfBounds;
```
Se colocan **dos** instancias en el nivel (`BP_HP_GoalVolume_Blue`,
`BP_HP_GoalVolume_Red`), cada una escalada para cubrir todo el perímetro
exterior de su mitad (fondo **y** laterales más allá del ancho jugable), no
solo la línea de fondo. Así "salida lateral de la pista" se resuelve con el
mismo volumen que "salida por el fondo", sin duplicar clases ni lógica —
resuelve el caso límite del GDD §9 con composición de nivel, no con código
adicional.
Su único acoplamiento de gameplay es el `Cast<AHPBall>` en el callback de
overlap para confirmar qué entró. No conoce `AHPGameMode` ni `AHPGameState`;
solo difunde el delegate y GameMode se suscribe desde fuera.

### 3.9 `AHPAIController` (extiende `AAIController`)
Sin Behavior Tree, sin Blackboard, sin NavMesh, sin AI Perception (decisión
de arquitectura justificada en §1). Es un controlador de seguimiento lateral
determinista con parámetros de dificultad.

```cpp
UPROPERTY(EditDefaultsOnly, Category="AI") float ReactionDelay = 0.15f;
UPROPERTY(EditDefaultsOnly, Category="AI") float AimErrorY = 40.f;
UPROPERTY(EditDefaultsOnly, Category="AI") float TrackingSpeedMultiplier = 0.9f;
TWeakObjectPtr<AHPBall> BallRef;

void SetBallReference(AHPBall* Ball);
virtual void Tick(float DeltaTime) override;
```
En `Tick`: lee `BallRef->GetActorLocation()`, calcula una Y objetivo con
error/retardo de dificultad, y llama `GetPawn<AHPPlayerCharacter>()->
RequestMove(Axis)` — **la misma función pública que usa el input humano**.
Cuando estima que la pelota está a tiempo/distancia de golpe en su mitad,
llama `RequestHit()` — también la misma función. Esto garantiza que la IA no
puede saltarse la validación de ventana/alcance: solo decide *cuándo lo
intenta*, igual que un humano. Dependencia de un solo sentido hacia
`AHPPlayerCharacter` (llamada a sus métodos públicos); el Character nunca
hace `Cast<AHPAIController>` ni lo incluye.

## 4. Flujo de eventos (quién dispara, quién escucha)

1. **Arranque de partida** (`AHPGameMode::BeginPlay`/`PostLogin`): spawns +
   inyección de referencias descrita en §3.1 → `GameState->SetPhase(Serving)`
   → `Ball->ResetToServePosition()` → timer de saque → `Ball->LaunchServe()`
   → `GameState->SetPhase(InPlay)`.
2. **Input humano**: `IA_HP_Move` (Triggered) → `Character::RequestMove` →
   `ZoneMovement::TryMove`. `IA_HP_Hit` (Started) → `Character::RequestHit`
   → `HitComp::RequestHit` → `OnHitRequested` → `Character::PlayAnimMontage`.
3. **Ventana de golpe**: montage llega al notify → `NotifyBegin` →
   `HitComp::OpenWindow` (activa tick del componente) → si hay contacto
   válido, `HitComp` llama `Ball->ApplyHit(...)` y difunde `OnBallReturned`
   → `NotifyEnd` → `HitComp::CloseWindow`.
4. **IA**: `AIController::Tick` → `Character::RequestMove` /
   `Character::RequestHit` (mismo camino que el punto 2, sin bypass).
5. **Puntuación**: `Ball` sale de la pista → overlap con
   `AHPGoalVolume` → `OnBallOutOfBounds(HalfThatFailed)` → único
   suscriptor: `AHPGameMode::HandleBallOutOfBounds` → `GameState::AddPoint`
   (lado contrario a `HalfThatFailed`) → `GameState` difunde
   `OnScoreChanged` → `GameMode` comprueba victoria; si no hay ganador,
   repite el flujo del punto 1 (fase `Serving`); si hay ganador, `GameState
   ::SetPhase(MatchOver)` + `OnMatchEnded` + `GameMode::EndMatch()`.
6. **HUD** (100% Blueprint, `WBP_HP_HUD`): se suscribe en `Construct` a
   `GameState->OnScoreChanged` y `OnMatchEnded`. No hace polling, no conoce
   `GameMode`, `Ball` ni `Character`.

No hay polling salvo donde es inherente a lo físico/continuo y está
justificado: integración de posición de la pelota (`AHPBall::Tick`),
comprobación de alcance mientras la ventana de golpe está abierta
(`UHPHitComponent::TickComponent`, activado/desactivado explícitamente), y
el seguimiento continuo de la IA (`AHPAIController::Tick`). Todo lo demás
(marcador, fases, resultado de golpe, fin de partida) es delegate-driven.

## 5. Rutas de assets (dentro de la estructura ya existente)

```
Content/_HandPong/
  L_HP_Prototype.umap                         (ya existe, no se mueve)
  Blueprints/
    BP_HP_GameMode.uasset
    BP_HP_GoalVolume_Blue.uasset
    BP_HP_GoalVolume_Red.uasset
    BP_HP_HUD.uasset                          (AHUD Blueprint, sin C++ nuevo)
  AI/
    BP_HP_AIController.uasset
  Characters/
    BP_HP_Character_Blue.uasset
    BP_HP_Character_Red.uasset
  Ball/
    BP_HP_Ball.uasset
  Data/
    DA_HP_MatchSettings.uasset
  Input/
    IMC_HP_Gameplay.uasset
    IA_HP_Move.uasset
    IA_HP_Hit.uasset
  Animations/
    AM_HP_Hit_Manny.uasset
    AM_HP_Hit_Quinn.uasset
    ABP_HP_Character.uasset (Anim Blueprint compartido o uno por variante)
  UI/
    WBP_HP_HUD.uasset
    WBP_HP_MainMenu.uasset                    (milestone 11)
  Materials/
    MI_HP_Blue.uasset, MI_HP_Red.uasset, MI_HP_Ball.uasset, M_HP_Court.uasset
  VFX/
    NS_HP_BallTrail.uasset, NS_HP_HitImpact.uasset
  Audio/
    (SoundCue/MetaSound, milestone 10)
  Maps/
    (reservado para mapas adicionales futuros; el prototipo actual queda donde está)
```

Código C++ en `Source/HandPong3D/HP/` (carpeta nueva, hermana de los
`Variant_*` existentes, sin tocar estos últimos):
```
Source/HandPong3D/HP/HPTypes.h
Source/HandPong3D/HP/HPMatchSettings.h / .cpp
Source/HandPong3D/HP/HPGameMode.h / .cpp
Source/HandPong3D/HP/HPGameState.h / .cpp
Source/HandPong3D/HP/HPPlayerCharacter.h / .cpp
Source/HandPong3D/HP/HPZoneMovementComponent.h / .cpp
Source/HandPong3D/HP/HPHitComponent.h / .cpp
Source/HandPong3D/HP/HPBall.h / .cpp
Source/HandPong3D/HP/HPGoalVolume.h / .cpp
Source/HandPong3D/HP/AI/HPAIController.h / .cpp
Source/HandPong3D/HP/Animation/HPHitWindowNotifyState.h / .cpp
```
`HandPong3D.Build.cs` necesitará añadir `"HandPong3D/HP"`, `"HandPong3D/HP/AI"`
y `"HandPong3D/HP/Animation"` a `PublicIncludePaths`, siguiendo el mismo
patrón que ya usan las carpetas `Variant_*`. Este es el único cambio de build
previsto y ocurre en el Milestone 2.

## 6. Cómo se evitan dependencias circulares

Grafo de dependencias (flechas = "incluye/depende de"):

```
HPTypes.h  ←── (todas las clases; no depende de nada)
UHPMatchSettings ←── (todas las clases en el momento de inyección; no depende de nada gameplay)

AHPGameState            (hoja: sin dependencias de gameplay salientes)
AHPBall                 (hoja: sin dependencias de gameplay salientes)
UHPZoneMovementComponent (hoja: solo su Owner genérico)

UHPHitComponent  ──→ AHPBall
AHPPlayerCharacter ──→ UHPHitComponent, UHPZoneMovementComponent   (los posee)
UHPHitWindowNotifyState ──→ AHPPlayerCharacter   (un solo sentido, vía asset no vía include del Character)
AHPAIController ──→ AHPPlayerCharacter, AHPBall
AHPGoalVolume ──→ AHPBall (solo Cast en overlap)

AHPGameMode ──→ AHPBall, AHPPlayerCharacter, AHPAIController, AHPGoalVolume, AHPGameState, UHPMatchSettings
```

Regla aplicada: **nada por debajo de `AHPGameMode` incluye `AHPGameMode.h`**.
`AHPGameMode` es la única raíz de composición y wiring (spawns + inyección de
referencias); todas las demás relaciones apuntan "hacia abajo" hacia clases
más simples (Ball, GameState) o son de un solo sentido explícito
(HitComponent→Ball, NotifyState→Character, AIController→Character). El
acoplamiento inverso (p. ej. que `AHPBall` necesitara conocer a
`AHPPlayerCharacter` para pedir el golpe) se evitó deliberadamente: es el
`HitComponent` (que vive en el Character) quien llama a `Ball->ApplyHit(...)`,
nunca al revés. `AHPGameState` se mantiene como hoja pura precisamente para
que HUD (Blueprint) pueda depender de él sin arrastrar `GameMode`,
`Character` ni `Ball` a la capa de presentación.

## 7. Estado de ronda: qué se guarda y qué es transitorio

No se diseña ningún sistema de `SaveGame`/persistencia en disco — el GDD no
lo pide y la restricción explícita del encargo excluye esto. "Restaurar una
ronda" es orquestación en memoria, dentro de la misma sesión de partida.

**Vive en `AHPGameState` (sobrevive entre puntos, dentro del mismo match):**
- `BlueScore`, `RedScore`.
- `CurrentPhase` (`WaitingToStart` / `Serving` / `InPlay` / `MatchOver`).

**Transitorio, se resetea en cada punto (no se copia a GameState):**
- Posición/velocidad de `AHPBall` → `ResetToServePosition()`.
- Posición Y de cada `AHPPlayerCharacter` → `ZoneMovement->ResetToSpawnY()`.
- `bWindowOpen` / `bConsumedThisWindow` de `UHPHitComponent` → ya están en
  `false` entre puntos porque ningún montage está reproduciéndose.
- Estado de predicción del `AHPAIController` → no se persiste nada; se
  recalcula cada `Tick` a partir de la posición actual de la pelota.

**Vive solo en `AHPGameMode` (orquestación efímera, no expuesta a nadie):**
- `FTimerHandle` del saque, banderas internas de "ronda activa". Como
  `GameMode` no viaja entre niveles en esta v1 (no hay `ServerTravel` ni
  `seamless travel` entre rondas — es el mismo mapa todo el partido), no hace
  falta preservar nada de esto ante nada: `GameMode` es el único objeto de
  todo el sistema con vida igual a la del match completo, así que sus
  variables efímeras nunca necesitan reconstruirse.
