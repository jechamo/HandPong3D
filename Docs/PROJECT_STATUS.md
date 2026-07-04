# HandPong3D — Estado del proyecto

Última verificación: sesión actual, contra el estado real del repositorio y del `.uproject`.

## Fase actual

Configuración finalizada: estructura de carpetas de contenido, scaffold del
proyecto y documentación de diseño/arquitectura/milestones completadas.
Ninguna mecánica de HandPong está implementada todavía.

## Nivel

- `Content/_HandPong/L_HP_Prototype.umap` **ya existe** y ya está configurado
  como `GameDefaultMap` y `EditorStartupMap` en `Config/DefaultEngine.ini`.
  No es un nivel de demostración de la plantilla (no es `Lvl_ThirdPerson` ni
  `Lvl_Combat`): ya es el nivel propio del proyecto.
- El nivel está vacío de lógica y de geometría de juego: no tiene pista,
  cámara fija, ni `PlayerStart` propios todavía (eso es el Milestone 1).
- `GlobalDefaultGameMode` en `DefaultEngine.ini` todavía apunta a
  `BP_ThirdPersonGameMode` (de la plantilla). No se ha aplicado ningún
  `Game Mode Override` en el nivel. Esto se corrige en el Milestone 2, en
  World Settings del propio mapa, no cambiando el valor global.

## Código y assets de HandPong

- No existe ningún archivo fuente C++ con prefijo `HP` en `Source/`.
- No existe ningún Blueprint, widget, material ni Input Action con prefijo
  `BP_HP_`, `WBP_HP_`, `M_HP_`/`MI_HP_`, `IA_HP_`/`IMC_HP_`.
- Las subcarpetas de `Content/_HandPong/` (`AI`, `Animations`, `Audio`,
  `Ball`, `Blueprints`, `Characters`, `Data`, `Input`, `Maps`, `Materials`,
  `UI`, `VFX`) existen pero están vacías.

## Documentación

- `Docs/GAME_DESIGN.md` — reglas de juego v1 (game-designer).
- `Docs/ARCHITECTURE.md` — clases, eventos, rutas de assets, convenciones
  (unreal-architect).
- `Docs/MILESTONES.md` — los 11 milestones con alcance y clases por milestone
  (unreal-architect).
- `Docs/PROJECT_STATUS.md` — este documento.

## Próximo paso

Milestone 1 (Nivel y arena) sobre el `L_HP_Prototype.umap` ya existente:
geometría de pista, cámara fija elevada, `PlayerStart`. No se crea un nivel
nuevo; se puebla el que ya está configurado como mapa de arranque.
