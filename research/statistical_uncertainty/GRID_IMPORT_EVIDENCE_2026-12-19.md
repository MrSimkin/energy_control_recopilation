# Registro consolidado de evidencia de importación — 2026-12-19

## Corpus y suficiencia
Paquete R1 acumulativo 20/04–19/12/2026, seis archivos del manifiesto comprobados, 335270 métricas, 67054 instantes de importación válidos deduplicados, 244 fechas, 213 con >=280 muestras. Día final parcial. R3 inicio 28/09; R4/R5 inicio 25/11. ACTIVE significa extremo inicial >100 W, no energía interior positiva. Conteos ciegos originales al último día completo: R3 18/15 fechas, 207/100 activos, grupos 81/109/17; R4 5/10 fechas, 70/80 activos, grupos 27/36/7 (todos >=5); R5 4/10 fechas, 21/30 activos, grupos 14/7 (>=5). R4/R5 insuficientes, no puntuados. Recontar con nuevos datos; primero READY independiente. Revisión si bloqueados al 31/01/2027; no investigación indefinida.

## R3 enmienda previa a outcomes
Original congelado: phase2r_r3_future_validation.py, blob 8e50f134f35c83774edca47652ff22b8315acd1c, SHA256 39012e73ac5638f8b37f765d370ea91b1f0d994c21127c1e9a5d17e696504e57. Problema: 173 de 175 ventanas nominales 240 excedían 240 reales por segundos. Diagnóstico estricto sin sustitución: 192 activos, grupos 81/109/2, INSUFFICIENT. Enmienda aprobada antes de scoring: límite real >15 y <=240 para todo objetivo; por fecha/franja primera ventana 240 elegible o, si no existe, primera nominal 225 con real >180 y <=240. G240 conserva referencia de donantes nominales y modelo original. C2 usa nominal 225 (45 enlaces, 24+21) cuando corresponde. No duplicar objetivo largo por franja. Preservar seeds v1 de bootstrap/agregación, cuantiles, thresholds y calibración original. Recortar grid al día de parada antes de outcomes. Ejecutable v1.1 SHA256 47f0833a857bf087e5c913e5b6133fc90f5fddb48027a3495b918fb635ffed3b; patch y código en ZIP privado, no modificar original. Generalización a duraciones internas no significa extrapolación >240.
Conteo oficial READY 13/12: 15 fechas activas, 179 casos activos (69/93/17); 2022 casos, 67 fechas, 174 ventanas 225 y 4 de 240; duración real 19.621–239.962. Score una vez 19/12, 9 gates cuantitativos PASS; G10 FAIL por revisión separada (JSON original conserva REQUIRES_REVIEW). No repetir.

| Indicador | R3 |
|---|---:|
| Cobertura global | 96.83% |
| Activa | 86.03% |
| Inactiva | 97.88% |
| IC95 activo por fecha | 77.65–93.48% |
| IC95 inactivo por fecha | 96.52–99.04% |
| Cobertura mínima grupo | 95.51% |
| Interval score | 0.4578 (C2 1.4428) |
| Sesgo activo kWh | +0.0756 (C2 −0.9065) |
| Agregación | 186/201 = 92.54% |
| Insuficiencia calibración | 0% |

G10: 0→+ 2/41 (4.88%), +→0 18/35 (51.43%), +→+ 136/144 (94.44%); 0→0 1802/1802 sin verdad interior positiva en esa muestra. 31 casos positivos con ancho casi cero. Verdad positiva global 156/220=70.91% vs C2 181/220=82.27%. Agregación con verdad positiva 30/45=66.67%; con componente activo 30/36=83.33%. Cobertura activa corta/media/larga 92.75/82.80/76.47%. Ambos extremos positivos por duración 58/60, 68/73, 10/11; selección post-hoc, no aceptación independiente. R3 no es universal, preservar ámbito restringido experimental y evidencia negativa. Puente determinista como comparador adicional. No calibrar con Enel.

## Benchmark histórico de ocultamiento
Desarrollo únicamente anterior a 28/09: 43816 muestras de importación, objetivos 01/07–27/09, 80 fechas elegibles, 963195 ventanas potenciales, >=280 muestras/fecha, enlaces 4.5–5.5 min, misma fecha y bandas 6h/12h. Verdad integración trapezoidal, extremos conservados. O1/R3/R4/R5 calibración previa al día; C2 bloques final anterior a inicio. Base seed 20261219, 10000 objetivos por cada grupo real >15–45, >45–180, >180–240, >240–360, >360–480 (50000). Estrés seed 20261220, 20 celdas duración × extremos, hasta 10000 por celda, censo si menos (175908); censo adicional 8210 0→0 con verdad positiva. Unión 221716 ventanas distintas; 233381 evaluaciones de objetivos, 826907 resultados modelo-caso, R5 106617×10000=1066170000 trayectorias. No independencia por solapamiento ni prevalencia natural; bootstrap pareado por fecha 5000 réplicas. 
O1 reprodujo lógica C# en Python sin paridad nativa, C2 auditado contra referencia en 500 casos, R5 acelerado auditado en 1144 casos con diferencias Monte Carlo; no paridad formal. H1/H2/H3 son reglas exploratorias definidas post-hoc, no validación prospectiva.

| Método (50000) | Cobertura % | MAE kWh | RMSE kWh | Varianza kWh² | Sesgo kWh | Interval score |
|---|---:|---:|---:|---:|---:|---:|
| O1 | 93.74 | 1.0285 | 2.3031 | 5.2410 | -0.2516 | 7.0419 |
| C2 | 89.96 | 1.1826 | — | 5.8129 | — | 7.7881 |
| H1 | 95.82 | 0.9219 | 2.2195 | 4.9121 | -0.1189 | 6.5941 |
| H2 conservador | 96.79 | 0.8318 | 2.0820 | 4.3214 | +0.1161 | 6.1232 |
| H3 extendido | 97.08 | 0.8003 | 1.9526 | 3.7643 | +0.2202 | 5.3496 |

H1 en 30000 cortos: MAE O1 0.5907 → H1 0.4129, cobertura 94.17→97.63%, varianza 2.1867→1.5682, tasa 0.4657→0.2567 kW². 5030 con ambos >100 W: MAE O1 1.4116 vs R3 0.3511; diferencia IC95 pareado [-1.3030,-0.8523]. R3 favorable +→+, R4 favorable transiciones cortas, R5 favorable +→+ largos pero transiciones inciertas. Censo 0→0 verdad positiva cortos 395: cobertura O1 98.48%, C2 87.09%, R3 0%, R4 55.70%; largos 7815: O1 73.22%, C2 49.67%, R5 39.13%. Conservar O1; H3 no elimina heterocedasticidad ni garantiza totales. Más simulaciones no aumentan fechas independientes.
 
## Próximos trabajos no ejecutados
Agregación múltiple: objetivo inicial 10000 escenarios por 8 configuraciones (2,4,8,16,32 vacíos; agrupados temporalmente; duración/régimen mixto; patrón natural), hasta 80000 si combinaciones válidas. Comparar draws independientes, rango común y dependencia por bloques; no usar valores ocultos en calibración posterior; no sumar cuantiles marginales. Evaluar cobertura positiva, sesgo, MAE, interval score, disponibilidad, clusters temporales y dependencia. No exigir cantidad ficticia de observaciones independientes. H1/H3 confirmación independiente, paridad Python/C#, control de límites y QA antes de declarar calibración productiva.
Fuentes: protocolos congelados R3/R4/R5, [decisión H1/H2/H3](../../solar_of_things_windows_app/HYBRID_H1_H2_H3_NEXT_BUILD_2026-12-19.md), paquetes privados enumerados en [estado consolidado](RESEARCH_RESUME_2026-12-19.md). Los valores redondeados son los resultados registrados localmente, no una nueva ejecución.

## Archivos de reproducción preservados

[Parche exacto v1.1](R3_AMENDMENT_v1_1_2026-12-19.patch), blob Git 45aa851bb3c6834764ca131599f22182c045fdf6, SHA256 58ec72186c4b91f9063a9f585469cb419f47f5b01664a1476da3fedc3ebd2d2f; [ejecutable enmendado exacto](phase2r_r3_future_validation_v1_1.py), blob c719b8b9e086ee913536a8a68d80d2eecafbcc07, SHA256 47f0833a857bf087e5c913e5b6133fc90f5fddb48027a3495b918fb635ffed3b. El original v1 permanece intacto. Estos artefactos son de auditoría/reproducción del intento cerrado, no autorización de volver a puntuar. El lock y resultados individuales permanecen en el ZIP privado; no crear un lock nuevo para repetir score.
