# Estado consolidado — 2026-12-19

> **CHECKPOINT VIGENTE:** Investigación histórica cerrada por el momento, por decisión del propietario. R2.0.1 entregado, falsaciones históricas y simulación integrada completadas. [Regla obligatoria de reanudación](REGLAS_REANUDACION_Y_LINEAS_ACTIVAS.md): al pedir leer/revisar, recuperar contexto, explicar líneas y preguntar «¿Por cuál línea vamos a continuar?». No iniciar línea sin elección expresa. Próximas opciones A aplicación (planificación), B preparación prospectiva, C recopilación/seguimiento, D validación al contar con datos, E investigación suspendida. No solicitar exportación ahora ni iniciar app. Los apartados históricos preservan sus estados originales y no son órdenes vigentes.

## Baseline y decisiones vigentes
- Main anterior a esta consolidación: `fc50d999c22f0df6d80ef45cb1c2a52a29750086`. Aplicación .NET 10/WPF x64, SQLite, v0.10.0; objetivo v0.11 no liberado. Build 875 CI PASS, run 45630452568; manual QA diferida. Ver recibo y continuidad histórica. H1/H3 no implementados: Build 875 tiene tres híbridos experimentales separados R3+O1/R4+O1/R5+O1.
- Research Exporter R1 independiente, `research_exporter/`, WPF, Mode=ReadOnly, contrato CSV v1. No recuerda ubicaciones; conserva el contrato de extracción actual.
- O1 original de auditoría, C2 comparador distinto. R3 score cerrado, 9 gates cuantitativos PASS y G10 FAIL. R4/R5 pendientes; no modificar ni volver a puntuar R3. H1 selectivo es requisito provisional del siguiente reporte habitual; H2 (conservador) investigación; H3 (antes H2 extendido) botón alternativo del mismo reporte. Ver [decisión](../../solar_of_things_windows_app/HYBRID_H1_H2_H3_NEXT_BUILD_2026-12-19.md).
- H1/H3 no validados prospectivamente como políticas de selección; agregación y paridad nativa pendientes. No sustituir este estado por una afirmación de aceptación productiva.
- Propietario pidió consolidar primero para evitar pérdida de continuidad; después continuar R2. Autoriza y exige usar ubicación exacta para meteorología y geometría, sin necesidad de publicarla. Mantener aplicación principal en pausa.
- Nueva investigación meteorológica complementa, no reemplaza modelos anteriores. Solo factibilidad y falsación inicial; no prometer regresiones, gemelo digital, facturación ni aprendizaje continuo sin mérito predictivo.

## Orden operativo histórico y criterios de parada
El orden siguiente describe la etapa ya recorrida; no es un mandato de reiniciar R2 o continuar automáticamente. Prevalece la [regla vigente](REGLAS_REANUDACION_Y_LINEAS_ACTIVAS.md).
1. Confirmar HEAD y leer estos documentos; no releer historial completo sin delta.
2. Implementar R2 básico independiente según especificación; probar contratos, normalización, cálculo, persistencia, caché, seguridad y compatibilidad R1. CI independiente; no lanzar build principal.
3. Entregar ZIP win-x64 verificado o indicar bloqueo real, versión, fuente, checks y pasos. El propietario elige DB, carpeta y coordenadas precisas de su instalación, exporta ZIP acumulativo y lo adjunta.
4. Validar manifiesto, cobertura, unidades, calidad, procedencia y alineación temporal. Usar corpus de desarrollo anterior al 28/09/2026 cuando corresponda, preservar reservas de R4/R5 y crear reserva propia de meteorología antes de mirar resultados. Recontar R4/R5 con nuevas telemetrías de forma independiente, solo score cuando READY y exactamente una vez.
5. Falsar según plan meteorológico. Si no mejora al mejor baseline simple, detener esa línea; no loops ni optimización por Enel. Si mejora material, evaluar robustez, horizontes y extensión.
6. Agregación de H1/H3, paridad y build principal son línea separada, pendiente de reanudación por propietario. No confundir autorización R2 con autorización del software principal.
7. Al reanudar, actualizar este checkpoint con cambios verificados; preservar documentos históricos, no prometer trabajos en segundo plano.

## Custodia privada de evidencia
Archivos entregados por chat, no incluidos en repo público:
- SolarOfThings-ResearchPackage-20261219-120959.zip (original R1 acumulativo).
- R3_Validacion_Prospectiva_2026-12-19_PRIVADO.zip, R3_RESULTADO_PROSPECTIVO_2026-12-19.md; incluye original, ejecutable v1.1, enmienda, patch, score lock, resultados por caso, logs, SHA256SUMS. No borrar el lock ni repetir score. Un lock local no demuestra ausencia de intentos externos.
- Benchmark_O1_C2_R345_2026-12-19_PRIVADO.zip e Investigacion_Modelos_O1_C2_R345_2026-12-19.md; 54 archivos, scripts de muestreo/análisis/auditoría, outputs y manifiesto. Nombres históricos H2 conservador y H2 extendido equivalen a H2 y H3 respectivamente.
Conservar paquetes íntegros y solicitar al propietario si ya no están accesibles. Repositorio contiene resúmenes, reglas, protocolos y referencias; no todos los scripts ni outputs privados. Prohibido publicar ubicación precisa, rutas privadas, DB, credenciales y resultados individuales. Los valores meteorológicos del sitio y coordenadas exactas pueden viajar en el paquete privado con consentimiento del propietario.


## Corrección R2.0.1 — geocodificación por dirección (19/12/2026)

Propietario no conoce lat/lon, ya facilitó dirección y requiere que la herramienta resuelva y recuerde la ubicación. R2.0.1 acepta calle, número, comuna y país (sin departamento), busca mediante Photon/OpenStreetMap por acción explícita, muestra candidatos numerados, excluye centroides sin numeración y exige confirmación del usuario. Completa lat/lon y guarda inmediatamente el sitio, procedencia y dirección localmente; el ZIP privado incluye coordenadas y procedencia, no el texto de dirección. No se publica ubicación personal en repo. Inclinación y azimut opcionales. Para prueba meteorológica inicial, ubicación verificada a nivel de edificio es suficiente; no equivale a posición exacta del panel ni a sombra física. Si no hay coincidencia correcta, no inventar ni seleccionar centroide: usar coordenadas verificadas manualmente. El acceso live desde este entorno no permitió obtener coordenadas verificables de la dirección concreta; búsqueda real del propietario pendiente. 

Fuente `7f4da3228c757465de24a9b622072430b811de26`, [CI run 50519094647](https://github.com/MrSimkin/energy_control_recopilation/actions/runs/50519094647) SUCCESS, artefacto 17321534708. ZIP entregado `SolarOfThings-ResearchExporter-R2.0.1-win-x64.zip`, 66.240.538 bytes, SHA-256 `79f96f1458ab4c80e397be27a2f41d098be3bb92b07c8efa44a0fa678c55e847`, CRC y BUILD.txt verificados. SELF_TEST_PASS, incluida prueba sintética de candidato geocodificado, orden lat/lon, rechazo de centroides y persistencia; también pasan controles R2 previos. No acredita cobertura live de Photon ni Open-Meteo. Sustituye artefacto R2 0.2.0 para ejecución del propietario. Aplicación principal intacta.

## Primera prueba meteorológica recibida y completada (2026-12-19)

[Resultados y continuidad](WEATHER_FIRST_FALSIFICATION_2026-12-19.md): R2.0.1 real recibido, integridad y cobertura suficientes; corpus energético idéntico al anterior, no avance R4/R5. PV supera filtro (MAE día1 −30.94%, 3d −21.50%, 7d −23.62%); restantes regresiones directas no justificadas por MAE. Red presenta sesgo de baseline casi cero; no inferir rendimiento de cuenta. Próxima etapa PV acotada, no entrenar en reservas ni iniciar aplicación principal. Paquete privado Falsacion_Meteorologica_2026-12-19_PRIVADO.zip conserva protocolo, código y evidencia. No solicitar reexportación para esta etapa.

## Segunda ronda solar por prioridad de aporte (2026-12-19)

[Resultados](WEATHER_PV_PRIORITY_ROUND_2026-12-19.md). Ninguna alternativa supera de forma material al Ridge original; reducido radiación+temperatura es challenger, no aceptación independiente. Proxy físico suspendido. Heterocedasticidad y sesgo por período; intervalos estratificados mejoran globalmente a 1d pero cobertura alta irradiancia 78.95%, no calibrados. Cerrar ajuste histórico repetitivo; siguiente PV confirmación con nuevas fechas y protocolo previo. Agregación H1/H3 pendiente y realizable separadamente con corpus histórico. R4/R5 sin cambios, aplicación principal intacta. Paquete privado Segunda_Ronda_Solar_2026-12-19_PRIVADO.zip.

## Agregación histórica H1/H3 (2026-12-19)

[Resultados y decisión](HYBRID_AGGREGATION_ROUND_2026-12-19.md): 80.000 intradiarios y 20.000 multidiarios, 840.000 componentes. Independencia falla en escenarios densos y 28d; dependencia empírica mejora diario pero no 28d; rango común muy ancho, no calibrado. H1 sigue provisional preferente, H3 alternativo, O1 fallback. Siguiente: ensayo causal de actualización de donantes sin acceso a vacíos ocultos, protocolo previo; no iniciar app ni repuntuar reservas. ZIP privado Agregacion_H1_H3_2026-12-19_PRIVADO.zip. No nueva telemetría, R4/R5 sin cambio.

## Actualización causal de donantes (2026-12-19)

[Resultado](HYBRID_CAUSAL_UPDATE_2026-12-19.md): mismos 20.000 escenarios, 120.000 componentes, 152M paths R5. MAE 28d independiente mejora O1 22.79%, H1 21.30%, H3 14.20%, cobertura actualizada 81.25/77.27/67.52%, ninguno cumple 85%; O1 menor MAE y H1 menor score. Empírico falla 28d, rango común sobrecubre. 7d aporte no material. Cerrar tuning histórico repetitivo, preservar política provisional H1/H3 y O1 referencia; no afirmar aceptación mensual. Próxima prioridad nuevas fechas, R4/R5 y PV confirmación previa a outcomes, H1/H3 independiente. Aplicación principal intacta. Paquete privado Actualizacion_Causal_H1_H3_2026-12-19_PRIVADO.zip.

## Falsación meteorológica de vacíos

[Resultados](WEATHER_GAP_FALSIFICATION_2026-12-19.md): 40.140 ventanas, ningún candidato supera gate incremental. Cerrar especificaciones M1/M2/M3; propuesta prospectiva PV/H1/H3 pendiente de congelación ejecutable. R4/R5 sin cambio. App intacta.

## Auditoría, inversor y simulación integrada (2026-12-19)

[Resultados y protocolo](ENERGY_BALANCE_DYNAMICS_FALSIFICATION_2026-12-19.md). Auditoría 43.816 registros, capacidades aparentes 13.43/12.78kWh. Transición proyectada septiembre11/19 TP,39 FP. Simulación 1/6/12/24h no supera gate, 12h mejora importación pero empeora SOC; 24h solo6 ventanas. Cerrar esta especificación y tuning histórico repetitivo. Próxima acción congelar protocolos ejecutables PV/H1/H3; R4/R5 intactos, R3 cerrado. Paquetes privados Auditoria_Energetica_PRIVADO.zip, Inversor_Dinamica_PRIVADO.zip, Modelo_Energetico_Integrado_PRIVADO.zip. App intacta.

## Cierre de etapa y regla de arranque (19/12/2026)

Propietario ordena consolidar y detener investigación adicional por el momento. [Regla de reanudación y líneas](REGLAS_REANUDACION_Y_LINEAS_ACTIVAS.md) prevalece sobre próximos pasos anteriores. A y B disponibles bajo elección, C uso normal, D pendiente de nueva evidencia y E suspendida. La solicitud genérica de leer/revisar no autoriza cambios; preguntar qué línea continuar después de informar opciones. Sin cambios de código, datos, protocolos congelados ni builds en este checkpoint.

## Línea A — preparación v1.0 (19/12/2026)
El propietario elige A. [Auditoría y plan de release](../../solar_of_things_windows_app/V100_RELEASE_READINESS_AND_PLAN_2026-12-19.md) documentados; propuesta de alcance pendiente de aprobación. No nuevo build, updater ni release, investigación en pausa y reservas intactas. No repetir auditoría al retomar; ejecutar primera tanda R01–R03 una vez aprobado el alcance.
