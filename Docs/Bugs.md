# Reporte de bugs - Unbreathe

Registro de errores y avisos encontrados durante las pruebas del juego.
Unity 6 (`6000.3.25f1`). Responsable de pruebas: Sandro.

## 1. Cómo reportar un bug

Cada bug lleva su propia ficha con estos campos:

| Campo | Qué escribir |
|---|---|
| ID | `BUG-01`, `BUG-02`... |
| Escena | Dónde ocurrió (`MainMenu`, `Primer Plano`, `Segundo plano`, `Tercer Plano`) |
| Pasos para repetirlo | Qué se hizo, en orden |
| Resultado esperado | Qué debía pasar |
| Resultado obtenido | Qué pasó realmente |
| Gravedad | Alta / Media / Baja |
| Evidencia | Captura o mensaje de la Console |
| Estado | Abierto / En revisión / Corregido |
| Reportado por | Nombre |

### Escala de gravedad

| Gravedad | Cuándo usarla |
|---|---|
| **Alta** | El juego se cierra, se queda trabado o no se puede avanzar |
| **Media** | Algo no funciona como debería, pero se puede seguir jugando |
| **Baja** | Detalle visual, texto o aviso que no afecta el juego |

## 2. Avisos conocidos de la Console

Estos avisos aparecen al abrir o importar el proyecto. No impiden jugar, pero conviene tenerlos registrados.

| ID | Escena / Asset | Mensaje | Gravedad | Estado |
|---|---|---|---|---|
| AV-01 | `Assets/Furniture_ges1/interior/bank.FBX` | Un polígono de la malla `Box066` se cruza consigo mismo y fue descartado | Baja | Abierto |
| AV-02 | Modelo `GwangjuTheater_Interior.fbx` | Un polígono de la malla `GtTheaterSide` se cruza consigo mismo y fue descartado | Baja | Abierto |
| AV-03 | Modelo `DVDs` | La malla no tiene normales y Unity las recalcula automáticamente | Baja | Abierto |
| AV-04 | `Primer Plano` | Aviso de que se redujo la resolución de las sombras de luces puntuales para que quepan en el atlas de 2048x2048 | Baja | Abierto |

> Confirmar en la Console cuáles siguen apareciendo en la versión actual de `main` y actualizar la columna Estado.

## 3. Bugs encontrados jugando

Copiar la plantilla de abajo por cada bug nuevo.

### Plantilla

```
### BUG-XX: Título corto

- Escena:
- Pasos para repetirlo:
  1.
  2.
  3.
- Resultado esperado:
- Resultado obtenido:
- Gravedad:
- Evidencia:
- Estado: Abierto
- Reportado por:
```

### Lista de bugs

| ID | Título | Escena | Gravedad | Estado |
|---|---|---|---|---|
| | | | | |

## 4. Historial de revisiones

| Fecha | Versión probada (commit) | Bugs nuevos | Bugs corregidos | Notas |
|---|---|---|---|---|
| | | | | |
