# Solar of Things — Research Exporter R2 (0.2.0)

Independent Windows x64 WPF / .NET 10 tool. R1 remains available unchanged by unchecking the R2 weather option. See [R2 specification](RESEARCH_EXPORTER_R2_SPEC_2026-12-19.md) and [research continuity](../RESEARCH_RESUME_2026-12-19.md). R2 is a data acquisition tool, not a predictive model.

## Ejecución del propietario
1. Descarga el artefacto SolarOfThings-ResearchExporter-R2-win-x64 del workflow Research Exporter Build exitoso; extrae todo el ZIP a una carpeta de trabajo. Abre SolarOfThings.ResearchExporter.exe. Es self-contained; no necesita instalar el SDK. No reemplaza Solar Energy Monitor.
2. Selecciona el energy.db real de la aplicación y la carpeta donde quieras el ZIP. Opcionalmente cierra Solar Energy Monitor antes para una extracción estable. No copiar DB ni WAL por separado; el lector usa Mode=ReadOnly.
3. Mantén activado R2. Obtén desde el mapa el pin exacto de la ubicación de los paneles y copia latitud y longitud WGS84 sin redondear. El programa no adivina coordenadas a partir de una comuna ni confunde sector del edificio con orientación de panel. Inclinación, azimut (norte=0, este=90) y contexto son opcionales: déjalos vacíos si no se conocen. Exactitud de ubicación autorizada por propietario; se envía sólo lat/lon al proveedor climático. No introducir domicilio en contexto libre.
4. Generar paquete de investigación. El progreso muestra extracción, meteorología por mes, integración y ZIP. Si una fuente falla, el ZIP se mantiene con meteorología PARTIAL o UNAVAILABLE; revisar weather_sources.json, no confundir parcial con completo.
5. Envía únicamente el ZIP generado SolarOfThings-ResearchPackage-R2-*.zip por canal privado. Incluye coordenadas precisas y telemetría. No publicar. Para R4/R5, el perfil clásico R1 también permanece disponible.
6. Próxima ejecución recuerda paths, sitio y perfil en %LOCALAPPDATA%\SolarOfThings\ResearchExporter\settings-v2.json; caché weather-cache-v2 reutiliza meses completos durante 30 días y recientes/parciales 24h. No almacena nada en energy.db.

## Payload y semántica
R1: normalized_metrics.csv, mode_context.csv, historical_soc_config.csv, history_day_status.csv, research_settings.json, README.txt; todos intactos. R2 agrega weather_reanalysis.csv (ERA5), weather_historical_forecast.csv (ECMWF IFS025 stitched), weather_previous_runs.csv (ECMWF IFS025 1–7 días), weather_sources.json, site_metadata.json (privado), analytical_hourly.csv, solar_geometry.csv, quality_gaps.csv, quality_control.json, README_R2.txt. Manifiesto v2 con tamaños y SHA-256 de todos los payloads; versión de origen v1. Sin boletas, tarifas, originales de dispositivos, seriales, credenciales ni respuestas crudas del inversor.

- UTC con zona local histórica y DST; radiación de hora precedente y join al fin de intervalo, temperatura/variables instantáneas al instante marcado; no confundir stitched con fixed-lead ni fixed-lead con una emisión completa.
- Integración trapezoidal de links válidos 4.5–5.5min, split de fronteras UTC, energía observada parcial o completa; SOC media ponderada, batería signo original, cobertura/CONFIRMED por métrica. No imputación. Geometría NOAA aproximada, no sombras ni POA. Contexto original permanece como tabla separada; construir as-of joins causales en investigación, no asumir estado fijo durante huecos.
- ERA5 se limita conservadoramente a hoy UTC−6 días; archivo forecast y previous runs a ayer UTC. Blanks explícitos, status por fuente/campo/lote. Reintentar cuando haya nuevos datos; no garantizar disponibilidad de APIs ni resolución exacta de panel.
- Fuentes: https://open-meteo.com/en/docs/historical-weather-api, https://open-meteo.com/en/docs/historical-forecast-api, https://open-meteo.com/en/docs/previous-runs-api. Uso sujeto a términos de Open-Meteo. Sin contratación ni claves en R2 básico.

## Pruebas
El workflow independiente publica win-x64 y ejecuta `--self-test <ruta de recibo>` sobre datos sintéticos sin red. Pruebas de persistencia, privacidad, DB hash, R1, timestamps/DST, cobertura, nulos, cache, proveedor simulado, manifiesto. La prueba live de APIs para el sitio privado se hace en la ejecución del propietario; fixture no demuestra cobertura real. No se modifica el software principal ni se activa H1/H3.

## R2.0.1: búsqueda por dirección
Introduce calle, número, comuna, país; sin departamento. Pulsa Buscar dirección (Photon/OpenStreetMap), revisa coincidencia numerada, pulsa Usar y guardar y confirma. Lat/lon se completan y se guardan en configuración local inmediatamente; no se afirma precisión de panel. Si no hay coincidencia numerada, usar coordenadas manuales verificadas. El ZIP contiene coordenadas y procedencia, no el texto de búsqueda. Inclinación y azimut siguen opcionales. Servicio público best-effort, sin clave; no consulta automática ni masiva. No se ha probado geocodificación real del domicilio en CI. Atribución © OpenStreetMap contributors.
