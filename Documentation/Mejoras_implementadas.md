# Implementación de las 30 ideas

Cada mejora se implementa y registra en un commit separado. Los archivos del Excel se conservan para el seguimiento manual.

## Adicional: tutorialización con curva de aprendizaje

El aprendizaje inicial se organiza en cinco fases dentro de la run, no en una cadena de cuadros: **movimiento y orientación → Dash → Parry → recursos → integración con estados y eventos**. Hay una pista breve de práctica, una sola lección ordinaria cada ocho segundos de juego activo como mínimo y una protección de 1,25 segundos contra confirmar accidentalmente un cuadro recién abierto. La lectura, las pausas, transiciones y selección de mejoras no cuentan como práctica.

La primera fase exige diez segundos de práctica después de confirmar movimiento y tres de desplazamiento real. Dash reserva doce segundos y propone dos usos aceptados; Parry reserva doce segundos y propone dos intentos aceptados o un acierto real. Los recursos tienen otra ventana de doce segundos tras su explicación y una recogida. Existen salidas por tiempo de práctica —26 segundos para Dash y 30 para Parry/recursos— para que un error del principiante no bloquee permanentemente el resto del juego. Esas salidas representan exposición, no una certificación de dominio. Nunca se avanza únicamente por dejar correr el reloj antes de leer la lección.

El HUD deja de encadenar seis diapositivas: el reloj se explica por separado y las barras relevantes se encuadran cuando se enseña su mecánica. Los controles de teclado y mouse se conservan. Firewall se presenta al estar cargado y después de llegar a recursos; no se exige tenerlo disponible para avanzar al entorno. Las oportunidades tempranas de datos se recuerdan; la explicación de un powerup espera a que haya un efecto activo, en lugar de describir uno ya vencido.

Solo mientras quedan fases básicas pendientes se posponen estados especiales, maquinaria/eventos, pulsos y State Hijack; mejoras y contratos esperan al bloque de recursos. No se modifican velocidades, ataques, valores de score ni los tiempos base de la curva: al completar las bases vuelven a regir los desbloqueos normales. Jugadores con las cuatro lecciones básicas ya confirmadas conservan su progreso y entran directamente a integración. El modo sin tutorial, versus, QA y los atajos de inicio avanzado no sufren ese aplazamiento.

Los avisos nativos siguen visibles. Una Breach puede interrumpir el intervalo entre lecciones cuando las bases ya están aprendidas; las demás explicaciones de eventos esperan una aparición real compatible con el ritmo, sin marcar como visto un evento pospuesto ni reproducir un aviso antiguo. Abrir un cuadro no guarda su finalización. Se guardan fase, práctica parcial y acciones al confirmar lecciones, cambiar de fase, morir o salir, sin escrituras por frame. Reset tutoriales borra también este avance, sin borrar progreso de juego ni nombre del ranking.

Validación: 33 comprobaciones deterministas de orden, práctica real, intervalos, pausas, fallos, persistencia y caché de lecciones pospuestas; se mantienen las 12 comprobaciones de continuidad tras una muerte temprana. Compilación conjunta sin errores. Pendiente probar en Play Mode la duración percibida de las fases y el encuadre de las pistas. Para reproducir el caso de principiante, usar **Opciones → Reset tutoriales**; no hace falta borrar toda la partida guardada.

## Adicional: telemetría opcional en Google Sheets

Se agregó una salida remota de los resúmenes locales de runs mediante un receptor de Apps Script y una hoja privada del desarrollador. Incluye una cola persistente acotada, reintentos con espera creciente, lotes de hasta cinco registros y deduplicación por run. El consentimiento viene desactivado y se controla en Opciones → Datos de juego; no se sube el historial anterior ni se envían nombres del ranking o credenciales de Firebase. La baja invalida los pendientes y reinicia el seudónimo local, sin prometer borrar filas ya recibidas por Google.

El receptor valida datos y tamaños, protege textos contra fórmulas y permite actualizar a pedido un resumen de supervivencia, abandonos, muertes tempranas, uso de Parry y distribuciones por arena, causa, estado, clase y versión. Los indicadores de retorno son aproximados por instalación, no retención D1/D7 ni una medición de satisfacción. Las runs del banco de QA se excluyen del envío. No altera el ranking ni el registro local existente.

Validación: 16 pruebas deterministas de cola y 22 del receptor con servicios simulados, más compilación conjunta de gameplay sin errores. La conexión viene deshabilitada hasta crear/desplegar la hoja y completar el JSON de configuración. Pendientes la prueba contra la cuenta real de Google y la revisión visual en Play Mode. Instrucciones completas en `Documentation/Telemetria_Google_Sheets.md`.

## Corrección: continuidad de tutoriales después de morir

Al iniciar otra run se reiniciaban los indicadores temporales, pero el disparador de movimiento salía de la revisión incluso cuando su cuadro ya estaba completado y no se abría. Al no registrar ese descarte en la caché de la nueva run, se repetía cada frame y bloqueaba los tutoriales posteriores. Algunos disparadores de combate podían interrumpir la revisión de forma similar.

Ahora todo tutorial ya gestionado se recuerda en la run actual, aunque su finalización provenga del guardado. Los disparadores solo interrumpen la revisión cuando efectivamente abren un cuadro. Abrir o descartar un cuadro no guarda su finalización: esa escritura sigue reservada a su confirmación completa. Tampoco se abre un tutorial cuando la run ya no está activa, incluida la secuencia de derrota. No se borran los tutoriales vistos, preferencias ni progreso del jugador.

Validación: doce comprobaciones de continuidad tras una muerte temprana, cuadros interrumpidos, eventos independientes, desactivación voluntaria y conservación del progreso. Compilación conjunta de gameplay sin errores. Pendiente reproducir en Play Mode la primera derrota y el reintento con tutoriales pendientes.

## 27. Resumen breve y útil de la derrota

El resultado individual reúne la causa de muerte ya capturada, la clasificación por letras, un hito destacado de la run y cuatro métricas: puntos, tiempo, datos ganados y Parrys exitosos. El hito usa únicamente contadores reales de la run; prioriza brechas superadas, contratos completados, mejoras elegidas, Parrys y datos recogidos. Si no hubo ninguno, usa «Supervivencia», sin inventar un desbloqueo o una cadena de acciones.

Se leen los contadores en memoria que ya usa la telemetría, sin otro guardado ni lectura de red. Los contadores dejan de aceptar eventos al cerrar el registro. La letra conserva la jerarquía visual; el hito ocupa una sola línea. Las métricas usan una fila de cuatro tarjetas en ventanas amplias y dos filas de dos en las angostas, con scroll donde hace falta y acciones fuera del cuerpo desplazable. Versus conserva su resultado independiente.

Validación: diez comprobaciones del resumen y sus prioridades, veintiuna de geometría del resultado (cuatro nuevas respecto de la validación previa), y compilación conjunta. Pendiente comparar los contadores con una run real y comprobar la jerarquía, scroll y contraste en Play Mode. No cambia los umbrales de clasificación ni los premios.

## 26. Opciones de accesibilidad visual

Opciones incluye una página de Accesibilidad con controles persistentes para impactos de cámara y destellos, ambos desde 0 hasta 100 %, y acceso al ajuste existente de movimiento decorativo. Los defaults conservan el aspecto previo y Reset opciones restaura también los nuevos valores. Se validan los números como el resto de las preferencias.

El control de cámara escala sacudida y zoom de impacto de GameFeelDirector al aplicarlos, sin alterar el encuadre base. El de destellos actúa sobre el flash de derrota, el de la cuenta regresiva, interferencias y separación RGB de texto de menús, y los blanqueos de impacto del jugador y la anomalía. No escala la opacidad de los telegraphs, los fondos de lectura ni los controles. Los iconos, glifos, flechas y ejemplos por forma conservan las señales que complementan el color. Los ejemplos de la guía y el flotado de los hubs respetan el ajuste de movimiento.

Validación: diez comprobaciones de escala, apagado, defaults y valores inválidos, revisión de cada punto de integración y compilación conjunta. Pendiente comprobar cámara, flashes, persistencia y contraste en Play Mode. No es una certificación de ausencia de fotosensibilidad ni un filtro universal sobre cada partícula del juego.

## 24. Volver a consultar controles y mecánicas

Archivo incluye una Guía de mecánicas con ocho fichas: movimiento, Dash, Parry, Firewall, datos/powerups, Phase Dash, Breach y State Hijack. Cada una presenta una explicación breve, sus controles reales y un ejemplo visual animado. Los ejemplos usan las formas del juego, sin crear actores de gameplay ni iniciar una run.

Se pueden consultar incluso con las pausas tutoriales desactivadas, y los flags existentes señalan los tutoriales ya vistos. La guía no marca tutoriales como completados ni reinicia su progreso. Tiene navegación anterior/siguiente, vuelta a Archivo y scroll para ventanas bajas, incluido el propio hub de Archivo. No altera ranking, recompensas o dificultad. Validación: trece comprobaciones del contenido y sus controles, compilación de gameplay y revisión de navegación sin escrituras de progresión. Pendiente comprobar ejemplos, scroll y texto en Play Mode.

## Adicional: espera finita en las peticiones de Firebase

Las lecturas del top, la lectura del récord personal, la escritura condicional y las peticiones de autenticación configuran un timeout por petición. Por defecto es de quince segundos. El campo opcional `requestTimeoutSeconds` del JSON de configuración permite ajustarlo entre cinco y sesenta segundos; un valor ausente, cero o negativo usa el valor por defecto, nunca una espera ilimitada.

Un fallo de conexión sigue las rutas de error existentes: conserva el récord pendiente y la identidad, y permite terminar el intento en vez de dejar una petición de red sin límite configurado. El límite corresponde a cada petición, no al lote completo ni a una promesa de tiempo total de toda la autenticación. No introduce reintentos periódicos ni cambia las reglas, la caché o el criterio de récord superior.

Validación: ocho comprobaciones del rango y compatibilidad de configuración, revisión de todos los constructores de peticiones y compilación conjunta. No se realizaron llamadas a Firebase. Pendiente probar con red lenta o interrumpida que Unity informe el timeout y libere el intento de lectura/subida.

## Adicional: causa de derrota en el título existente

La pantalla de derrota individual muestra una etiqueta breve de la causa conocida en lugar del título genérico. Distingue contacto con la anomalía, clon de Split, proyectil, eco de Replay Predator, espinas de Core y barrido de Breach. No añade otro párrafo ni otra fila al resultado: conserva el foco en la letra de rendimiento y las estadísticas.

La causa se toma de la primera solicitud de derrota aceptada, antes de la cinemática, y se limpia al comenzar otra run. Una causa desconocida conserva el título configurado; no se infiere un culpable por proximidad. Versus mantiene su resultado propio. Validación: diez comprobaciones del catálogo y los casos sin causa, revisión de la captura y compilación conjunta. Pendiente comprobar las etiquetas y su ajuste de fuente en Play Mode.

## Adicional: resultados sin superposiciones en ventanas bajas

La pantalla de derrota individual conserva el título y las acciones fuera del cuerpo desplazable. La letra de rendimiento y las tres estadísticas usan una región con scroll únicamente cuando no entran en la altura disponible. Esto evita que la distribución fija de 190 píxeles para la letra y las estadísticas a 270 píxeles invadan los botones al reducir la ventana.

Se mantiene la distribución vertical habitual en ventanas grandes. Las cifras de las métricas ajustan su fuente al ancho de su tarjeta para no dibujarse encima de la siguiente. La posición del scroll se reinicia al entrar en derrota; no cambia la clasificación ni el bloqueo inicial de interacción. Validación: diecisiete comprobaciones geométricas para cinco alturas y el espacio del scrollbar, más compilación conjunta. Pendiente comprobar scroll, animación y tamaños de ventana en Play Mode. La pantalla de resultado de Versus no forma parte de este cambio.

## Adicional: conservar identidad al renovar la sesión de Firebase

Un fallo de red, una renovación rechazada o un 401 al leer el ranking ya no elimina el UID y la credencial de renovación para crear otra cuenta anónima. El 401 invalida únicamente el acceso temporal; el siguiente intento usa la identidad guardada. Un fallo de renovación deja el envío pendiente y comunica el problema, sin recurrir al alta de otra identidad.

Solo una instalación sin UID ni credencial de renovación puede iniciar un alta anónima. Las respuestas deben incluir los campos necesarios y, si había un UID, pertenecer al mismo usuario. Una credencial faltante o revocada queda como un problema explícito: no se recupera automáticamente la cuenta ni se borra la progresión para resolverlo.

Los lectores y el uploader comparten un único intento de autenticación concurrente, incluso si ese intento falla. Se impide que un token viejo siga usándose tras una renovación fallida y el log de ese fallo ya no incluye el cuerpo de la respuesta. Validación: once pruebas de la política de identidad, revisión de las rutas de autenticación y compilación conjunta. No se realizaron llamadas ni escrituras remotas. Pendiente comprobar con Firebase real los casos de sesión vencida, desconexión, 401 y petición simultánea.

## Adicional: preferencias numéricas resistentes a valores inválidos

Volumen general, música, SFX, escala de menú, escala del HUD e intensidad de movimiento validan que sus valores sean finitos al leer y al guardar. Si aparece NaN o infinito usan el valor por defecto de esa opción; los valores finitos fuera de rango conservan el recorte a los límites existentes.

Se preservan el mute voluntario, los extremos permitidos y cualquier configuración válida. Leer una preferencia corrupta no borra progresión ni escribe en disco para repararla: devuelve un valor seguro hasta que el usuario vuelva a ajustarla. No modifica los rangos configurados. Validación: diez pruebas de límites, defaults, NaN, infinitos y mute, más compilación conjunta. Pendiente comprobar la propagación visual y de audio en Unity con preferencias de prueba.

## Adicional: pausa consistente de la anomalía y sus ataques

La anomalía no procesa cambios de estado, navegación ni habilidades con el reloj detenido o durante una transición. Esto incluye el input manual de estado en Versus. Split, el controlador de nivel tres, Replay Predator, Checksum Lattice, Signal Possession y los proyectiles también detienen sus actualizaciones de gameplay. El guardado de muestras del jugador no avanza detrás del menú.

Los callbacks físicos del jefe, clones y proyectiles respetan esa protección. No se borra la velocidad al pausar ni se reinician estados o enfriamientos: al continuar retoman sus valores. La presencia del enemigo se distingue de su capacidad de hacer daño para que el indicador de inmovilización pueda seguir visible y congelado en pausa. Se conserva la limpieza al terminar la run o perder al propietario.

Validación: ocho pruebas de la política compartida de reloj, recompilación de las diez comprobaciones de input y compilación conjunta. Pendiente comprobar en Play Mode cada estado, sus objetos secundarios y la pulsación de Enter/Ctrl en Versus durante la pausa. No constituye una auditoría de todos los eventos ambientales del mapa.

## Adicional: conservar el mejor récord pendiente de Firebase

Una respuesta de subida para 2000 puntos ya no borra un pendiente más nuevo de 2001. Solo se elimina el pendiente si el puntaje confirmado es igual o mayor. Si Firebase ya contiene ese récord o uno superior, se reconoce sin volver a escribirlo y se limpia únicamente lo que esa confirmación cubre.

Las subidas pasan por un único proceso que consulta el pendiente más alto al completar cada operación. También toma un récord nuevo que haya llegado durante la autenticación o la lectura, antes de gastar una escritura en el anterior. Mantiene la condición ETag para no sobrescribir una actualización remota concurrente y solicita como máximo una actualización del top al terminar un lote que haya escrito datos. Una confirmación de algo que ya existía no fuerza otra lectura del top.

Ante un error, conflicto o ausencia de ETag, conserva el pendiente para el siguiente intento normal y no entra en un bucle de reintentos. La lectura exitosa tras renovar la autenticación también puede reactivar el envío pendiente. No cambia las reglas de Firebase ni envía récords de prueba. Validación: once comprobaciones de la política de confirmación, revisión de la serialización de coroutines y compilación conjunta. Pendiente probar la secuencia completa con red lenta, error de conexión y dos récords consecutivos contra Firebase.

## Adicional: controles consultables desde pausa

La pausa incluye un botón Controles que abre una referencia breve de teclado y mouse, organizada por acción e input. En modo normal incluye ambas opciones del mouse, movimiento con WASD o flechas, dash, Parry, Firewall y State Hijack. En Versus separa J1 y J2, muestra el cambio de estado de la anomalía y omite mouse e Hijack, que no están habilitados allí.

La referencia reemplaza temporalmente el menú: no agrega texto permanente al HUD. Volver o Escape retorna a la pausa, sin reanudar el juego. Tiene scroll para pantallas bajas y ajusta las etiquetas a sus columnas. No implementa remapeo ni pretende ser una guía de mando; los textos reflejan los bindings actuales y deben actualizarse si cambian. Validación: catorce comprobaciones del catálogo, revisión de las rutas de teclado/mouse y compilación conjunta. Pendiente comprobar clics, scroll y resoluciones en Play Mode.

## Adicional: bloqueo efectivo de habilidades durante pausa

El jugador deja de leer acciones y de escanear amenazas cuando el reloj está detenido o hay una transición de escena. Las activaciones directas de Firewall, Parry, dash y State Hijack comparten la protección, y Orbit Guard no hace escaneos mientras está pausado. No se consumen cargas ni se inician efectos detrás del menú.

El menú procesa Escape antes que el controlador del jugador. Al reanudar se bloquean las acciones durante ese frame para que el mismo input no active una habilidad. No se elimina la velocidad física ni se reinician cooldowns al pausar. Las acciones tutoriales conservan su ruta explícita una vez que el tutorial devuelve el control. Validación: diez pruebas de la política de input, incluyendo pausa, transición, reanudación y cámara lenta positiva, más compilación conjunta. Pendiente comprobar en Play Mode todas las teclas y el clic de Continuar.

## Adicional: confirmar reinicio o abandono desde pausa

Reiniciar o volver al menú desde pausa abre una confirmación breve con dos opciones: cancelar o ejecutar la acción elegida. El menú y sus botones dejan de dibujarse mientras esa confirmación está abierta, evitando entradas hacia controles que estuvieran detrás. No se confirma automáticamente con Enter ni se reutiliza el clic inicial como una segunda aceptación.

Escape cierra la confirmación sin reanudar la partida; cancelar también conserva la pausa. La acción se consume una sola vez y se limpia al abandonar el estado de pausa. Los accesos de la pantalla de derrota mantienen su comportamiento. Al confirmar una salida se registra su motivo explícito en la telemetría local antes de cambiar de escena.

La ventana reutiliza tipografía y botones existentes, con amarillo de advertencia y solo una línea explicativa. Validación: nueve comprobaciones de solicitud, cancelación, elección y consumo único, más compilación conjunta de gameplay. Pendiente probar el clic real, Escape y encuadre en varias resoluciones en Play Mode.

## Adicional: contexto del final de cada run en telemetría local

Cada registro nuevo incluye `schemaVersion: 2` y un bloque `endContext` con causa, arena, estado actual del jefe, posición del jugador y segundos de gameplay al aceptar el final. La primera captura se conserva aunque lleguen más contactos, termine la cinemática o se destruya la escena. Los campos existentes y los archivos históricos no se reescriben.

Las rutas letales actuales distinguen contacto del jefe, clon de Split, proyectil, fantasma de Replay Predator, espinas de Core y barrido de Breach. La API de salida también distingue reinicio, regreso al menú, cierre de aplicación y destrucción genérica de escena. `enemyState` representa el estado observado al aceptar la derrota, no necesariamente el que creó un proyectil anterior. Una causa no informada queda como `unknown`: no se adivina.

Los datos se acumulan en memoria y aprovechan el guardado único al terminar, sin nuevos envíos a Firebase, consultas de red ni escrituras por frame. Cerrar durante la cinemática conserva la derrota ya aceptada en lugar de clasificarla como abandono. Validación: diez pruebas de primera captura, independencia entre runs y normalización de campos, revisión de todos los puntos de derrota y compilación conjunta. Pendiente verificar los JSONL generados en una run real, reinicio y cierre de build.

## Adicional: recogida única de recompensas

Los pickups de puntos y powerups se cierran antes de entregar su recompensa y desactivan su collider inmediatamente. Esto evita que varios contactos físicos en el mismo frame dupliquen puntos, efectos, carga de Firewall, estadísticas, audio o partículas mientras Unity espera para destruir el objeto. Al vencer también se cierran antes de pedir su destrucción.

Se reconoce al jugador desde sus colliders hijos. Un contacto en pausa, durante su muerte, durante el consumo de Breach o fuera de una run activa no consume el pickup; uno posterior válido puede recogerlo. No cambia el valor ni el efecto de las recompensas. Validación: siete comprobaciones de recogida única, expiración, contactos inválidos e independencia entre pickups, más compilación de gameplay sin errores. Pendiente comprobar callbacks físicos con varios colliders en Play Mode.

## Adicional: aviso de dash recargado en el jugador

La carcasa del jugador produce un pulso cian breve cuando el dash pasa de no disponible a listo. No se dispara al aparecer, no se repite mientras permanece listo y se cancela si el jugador vuelve a gastarlo. Usa la disponibilidad real del controlador, no una copia del cooldown, por lo que también espera que termine un dash todavía activo.

Se reutiliza la carcasa existente: no agrega texto, iconos, objetos ni sonidos. El movimiento respeta la intensidad visual configurada y se congela al pausar. Los colores de aviso de Phase Dash, fallo de Parry y los flashes de éxito conservan prioridad; Firewall listo conserva su color. Validación: nueve comprobaciones del detector de disponibilidad y su reinicio, más compilación conjunta sin errores. Pendiente comprobar la intensidad del pulso en Play Mode.

## Adicional: vencimiento legible de powerups en el suelo

Los powerups muestran una barra amarilla durante sus últimos tres segundos disponibles en la arena. Indica el tiempo antes de desaparecer, no la duración del efecto tras recogerlos. Un pickup con vida menor a tres segundos usa su vida total como referencia, sin comenzar con la barra parcialmente vacía.

El aviso no añade texto ni reemplaza los iconos. Usa dos renderers creados una sola vez al entrar en la ventana de advertencia y conserva el tamaño de mundo, separado del flotado del icono. Se destruye junto con el pickup y comparte su reloj de gameplay. No modifica recogida, recompensas ni duración. Validación: once pruebas de límites, vidas cortas y valores inválidos, y compilación conjunta sin errores. Pendiente comprobar contraste y solapamientos en Play Mode.

## Adicional: pausa al perder el foco

Una run activa se pausa al cambiar de ventana o suspender la aplicación. Al volver permanece en pausa hasta que el jugador elige continuar. Se usa el menú de pausa existente, sin otro overlay ni una segunda autoridad sobre el reloj.

No interrumpe cuenta regresiva, derrota, transiciones ni tutoriales que ya congelaron el juego. Si la run empieza a avanzar mientras la ventana sigue en segundo plano, se aplica la pausa en la siguiente actualización. También se ignora Escape mientras la aplicación está en segundo plano. Validación: ocho comprobaciones de la política de pausa y compilación conjunta de gameplay sin errores. Pendiente probar Alt+Tab, minimizar y volver desde una transición en una build.

## 13. Avance: lectura de la inmovilización real del jefe

El jefe muestra una pequeña marca neutra y una barra mientras su temporizador de inmovilización está activo por Parry, Firewall o Containment Lock. La barra sigue el tiempo real restante y toma como referencia el mayor tiempo observado en esa inmovilización; una extensión del efecto actualiza esa referencia. No es una cuenta regresiva del estado especial ni predice cuándo termina un ataque.

La señal conserva su tamaño de mundo aunque el cuerpo se deforme, usa cuatro renderers reutilizados y no crea objetos por frame. Se oculta con el enemigo, durante la llegada protegida, al terminar la run o al reiniciar sus visuales. El reloj sigue siendo el del gameplay y no avanza al pausar. Se mantienen los colores del cuerpo y las señales de ataque: ni el contacto, ni los proyectiles, ni las habilidades se vuelven inofensivos.

Esto mejora la lectura de la inmovilización, pero **no completa la idea 13 como una ventana segura general**: requeriría decidir qué habilidades se interrumpen y revisar el balance de cada estado. Validación: compilación de gameplay sin errores y revisión de tiempo, visibilidad y reutilización. Pendiente Play Mode para comprobar contraste, escala y convivencia con los glifos de estado.

## 16. Identidad y duración de State Hijack

El slot de la habilidad capturada muestra el glifo existente del estado de origen, el efecto y su duración configurada cuando corresponde. Los efectos instantáneos se describen como acciones, sin un temporizador ficticio. La duración informada corresponde al efecto tras activarlo: la captura guardada no caduca.

Orbit Guard muestra su tiempo restante real y una barra mientras está activo y no hay otra captura ocupando el slot. El aviso de ejecución deja de mostrar F como si la habilidad siguiera disponible. No se cambian iconos base, efectos ni duraciones. Validación: compilación conjunta sin errores y revisión del origen de los valores y sus condiciones de visualización. Pendiente comprobar el ajuste del texto en distintas resoluciones en Play Mode.

## 14. Respuesta clara cuando el Parry no conecta

El jugador recibe un aviso breve y un pulso amarillo cuando intenta hacer Parry durante la recarga, no tiene cargas en Versus o termina su ventana sin contacto. Se muestran hechos comprobables: no se atribuye el fallo a un input temprano, tardío o fuera de alcance sin evidencia. Un Parry exitoso o una nueva activación limpia el aviso anterior.

El indicador reutiliza un solo componente por jugador, limita repeticiones y no captura eventos de input. Respeta la pausa y se oculta durante la muerte o el consumo de Breach. No modifica ventanas, cargas ni enfriamientos. Validación: compilación conjunta sin errores y revisión de las rutas de entrada, expiración y éxito. Pendiente comprobar ubicación y contraste en Play Mode.

## 15. Dirección visible del proyectil reflejado

Cada reflexión puede mostrar una flecha verde breve delante del proyectil durante 0,28 segundos. La señal sigue su velocidad real, incluidas correcciones posteriores de trayectoria, y conserva un tamaño de mundo legible aunque el sprite del proyectil sea pequeño. No reemplaza sus iconos ni cambia hacia dónde se refleja.

Se limita a cuatro señales simultáneas para no saturar la arena durante reflejos múltiples. El efecto se desvanece y se elimina al vencer, destruirse o desactivarse el proyectil. Su reloj respeta la pausa. Validación: compilación conjunta y revisión del seguimiento, límite y liberación del efecto. Pendiente comprobar legibilidad y duración en Play Mode.

## 11. Preparación y ejecución reales del jefe

La firma visual del jefe antes pasaba de amarillo a rojo mediante un reloj decorativo de entrada. Ese reloj no coincidía con los ataques que se repiten dentro del mismo estado. Ahora Expansion Shoot, Phase Blink, Pincer Barrage, Signal Jam, Orbit Barrage y Map Recompile exponen si su aviso real está activo. La firma reaparece en amarillo durante cada carga y muestra rojo al ejecutarse; su deformación también sigue esas fases en vez del porcentaje transcurrido del estado.

Se conserva el estilo y los sprites del slime. Los seis ataques revisados no aparentan una recuperación al final del reloj del estado si todavía están activos. Los demás estados mantienen sus señales nativas y su identidad; esta mejora no añade nuevas ventanas de vulnerabilidad ni altera duraciones o ataques.

Validación: compilación conjunta y revisión de cada flag o telegraph que alimenta la presentación. Pendiente comparar señales y repetición de cargas en Play Mode. La idea 13 sigue pendiente de definir: el aturdimiento actual suspende la persecución, pero las habilidades continúan actualizándose, por lo que no debe presentarse como una oportunidad segura general.

## 10. Alcance legible de los campos de Archive

El dibujo anterior usaba un radio independiente de 2,8 unidades que además se encogía al pulsar, mientras la fuerza alcanzaba 3,6 unidades. Ahora el borde permanece fijo en `influenceRadius`, incluyendo sus modificaciones en Caos. Un relleno tenue usa el mismo factor de caída radial que la física: se intensifica hacia el centro. El amarillo identifica el aviso y el rojo el campo activo; solo respira el núcleo.

Un sprite procedural compartido y cacheado reemplaza la superficie anterior. No se añaden capas decorativas ni se cambian las fuerzas, duraciones o radios efectivos. El borde representa el alcance de entrada del jugador: los objetos ya capturados pueden seguir orbitando fuera, y los obstáculos conservan su regla de captura más amplia.

Validación: compilación conjunta y revisión del uso del mismo radio y factor de caída en dibujo y fuerza. Pendiente comprobar los campos superpuestos y el contraste en Play Mode.

## 4. Margen al llegar a un sector

Ya existían una llegada de tres segundos antes de reinsertar al enemigo, una gracia de reinserción y seis segundos de recuperación del director. Sin embargo, las compuertas ambientales de Lab, las grúas de Storage y las grietas pasivas de Rupture podían iniciar operaciones sin consultar esas protecciones.

Ahora esos sistemas posponen nuevos eventos durante la supresión sensible de Breach y la ventana de llegada configurada mediante `sectorArrivalRecoverySeconds`. La ventana usa el tiempo de gameplay, se congela al pausar y se limpia al iniciar otra run. También funciona cuando el director híbrido está deshabilitado. Las operaciones ya iniciadas conservan su finalización normal: no se congela una carga a mitad de movimiento.

La mejora no añade otra pausa al control del jugador ni retrasa el primer mapa de una run. Las herramientas de debug pueden seguir forzando eventos para probarlos. Validación: siete pruebas del reloj de protección, límites y reinicio, compilación conjunta y revisión de los tres puntos de programación ambiental. Pendiente observar la llegada a cada sector en Play Mode.

## 7. Conservar pasos durante SpinMotion de Rupture — revertida, pendiente

Se retiró la implementación del commit `257e19b` a pedido del usuario: la comprobación conservadora de conectividad podía cancelar el inicio del evento o detener la formación durante el giro, perjudicando su funcionamiento. La idea 7 vuelve a quedar pendiente; no debe contarse como una mejora vigente.

Se restauró íntegramente `RuptureSpinEventController.cs` a la versión anterior a ese cambio: movimiento orbital en Update, aceleración y desaceleración originales, elección de dirección y radios elípticos ajustados a los límites. Se eliminaron la grilla de seguridad, la comprobación de huellas barridas en FixedUpdate y sus pruebas específicas. Las otras variantes de Rupture no cambian.

La captura y el apartado 7 del video previo documentan la versión retirada, no la actual. La restauración no implica garantizar que las órbitas anteriores mantengan siempre conectados todos los pasillos.

Validación de la reversión: el controlador coincide exactamente con la revisión anterior a `257e19b`; no quedan referencias a `RuptureOrbitSafety` en el código del juego ni en sus pruebas. Compilación conjunta de gameplay sin errores (con advertencias existentes del compilador y de APIs obsoletas). Pendiente comprobar la fluidez restaurada en Play Mode.

## 9. Dirección del reorden magnético de Storage

La idea original hablaba de campos magnéticos que empujan o atraen al jugador. En la versión actual, el evento activo de Storage es el reorden magnético de carga; el código de campos circulares no se instancia. La mejora se aplica a ese sistema real: pequeñas flechas junto a los objetos indican su desplazamiento durante el aviso amarillo y acompañan el movimiento en rojo. Al regresar, apuntan a su posición inicial.

Se muestran como máximo cuatro indicadores, priorizando los objetos más cercanos al jugador. Se pueden ajustar o desactivar mediante `maxMagneticDirectionPreviews`. Las señales usan el destino calculado por el evento y respetan su desfase y los límites de la arena. Desaparecen al llegar, destruirse la carga, cancelarse el evento o cambiar de arena. No se crean campos nuevos ni se altera el movimiento de los objetos.

Validación: compilación conjunta y revisión del cálculo de destino, fases y limpieza de referencias. Pendiente evaluar tamaño, contraste y ubicación de las flechas en Play Mode. En el seguimiento del Excel conviene renombrar esta fila a «Mostrar la dirección del reorden magnético de Storage».

## 8. Espinas de Core por grupos

El evento reparte los obstáculos seleccionados entre dos grupos que se activan por turnos. Cada grupo tiene su propio aviso amarillo; solo el grupo activo aparece en rojo y causa daño. El anterior se desarma antes de encender el siguiente, incluso si un frame atraviesa el límite entre fases. Los obstáculos del grupo que todavía no avisa conservan su aspecto original.

Se conserva la duración total y la reserva de presión: con los valores actuales son 1,5 segundos de aviso, 2,75 activos, otro aviso de 1,5 y otros 2,75 activos. El aviso adicional consume parte del tiempo activo anterior. Se eligen hasta dos veces los candidatos configurados, pero como máximo una mitad está armada simultáneamente. Con un solo candidato se mantiene el ciclo anterior.

La distancia de seguridad al seleccionar obstáculos se mide desde su superficie, incluido el margen de espinas, para no considerar seguro un bloque largo cuyo centro esté lejos pero cuyo borde esté junto al jugador. Validación: trece pruebas de fases, límites, grupos y duraciones cortas; compilación conjunta aprobada. Pendiente ajustar la sensación de peligro en Play Mode.

## 6. Duración contextual de las compuertas de Lab

Antes de iniciar un cierre, Lab compara el área alcanzable desde el jugador con el área que quedaría al desplegar ambas compuertas. Incluye también los destinos de compuertas ya anunciadas para no evaluar cada cierre como si fuera el único. Usa copias de la grilla de navegación; probar o rechazar una posición no modifica la geometría real.

Si el cierre conserva al menos el 92 % del espacio disponible, respeta la duración sorteada de `gateActiveHoldRange`. Cuando restringe más el recorrido, reduce progresivamente esa duración hasta un 45 % del valor sorteado, con un piso contextual de tres segundos que nunca extiende una duración configurada más corta. Si conservaría menos del 55 % del área disponible, descarta esa posición y prueba otra.

Los límites se ajustan en `minimumGateReachableFraction` y `minimumContextualHoldSeconds`. El aviso, despliegue y retracción mantienen sus tiempos propios; el escáner se sincroniza con la duración final del cierre. La comprobación se realiza al programar el evento, no cada frame. Los desplazamientos posteriores del jugador y los eventos móviles pueden cambiar el área efectiva durante el aviso.

Validación: nueve pruebas de duración, rechazo, límites y copias de navegación, además de las once comprobaciones originales de conectividad. Compilación conjunta de gameplay aprobada. Pendiente Play Mode para evaluar frecuencia de cierres, especialmente en Ambient Overdrive.

## 5. Mostrar el origen y la dirección del barrido de Breach

El aviso previo identifica el borde de entrada del barrido con una banda amarilla dentro de los límites visibles y tres flechas animadas que indican su avance. Las flechas existentes hacia el portal siguen mostrando la ruta de escape. Al activarse el barrido, su frente letal y los fragmentos usan el rojo de peligro; el portal conserva su color propio.

La banda respeta un margen interior de 0,85 unidades para separarse de las paredes. No cambia la velocidad, el tiempo disponible ni las colisiones del barrido. Validación: compilación de gameplay y revisión de la dirección y el montaje del aviso. Pendiente comprobar encuadre y contraste en Play Mode para los cuatro bordes.

## 3. Coordinar combinaciones de amenazas

La admisión de eventos y la supresión de ataques mayores comparten el umbral de presión configurado del director. Antes, un evento como Core Spikes podía empezar encima de un ataque mayor porque su entrada exigía 0,8 de presión, mientras el bloqueo inverso empezaba en 0,6. Ahora se considera también la suma de los eventos ya reservados: varias amenazas pequeñas no pueden superar ese umbral encima de un estado mayor. Breach conserva su excepción de escape.

La reserva de Containment Pulse incluye los peligros adicionales de sectores avanzados. Si se interrumpe la creación de nuevos pulsos, mantiene la presión hasta que terminan los peligros que ya aparecieron. Luego libera la reserva, sin dejarla ocupada hasta un vencimiento artificial.

Validación: doce pruebas independientes de umbrales, combinaciones acumuladas, duraciones, escalado de sectores y valores límite; compilación conjunta de gameplay aprobada. Pendiente observar las combinaciones en Play Mode.

## 12. Evitar repeticiones inmediatas de estados

La selección normal recuerda cuándo terminó cada especial y lo excluye durante diez segundos desde su salida, incluso si entre ambos usos aparece BasePursuit. Se configura mediante `specialStateRepeatCooldown` en el apartado Anomaly State Machine del enemigo. La memoria se reinicia al comenzar el ritmo de una run. Las prioridades, desbloqueos y pesos de los estados disponibles permanecen vigentes, y WeaveHunter conserva su restricción específica de 45 segundos.

Si no queda un especial elegible, el enemigo usa su persecución base en vez de recurrir a un ataque que eluda la espera. Las herramientas de QA, la selección manual de versus y Destroyer de emergencia pueden forzar estados por sus propias reglas.

Validación: nueve comprobaciones independientes de disponibilidad inicial, salida inmediata, límites del enfriamiento, historial independiente, renovación de la espera, configuración deshabilitada, reloj detenido y reinicio. Compilación conjunta de gameplay aprobada. Pendiente observar la distribución de ataques y el ritmo en Play Mode.

## 2. Recuperación del enemigo atascado

La salida de un atasco conserva un destino temporal, en lugar de dejar que la persecución lo sobrescriba en el siguiente frame. Se prueban direcciones alrededor del enemigo mediante CircleCast, incluido el retroceso, con su radio de colisión y los límites de la arena. Se mantiene la velocidad del estado actual. Al llegar, agotarse el tiempo o bloquearse la salida se reconstruye la ruta hacia el jugador.

La detección distingue el desplazamiento real del acercamiento al jugador: rodear un obstáculo puede alejar al enemigo de su objetivo sin constituir un atasco. Destroyer de emergencia permanece como último recurso después de recuperaciones fallidas. Si A* no encuentra una ruta, se descarta la anterior para evitar seguir waypoints obsoletos.

El escape se cancela al cambiar de estado, entrar en Breach, desactivar al enemigo o pasar a control versus. Los movimientos especiales de nivel tres y la fusión de Split mantienen su propio control. La animación continúa actualizándose mientras el enemigo escapa.

Validación: compilación de gameplay y revisión del orden de actualización, limpieza de estados y comprobación de salida con el radio del enemigo. Pendiente Play Mode para comprobar esquinas, obstáculos móviles y tasas de activación de Destroyer en Rupture.

## 17. Aviso de vencimiento de Phase Dash

Durante los últimos tres segundos, el icono, la barra y el tiempo del HUD pulsan hacia amarillo de advertencia. La carcasa existente del jugador comparte esa señal a dos pulsos por segundo; el cuerpo permanece visible. El aviso usa tiempo de gameplay, de modo que se congela al pausar junto con la duración del powerup. No cambia el enfriamiento, las colisiones ni la duración de Phase Dash.

Validación: compilación de gameplay, revisión de los límites del aviso (solo mientras está activo y quedan como máximo tres segundos) y del uso de la misma señal en HUD y personaje. Pendiente observar el contraste y la lectura en Play Mode.

## 1. Rutas transitables y nodos accesibles

El generador comprueba la conectividad antes de crear cada obstáculo. Una grilla conservadora reserva espacio para el jugador y recorre las celdas libres mediante BFS, sin atravesar esquinas en diagonal. Se rechazan las colocaciones que dividen el espacio libre. Los obstáculos compuestos se comprueban como conjunto; los cuadrados girados usan su huella de colisión rotada.

Al iniciar un evento de nodos se captura la geometría de colisión actual, incluidos obstáculos móviles y compuertas sólidas activas. Los nodos se colocan únicamente en puntos alcanzables desde la posición del jugador. Si no se encuentra ninguno, se cancela ese intento y se libera su presupuesto de presión. La captura se calcula una sola vez por evento, no por frame ni por candidato.

El margen de navegación se configura mediante `navigationClearance` en `ProceduralArenaGenerator` (0,55 unidades por defecto). La grilla utiliza celdas de hasta 0,3 unidades; considera las cajas envolventes de los obstáculos, por lo que puede rechazar un paso estrecho aunque una forma redondeada permita atravesarlo.

Validación: compilación de los scripts de gameplay y 11 comprobaciones automatizadas de caminos abiertos, barreras completas, pasos estrechos, obstáculos compuestos, objetivos separados por compuertas, reconstrucción del alcance, límites de arena y esquinas diagonales. En Unity pueden ejecutarse desde `GLITCH > Validation > Arena reachability`.

Pendiente de comprobación visual en Play Mode: densidad de obstáculos y ritmo en las cinco arenas. El arranque automatizado del Editor estuvo bloqueado por su licencia local. La comprobación garantiza la conectividad de la distribución al generarse y la accesibilidad de los nodos al aparecer; los eventos que después cambian la geometría pueden modificar esas rutas y se revisarán en sus propias mejoras.
