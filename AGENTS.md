# HandPong3D

Proyecto Unreal Engine 5.8 C++.

## Producto

HandPong3D es un juego arcade de un jugador contra IA.
Dos personajes humanoides se enfrentan en una pista 3D.
Para devolver la pelota deben pulsar un botón y golpearla con la mano.

## Primera versión

- Windows.
- Un jugador contra IA.
- Cámara fija.
- Marcador a 7.
- Manny/Quinn como personajes iniciales.
- Sin red, tienda, progresión ni multijugador online.

## Arquitectura

C++ contiene las reglas y el comportamiento determinista.
Blueprints contienen composición visual, configuración y presentación.

Clases previstas:

- AHPGameMode
- AHPGameState
- AHPPlayerCharacter
- AHPAIController
- AHPBall
- AHPGoalVolume
- UHPHitComponent
- UHPHitWindowNotifyState

## Reglas de trabajo

- Trabajar por milestones pequeños.
- No desarrollar varias mecánicas a la vez.
- No eliminar, mover o renombrar assets sin permiso.
- No modificar Engine Content.
- No usar física impredecible para la lógica principal de la pelota.
- No escribir simultáneamente desde Cursor y Claude.
- Guardar y compilar todo Blueprint modificado.
- Ejecutar pruebas después de cada milestone.
- Crear un commit antes de cambios MCP amplios.

## Convenciones

- Código C++ con prefijo HP.
- BP_HP_ para Blueprints.
- WBP_HP_ para widgets.
- M_HP_ y MI_HP_ para materiales.
- A_HP_ y AM_HP_ para animaciones.
- IA_HP_ e IMC_HP_ para Enhanced Input.
- L_HP_ para niveles.

## Flujo

Antes de implementar:

1. Leer el código existente.
2. Revisar git status.
3. Enumerar archivos y assets afectados.
4. Confirmar que el cambio pertenece al milestone actual.

Después de implementar:

1. Compilar.
2. Revisar errores y warnings.
3. Ejecutar Play In Editor.
4. Verificar visualmente.
5. Enumerar todo lo modificado.

## Agentes

Subagentes definidos en `.claude/agents/`,`.cursor/agents/`,`.github/agents/`  (ver también `Docs/agentes_ejemplo.md`):

1. `game-designer` — define reglas y mecánicas del milestone. Solo lectura.
2. `unreal-architect` — diseña clases, eventos y datos. Solo lectura.
3. `gameplay-programmer` — implementa C++. Sin acceso a MCP ni a Agent.
4. `unreal-editor-specialist` — crea o edita Blueprints, niveles y assets vía Unreal MCP.
5. `qa-debugger` — revisa compilación, riesgos y pruebas. Solo lectura.

Orden de trabajo por milestone: `game-designer` → `unreal-architect` → `gameplay-programmer` y/o `unreal-editor-specialist` → `qa-debugger`.

Regla de concurrencia: nunca invocar `gameplay-programmer` y `unreal-editor-specialist` en paralelo sobre el mismo milestone. Uno recompila C++, el otro usa MCP contra el editor abierto; ejecutarlos a la vez viola la regla de "no escribir simultáneamente desde Cursor y Claude".
