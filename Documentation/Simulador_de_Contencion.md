# Simulador de Contención

La primera vez que se entra a **Jugar**, hay que completar el simulador antes de iniciar Contención o Duelo local. Abrirlo o salir antes de terminar no desbloquea partidas. Después se puede volver a practicar desde **Jugar → Simulador** o **Opciones → Practicar en simulador**. **Opciones → Reset tutoriales** vuelve a exigir el entrenamiento; no borra récords, datos ni nombre.

El simulador vive en una escena propia. No crea GameManager, director de arena o pantalla de resultados. Usa movimiento, Dash, Parry, Firewall, proyectiles y pickups reales, pero no genera una run ni reparte progreso, puntaje de ranking o telemetría de partida. Al final permite empezar una Contención o volver al menú. Esc abre las opciones para volver, continuar o repetir la estación.

| Estación | Qué practica | Qué permite avanzar |
| --- | --- | --- |
| Movimiento | WASD/flechas y rodear cobertura | Pasar por tres marcas en orden |
| Dash | Atravesar una amenaza en el momento adecuado | Cruzar toda la franja con el impulso |
| Parry | Espacio, E o clic izquierdo; leer la trayectoria | Reflejar un proyectil; la torreta repite si se falla |
| Escudo | Distinguir protección temporal de esquivar | Absorber un impacto y consumir el escudo |
| Velocidad | Notar el cambio de desplazamiento | Recorrer el mismo tramo a velocidad normal y con el efecto, sin Dash |
| Compacto | Leer el espacio y el temporizador | Cruzar una ranura física mientras el efecto está activo |
| Phase Dash | Contrastar el Dash normal con el potenciado | Probar primero contra una pared y después cruzarla con Phase Dash |
| Firewall Burst | Diferenciar Datos y powerups | Cargar la barra y activar Q/R/clic derecho con el objetivo en alcance |
| Breach | Leer el aviso, buscar ruta y escapar | Entrar al portal antes de que alcance el barrido |

No hay espera obligatoria entre estaciones: avanza el jugador tras completar la acción. Cada ejercicio muestra una instrucción, controles y, cuando corresponde, el indicador de recarga o duración con su ícono. Los títulos usan Pixelmax y los textos funcionales usan Liberation Sans; ambas fuentes vienen incluidas en el proyecto. El cronómetro de Velocidad compara las pasadas reales del jugador, no garantiza que una pasada con desvíos sea más rápida. El barrido empieza con el primer movimiento; si alcanza al jugador, se repite solo Breach. Los powerups vuelven a estar disponibles si vencen antes del objetivo.

En las partidas normales se restauró el ritmo previo a las fases y se dejaron las ayudas contextuales de eventos de arena y Breach. La guía del Archivo sigue disponible para consultar controles. No se cambia la configuración de telemetría.

## Prueba manual

1. Resetear solo tutoriales. Entrar a Jugar y comprobar que no haya un botón para saltear el simulador. Salir a mitad del entrenamiento y volver a Jugar: debe seguir bloqueado. Tras cruzar Breach y elegir Finalizar, volver al menú y comprobar que Contención y Duelo local se desbloquearon. Repetir Reset tutoriales para verificar que el requisito vuelve.
2. Recorrer las nueve estaciones. En Parry, dejar pasar un disparo y reflejar el siguiente. En Phase Dash, intentar cruzar primero con Dash normal y luego dejar vencer el powerup antes de reintentar. En Firewall, probar primero desde lejos para ver cómo se recupera la carga.
3. En Breach, comprobar que se puede leer antes de mover, que el fracaso reinicia únicamente el ejercicio y que se puede acabar el recorrido. Entrar a una run desde el final y verificar el ritmo normal.
4. Repetir en una ventana angosta y en pantalla completa. Verificar que la arena, los textos, la barra de habilidad y los botones no se superponen.
