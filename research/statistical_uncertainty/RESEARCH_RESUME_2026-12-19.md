# Estado consolidado — 2026-12-19

> **ACTUALIZACIÓN FINAL:** R2 0.2.0 implementado, CI PASS, artefacto verificado y entregado. Ver [recibo de entrega](RESEARCH_EXPORTER_R2_DELIVERY_2026-12-19.md). No repetir implementación. Siguiente acción: ejecutar R2 con coordenadas exactas y adjuntar ZIP privado; no iniciar aplicación principal. Los puntos de baseline siguientes preservan el estado anterior a la entrega.

## Baseline y decisiones vigentes
- Main anterior a esta consolidación: `fc50d999c22f0df6d80ef45cb1c2a52a29750086`. Aplicación .NET 10/WPF x64, SQLite, v0.10.0; objetivo v0.11 no liberado. Build 875 CI PASS, run 45630452568; manual QA diferida. Ver recibo y continuidad histórica. H1/H3 no implementados: Build 875 tiene tres híbridos experimentales separados R3+O1/R4+O1/R5+O1.
- Research Exporter R1 independiente, `research_exporter/`, WPF, Mode=ReadOnly, contrato CSV v1. No recuerda ubicaciones; conserva el contrato de extracción actual.
- O1 original de auditoría, C2 comparador distinto. R3 score cerrado, 9 gates cuantitativos PASS y G10 FAIL. R4/R5 pendientes; no modificar ni volver a puntuar R3. H1 selectivo es requisito provisional del siguiente reporte habitual; H2 (conservador) investigación; H3 (antes H2 extendido) botón alternativo del mismo reporte. Ver [decisión](../../solar_of_things_windows_app/HYBRID_H1_H2_H3_NEXT_BUILD_2026-12-19.md).
- H1/H3 no validados prospectivamente como políticas de selección; agregación y paridad nativa pendientes. No sustituir este estado por una afirmación de aceptación productiva.
- Propietario pidió consolidar primero para evitar pérdida de continuidad; después continuar R2. Autoriza y exige usar ubicación exacta para meteorología y geometría, sin necesidad de publicarla. Mantener aplicación principal en pausa.
- Nueva investigación meteorológica complementa, no reemplaza modelos anteriores. Solo factibilidad y falsación inicial; no prometer regresiones, gemelo digital, facturación ni aprendizaje continuo sin mérito predictivo.

## Orden operativo y criterios de parada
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
