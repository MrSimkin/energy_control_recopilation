# Decisión del propietario — H1 por defecto y H3 comparativo en la próxima build

Fecha: 2026-12-19 (America/Santiago).
Estado: **REQUISITO APROBADO / DOCUMENTACIÓN ÚNICAMENTE / DESARROLLO EN PAUSA**.
Baseline: main `573031c0e3a68f92ac382293dd650ff047fd6e8e`, Build 875 (CI PASS; QA manual diferida).
Esta decisión prevalece sobre las propuestas anteriores de integración híbrida en lo que respecta a la próxima build. No es autorización para comenzar el desarrollo, disparar CI, compilar, publicar o alterar datos.

## 1. Nomenclatura estable

- **O1** (Original 1): `bill-gap-calendar-window-empirical.v1`, método original específico del informe de importación de red/Enel. Ventanas históricas de igual hora local, duración real y tipo de día; fechas estrictamente anteriores; últimas 15 comparables, mínimo 10; cuantiles empíricos inversos. Conserva completado de bordes cortos y reglas de insuficiencia existentes.
- **C2**: `C2_120`, comparador de investigación contextual por bloques de hasta 120 min, 90 días de historia, coincidencia contextual progresiva y 2.000 simulaciones en referencia congelada. No es O1 ni el método productivo original.
- **R3**: `grid-import-boundary-residual-dayweighted-240m.candidate-v4`. Residuos ponderados por fecha alrededor del puente de extremos; >15 y <=240 min reales, extremos válidos, mínimo 10 fechas comparables, hasta 15.
- **R4**: `grid-import-boundary-hurdle-dayweighted.candidate-v5.r4-v3`. Masa en cero y magnitud positiva, condicionada por extremos; >15 y <=240 min reales, misma fecha y franja de seis horas, soporte según referencia.
- **R5**: `grid-import-hidden-semi-markov-duration.candidate-v6`. Semi-Markov de dos estados con duración explícita y extremos observados; >240 y <=480 min reales, misma fecha/franja de 12 horas y soporte según referencia.
- **H1**: híbrido selectivo O1 + R3. R3 solamente para vacío interno con extremos válidos ambos estrictamente >100 W, duración real >15 y <=240 min, soporte y ámbito de aplicabilidad respaldado. En los demás casos o insuficiencia de R3, O1 si es estimable.
- **H2**: nombre definitivo de la variante anteriormente denominada H2 conservador. H1 más R4 en transición cero/positivo corta y R5 en vacío largo con ambos extremos >100 W, siempre dentro de su ámbito y soporte; O1 en los demás casos.
- **H3**: nombre definitivo de la variante anteriormente denominada H2 extendido. R3 para ambos extremos >100 W en vacíos cortos; R4 para restantes vacíos cortos con al menos un extremo positivo (incluye transiciones); R5 para vacíos largos con al menos un extremo positivo; O1 para ambos extremos cero, fuera de alcance o candidato insuficiente. Se mantienen los límites de cada candidato. Si el candidato prioritario no es estimable, respaldo O1; no introducir cascadas adicionales ni escoger retrospectivamente por cercanía a Enel.
- Los nombres H1/H2/H3 son nombres de políticas de selección, no nuevas arquitecturas R ni renombres de IDs congelados. Toda modificación futura a las reglas exige versión y evidencia.

## 2. Evidencia y decisión estadística

- R3 completó la primera evaluación prospectiva conforme a la enmienda pre-score que usa 225 min como sustituto de 240 nominal cuando no existe ventana válida <=240 reales. Los nueve gates cuantitativos se superaron; la revisión estructural detectó fallo material en transiciones, en especial cero a positivo. No hay aceptación general de R3. No repetir el score oficial ni modificar candidato después de observar resultados.
- La especialización de R3 con extremos positivos y la regla H1 muestran ventaja exploratoria frente a C2 y a la reproducción Python de O1 en investigación histórica. La selección restringida es posterior a observar resultados y aún no tiene confirmación independiente; O1 nativo/Python pendiente de paridad.
- H3 obtuvo los mejores resultados históricos globales entre los híbridos comparados, pero no está prospectivamente validado. H2 queda como variante conservadora de investigación. R4/R5 continúan congelados y pendientes de suficiencia/score prospectivo; no consumir sus reservas para optimizar reglas.
- El benchmark del 19/12 usó ocultamiento de ventanas históricas anteriores a 28/09; pruebas generales y de estrés por duración/extremos. Las ventanas se superponen y no equivalen a observaciones independientes. Los resultados individuales, telemetría, archivos privados, locks de score y hashes de paquetes privados no se publican aquí. Los informes y paquetes de evidencia se entregaron al propietario por separado; no constituyen una nueva aceptación productiva.
- H1 se elige como método preferente provisional de la próxima build por su respaldo relativo y alcance más conservador. No afirmar que sea el mejor en todos los casos, que haya pasado validación independiente del selector ni que sus totales mensuales estén calibrados. H3 queda explícitamente comparativo. No usar Enel para calibrar/seleccionar.

## 3. Requisito de próxima build (no ejecutar aún)

1. El reporte habitual de reconstrucción estadística de importación de red / auditoría Enel deberá utilizar H1 por defecto, con O1 como respaldo por vacío. Mantener el resto del informe y sus criterios de identidad, período, lecturas, datos observados y metodología existentes; no convertir todo el reporte en un documento experimental.
2. Incorporar un **botón separado** de exportación del mismo reporte usando H3 como método de reconstrucción alternativo, de referencia/experimental. No sustituye al botón normal. Etiqueta sugerida (no congelada): «Exportar informe H3 (referencia)». Mantener la misma selección de período, factura, fuentes, datos observados, formato y secciones; diferenciar método, nombre de archivo y limitaciones para evitar confusión o sobrescritura.
3. O1 sigue disponible como motor de respaldo y referencia reproducible. H2 se conserva en la investigación; no se solicita botón H2 ni selector de modelos general en esta build.
4. Registrar por vacío modelo elegido, motivo, versión, soporte y resultado; distinguir estimado de observado. Si ningún método es estimable, declarar insuficiencia y no fabricar un total completo.
5. Agregar distribuciones, no sumar cuantiles marginales. No presentar P5–P95 agregados como intervalos calibrados hasta la validación correspondiente; informar explícitamente las hipótesis de dependencia y limitaciones, incluidos ambos extremos cero y duraciones fuera del alcance.
6. Reutilizar la infraestructura experimental de Build 875 sin confundir sus híbridos individuales R3+O1/R4+O1/R5+O1 con el selector único H3.
7. Antes de entregar, verificar paridad Python/C# para las ramas efectivamente usadas, selección/fallback, límites, ausencia de fuga temporal, agregación, regresión de informes y exportación ES/EN; pruebas dirigidas de interfaz y coherencia de números. Mantener QA manual pendiente hasta aceptación del propietario. No modificar datos de producción ni forzar una nueva migración por esta decisión.
8. Confirmación independiente de H1/H3 y evaluación prospectiva R4/R5 siguen pendientes. La investigación de agregación sigue abierta; no confundir autorización de uso provisional interno con aprobación estadística definitiva. Preservar O1 como referencia reversible.

## 4. Punto de reanudación

**STOP: no comenzar implementación hasta nueva instrucción del propietario.** La siguiente conversación se dedicará a una nueva teoría del propietario, todavía no formulada. No anticipar su contenido ni fijar un nuevo alcance sin recibirlo.

Referencias públicas de código y protocolo: `src/SolarOfThings.Core/Utility/UtilityBillGapStatisticalCompletionService.cs`, `src/SolarOfThings.Core/Utility/ExperimentalGridImportCandidates.cs`, `research/statistical_uncertainty/PHASE2R_R3_FUTURE_VALIDATION_PROTOCOL_2026-09-30.md`, `research/statistical_uncertainty/phase2r_r3_future_validation.py`, `research/statistical_uncertainty/frozen_candidates/R4/PROTOCOL.md`, `research/statistical_uncertainty/frozen_candidates/R5/PROTOCOL.md`, [Build 875](HYBRID_R345_2026-11-25.md).

## Continuidad posterior 2026-12-19

La teoría ya fue formulada: [investigación meteorológica](../research/statistical_uncertainty/WEATHER_ENERGY_FALSIFICATION_PLAN_2026-12-19.md) y [R2](../research/statistical_uncertainty/research_exporter/RESEARCH_EXPORTER_R2_SPEC_2026-12-19.md). El propietario autorizó desarrollar exclusivamente Exporter R2 después de consolidar; el STOP de implementación H1/H3 de la aplicación principal permanece. No alterar el alcance de próxima build por esta autorización.
