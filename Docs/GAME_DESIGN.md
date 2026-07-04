# HandPong3D — Documento de Diseño de Juego (Game Design Document)

Versión: v1 (primer milestone jugable)
Estado: Especificación de diseño. No contiene decisiones de implementación en C++/Blueprint.

---

## 1. Objetivo

HandPong3D es un Pong arcade en 3D, jugado por dos personajes humanoides que se
enfrentan a lo largo de una pista. El jugador controla al personaje azul, la IA
controla al personaje rojo. La pelota se devuelve golpeándola con la mano, y ese
golpe debe ejecutarse manualmente y en el momento adecuado: no hay devolución
automática por colisión pasiva.

La sensación buscada es la de un duelo de reflejos y posicionamiento lateral,
con la lectura clara de "veo llegar la pelota, me coloco, golpeo en la
ventana correcta". El componente humanoide (animación de golpe visible) es
parte del objetivo de diseño, no un detalle cosmético: el jugador debe percibir
que golpea con una mano, no que la pelota rebota en una pared invisible.

Alcance de esta especificación: exclusivamente el primer milestone jugable
descrito en la introducción (un jugador contra IA, cámara fija, marcador a 7).
No se diseñan sistemas de progresión, power-ups, tienda, multijugador ni
variantes de personajes.

---

## 2. Reglas de juego

Valores fijados para la primera versión (no deben cambiarse en esta
especificación; se listan aquí como referencia central):

| Parámetro | Valor |
|---|---|
| Jugadores | 1 humano (azul) vs 1 IA (rojo) |
| Posición inicial jugador azul | X = -850 |
| Posición inicial rival rojo (IA) | X = +850 |
| Posición inicial de la pelota | X = 0, Y = 0, Z = 140 |
| Eje de longitud de la pista | X |
| Eje de anchura de la pista | Y |
| Puntuación para ganar | 7 puntos, el primero en llegar gana |
| Cámara | Fija, elevada, encuadra toda la pista |
| Multijugador online | No existe en v1 |

Notas de diseño sobre estos valores:

- El eje X es el eje "largo" de la pista: la pelota viaja principalmente por
  X entre los dos lados. La distancia total entre las posiciones iniciales de
  los personajes (1700 unidades) es la referencia de longitud de la pista de
  cara a la fase de arquitectura, pero la anchura exacta en Y y el margen de
  fuera-de-pista quedan como parámetros de balance (ver sección 10).
- Z=140 en la posición inicial de la pelota corresponde a una altura de golpeo
  cómoda para la mano de un personaje humanoide en pie; es el plano de juego
  vertical de referencia, no una mecánica de altura variable (no hay salto ni
  golpes a distintas alturas en v1).

---

## 3. Movimiento y zonas

- El movimiento del jugador (y de la IA) es **lateral**, es decir, sobre el
  eje Y, dentro de su propia mitad de la pista.
- Cada personaje tiene una **zona de juego** delimitada:
  - El jugador azul opera en la mitad de la pista donde X < 0 (su lado),
    con su profundidad de referencia en torno a X = -850.
  - El rival rojo opera en la mitad donde X > 0, con su profundidad de
    referencia en torno a X = +850.
- **Ningún personaje puede cruzar la línea central (X = 0) ni entrar en la
  mitad contraria.** Esto es una regla dura, no de balance: cruzar de lado
  rompe la lectura de "cancha propia" del Pong y no debe ser posible ni
  temporalmente.
- Dentro de su mitad, el desplazamiento lateral (Y) está acotado por el ancho
  jugable de la pista. Al llegar al límite lateral el personaje se detiene
  (no hay rebote, teleport ni salida de la geometría de la pista).
- No se contempla movimiento de profundidad (avanzar/retroceder en X) como
  mecánica de v1: el personaje se desplaza en Y mientras mantiene su
  profundidad de referencia en X. Cualquier variación de profundidad quedaría
  fuera de alcance de este milestone.

---

## 4. Ventana de golpe

Definición de diseño (independiente de la implementación):

- Golpear no es automático. El jugador debe pulsar el botón de golpe y, al
  hacerlo, el personaje ejecuta una animación de golpe con la mano.
- Existe una **ventana de impacto**: un intervalo de tiempo, ligado a la
  llegada de la pelota a la zona de alcance del personaje, durante el cual la
  pulsación del botón de golpe tiene efecto sobre la trayectoria de la
  pelota.
- **Fuera de esa ventana, pulsar el botón hace que el personaje ejecute la
  animación de golpe igual (feedback visual de "he intentado golpear"), pero
  la pelota no se ve afectada.** Esto es intencional: se prioriza la
  legibilidad de "he fallado el timing" frente a inhibir la animación.
- El "momento correcto" se define, a nivel de diseño, por tres condiciones
  que deben cumplirse simultáneamente:
  1. **Proximidad temporal**: la pelota debe estar dentro de una franja de
     tiempo antes/después del instante en que alcanzaría al personaje (por
     ejemplo, "la pelota llega dentro de los próximos X ms y no ha pasado de
     largo hace más de Y ms"). Esta franja es la "ventana de golpe" y es el
     parámetro de dificultad principal del juego.
  2. **Proximidad espacial**: la pelota debe estar dentro del alcance físico
     de la mano del personaje en el instante del golpe (una zona de impacto
     alrededor de la posición lateral del personaje, no toda su mitad de
     pista).
  3. **Sincronía con la animación**: el efecto sobre la pelota debe coincidir
     con el instante visual en que la mano "contacta" en la animación de
     golpe, para que el jugador perciba causalidad entre lo que ve y lo que
     ocurre con la pelota. La pulsación del botón inicia el golpe; el efecto
     sobre la pelota ocurre en el punto de contacto de esa animación, no en
     el instante exacto de la pulsación.
- Golpear demasiado pronto (pelota aún lejos) o demasiado tarde (pelota ya
  pasó la zona de impacto) son ambos "fuera de ventana" y tienen el mismo
  resultado: sin efecto sobre la pelota.
- No existen golpes "especiales" según precisión (golpe perfecto vs golpe
  normal): en v1 el golpe dentro de ventana siempre devuelve la pelota con
  una trayectoria válida hacia el lado contrario. Matices de potencia o
  ángulo por precisión de timing quedan fuera de alcance de este milestone.

---

## 5. Puntuación y condición de victoria

- Se anota un punto cuando la pelota sale de la pista por el fondo de la
  mitad de un jugador (es decir, supera su línea de fondo sin haber sido
  devuelta a tiempo), otorgando el punto al **jugador contrario**.
- Gana la partida el primero en llegar a **7 puntos**. No se especifica en
  esta versión una regla de "diferencia mínima" tipo tenis: llegar a 7
  primero basta, sea 7-0 o 7-6.
- Tras cada punto, la partida entra en una fase de **saque/reinicio**: la
  pelota vuelve a su posición inicial (X=0, Y=0, Z=140) y ambos personajes
  vuelven a estar disponibles en sus zonas antes de que la pelota se ponga en
  movimiento de nuevo.
- Al alcanzar 7 puntos, la partida termina: no hay golpes ni movimiento
  posterior que afecten el resultado. La resolución de "qué ocurre en
  pantalla" al terminar la partida (pantalla de fin, reinicio, vuelta a menú)
  no se especifica en este documento porque no fue solicitada para este
  milestone; se deja como decisión de un milestone posterior de UI/flujo.

---

## 6. Cámara

- Cámara **fija** (no sigue al jugador, no hay control de cámara para el
  usuario).
- Posición **elevada**, con un ángulo que permite ver la pista completa: ambas
  mitades, ambos personajes y el recorrido íntegro de la pelota en todo
  momento.
- La cámara debe mostrar de forma inequívoca en qué mitad está la pelota y
  cuánto le queda para llegar a cada línea de fondo, ya que la lectura de la
  ventana de golpe depende de que el jugador pueda anticipar la llegada.
- No hay corte de cámara, zoom dinámico ni cambio de plano en v1.

---

## 7. Controles

| Acción | Teclado/Ratón | Mando |
|---|---|---|
| Movimiento lateral | A / D | Stick izquierdo (eje lateral) |
| Golpe | Espacio | Botón inferior (Cruz en PlayStation / A en Xbox) |

- El movimiento lateral es continuo mientras se mantiene la entrada, respetando
  los límites de zona descritos en la sección 3.
- El golpe es una pulsación discreta (press), no mantenida: cada pulsación
  dispara un intento de golpe. No hay carga de golpe ni golpe mantenido en v1.
- No se contempla remapeo de teclas ni soporte de otros periféricos en esta
  versión.

---

## 8. Fuera de alcance en la v1

Explícitamente no forman parte de este milestone ni de esta especificación:

- Multijugador online o local (2 jugadores humanos).
- Power-ups, ítems, modificadores de pelota o de personaje.
- Progresión, desbloqueables, tienda o metajuego.
- Movimiento en profundidad (eje X) de los personajes.
- Golpes con potencia/ángulo variable según precisión del timing.
- Selección de personaje distinta a Manny/Quinn.
- Cámara dinámica, múltiples planos o control de cámara por el usuario.
- Reglas de desempate tipo "ventaja" o diferencia mínima de puntos.
- Dificultad de IA adaptativa o configuración de dificultad en tiempo real
  (la IA puede tener parámetros de dificultad, pero seleccionarlos en un menú
  es un sistema de UI fuera de este milestone).
- Efectos de sonido, VFX o pulido de presentación más allá de lo mínimo para
  validar la mecánica (se puede necesitar feedback básico, pero su diseño
  detallado no es objeto de este documento).

---

## 9. Casos límite de diseño

| Situación | Resolución de diseño |
|---|---|
| El jugador no pulsa el botón de golpe mientras la pelota está en su ventana | La pelota continúa su trayectoria sin desviarse; si cruza la línea de fondo de esa mitad, es punto para el contrario. |
| El jugador pulsa el botón fuera de la ventana de golpe (demasiado pronto o demasiado tarde) | El personaje ejecuta la animación de golpe igualmente (feedback de intento), pero la pelota no cambia de trayectoria. No cuenta como golpe válido ni afecta al marcador directamente. |
| El jugador pulsa el botón dentro de la ventana pero fuera del alcance lateral de la mano (pelota pasa por un punto Y donde el personaje no está) | Se considera fuera de ventana a efectos de la pelota: no hay devolución, aunque la animación se reproduzca. La proximidad espacial es una condición más de "momento correcto" (ver sección 4). |
| La pelota sale de la pista por un lateral (fuera del rango de Y de la cancha) en vez de por el fondo | Se trata como punto para el jugador cuya mitad de fondo estaba "aguas abajo" de la trayectoria en el momento de la salida; es decir, la salida lateral se resuelve igual que si hubiera cruzado la línea de fondo de esa mitad, para evitar ambigüedad en el marcador. (La geometría exacta de la pista debe evitar en lo posible que esto ocurra con frecuencia; ver sección 10, ancho de pista.) |
| Un golpe válido envía la pelota directamente fuera de los límites laterales de la pista sin llegar al fondo contrario | No se punta hasta que la pelota complete su cruce de la línea de fondo correspondiente (ver caso anterior si sale antes por el lateral); un golpe válido no debe poder generar una trayectoria que salga por el lateral propio inmediatamente, y esto debe verificarse en el milestone de balance de físicas de la pelota. |
| Empieza el saque (tras punto o inicio de partida) y ninguno de los dos personajes está listo | El saque no debe iniciar movimiento de la pelota hasta que ambos personajes estén en su posición inicial de esa mitad; el saque es siempre desde el reposo en X=0, Y=0, Z=140, nunca desde una posición intermedia. |
| Se alcanza 7-7 o más (ambos superan el umbral por algún fallo de sincronización) | No debería ser posible: la partida debe terminar en el instante en que un jugador alcanza 7, sin permitir que el otro anote en el mismo intercambio. Es una condición de corrección a validar en el milestone de marcador, no una regla de diseño adicional (no hay "ventaja" en v1). |
| El jugador intenta moverse más allá del límite lateral de su zona | El personaje se detiene en el límite; no hay teletransporte, rebote ni salida de la geometría de la pista. |
| El jugador intenta cruzar al lado contrario | Movimiento bloqueado en la línea central (X = 0); es una restricción dura, no una penalización puntuable. |
| La pelota golpea a un personaje sin que se haya pulsado el botón de golpe (colisión pasiva) | No debe devolver la pelota: la devolución solo ocurre por golpe válido dentro de ventana. El contacto pasivo, si ocurre visualmente, no altera la trayectoria (para no romper la regla de "el golpe es manual"). Cómo se resuelve visualmente ese contacto pasivo (traspaso, leve colisión física decorativa, etc.) es una decisión de implementación posterior, no de esta especificación. |
| La partida termina a mitad de un intercambio (pelota en el aire cuando se alcanza el 7) | El punto que hace llegar a 7 debe resolverse completamente (la pelota debe completar su cruce de línea de fondo) antes de declarar fin de partida; no se corta la pelota a mitad de vuelo. |

---

## 10. Qué debe quedar configurable para balance

Estos valores deben poder iterarse sin recompilar lógica (UPROPERTY editable
y/o DataAsset de balance), porque son los que definirán la dificultad y el
"feel" real del juego más allá de esta especificación:

- Velocidad base de la pelota y su posible incremento progresivo durante el
  rally (si se decide que la pelota acelere; no está definido aquí si existe
  o no aceleración, se deja como parámetro a decidir en balance).
- Duración de la ventana de golpe (la franja temporal de la sección 4).
- Tamaño de la zona de alcance espacial de la mano (radio/anchura de
  impacto alrededor del personaje).
- Velocidad de desplazamiento lateral del jugador y de la IA.
- Ancho jugable de la pista en Y (límites laterales de movimiento y de
  salida de pelota).
- Profundidad de referencia en X de cada zona de personaje (actualmente
  -850 / 850 como posiciones iniciales, pero el margen de la zona de
  impacto en torno a esa profundidad debe ser ajustable).
- Parámetros de dificultad/predicción de la IA (qué tan pronto reacciona,
  margen de error introducido a propósito, etc.).
- Tiempo de pausa/transición entre el punto anotado y el nuevo saque.

Qué debe quedar fijo (reglas, no números de balance):

- Que el golpe sea manual y dependiente de una ventana de tiempo (no
  automático bajo ninguna configuración de dificultad).
- Que el golpe siempre vaya acompañado de una animación de golpe visible.
- Que los personajes no puedan cruzar la línea central.
- Que el movimiento de los personajes sea lateral (no de profundidad) en v1.
- Que la victoria se determine al primer jugador en llegar a 7 puntos, sin
  regla de ventaja.
- Que la cámara sea fija y única.
- Que no exista sesión online ni segundo jugador humano.

---

## 11. Siguiente paso

Siguiente paso: pasar esta especificación a `unreal-architect`.
