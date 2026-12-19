# H1/H3 — agregación histórica completada (2026-12-19)

Estado: exploratorio, NO aceptación prospectiva ni calibración de facturación. Sin cambios en la aplicación principal ni en los candidatos congelados.

## Diseño
Corpus exclusivamente anterior al 28/09/2026, objetivos julio–septiembre 27, fechas >=280 muestras, links 4.5–5.5 min, ventanas reales >15 y <=480 min, misma fecha y banda de 6/12 horas. 80.000 escenarios intradiarios (8 configuraciones de 10.000: 2/4/8/16/32 vacíos distribuidos, 4 agrupados, 4 mixtos, 2 inspirados en dos plantillas reales anteriores a julio). 117.527 ventanas distintas, 119.162 claves ventana/edad, 80 fechas (77 para 32 vacíos). Extensión multidiaria: 10.000 escenarios 4 vacíos en 7 días y 10.000 de 8 en 28 días, 9 orígenes por configuración, 12 en unión; 11.429 claves, 10.877 pares ventana/origen. Total 100.000 escenarios y 840.000 apariciones de componentes. Ventanas y períodos se reutilizan, no son observaciones independientes. Diseño estratificado no representa prevalencia natural. Todos los objetivos sin solapamiento ni extremos compartidos, verdad integral de muestras ocultadas. 
Donantes estrictamente anteriores al día objetivo; en multidiario congelados antes del inicio de todo el período para no contaminar calibración con otros intervalos ocultos. Es una variante conservadora, no equivalente a actualización operativa día a día. Edad R5 censurada en extremo de vacío previo. Reproducciones Python previas O1/R3/R4/R5, no paridad nativa. 512 puntos inversa marginal, R5 10.000 paths por clave (4.582+1.887=64.690.000 trayectorias). Independencia 1.024 draws, rango común comonotónico, dependencia empírica por rangos de errores previos por fecha/franja/duración (10–30 fechas, fallback por duración o fecha; en multidiario bloques de 7 días de índices históricos circulares, no necesariamente fechas consecutivas). Sensibilidad 4.096 draws en 200 escenarios por experimento; bootstrap agrupado 5.000 por fecha u origen, descriptivo en multidiario por solapamiento. Gate preliminar: disponibilidad >=95%, cobertura global y positiva >=85%, estabilidad y ventaja frente a O1. No tuning a posteriori ni uso Enel.

## Resultados diarios (80.000, soporte total)
| Política | Dependencia | Cobertura % | Positiva % | MAE kWh | Sesgo kWh | Ancho kWh | Interval score |
|---|---|---:|---:|---:|---:|---:|---:|
| O1 | Independencia |79.93|79.70|1.8825|+0.1104|5.7895|10.9990|
| H1 | Independencia |80.96|81.50|1.6833|+0.8949|5.5005|9.5129|
| H3 | Independencia |79.56|79.05|1.6897|+1.2868|5.4472|9.4821|
| O1 | Rango común |97.68|95.97|1.8088|-0.7954|11.5431|12.2739|
| H1 | Rango común |98.70|97.75|1.2388|+0.1554|10.8342|11.2129|
| H3 | Rango común |98.87|98.03|1.1464|+0.6235|10.8000|10.9935|

Soporte común empírico 69.854/80.000 (70 fechas, 38.776 positivos). Empírico O1/H1/H3: cobertura 92.20/94.88/93.91%, positiva 88.35/92.08/91.04%, MAE 1.8171/1.6138/1.5966, sesgo +.0686/+.8936/+1.2709, ancho 7.2407/6.6454/6.6412, score 9.2540/7.6220/7.3494. H3 empírico vs independencia mismo soporte: cobertura 78.22→93.91%, score 9.6903→7.3494. H3 vs H1 empírico diferencia MAE −.0172 kWh, IC exploratorio [−.0948,+.0564]; no superioridad inequívoca. Independencia 32 vacíos O1/H1/H3 cobertura 48.56/36.80/31.43%; H3 positiva 40.32%. Empírico H3 32 vacíos 96.19% global, 94.19% positiva en soporte común. Configuraciones también difieren duración, no efecto causal aislado de número.

## Multidiario
| Política | Dependencia | 7d cobertura % | 7d MAE | 28d cobertura % | 28d MAE | 28d sesgo | 28d ancho | 28d score |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| O1 | Independencia |93.38|2.6641|70.32|7.3757|3.5696|19.2359|38.1280|
| H1 | Independencia |94.17|2.5551|67.19|7.3973|4.2532|19.0629|37.1219|
| H3 | Independencia |94.09|2.3866|59.68|7.2727|5.9939|18.2517|37.0041|
| O1 | Rango común |98.20|2.5208|98.39|6.0789|.8308|40.6164|42.2746|
| H1 | Rango común |98.67|2.2630|98.70|5.9297|1.5730|40.2953|41.4213|
| H3 | Rango común |99.15|1.8051|98.88|5.5522|3.7029|39.1368|39.4224|

28d soporte común 7.811: H3 independiente global/positiva 54.77/58.79%, MAE 7.7084, sesgo +6.8125, ancho 18.3253, score 38.6860; empírico 54.26/58.25%, MAE 7.7131, sesgo +6.8155, ancho 18.2837, score 39.1997; rango común 98.83/98.71%, MAE 5.5351, sesgo +4.0834, ancho 39.4192, score 39.7122. Empírico O1/H1 global 68.29/64.11%, positiva 73.83/69.31%. Dependencia empírica intradiaria no transfiere a 28d. Rango común ancho, no calibrado al 90% ni garantía universal conservadora. Sesgo acumulado positivo; posible drift con calibración congelada, no aislado. Verdad solo energía de vacíos artificiales, no mes entero ni factura. Nueve períodos de 28d superpuestos, no inferencia prospectiva fuerte.

## QA
O1/H1/H3 disponibilidad 100% independencia/rango común, empírico elegible 87.32% intradiario y 78.07% multidiario (100% dentro de soporte); no confundir elegibilidad con disponibilidad incondicional. O1 117.527 ventanas +10.877 ventana/origen auditadas, cero donantes futuros, mínimo 15 fechas; cero solapamientos, cruces de día de objetivos, duraciones fuera de rango, marginales no finitas/no monótonas. R5 edad 24.898 apariciones auditadas cero discrepancias. Sensibilidad 1.024→4.096 draws en 200 escenarios multidiarios: H3 independiente P50 diferencia absoluta mediana .0989 kWh, diferencia P95 percentil95 .8871 kWh, cobertura 75.5→76.0%; H3 empírico 161 elegibles 70.81→70.81%. No precisión operativa ni paridad con 100.000 draws certificadas.

## Decisión
- H1 provisional preferente y H3 alternativo según decisión vigente; O1 fallback. No iniciar aplicación principal. No declarar intervalos mensuales calibrados. Independencia y rango común pueden servir como sensibilidades, no seleccionar retrospectivamente por cobertura. Cerrar esta ronda de agregación estática.
- Siguiente aporte: prueba causal de actualización de donantes usando únicamente segmentos visibles previos a cada vacío, excluir todos los donantes que crucen vacíos enmascarados conjuntamente; comparar congelación vs actualización y O1 para separar sesgo temporal de dependencia. Protocolo previo a resultados, sin Enel ni reservas R4/R5. No prolongar tuning solar en corpus repetido. R3 no se repuntúa; R4/R5 insuficientes sin nuevos datos. Build 875 sigue vigente.
- Evidencia privada: Agregacion_H1_H3_2026-12-19_PRIVADO.zip (52 archivos, protocolos, scripts, diseños, métricas, cuantiles, auditorías, resultados, hashes; matrices marginales grandes omitidas pero regenerables). Requiere ZIP Benchmark_O1_C2_R345_2026-12-19_PRIVADO.zip y paquete R1 original. No publicar telemetría, resultados individuales ni hashes privados.
