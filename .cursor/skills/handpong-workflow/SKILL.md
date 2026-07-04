\---

name: handpong-workflow

description: Arquitectura, reglas y flujo seguro para desarrollar HandPong3D en Unreal Engine 5.8. Usar al planificar, programar, crear assets, animaciones, UI, IA o pruebas del juego.

\---



\# HandPong3D workflow



\## Objetivo



Construir un Pong 3D con personajes humanoides que deben ejecutar manualmente

un golpe con la mano para devolver la pelota.



\## Alcance de la primera versión



\- Windows.

\- Un jugador contra IA.

\- Cámara fija elevada.

\- Movimiento restringido a cada mitad de la pista.

\- Botón de golpe.

\- Ventana de impacto sincronizada con animación.

\- Marcador a siete puntos.

\- Reinicio de saque.

\- HUD básico.

\- Manny y Quinn como personajes iniciales.



\## Separación de responsabilidades



Implementar en C++:



\- Movimiento y trayectoria de la pelota.

\- Validación del golpe.

\- Ventana activa del golpe.

\- Límites de movimiento.

\- Marcador y estados de partida.

\- Saque y reinicio.

\- Predicción y dificultad de la IA.



Implementar en Blueprint o assets:



\- Variantes visuales de personajes.

\- Materiales.

\- Pista.

\- Cámara.

\- Animation Montage.

\- Animaciones.

\- Widgets.

\- Niagara.

\- Sonidos.



\## Seguridad



\- No eliminar ni renombrar assets sin autorización explícita.

\- No mover carpetas completas.

\- No modificar contenido de Engine.

\- No realizar llamadas MCP simultáneas desde dos agentes.

\- Antes de una operación grande comprobar git status.

\- Guardar y compilar cada Blueprint modificado.

\- Verificar el resultado después de cada operación.

\- Trabajar solo en el milestone solicitado.



\## Convenciones



\- C++: prefijo HP en las clases.

\- Blueprint: BP\_HP\_.

\- Widget: WBP\_HP\_.

\- Material: M\_HP\_.

\- Instancia de material: MI\_HP\_.

\- Animación: A\_HP\_.

\- Montage: AM\_HP\_.

\- Niagara: NS\_HP\_.

\- Nivel: L\_HP\_.

\- Input Action: IA\_HP\_.

\- Input Mapping Context: IMC\_HP\_.



\## Flujo de trabajo



1\. Analizar el milestone.

2\. Enumerar archivos y assets afectados.

3\. Proponer el cambio.

4\. Implementar solo el alcance aprobado.

5\. Compilar código.

6\. Compilar Blueprints.

7\. Guardar assets.

8\. Probar en Play In Editor.

9\. Informar de archivos, assets, pruebas y riesgos.

