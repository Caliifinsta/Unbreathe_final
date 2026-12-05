# Plan de pruebas - Unbreathe

Documento de pruebas del juego **Unbreathe** (Unity 6, versión `6000.3.25f1`).
Responsable de pruebas: Sandro.

## 1. Alcance

Se prueban las funciones que existen hoy en el juego: menú principal, menú de pausa, aviso y transición de puertas, fundido entre escenas, diálogos, audio y estabilidad general de las escenas.

| Escena | Archivo |
|---|---|
| Menú principal | `MainMenu` |
| Primer nivel | `Primer Plano` |
| Segundo nivel | `Segundo plano` |
| Tercer nivel | `Tercer Plano` |

## 2. Preparación

| Paso | Detalle |
|---|---|
| 1 | Clonar el repositorio y hacer **Pull** de `main` antes de probar |
| 2 | Abrir el proyecto con Unity `6000.3.25f1` |
| 3 | Abrir la **Console** (Window > General > Console) y dejarla visible durante las pruebas |
| 4 | Ejecutar las pruebas con **Play** desde la escena indicada en cada caso |

## 3. Controles de referencia

| Acción | Tecla |
|---|---|
| Moverse | `W` `A` `S` `D` |
| Interactuar | `E` |
| Pausa | `Esc` |

> Confirmar el resto de controles jugando y actualizar esta tabla.

## 4. Casos de prueba

Estado: **OK** (pasó), **FALLA** (no pasó), **N/A** (no aplica todavía).

### 4.1 Menú principal

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| MP-01 | MainMenu | Dar Play | La escena carga y el menú se ve con el estilo común (azul marino y cian), sin errores rojos en la Console | |
| MP-02 | MainMenu | Pasar el mouse sobre los botones | Los botones muestran el efecto hover | |
| MP-03 | MainMenu | Abrir Opciones | El fondo se oscurece y las opciones se leen con claridad | |
| MP-04 | MainMenu | Revisar la casilla de Pantalla Completa | La casilla es visible y cambia al hacer clic | |
| MP-05 | MainMenu | Mover el control de volumen | La pista del volumen se ve clara y el volumen cambia | |
| MP-06 | MainMenu | Iniciar el juego desde el menú | Carga la escena de juego sin errores | |

### 4.2 Menú de pausa

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| PA-01 | Primer Plano | Presionar `Esc` durante el juego | Aparece el menú de pausa y el juego se detiene | |
| PA-02 | Primer Plano | Presionar `Esc` otra vez | El menú se cierra y el juego continúa | |
| PA-03 | Primer Plano | Probar cada botón del menú de pausa | Cada botón hace lo que indica su texto | |
| PA-04 | Segundo plano | Presionar `Esc` | El menú de pausa también funciona en esta escena | |
| PA-05 | Tercer Plano | Presionar `Esc` | El menú de pausa también funciona en esta escena | |
| PA-06 | Primer Plano | Pausar y volver a jugar varias veces seguidas | No se duplica el menú ni quedan errores en la Console | |

### 4.3 Interacción con puertas

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| PU-01 | Primer Plano | Acercarse a la puerta del edificio | Aparece el aviso de interacción en pantalla | |
| PU-02 | Primer Plano | Alejarse de la puerta | El aviso desaparece | |
| PU-03 | Primer Plano | Presionar `E` junto a la puerta | Se carga la escena `Segundo plano` | |
| PU-04 | Primer Plano | Presionar `E` lejos de la puerta | No pasa nada | |
| PU-05 | Primer Plano | Con el menú de pausa abierto, presionar `E` cerca de la puerta | La puerta no responde mientras el juego está en pausa | |

### 4.4 Fundido a negro entre escenas

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| FU-01 | Primer Plano | Usar la puerta hacia `Segundo plano` | La pantalla se funde a negro, carga la escena y vuelve a aclararse, sin corte brusco | |
| FU-02 | Segundo plano | Esperar a que termine el fundido | El jugador puede moverse al terminar | |
| FU-03 | Primer Plano | Presionar `Esc` durante el fundido | El juego no se rompe ni se queda en negro | |
| FU-04 | Cualquiera | Cambiar de escena varias veces | No se acumulan errores en la Console | |

### 4.5 Diálogos y audio

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| DI-01 | Primer Plano | Activar un diálogo | El texto se ve completo y se puede avanzar | |
| AU-01 | Primer Plano | Escuchar al iniciar | Suena la música ambiental | |
| AU-02 | Segundo plano | Pasar de escena | La música no se corta ni se duplica | |
| AU-03 | Cualquiera | Cambiar el volumen en Opciones | El volumen del juego cambia | |

### 4.6 Estabilidad general

| ID | Escena | Pasos | Resultado esperado | Estado |
|---|---|---|---|---|
| GE-01 | Primer Plano | Jugar 5 minutos | Sin errores rojos nuevos en la Console | |
| GE-02 | Segundo plano | Jugar 5 minutos | Sin errores rojos nuevos en la Console | |
| GE-03 | Tercer Plano | Jugar 5 minutos | Sin errores rojos nuevos en la Console | |
| GE-04 | Cualquiera | Moverse por toda la escena | No se atraviesan paredes ni se cae el jugador fuera del mapa | |
| GE-05 | Tercer Plano | Encontrarse con el enemigo | El enemigo funciona sin errores en la Console | |
| GE-06 | Cualquiera | Revisar los FPS durante el juego | El juego se mantiene fluido | |

## 5. Registro de errores

Cada error encontrado se anota en `Docs/Bugs.md` con este formato:

| Campo | Qué escribir |
|---|---|
| ID | BUG-01, BUG-02... |
| Escena | Dónde ocurrió |
| Pasos para repetirlo | Qué se hizo, en orden |
| Resultado esperado | Qué debía pasar |
| Resultado obtenido | Qué pasó realmente |
| Gravedad | Alta / Media / Baja |
| Evidencia | Captura o mensaje de la Console |
| Estado | Abierto / Corregido |

## 6. Criterio de aprobación

Una versión se considera lista para presentar cuando:

- Todos los casos de las secciones 4.1 a 4.4 están en **OK**.
- No hay errores rojos en la Console al jugar las tres escenas.
- No quedan bugs de gravedad **Alta** abiertos.

## 7. Historial de ejecución

| Fecha | Versión probada (commit) | Probado por | Casos OK | Casos con falla | Notas |
|---|---|---|---|---|---|
| | | | | | |
