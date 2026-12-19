# Actualización causal de donantes O1/H1/H3 — 2026-12-19

Estado: experimento histórico pareado completo. Mejora material a 28d, NO calibración mensual. No aceptación prospectiva ni cambios de software principal.

## Diseño y control
Protocolo previo: reutilizar exactamente los 20.000 escenarios multidiarios anteriores (10.000 de 7d/4 vacíos, 10.000 de 28d/8 vacíos). Para cada objetivo incorporar exclusivamente fechas locales previas al día objetivo, excluir todos los interiores ocultados de los vacíos anteriores, conservar extremos observados y censurar discontinuidades. O1 excluye ventanas cuyo intervalo solicitado intersecta hueco, incluso extensiones de bordes. R3/R4 regeneran ventanas y stride de días afectados, exigen >=280 muestras visibles; R5 reconstruye corridas, censura y recalcula elegibilidad/stride de residuales positivos en orden original. Mantener modelo, edad, semillas R5, cuantiles marginales (512), draws agregados (1024), dependencia y copula estrictamente previa al origen del período. Comparación primaria 28d independencia; secundaria 7d, rango común y empírico. Gate práctico previo: mejora >=10% MAE y score o reducción material de sesgo sin deterioro de cobertura/MAE; disponibilidad >=95%, coberturas global y positiva >=85%. Sin reajuste post-hoc.
120.000 apariciones de componentes, 15.200 llamadas R5 × 10.000 paths = 152.000.000 trayectorias. 36 prefijos comparados contra reconstrucción directa visible (pools R3/R4, fit y residuales R5) PASS. 8.686 componentes del día de origen coinciden con versión congelada (tolerancia 1e-5); 100 agregaciones congeladas reproducidas exactamente. O1 50.247 candidatos intersectantes excluidos de 7.416.473 apariciones de candidatos. Cero marginales no finitas/no monótonas, cero cambios de selección entre O1/R3/R4/R5. No outcomes posteriores al 27/09, no Enel, no scoring oficial ni reservas R4/R5. Python reproducciones anteriores, no paridad C#.

## Resultado principal, 28 días, independencia, 10.000 escenarios, 9 orígenes superpuestos
| Política | MAE anterior→actualizado | Reducción MAE | Cobertura anterior→actualizada % | Positiva actualizada % | Sesgo anterior→actualizado kWh | Score anterior→actualizado |
|---|---|---:|---|---:|---|---|
| O1 | 7.3757→5.6951 |22.79%|70.32→81.25|84.31|3.5696→2.2593|38.1280→29.2246|
| H1 | 7.3973→5.8213 |21.30%|67.19→77.27|79.93|4.2532→2.9995|37.1219→28.5250|
| H3 | 7.2727→6.2400 |14.20%|59.68→67.52|69.21|5.9939→5.0806|37.0041→29.7373|

MAE mejora en 8/9, 7/9, 6/9 orígenes respectivamente; IC bootstrap descriptivo 5.000 réplicas agrupadas por origen de ΔMAE O1 [-2.7965,-.5997], H1 [-2.7606,-.4528], H3 [-2.0934,-.0015] kWh. Orígenes se solapan, no inferencia confirmatoria. O1 menor MAE/RMSE/sesgo/cobertura más alta bajo independencia, H1 menor score. Ninguno supera cobertura mínima.
 
## Otras configuraciones, actualización
| Horizonte | Método | Política | Cobertura % | Positiva % | MAE | Sesgo | Ancho | Score |
|---|---|---|---:|---:|---:|---:|---:|---:|
|7d|independencia|O1|93.28|90.30|2.5504|.2423|10.3974|13.8971|
|7d|independencia|H1|94.13|91.61|2.4496|.5910|10.2540|13.1770|
|7d|independencia|H3|93.86|91.19|2.2976|1.2412|9.6853|11.5780|
|28d|rango común|O1|99.23|99.15|5.3430|-.6724|38.4292|39.1654|
|28d|rango común|H1|99.28|99.21|5.1034|.1915|38.0726|38.6291|
|28d|rango común|H3|98.92|98.81|4.6795|2.7636|36.7697|36.9790|
|28d|empírico|O1|80.87|84.66|5.4652|2.8176|17.8653|27.6308|
|28d|empírico|H1|75.50|78.80|5.6416|3.5098|17.6767|27.2227|
|28d|empírico|H3|64.35|66.32|6.0988|5.2498|16.6349|28.6511|

Independencia/rango común 100% disponibles. Empírico elegible 7.803/10.000 a 7d y 7.811/10.000 a 28d, disponibilidad 100% dentro de soporte, no incondicional. A 7d mejora MAE independiente solo 3.7–4.3% y score empeora ligeramente; no supera gate material. A 28d se reduce MAE/score y sesgo: envejecimiento de calibración es explicación parcial, no suficiente para resolver dependencia y sesgo acumulado. Rango común H3 tiene menor MAE pero intervalos muy anchos (98.92% cobertura vs nominal 90%), no certificado. La variante empírica sigue fallando cobertura y disponibilidad. No comparar métricas de subconjuntos como si fueran mismo soporte. Ver paquete privado para tablas completas.

## Decisión
- Conservar calibración causal por vacío; O1 ya utiliza donantes anteriores a cada objetivo en su diseño, por lo que no afirmar que este hallazgo exige cambiar el código productivo. Confirmar paridad/semántica antes de implementar. Mantener requisito vigente H1 provisional habitual, H3 alternativo experimental y O1 referencia/respaldo; no promover H3 ni afirmar que H1 supera O1 en totales mensuales. Si no hay evidencia para intervalos, informar sensibilidades no calibradas.
- Cerrar la optimización histórica repetitiva de agregación. No ajustar umbrales después de resultados. No validar facturación con simulaciones adicionales sobre los mismos 9 orígenes. La prioridad pasa a nuevas fechas para R4/R5, confirmación PV con protocolo pre-outcome y evaluación independiente H1/H3/total acumulado. Reconstrucción meteorológica de huecos sigue como línea separada potencial, no iniciada. No generar build principal sin autorización.
- Evidencia privada: Actualizacion_Causal_H1_H3_2026-12-19_PRIVADO.zip (18 archivos, protocolos, scripts, resultados y hashes). Matriz marginal actualizada de casi 1 GB omitida, regenerable. Requiere paquetes privados previos Benchmark_O1_C2_R345 y Agregacion_H1_H3, y R1 original. No publicar datos de usuario, hashes privados ni resultados individuales.
