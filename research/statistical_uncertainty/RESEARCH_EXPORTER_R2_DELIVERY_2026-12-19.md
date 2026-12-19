# Research Exporter R2 0.2.0 — entrega y continuidad 2026-12-19

**IMPLEMENTACIÓN INDEPENDIENTE COMPLETA / CI PASS / ARTEFACTO DESCARGADO Y VERIFICADO / QA REAL DEL PROPIETARIO PENDIENTE.**
 
- Consolidación previa: fbca809c1031fecbcfe44caf05ceda1551032206. Fuente R2: `b2fc3bc53dbb7ba83ba832c3e7f4f2127d2fc821`. Aplicación principal intacta, Build 875 sigue última registrada. La autorización cubre exclusivamente el Exporter.
- [Research Exporter Build run 50515232310](https://github.com/MrSimkin/energy_control_recopilation/actions/runs/50515232310), job 155868116758, COMPLETED/SUCCESS. Publish .NET10 win-x64 self-contained y self-test sobre exe publicado PASS; upload PASS. El commit previo de documentación tocó README en ruta del Exporter y disparó también su workflow anterior, run 50514122027 SUCCESS; no fue build de aplicación principal.
- Artefacto: `SolarOfThings-ResearchExporter-R2-win-x64.zip`, ID 17320477164, 66.234.560 bytes, SHA-256 `b4b08eaa7b5f6dfab72f89b67f8f19a76db059835f295d4cc47d509a8fcd2424`. Descargado, 408 entradas, CRC de ZIP PASS, hash coincide con digest GitHub. BUILD.txt coincide con commit y run. EXE 162.816 bytes, SHA-256 `d4134b63154e44b52298963445531f3ab13147261514dab7d9c79bb84c519ae3`. Artefacto no es release ni aceptación manual. Expira según metadata 19/03/2027; preservar copia entregada.
- R2_SELF_TEST.txt dentro del ZIP:
  - exact coordinates, settings, locale and cache isolation PASS;
  - UTC split, integration, observed zero, missing, solar position and DST PASS;
  - R1 SQLite read-only extraction, pseudonymization and DB hash unchanged PASS;
  - fixture package, all R1 payload hashes, manifest, three sources, end-hour radiation, cache reuse PASS;
  - provider failure, missing meteorology, partial status and package retained PASS;
  - SELF_TEST_PASS.
- El test de proveedor es simulado, no verifica datos live ni disponibilidad de un sitio. No se ha ejecutado R2 sobre DB real del propietario, no se ha consultado su ubicación por API desde CI. La comprobación de acceso a endpoint público desde herramienta web no devolvió respuesta; no es prueba de que la API falle. No prometer cobertura ni licencia ilimitada. El próximo dato necesario es el ZIP generado por el propietario. Si PARTIAL, inspeccionar cobertura; últimos días intencionalmente ausentes en reanálisis (hoy UTC−6), forecasts archivados hasta ayer UTC; otros faltantes pueden ser proveedor. Si UNAVAILABLE no comenzar regresiones meteorológicas; investigar errores/cobertura y reexportar.
 
## Contrato funcional implementado
Código en research_exporter/: R2Settings.cs, R2Weather.cs, R2Analysis.cs, R2PackageExporter.cs, R2SelfTest.cs y UI. R1 writer no modificado; perfil clásico sin conexión. R2 preserva payloads raíz R1; añade datos y manifiesto v2. Exact WGS84 requerido y autorizado por propietario, persistido localmente y enviado sólo como lat/lon a proveedor; archivo site_metadata.json en ZIP privado. No se han inventado ni geocodificado coordenadas; propietario debe confirmar pin real. Panel lado sur no implica orientación sur. Inclinación/azimut/contexto opcionales. No se publica dirección ni coordenadas en repo.
 
Meteorología: ERA5 reanalysis, ECMWF IFS025 stitched historical forecast, ECMWF IFS025 fixed-lead previous runs 1–7 días, UTC, variables y unidades explícitas, cache por consulta/mes (completos antiguos 30d; recientes/parciales 24h). Campo missing vacío, no zero; errores y cobertura documentados. La base horaria contiene energía integrada por métrica con cobertura, SOC medio, geometría solar aproximada, meteorología de fin de hora; no imputación. Los modos y configuraciones conservan formato original, no se asume estado fijo ni se entrena en el Exporter. Clima no equivale a irradiancia de panel, fixed-lead no es una emisión coherente. No facturación avanzada, otros proveedores ni agregaciones de menor granularidad en R2 básico.
 
## Instrucciones operativas
1. Extraer ZIP completo a carpeta nueva, abrir SolarOfThings.ResearchExporter.exe; no instalar sobre la aplicación.
2. Seleccionar energy.db de instalación y carpeta de salida. Cerrar app antes si se desea snapshot estable. No copiar DB/WAL por separado ni enviar DB.
3. Perfil R2 marcado; pegar latitud/longitud exactas del pin de paneles en mapa (WGS84 decimal), no dirección postal. Coordenadas no redondeadas; contexto lado sur y orientación/inclinación solo si se conocen.
4. Generar paquete; observar estado y ruta. Si PARTIAL, enviar ZIP igualmente para comprobar cobertura; si UNAVAILABLE, revisar weather_sources y conexión, enviar para diagnóstico. Sin compra de servicio ni claves.
5. Adjuntar `SolarOfThings-ResearchPackage-R2-*.zip` por chat privado. No enviar a repo público. Repeticiones recuerdan rutas/sitio/perfil en LocalApplicationData y cache.
6. Con nuevo paquete, comprobar manifiesto, cobertura, semántica, particiones temporales y luego benchmark mínimo de falsación; recontar R4/R5 independientemente sin score si insuficiente. H1/H3 principal en pausa. No entrenar ni repetir score R3 antes de leer las decisiones.
 
## Reanudación
Leer [plan meteorológico](WEATHER_ENERGY_FALSIFICATION_PLAN_2026-12-19.md), [especificación](research_exporter/RESEARCH_EXPORTER_R2_SPEC_2026-12-19.md) y [estado consolidado](RESEARCH_RESUME_2026-12-19.md). Este recibo actualiza el estado de implementación histórica de esos documentos; no reemplaza criterios. No publicar paquetes privados. 

## Corrección R2.0.1 — geocodificación por dirección (19/12/2026)

Propietario no conoce lat/lon, ya facilitó dirección y requiere que la herramienta resuelva y recuerde la ubicación. R2.0.1 acepta calle, número, comuna y país (sin departamento), busca mediante Photon/OpenStreetMap por acción explícita, muestra candidatos numerados, excluye centroides sin numeración y exige confirmación del usuario. Completa lat/lon y guarda inmediatamente el sitio, procedencia y dirección localmente; el ZIP privado incluye coordenadas y procedencia, no el texto de dirección. No se publica ubicación personal en repo. Inclinación y azimut opcionales. Para prueba meteorológica inicial, ubicación verificada a nivel de edificio es suficiente; no equivale a posición exacta del panel ni a sombra física. Si no hay coincidencia correcta, no inventar ni seleccionar centroide: usar coordenadas verificadas manualmente. El acceso live desde este entorno no permitió obtener coordenadas verificables de la dirección concreta; búsqueda real del propietario pendiente. 

Fuente `7f4da3228c757465de24a9b622072430b811de26`, [CI run 50519094647](https://github.com/MrSimkin/energy_control_recopilation/actions/runs/50519094647) SUCCESS, artefacto 17321534708. ZIP entregado `SolarOfThings-ResearchExporter-R2.0.1-win-x64.zip`, 66.240.538 bytes, SHA-256 `79f96f1458ab4c80e397be27a2f41d098be3bb92b07c8efa44a0fa678c55e847`, CRC y BUILD.txt verificados. SELF_TEST_PASS, incluida prueba sintética de candidato geocodificado, orden lat/lon, rechazo de centroides y persistencia; también pasan controles R2 previos. No acredita cobertura live de Photon ni Open-Meteo. Sustituye artefacto R2 0.2.0 para ejecución del propietario. Aplicación principal intacta.
