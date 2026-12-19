# Segunda ronda PV — prioridad de aporte — 2026-12-19

Estado: exploración histórica completada; conservar incumbente Ridge y candidato reducido para confirmación independiente. No aceptación prospectiva ni cambios productivos. No nueva telemetría, no modificar reservas R3/R4/R5.

## Protocolo y alcance
Mismo paquete R2, datos locales anteriores a 28/09; mismo soporte/folds/corte temporal de primera falsación. Julio-agosto 1347 horas/62 fechas para selección, septiembre 537 horas/27 fechas ya examinadas para estabilidad descriptiva (no holdout independiente). 1884 horas distintas, 7536 fuente-horas y 67824 predicciones de 9 configuraciones; cuatro fuentes/horizontes (ERA5 diagnóstico, ECMWF fixed lead 1/3/7 días). No tratar fixed lead como emisión certificada. Criterio antes de cálculo: mejora >=10% sobre incumbente en ambos períodos sin deterioro grave, o simplificación dentro de 2% del MAE en ambos. Mantener incumbent si no hay mérito.
Candidatos: Ridge calendario/geometría/rezagos con solo radiación, otras variables, radiación+temperatura; radiación sin rezagos; proxy angular no negativo (directa/difusa por bases triangulares de elevación 0/15/30/45/60/90 y este/oeste), con/sin factor térmico genérico fijo; corrección residual mediana acotada +/-0.2 kWh con predicciones OOF de desarrollo disponibles causalmente. Proxy no es modelo físico calibrado, no prueba sombras ni orientación.

| Método | MAE 1d | 3d | 7d |
|---|---:|---:|---:|
| Baseline sin clima | .292522 | .314195 | .325850 |
| Ridge original | .202019 | .246652 | .248895 |
| Ridge radiación+temperatura+lags | .198896 | .231623 | .248086 |
| Proxy angular | .228431 | .264369 | .299366 |
| Proxy térmico | .233324 | .267960 | .301959 |

Mejor nuevo por MAE julio-agosto: bias correction 1d mejora septiembre 0.41%; térmico 3d/7d empeora septiembre 8.64/21.32%. Ninguno alcanza criterio mejora 10% en ambos períodos. Reducido (5 variables meteorológicas vs 10) mejora vs incumbent desarrollo -1.37/-0.19/+0.73%, septiembre +1.55/+6.09/+0.32%. 3d introduce rezagos que incumbent no usa, no simplificación operacional inequívoca. Guardar challenger, no seleccionar retrospectivamente como ganador. Wald conjunto con covarianza cluster por fecha, 646 horas diurnas/61 fechas desarrollo: radiación p=4.42e-30/1.80e-29/1.67e-5 (1/3/7d); resto meteorología p=.739/.501/.740. Exploratorio, no causal; autocorrelación entre fechas y multiplicidad.
Incumbente 1d sesgo acumulado sobre horas comunes -13.54% julio-agosto y +7.89% septiembre (no meses completos). Varianza residual diurna baja/media/alta irradiancia .01260/.18247/.51439 kWh²; heterocedasticidad permanece.

## Diagnóstico de intervalos
Ronda separada, residual OOF actual menos estimación de julio-agosto disponible antes de cada bloque; no usar septiembre para calibración. Cuantiles 5/95 y límites >=0, pooled diurno vs estratos irradiancia <150/150–<500/>=500 W/m², mínimos 30 horas/10 fechas, pooled mínimo 50/10; noche separada. 4296 predicciones de intervalos, no fallback empleado.
| Horizonte | Cobertura global pooled→condicional | Diurna pooled→condicional | Interval score pooled→condicional |
|---|---|---|---|
| 1d | 90.50→91.81% | 85.14→87.68% | 1.41286→1.26587 |
| 3d | 91.25→90.88% | 86.59→85.87% | 1.60985→1.61177 |
| 7d | 94.04→93.67% | 92.03→91.30% | 1.36236→1.32416 |

Alta irradiancia 1d 114 casos: cobertura 78.95% y score 4.116 (pooled 77.19%, score 3.778). Condicional alta 3d 77.27%, 7d 81.44%. No aprobar calibración, no Monte Carlo, no sumar cuantiles ni pronóstico mensual. No ajustar bandas retrospectivamente para aprobar.

## Decisión y reanudación
1. Conservar Ridge previo como referencia (1d/7d clima+calendario/geometría+lags; 3d clima+calendario/geometría sin lags). Challenger reducido radiación GHI/directa/difusa/DNI y temperatura con calendario/geometría/rezagos. Alpha=10, transformaciones train-only, no targets imputados, gate noche <=-6° y no negativo, mismas reglas temporales. Nombres no definitivos.
2. Detener optimización sobre corpus usado. Nueva validación con fechas inéditas, protocolo definitivo previo al acceso a outcomes. Propuesta de gate: >=28 fechas con >=8 horas diurnas completas comunes por horizonte, >=30 casos/10 fechas por estrato, mínimo 224 horas diurnas; declarar insuficiencia si falta soporte. Baseline fuerte, MAE/RMSE/sesgo diurno, cobertura y estabilidad por fecha/régimen; no inferir totales de días incompletos. Separar entrenamiento causal y disponibilidad real de pronóstico emitido; fijar regla exacta de actualización y reserva antes de puntuar. No consumir reservas de importación R4/R5 para selección. Mantener umbrales de falsación previos, no rescatar por tuning.
3. Suspender proxy físico hasta geometría/sombra verificables o evidencia nueva. No entrenamiento de consumo/batería/SOC directo ni importación horario general, no gemelo digital, no facturación ni aplicación principal. Agregación H1/H3 sigue pendiente, línea separada realizable con corpus de desarrollo. Si se continúa sin nuevos datos, priorizar esa investigación sobre más tuning solar.
4. Evidencia privada: Segunda_Ronda_Solar_2026-12-19_PRIVADO.zip, 19 archivos, protocolo, código, referencia PV, métricas, intervalos y hashes. La primera ejecución heredó accidentalmente el cuerpo del benchmark histórico previo por delimitador de código; se corrigió y repitió solo ronda solar con resultados idénticos. No afectó reservas. No publicar predicciones, coordenadas ni datos privados. 
