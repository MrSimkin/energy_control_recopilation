# Regla vigente de reanudación y elección de línea
Aprobada por el propietario el 19/12/2026. Prevalece sobre instrucciones de arranque y próximos pasos históricos incompatibles. No modifica resultados, protocolos congelados ni autorizaciones técnicas previas.

## Puerta de entrada obligatoria
Cuando el propietario pida «lee y revisa el proyecto», «lee el repo», «adquiere contexto» o equivalente sin elegir una línea concreta:
1. Confirmar HEAD de main, leer LEEME_PRIMERO, esta regla, estado consolidado y documentos pertinentes; recuperar cambios, pendientes y bloqueos. No repetir lecturas sin necesidad.
2. Explicar en términos simples el estado vigente, qué líneas existen, qué se puede hacer ya, qué necesita nuevos datos y qué permanece suspendido. Presentar alternativas con su propósito y primera acción concreta; distinguir recomendación de autorización.
3. Preguntar explícitamente **«¿Por cuál línea vamos a continuar?»** o equivalente. Esperar elección antes de iniciar investigación, desarrollo, scoring, modificaciones o builds. La solicitud genérica de lectura no autoriza ejecución. Si el propietario elige explícitamente una línea en su solicitud, no repetir la pregunta: proceder dentro de ese alcance, respetando bloqueos y aprobaciones.
4. La lista de líneas es actualizable con evidencia nueva; no inferir reapertura automática ni fabricar avances. La consolidación documental explícitamente solicitada sí está autorizada. Mantener privacidad y verificar cambios efectivos.

## Líneas al cierre del 19/12/2026
| Línea | Estado | Primera acción cuando se elija |
|---|---|---|
| A. Aplicación principal (Solar Energy Monitor) | Disponible para planificación, implementación aún no autorizada | Consolidar requisitos y proponer alcance del próximo build para aprobación del propietario: H1 habitual provisional, H3 alternativo experimental, O1 respaldo, incertidumbre con límites; valorar pronóstico solar experimental e indicadores descriptivos de batería/inversor. Paridad nativa y QA pendientes. No presentar como validados. Build 875 es el último entregado; QA manual diferida. |
| B. Preparación de validación prospectiva | Disponible; preparación no es investigación histórica nueva ni scoring | Congelar protocolos ejecutables PV y H1/H3 antes de resultados; fijar elegibilidad, fechas, semillas, comparadores, emisión meteorológica y criterios de parada. R4/R5 ya congelados, R3 cerrado. |
| C. Recopilación, calidad y seguimiento de datos | Uso normal; seguimiento condicionado a nueva evidencia | Revisar necesidad real de telemetría adicional y exportaciones cuando corresponda; conservar R2.0.1 y privacidad. No solicitar nueva exportación ahora solo por retomar. Checkpoint R4/R5 02/01/2027 y revisión 31/01/2027; no acciones automáticas ni promesas de seguimiento en segundo plano. |
| D. Validación con datos nuevos | En espera de suficiencia y protocolos | Recontar R4/R5 cuando haya nueva telemetría; score oficial solo al cumplir reglas congeladas, una vez. Confirmar PV y H1/H3 solo después de congelar protocolos y reunir evidencia elegible independiente. |
| E. Investigación histórica adicional / modelo integrado / facturación predictiva | Suspendida por el momento, no seleccionable como tarea rutinaria | Reabrir únicamente con evidencia nueva relevante o hipótesis específica justificada y autorización explícita. No repetir tuning, simulaciones o falsaciones sobre el mismo corpus por inercia. |

Se pueden elegir varias líneas expresamente. La recomendación inicial si se pregunta es A y/o B, mientras C sigue mediante uso normal; no elegir en nombre del propietario. D/E no se ejecutan por el mero hecho de leer el repo.

## Cierre de etapa
El propietario da por terminada la investigación adicional **por el momento**. No equivale a afirmar que se agotó toda pregunta científica, que los candidatos están validados o que los prototipos fallidos son inútiles. Se preservan los resultados y sus límites: H1/H3 provisionales, PV prometedor pendiente de confirmación, R4/R5 insuficiencia de datos, simulación integrada no aprobada. No se reabre investigación histórica con los datos actuales salvo decisión expresa y fundamento nuevo. La aplicación principal sigue sin cambios y su desarrollo requiere elección de línea y aprobación de alcance. No se congela ni ejecuta ningún protocolo nuevo con esta consolidación.
## Actualización de línea A — preparación v1.0 (19/12/2026)
El propietario eligió A y solicitó auditoría/preparación. [Auditoría y plan v1.0](../../solar_of_things_windows_app/V100_RELEASE_READINESS_AND_PLAN_2026-12-19.md) realizados. Siguiente R01–R03 tras aprobación de alcance, no repetir auditoría inicial. No autoriza publicación ni intervención de datos; B–E sin cambio. Puerta de elección sigue aplicando a futuras peticiones genéricas.

## Regla adicional aprobada para v1.0
Cada etapa requiere consolidación verificable en repo con código, pruebas, resultado real, pendientes y próxima acción; consultar [checkpoint de ejecución](../../solar_of_things_windows_app/V100_STAGE_PROGRESS.md). Etapa 1 iniciada en PR #9, no aceptada. La elección de línea A ya está expresada en esta ejecución; al pedir leer genéricamente en otro chat, preguntar línea como antes.
