# Primera falsación meteorológica — 2026-12-19

Estado: **R2 real recibido, integridad PASS, prueba exploratoria temporal completada; solo PV supera claramente primera compuerta. No aceptación prospectiva ni desarrollo del software principal.**

## Datos y alcance
- Paquete R2.0.1, 16 payloads declarados verificados por SHA-256/tamaño, CRC PASS. Los seis payloads R1 son idénticos a la entrega energética previa. R4/R5 no avanzan por falta de nueva telemetría; mantener conteos anteriores (R4 5/10 fechas activas y 70/80 casos, R5 4/10 y 21/30). No repetir score R3, no score R4/R5.
- 5828 bins horarios, 4949 completos; ERA5 5692/5829, histórico ECMWF 5812/5829, mínimo por variable previous runs 5760/5829. 27 lotes sin error HTTP, uno parcial; recencia limitada por diseño. Coordenadas WGS84 manuales presentes, ubicación no verificada independientemente, resolución regional (centro de celda a ~12.6 km). Sin inclinación/azimut; no publicar dirección ni coordenadas.
- Desarrollo exclusivamente local <28/09/2026, 3847 bins, 3410 completos, 3379 en intersección de meteorología común y targets. No ajustar ni puntuar con resultados posteriores. Julio–agosto 1347 horas/62 fechas para selección; septiembre 1–27 537 horas/27 fechas de evaluación temporal, 4 bloques semanales. No reserva prospectiva inédita: el corpus ya fue usado para investigación de huecos.
- 5 objetivos: PV, carga, importación, batería firmada PROBABLE, SOC medio. 4 fuentes/horizontes: ERA5 retrospectivo diagnóstico, ECMWF fixed-lead 1/3/7 días (no emisión real certificada). 5 baselines: mediana histórica por hora/tipo de día, mediana 28 días, persistencia con lag causal, Ridge calendario/geometría con/sin lags. 4 candidatos: OLS/Ridge calendario/geometría+10 variables comunes de clima e interacciones limitadas, con/sin lags. Refit expansivo semanal, labels anteriores al origen más temprano menos buffer, imputación/escalado X solo en train, no imputar target. PV noche <=-6° cero en todos, no negativo; SOC 0–100; batería signo original. Selección por MAE desarrollo, evaluación de seleccionados en septiembre. 339120 predicciones, 1884 horas distintas de evaluación, no independencia por repetir fuentes/modelos. Timeout inicial, checkpoint y continuación equivalentes, no cambio de modelos ni criterios.
- 5000 réplicas bootstrap por fecha y bloques circulares de 7 días como sensibilidad, pocos bloques; intervalos exploratorios. Umbrales prácticos previamente documentados, no significación causal.

## Resultados holdout: reducción MAE (%) vs baseline elegido en desarrollo
| Objetivo | ERA5 | ECMWF 1d | ECMWF 3d | ECMWF 7d |
|---|---:|---:|---:|---:|
| PV | 27.82 | 30.94 | 21.50 | 23.62 |
| Carga | 10.77 | 7.38 | -2.68 | -15.06 |
| Batería firmada | -15.77 | -14.56 | -15.77 | 3.28 |
| SOC medio | 5.40 | 4.40 | -2.81 | -4.86 |
| Red | -61.39 | -59.86 | -71.54 | -104.47 |

PV día1: MAE 0.2925→0.2020 kWh/hora, RMSE 0.5339→0.3846, R² OOS 0.8597, sesgo +0.0090→+0.0483, 24/27 días mejor, 4/4 semanas mejor, IC exploratorio bloque7 [19.61,44.75]%. Horas luz 276, mejora 30.94% (gate noche compartido). Día3 MAE 0.3142→0.2467, IC [10.33,30.98]; día7 0.3258→0.2489, IC [14.60,32.52]; ERA5 0.2925→0.2111, IC [21.71,34.92]. Sensibilidad comparando retrospectivamente contra mejor baseline de septiembre (persistencia) PV 27.15/19.23/21.24/23.86% para 1d/3d/7d/ERA5; no utilizar para seleccionar a posteriori. La meteorología mejora incluso mismo Ridge con/sin clima. No ordenar horizontes con evidencia limitada. 
Carga día1: misma Ridge con/sin clima prácticamente igual; IC incluye empeoramiento. Batería/SOC directos no demuestran mejora estable; dinámica física con SOC inicial y modos no probada. Red: MAE horario desfavorable; mediana histórica predice casi siempre cero y subestima gravemente suma del soporte común (90/537 horas positivas). Día1 clima mejora sesgo y error en positivos, aunque empeora MAE global. Por tanto NO extrapolar criterio MAE horario a totales de cuenta; investigación de agregación específica aún no hecha. Solo 4 fechas con >=23 horas de soporte; suma parcial no total mensual. No declarar clima inválido para cualquier arquitectura de red.

## Decisión y reanudación
- Continuar únicamente PV como línea de predicción prioritaria: modelo físico-estadístico vs Ridge, irradiancia/posición/sombra/temperatura, persistencia fuerte, estabilidad y reserva independiente, incertidumbre luego si aporta mérito. ANOVA robusta/diagnósticos adicionales no ejecutados aún. No Monte Carlo masivo, no modelo de facturación, no gemelo digital ni UI antes de demostrar valor.
- Suspender por ahora regresiones meteorológicas directas generales de consumo/batería/SOC/red; no descartar balances físicos, demanda histórica, reconstrucción meteorológica de huecos o evaluación agregada si protocolo separado demuestra utilidad. H1/H3 no comparados con meteorología en esta ronda, no cambiar políticas ni aplicación principal.
- No nueva extracción necesaria para filtro inicial; próximo experimento PV acotado con protocolo previo. Preservar reservas R4/R5. No confundir hallazgo retrospectivo con validación operativa.
- Evidencia privada entregada: Falsacion_Meteorologica_2026-12-19_PRIVADO.zip, 12 archivos (protocolo, código, métricas, folds, sensibilidad, resultados individuales, hashes e informe). Reutilizar archivo privado; no publicar datos ni hashes privados. Script se ejecuta en salida vacía para evitar checkpoint de otro paquete.
