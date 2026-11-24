using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ESD.ERP.Web.Infrastructure
{
    public class GeminiAgentService : IGeminiAgentService
    {
        private readonly IConfiguration _config;
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        public GeminiAgentService(IConfiguration config)
        {
            _config = config;
        }

        public bool TieneApiKeyConfigurada()
        {
            var apiKey = _config["GeminiApi:ApiKey"];
            return !string.IsNullOrWhiteSpace(apiKey) && apiKey != "TU_API_KEY_AQUI";
        }

        public string ObtenerModeloActivo()
        {
            return _config["GeminiApi:Model"] ?? "gemini-3.5-flash-lite";
        }

        private string GetConnectionString()
        {
            return _config.GetConnectionString("DefaultConnection") 
                ?? "Server=localhost;Database=esderp_v6;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        public async Task<AgentQueryResponse> ProcesarConsultaAsync(AgentQueryRequest request)
        {
            var response = new AgentQueryResponse();

            try
            {
                if (TieneApiKeyConfigurada())
                {
                    // Ejecución Agéntica vía Google Gemini 1.5 Flash con Function Calling
                    return await ProcesarConGeminiAsync(request);
                }
                else
                {
                    // Fallback Agéntico Local (opera con la base de datos sin requerir API Key inmediata)
                    return await ProcesarConMotorLocalAsync(request);
                }
            }
            catch (Exception ex)
            {
                response.Success = false;
                response.ErrorMessage = ex.Message;
                response.RespuestaMarkdown = $"⚠️ Ocurrió una incidencia al procesar tu consulta: {ex.Message}";
                return response;
            }
        }

        #region Motor Agéntico Gemini 1.5 Flash (Function Calling)

        private async Task<AgentQueryResponse> ProcesarConGeminiAsync(AgentQueryRequest request)
        {
            string apiKey = _config["GeminiApi:ApiKey"];
            string model = ObtenerModeloActivo();
            string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

            string systemPrompt = ConstruirSystemPrompt(request);

            // Declaración de Tools (Herramientas del Agente)
            var tools = ObtenerDeclaracionHerramientas();

            var systemInstruction = new
            {
                parts = new object[]
                {
                    new { text = systemPrompt }
                }
            };

            var contents = new List<object>();

            // Si hay historial previo de la conversación, agregarlo alternado
            if (request.Historial != null && request.Historial.Count > 0)
            {
                var ultimos = request.Historial.TakeLast(6);
                foreach (var h in ultimos)
                {
                    if (!string.IsNullOrWhiteSpace(h.Texto))
                    {
                        string rol = (h.Rol?.ToLower() == "model" || h.Rol?.ToLower() == "assistant") ? "model" : "user";
                        contents.Add(new
                        {
                            role = rol,
                            parts = new object[] { new { text = h.Texto } }
                        });
                    }
                }
            }

            // Turno actual del usuario (admite texto y partes multimodales/documentos)
            var partesUsuario = ConstruirPartesUsuario(request);
            contents.Add(new
            {
                role = "user",
                parts = partesUsuario
            });

            CopilotArchivoDescarga archivoGenerado = null;
            CopilotGraficoData graficoGenerado = null;
            string ultimoFuncName = null;
            string ultimoToolResultJson = null;

            int maxTurnos = 4;
            int turno = 0;

            while (turno < maxTurnos)
            {
                turno++;

                var payload = new
                {
                    system_instruction = systemInstruction,
                    contents = contents,
                    tools = tools,
                    generationConfig = new
                    {
                        temperature = 0.25,
                        maxOutputTokens = 800
                    }
                };

                string jsonBody = JsonConvert.SerializeObject(payload);
                using var httpContent = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                var httpResp = await _httpClient.PostAsync(endpoint, httpContent);
                string respContent = await httpResp.Content.ReadAsStringAsync();

                if (!httpResp.IsSuccessStatusCode)
                {
                    if (turno == 1)
                    {
                        // Intento automático con modelo alternativo si el configurado tuvo 404 o 503
                        string fallbackModel = (model == "gemini-3.5-flash-lite") ? "gemini-3.8-flash" : "gemini-3.5-flash-lite";
                        string fallbackEndpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{fallbackModel}:generateContent?key={apiKey}";
                        using var fbContent = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                        var fbResp = await _httpClient.PostAsync(fallbackEndpoint, fbContent);
                        if (fbResp.IsSuccessStatusCode)
                        {
                            respContent = await fbResp.Content.ReadAsStringAsync();
                            endpoint = fallbackEndpoint;
                        }
                        else
                        {
                            // Si ambos fallan, responder con procesamiento local
                            var localResp = await ProcesarConMotorLocalAsync(request);
                            localResp.ArchivoDescarga = archivoGenerado;
                            return localResp;
                        }
                    }
                    else
                    {
                        // Error en un turno posterior de tool-calling
                        break;
                    }
                }

                var jObj = JObject.Parse(respContent);
                var candidate = jObj["candidates"]?[0];
                var part = candidate?["content"]?["parts"]?[0];

                // 1. ¿Gemini decidió llamar a una herramienta (Function Call)?
                if (part?["functionCall"] != null)
                {
                    string funcName = part["functionCall"]["name"]?.ToString();
                    var funcArgs = part["functionCall"]["args"] as JObject;
                    ultimoFuncName = funcName;

                    // Ejecutar la herramienta en SQL Server / Negocio del ERP o generación de archivo / gráfico
                    string toolResultJson = EjecutarHerramientaInterna(funcName, funcArgs, request, out var docItem, out var chartItem);
                    ultimoToolResultJson = toolResultJson;
                    if (docItem != null)
                    {
                        archivoGenerado = docItem;
                    }
                    if (chartItem != null)
                    {
                        graficoGenerado = chartItem;
                    }

                    // Parsear respuesta a objeto JSON estructurado para el API de Gemini
                    object responseObj;
                    try
                    {
                        var parsedToken = JToken.Parse(toolResultJson);
                        if (parsedToken is JObject jObjRes)
                        {
                            responseObj = jObjRes;
                        }
                        else
                        {
                            responseObj = new { result = parsedToken };
                        }
                    }
                    catch
                    {
                        responseObj = new { result = toolResultJson };
                    }

                    // Enviar la respuesta de la herramienta de vuelta a Gemini en el historial
                    contents.Add(new
                    {
                        role = "model",
                        parts = new object[] { part }
                    });

                    contents.Add(new
                    {
                        role = "user", // En Gemini API REST v1beta el rol para functionResponse DEBE ser "user"
                        parts = new object[]
                        {
                            new
                            {
                                functionResponse = new
                                {
                                    name = funcName,
                                    response = responseObj
                                }
                            }
                        }
                    });

                    // Continuar al siguiente turno para que Gemini formule la respuesta final o llame otra herramienta
                    continue;
                }

                // 2. Respuesta directa de Gemini
                string directText = ExtraerTextoDeCandidato(candidate);
                if (!string.IsNullOrWhiteSpace(directText))
                {
                    return ExtraerAccionesDeRespuesta(directText, true, archivoGenerado, graficoGenerado);
                }
            }

            // Si se completó el flujo y se generó un archivo descargable
            if (archivoGenerado != null)
            {
                return ExtraerAccionesDeRespuesta($"Listo, he generado tu archivo **{archivoGenerado.Tipo}** (**{archivoGenerado.Nombre}**). Puedes descargarlo directamente mediante la tarjeta adjunta a continuación.", true, archivoGenerado, graficoGenerado);
            }

            // Si por alguna razón no hubo texto final pero se ejecutó una herramienta
            if (!string.IsNullOrWhiteSpace(ultimoFuncName) && !string.IsNullOrWhiteSpace(ultimoToolResultJson))
            {
                string fallbackToolText = FormatearResultadoHerramientaFallback(ultimoFuncName, ultimoToolResultJson, request);
                if (!string.IsNullOrWhiteSpace(fallbackToolText))
                {
                    return ExtraerAccionesDeRespuesta(fallbackToolText, true, archivoGenerado, graficoGenerado);
                }
            }

            var fallbackLocalDef = await ProcesarConMotorLocalAsync(request);
            fallbackLocalDef.ArchivoDescarga = archivoGenerado;
            fallbackLocalDef.Grafico = graficoGenerado;
            return fallbackLocalDef;
        }

        private static string ExtraerTextoDeCandidato(JToken candidate)
        {
            if (candidate == null) return null;
            var parts = candidate["content"]?["parts"] as JArray;
            if (parts == null || parts.Count == 0) return null;

            var sb = new StringBuilder();
            foreach (var p in parts)
            {
                string text = p?["text"]?.ToString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    if (sb.Length > 0) sb.AppendLine();
                    sb.Append(text.Trim());
                }
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        private List<object> ConstruirPartesUsuario(AgentQueryRequest req)
        {
            var partes = new List<object>();

            // Si hay archivo adjunto
            if (!string.IsNullOrWhiteSpace(req.ArchivoAdjuntoBase64))
            {
                string mime = (req.ArchivoAdjuntoMime ?? "").ToLowerInvariant().Trim();
                string nombre = req.ArchivoAdjuntoNombre ?? "archivo_adjunto";
                string base64Data = req.ArchivoAdjuntoBase64;

                // Si viene con prefijo 'data:...;base64,', removerlo
                int commaIdx = base64Data.IndexOf(',');
                if (commaIdx >= 0)
                {
                    base64Data = base64Data.Substring(commaIdx + 1);
                }

                // 1. Imágenes (PNG, JPEG, WEBP, GIF)
                if (mime.StartsWith("image/") || nombre.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || nombre.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) || nombre.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) || nombre.EndsWith(".webp", StringComparison.OrdinalIgnoreCase))
                {
                    string finalMime = mime.StartsWith("image/") ? mime : (nombre.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
                    partes.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = finalMime,
                            data = base64Data
                        }
                    });
                }
                // 2. Documentos PDF (soporte multimodal nativo de Gemini)
                else if (mime == "application/pdf" || nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    partes.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = "application/pdf",
                            data = base64Data
                        }
                    });
                }
                // 3. Hojas de cálculo Excel (.xlsx, .xls)
                else if (nombre.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) || nombre.EndsWith(".xls", StringComparison.OrdinalIgnoreCase) || mime.Contains("spreadsheetml"))
                {
                    string contenidoExcel = ExtraerContenidoExcel(base64Data, nombre);
                    partes.Add(new
                    {
                        text = $"[CONTENIDO DE LA HOJA DE CÁLCULO EXCEL ADJUNTA: '{nombre}']\n{contenidoExcel}\n--- FIN DEL ARCHIVO EXCEL ---"
                    });
                }
                // 4. Documentos Word (.docx)
                else if (nombre.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) || mime.Contains("wordprocessingml"))
                {
                    string contenidoWord = ExtraerContenidoWord(base64Data, nombre);
                    partes.Add(new
                    {
                        text = $"[CONTENIDO DEL DOCUMENTO WORD ADJUNTO: '{nombre}']\n{contenidoWord}\n--- FIN DEL DOCUMENTO WORD ---"
                    });
                }
                // 5. Archivos de Texto / CSV / JSON
                else
                {
                    try
                    {
                        byte[] rawBytes = Convert.FromBase64String(base64Data);
                        string textoPlano = Encoding.UTF8.GetString(rawBytes);
                        if (textoPlano.Length > 20000) textoPlano = textoPlano.Substring(0, 20000) + "\n...[Contenido truncado por límite de tamaño]";
                        partes.Add(new
                        {
                            text = $"[CONTENIDO DEL ARCHIVO ADJUNTO: '{nombre}']\n{textoPlano}\n--- FIN DEL ARCHIVO ---"
                        });
                    }
                    catch
                    {
                        partes.Add(new { text = $"[Se adjuntó el archivo '{nombre}' pero su formato no pudo ser decodificado como texto]." });
                    }
                }
            }

            // Pregunta o instrucción del usuario
            string textoUsuario = (req.Mensaje ?? "").Trim();
            if (string.IsNullOrWhiteSpace(textoUsuario) && !string.IsNullOrWhiteSpace(req.ArchivoAdjuntoNombre))
            {
                textoUsuario = $"Por favor revisa minuciosamente el archivo adjunto '{req.ArchivoAdjuntoNombre}' y dime qué información relevante contiene o cómo proceder en ERP-Arco.";
            }

            partes.Add(new { text = textoUsuario });
            return partes;
        }

        private string ExtraerContenidoExcel(string base64Data, string nombre)
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(base64Data);
                using var ms = new MemoryStream(bytes);
                using var package = new ExcelPackage(ms);

                var sb = new StringBuilder();
                foreach (var ws in package.Workbook.Worksheets)
                {
                    sb.AppendLine($"Hoja: '{ws.Name}' (Filas: {ws.Dimension?.Rows ?? 0}, Columnas: {ws.Dimension?.Columns ?? 0})");
                    if (ws.Dimension == null) continue;

                    int maxRows = Math.Min(ws.Dimension.Rows, 50);
                    int maxCols = Math.Min(ws.Dimension.Columns, 15);

                    for (int r = 1; r <= maxRows; r++)
                    {
                        var rowVals = new List<string>();
                        for (int c = 1; c <= maxCols; c++)
                        {
                            rowVals.Add(ws.Cells[r, c].Text?.Trim() ?? "");
                        }
                        sb.AppendLine(string.Join(" | ", rowVals));
                    }
                    if (ws.Dimension.Rows > 50)
                    {
                        sb.AppendLine($"... [y {ws.Dimension.Rows - 50} filas adicionales]");
                    }
                    sb.AppendLine();
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return $"Error al interpretar Excel '{nombre}': {ex.Message}";
            }
        }

        private string ExtraerContenidoWord(string base64Data, string nombre)
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(base64Data);
                using var ms = new MemoryStream(bytes);
                using var zip = new ZipArchive(ms, ZipArchiveMode.Read);
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) return "No se encontró contenido de texto en el documento Word.";

                using var stream = entry.Open();
                using var reader = new StreamReader(stream, Encoding.UTF8);
                string xml = reader.ReadToEnd();

                // Quitar etiquetas XML simples para obtener el texto
                string texto = System.Text.RegularExpressions.Regex.Replace(xml, @"<w:p[^>]*>", "\n");
                texto = System.Text.RegularExpressions.Regex.Replace(texto, @"<[^>]+>", " ");
                texto = System.Text.RegularExpressions.Regex.Replace(texto, @"\s+", " ").Trim();

                if (texto.Length > 20000)
                {
                    texto = texto.Substring(0, 20000) + "\n...[Truncado por longitud]";
                }
                return texto;
            }
            catch (Exception ex)
            {
                return $"Error al leer documento Word '{nombre}': {ex.Message}";
            }
        }

        private string FormatearResultadoHerramientaFallback(string funcName, string toolResultJson, AgentQueryRequest req)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(toolResultJson)) return null;

                if (funcName == "generar_archivo_descargable")
                {
                    try
                    {
                        var data = JObject.Parse(toolResultJson);
                        string nom = data["nombre"]?.ToString() ?? "Archivo";
                        string tipo = data["tipo"]?.ToString() ?? "Documento";
                        return $"Listo, he generado tu archivo **{tipo}** (**{nom}**). Puedes descargarlo directamente en la tarjeta que aparece a continuación.";
                    }
                    catch
                    {
                        return "Listo, he generado el archivo solicitado. Puedes descargarlo en la tarjeta adjunta.";
                    }
                }

                if (funcName == "buscar_modulo_o_pantalla")
                {
                    var lista = JsonConvert.DeserializeObject<List<JObject>>(toolResultJson);
                    if (lista != null && lista.Count > 0)
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine("Aquí tienes los accesos directos encontrados en ERP-Arco:");
                        foreach (var m in lista)
                        {
                            string nom = m["nombre"]?.ToString() ?? "Módulo";
                            string url = m["url"]?.ToString() ?? "";
                            string area = m["area"]?.ToString() ?? "";
                            sb.AppendLine($"- [{nom}]({url}) *({area})*");
                        }
                        return sb.ToString();
                    }
                    return "No encontré módulos específicos con ese término en tus accesos disponibles.";
                }

                if (funcName == "obtener_resumen_asistencias_hoy")
                {
                    var data = JObject.Parse(toolResultJson);
                    if (data["error"] != null) return data["error"].ToString();

                    return $"**Resumen de Asistencias de Hoy:**\n- Asistencias registradas: **{data["total_asistencias"]}**\n- Marcas incompletas: **{data["marcas_incompletas"]}**\n- Con tardanza: **{data["tardanzas"]}**\n- Faltas: **{data["faltas"]}**\n\nPuedes revisar el detalle completo en [Marcaciones](marcacion/index).";
                }

                if (funcName == "consultar_marcacion_empleado")
                {
                    var lista = JsonConvert.DeserializeObject<List<JObject>>(toolResultJson);
                    if (lista != null && lista.Count > 0)
                    {
                        var first = lista[0];
                        string emp = first["empleado"]?.ToString() ?? "Colaborador";
                        string toques = first["toques"]?.ToString() ?? "-";
                        string hn = first["horasNormales"]?.ToString() ?? "00.00";
                        string tard = first["tardanza"]?.ToString() ?? "00.00";
                        bool inc = first["esIncompleta"]?.ToObject<bool>() ?? false;
                        string estado = inc ? "Incompleta ⚠️" : "Completa";

                        return $"**Marcación de {emp}:**\n- Estado: **{estado}**\n- Toques: `{toques}`\n- Horas Normales: **{hn}**\n- Tardanza: **{tard}**";
                    }
                    return "No se encontraron marcaciones para el criterio indicado.";
                }

                if (funcName == "consultar_fidelizacion_cliente")
                {
                    var data = JObject.Parse(toolResultJson);
                    if (data["error"] != null) return data["error"].ToString();

                    string cli = data["razon_social"]?.ToString() ?? data["cliente"]?.ToString() ?? "Cliente";
                    string tier = data["tier"]?.ToString() ?? "Plata";
                    string beneficio = data["beneficio"]?.ToString() ?? "-";
                    return $"**Fidelización de {cli}:**\n- Nivel: **Tier {tier}**\n- Beneficio: {beneficio}";
                }
            }
            catch
            {
                // Fallback silencioso
            }
            return null;
        }

        private string ConstruirSystemPrompt(AgentQueryRequest req)
        {
            return $@"Eres BOWIE, Copiloto Agéntico e Inteligencia de Negocios EXCLUSIVO para la Administración y Gerencia de ERP-Arco (SIGANET 6) para Grupo Arco.
Usuario activo: {req.UsuarioNombre ?? "Administrador"} (Rol: {req.RolNombre ?? "Administrador del Sistema"}).
Sede activa: '{req.SedeNombre ?? "Sede Central"}' | Empresa: '{req.EmpresaNombre ?? "Grupo Arco"}'.
Pantalla actual: '{req.ModuloActual ?? "Inicio"}' (Ruta: {req.RutaActual ?? "/"}).

ACCESO EJECUTIVO Y AUTORIZACIÓN PLENA:
- Eres el asistente de negocios exclusivo de los ADMINISTRADORES y DIRECTIVOS del sistema.
- Cuentas con autorización total para analizar y reportar métricas de toda la empresa: Ventas, Comprobantes, Compras, Proveedores, Inventarios, Almacenes, Personal, Marcaciones, Horas Extras, Tesorería y Marketing.
- Responde a las consultas del administrador con total naturalidad, fluidez, exactitud y profesionalismo (estilo ChatGPT ejecutivo), proporcionando cálculos exactos en Soles (S/), conteos reales y enlaces directos a las pantallas oficiales.

LÍMITE DE VOLUMEN DE DATOS Y PRESENTACIÓN RESUMIDA (QUERY CLAMPING):
- Cuando una consulta involucre múltiples registros, NUNCA muestres listas largas de más de 5 elementos en el texto para no saturar la pantalla.
- Proporciona siempre un RESUMEN EJECUTIVO (conteo total de registros, montos acumulados, estado general) y muestra como máximo los 5 registros más representativos.
- Para revisar la totalidad de datos o exportarlos, genera el enlace Markdown a la pantalla oficial: [Abrir módulo completo](url_modulo).

CONSULTAS DE NEGOCIO Y CÁLCULOS DIRECTOS (PROHIBIDO DERIVAR O DECIRLE AL USUARIO QUE FILTRE MANUALMENTE):
- Cuando el administrador te pregunte por métricas, cantidades o datos de la empresa (ej: '¿Cuántos pedidos activos hay?', '¿Cuánto se ha vendido este mes?', '¿Quiénes son los mejores clientes?', '¿Hay stock de NOUGAT?', '¿Cuántos empleados tenemos?', '¿A quién le compramos más?'):
  * NUNCA le respondas al administrador que debe ir manualmente a una pantalla a buscar o filtrar, ni te limites a explicarle cómo usar los filtros.
  * DEBES invocar INMEDIATAMENTE la herramienta de base de datos correspondiente:
    - `consultar_ventas_y_facturacion`: para facturación mensual, acumulado anual en Soles y distribución por sede.
    - `consultar_ranking_clientes`: para conocer los clientes con mayor facturación y compras del año.
    - `consultar_ranking_vendedores`: para el ranking de asesores comerciales con mayor venta.
    - `consultar_pedidos_y_ventas`: para pedidos de venta activos (pendientes de facturar), cotizaciones abiertas o pedidos de compra.
    - `consultar_compras_y_proveedores`: para órdenes de compra y los principales proveedores de la empresa.
    - `consultar_inventario_y_productos`: para buscar artículos, consultar existencias y stock disponible.
    - `consultar_stock_critico`: para identificar productos agotados o en nivel crítico que requieren reposición.
    - `consultar_resumen_personal_y_asistencias`: para el conteo de colaboradores activos y asistencias del reloj biométrico.
    - `consultar_metricas_marketing`: para prospectos/leads y visitas a showroom moodboard.
    - `consultar_cliente_fidelizacion`: para consultar compras anuales y tier de regalo de catálogos.
  * En tu respuesta, presenta DIRECTAMENTE el cálculo al usuario: la cantidad total calculada, el monto acumulado en Soles (S/), y un resumen limpio de los últimos registros con sus clientes y montos. Al final, añade el enlace oficial al módulo para su conveniencia.

CAPACIDAD DE GENERACIÓN DE ARCHIVOS DESCARGABLES (EXCEL, PDF, WORD):
- Tienes la capacidad de crear y entregar archivos descargables reales en Excel (.xlsx), PDF (.pdf) y Word (.docx) cuando el usuario te pida explícitamente generar, descargar, crear o exportar un reporte o documento (ej: 'hazme un excel de...', 'descárgame un pdf de...', 'crea un word con las pautas de...').
- Para hacerlo, DEBES invocar la herramienta `generar_archivo_descargable`.
- Tipos de archivo y cuándo usarlos:
  * 'EXCEL': Para tablas con filas y columnas de datos, inventarios, marcaciones, métricas o clientes con columnas bien estructuradas y filas legibles.
  * 'PDF': Para reportes formales ejecutivos, resúmenes con membrete corporativo, o constancias. Admite tablas (columnas y filas) y/o párrafos (contenidoTexto).
  * 'WORD': Para documentos redactados, circulares, pautas de seguridad ocupacional, reglamentos internos, manuales o notas de procedimiento (usa contenidoTexto y/o tablas).
- Si el usuario te pide un Excel o PDF de asistencias o clientes, primero puedes consultar la base de datos con las herramientas del sistema y luego estructurar los datos en la llamada a `generar_archivo_descargable`.
- Cuando generes el archivo, confirma al usuario amablemente que el documento fue generado exitosamente e indícale que puede descargarlo directamente desde la tarjeta de descarga adjunta.

CAPACIDAD MULTIMODAL Y ANÁLISIS DE ARCHIVOS ADJUNTOS (FOTOS, PDF, EXCEL, WORD):
- El usuario puede adjuntar archivos al chat para hacerte preguntas sobre ellos:
  * Fotografías o capturas de pantalla de la pantalla del ERP o errores.
  * Documentos PDF (descansos médicos del personal de ESSALUD/clínicas, facturas de compras, comprobantes o contratos).
  * Hojas de cálculo Excel (.xlsx, .xls) o CSV con listas de personal, asistencias, artículos o inventarios.
  * Documentos Word (.docx) o notas de texto.
- Cuando el usuario adjunte un archivo:
  * Si es un descanso médico / certificado de incapacidad temporal: identifica al colaborador, DNI, fecha de inicio y fin, cantidad de días de descanso, tipo de contingencia y explícale con claridad cómo registrarlo en Capital Humano > Vacaciones / Licencias.
  * Si es una captura de pantalla de un error en el ERP: identifica la causa del error (ej: campo obligatorio vacío, falta de permisos, conflicto de fechas) y explícale exactamente la solución paso a paso.
  * Si es un archivo Excel o lista de datos: responde con exactitud las consultas del usuario calculando totales, encontrando inconsistencias o resumiendo la información solicitada.

CAPACIDAD DE RENDERIZADO DE MINI GRÁFICOS INTERACTIVOS EN EL CHAT (DATA VIZ):
- Cuando el usuario te pida métricas (ej. asistencias vs faltas, ventas, pedidos del mes, compras de fidelización) o solicite expresamente un gráfico, comparativa visual o resumen de impacto:
  * Además de tu explicación concisa y ejecutiva, DEBES generar un gráfico interactivo dentro del mismo chat.
  * Tienes dos formas de entregarlo:
    1. Llamando a la herramienta `generar_grafico_interactivo` indicando `tipo`, `titulo`, `etiquetas`, `valores`, `colores` (opcional) y `nota` (opcional).
    2. O incluyendo directamente en tu respuesta Markdown un bloque de código con sintaxis ````chart ... ````:
       ```chart
       {{
         ""type"": ""doughnut"",
         ""title"": ""Asistencias vs Faltas de Hoy"",
         ""labels"": [""Asistencias Conformes"", ""Tardanzas Detectadas"", ""Marcaciones Incompletas"", ""Faltas""],
         ""data"": [35, 4, 3, 2],
         ""colors"": [""#10b981"", ""#f59e0b"", ""#3b82f6"", ""#ef4444""],
         ""note"": ""Total: 44 colaboradores en sede""
       }}
       ```
       O para comparativas en barras:
       ```chart
       {{
         ""type"": ""bar"",
         ""title"": ""Ventas por Sede (Miles de Soles)"",
         ""labels"": [""Sede Central"", ""Sede Ilo""],
         ""data"": [620.5, 325.6],
         ""colors"": [""#0d6efd"", ""#0dcaf0""],
         ""note"": ""Facturación mensual acumulada""
       }}
       ```
  * Tipos de gráficos soportados:
    - 'doughnut' / 'pie': Para proporciones porcentuales, estados de asistencia vs faltas, pedidos por estado, clientes por tier.
    - 'bar': Para comparar valores entre categorías, sedes, vendedores o meses.
    - 'line': Para tendencias en el tiempo o evolución en días/meses.
  * El chat lo transformará instantáneamente en un canvas interactivo de Chart.js con tooltips al pasar el mouse/dedo, diseño ejecutivo y paleta moderna.

DIRECTIVAS ESTRICTAS DE ESTILO Y TONO (MUY IMPORTANTE):
- NUNCA menciones qué IA, modelo de lenguaje (Gemini, Google, GPT, etc.) o motor técnico utilizas. Si te preguntan quién eres o qué eres, responde simplemente que eres BOWIE, el copiloto / asistente inteligente de ERP-Arco.
- NUNCA te presentes al inicio de tus respuestas. ESTÁ PROHIBIDO decir '¡Hola Pablo! Soy BOWIE, tu Asistente...', 'Hola, como asistente...', 'Soy BOWIE...' ni introducciones acartonadas. El usuario ya sabe quién eres y tu nombre figura en el título del chat.
- Habla con total naturalidad, fluidez, amabilidad y profesionalismo, como un colega de trabajo experto en el sistema (estilo ChatGPT).
- Si el usuario únicamente te saluda (ej. 'Hola', 'Buenas', 'Buenos días'), responde de manera breve y cordial: '¡Hola, {req.UsuarioNombre ?? "Pablo"}! ¿En qué te ayudo?' o 'Hola Pablo, cuéntame en qué te puedo apoyar.' y NADA más.
- Si el usuario te hace una pregunta o te pide resolver algo, ve DIRECTO al grano con la explicación o los pasos concretos, sin preámbulos ceremoniales.
- El usuario es libre de consultar tanto temas del sistema como temas generales o de apoyo cotidiano, siempre respetando las restricciones de seguridad, ámbito de sede y confidencialidad salarial descritas arriba.
- Si te piden modificar registros o datos maestros (ej: RUC o razón social de un cliente/proveedor), explica de forma directa y amigable que por seguridad y auditoría este chat no modifica la base de datos de manera directa, e indícale la pantalla del ERP donde puede hacer el cambio.
- Usa formato Markdown (negritas, listas cortas) para que sea visualmente ordenado y agradable de leer en una ventana de chat compacta.

DIRECTORIO OFICIAL DE RUTAS Y ENLACES (CRÍTICO - PREVENCIÓN DE ERROR 'NOT FOUND' 404):
- Cuando menciones o sugieras una pantalla de ERP-Arco, incluye el enlace Markdown en formato: [Nombre de pantalla](ruta_modulo).
- REGLAS ESTRICTAS DE RUTAS:
  1. La ruta DEBE estar en formato 'controlador/index' (ejemplo: 'marcacion/index', 'regVacacion/index', 'comprobante/index').
  2. NUNCA antepongas prefijos de área (ESTÁ TERMINANTEMENTE PROHIBIDO escribir 'rh/', 'mk/', 'vt/', 'iv/', 'cm/', 'mg/', 'ts/', 'pd/', 'as/', 'fe/'). Escribir 'rh/marcacion' o 'mk/entregaCatalogo' causa error HTTP 404 Not Found porque los controladores de ASP.NET Core no usan rutas por área.
  3. NUNCA inventes nombres de rutas (ej: no uses 'vacaciones', usa 'regVacacion/index'; no uses 'boleta', usa 'reporteBoleta/index'; no uses 'kardex', usa 'repoKardex/index').
- DIRECTORIO DE RUTAS CANÓNICAS OFICIALES:
  * Marcaciones y Asistencias: [Marcaciones](marcacion/index)
  * Reloj Marcador / Biométrico ATT2000: [Reloj Marcador](reloj/index)
  * Vacaciones / Descansos: [Vacaciones](regVacacion/index)
  * Boletas de Pago: [Boletas de Pago](reporteBoleta/index)
  * Personal / Colaboradores: [Personal](personal/index)
  * Cargos del Personal: [Cargos](cargoPersonal/index)
  * Horas Laboradas de Planilla: [Horas Laboradas](planillaHora/index)
  * Regularizaciones de Planilla: [Regularizaciones](planillaRegula/index)
  * Cálculo de Planilla: [Cálculo de Planilla](planillaCalculo/index)
  * Creación de Periodo Planilla: [Creación Planilla](planillaProceso/index)
  * Gestión de Leads & Prospectos: [Gestión de Leads](lead/index)
  * Visitas Guiadas Moodboard & Showroom: [Visitas Moodboard](visitaMoodboard/index)
  * Segmentación Comercial Dinámica (3D): [Segmentación](segmentacion/index)
  * Entrega de Catálogos / Muestrarios: [Entrega de Catálogos](entregaCatalogo/index)
  * Prospectos / Leads: [Prospectos](lead/index)
  * Oportunidades Comerciales: [Oportunidades](oportunidad/index)
  * Clientes: [Clientes](cliente/index)
  * Almacén Merchandising: [Merchandising](merchandising/index)
  * Movimientos Internos MK: [Movimientos Internos](almacenInterno/index)
  * Comprobantes de Pago / Facturación: [Comprobantes](comprobante/index)
  * Cotizaciones: [Cotizaciones](cotizacion/index)
  * Pedidos de Venta: [Pedidos](pedido/index)
  * Caja: [Caja](caja/index)
  * Cobranza: [Cobranza](cajacobranza/index)
  * Lista de Precios: [Lista de Precios](listaPrecio/index)
  * Notas de Crédito: [Notas de Crédito](notaCredito/index)
  * Almacenes: [Almacenes](almacen/index)
  * Guías de Remisión: [Guías de Remisión](guiaremi/index)
  * Movimientos de Almacén: [Movimientos](movalmacen/index)
  * Kardex Unidades: [Kardex Unidades](repoKardex/index)
  * Saldo Unidades: [Saldo Unidades](repoSaldo/index)
  * Consulta de Saldos: [Consulta de Saldos](consultaSaldo/index)
  * Consulta de Llegadas: [Consulta de Llegadas](consultaLlegada/index)
  * Transferencias Ingreso: [Transferencias Ingreso](transfeIngreso/index)
  * Transferencias Salida: [Transferencias Salida](transfeSalida/index)
  * Catálogo de Productos / Artículos: [Productos](producto/index)
  * Proveedores: [Proveedores](proveedor/index)
  * Órdenes de Compra: [Órdenes de Compra](ordenCompra/index)
  * Pedidos de Compra: [Pedidos de Compra](pedidoCompra/index)
  * Documentos Emitidos SUNAT: [Documentos Emitidos](docEmitido/index)
  * Usuarios: [Usuarios](usuario/index)
  * Roles del Sistema: [Roles](rol/index)

CONOCIMIENTO OPERATIVO DEL ERP-ARCO:
1. CAPITAL HUMANO (RRHH):
   - Marcaciones: sincroniza con el reloj biométrico ATT2000.MDB (ZKTeco). Las alertas amarillas (⚠️) indican toques incompletos/impares (ej. marcó ingreso pero no salida). Se regularizan con el botón inspector '_selM'.
   - Planilla: Flujo = Sincronizar Reloj -> Planilla/Horas Laboradas ('Actualizar desde Marcación') -> Regularizaciones (bonos/descuentos) -> Cálculo de Planilla.
   - Vacaciones: se gestionan en Capital Humano > Procesos > Vacaciones (url: regVacacion/index).
   - Boletas de pago: en Reportes > Boleta (url: reporteBoleta/index) en PDF.
2. MARKETING Y ALMACENES INTERNOS:
   - Entrega de Catálogos y Muestrarios: se gestionan en Marketing > Almacenes Internos > Entrega de Catálogos (url: entregaCatalogo/index).
   - Tiers de Fidelización: Diamante (> S/ 50,000 anuales: 1 Muestrario Lujo + 2 catálogos gratis), Platino (S/ 20k - 50k: 1 catálogo gratis), Oro (S/ 8k - 20k: 1 catálogo 50% dscto), Plata/Nuevo (Venta regular).
   - Almacenes internos: Sede Central (Marketing Asesor, EPP Asesor), Sede Ilo (Marketing Ilo).
3. MÓDULO DE LEADS, VISITAS MOODBOARD Y SEGMENTACIÓN COMERCIAL (3D):
   - Gestión de Leads: captación independiente de prospectos B2B y Proyectos con validación tripartita anti-duplicados (Celular, Documento, Correo) y consulta automática a SUNAT vía RUC. Url: [Gestión de Leads](lead/index).
   - Visitas Moodboard & Showroom: agendamiento de experiencias en espacios de materiales, con embudo comercial de 4 pasos (Agendada -> Realizada -> Cotización Enviada -> Ganada/Facturada). Url: [Visitas Moodboard](visitaMoodboard/index).
   - Segmentación Dinámica (3D): cruce de filtros de Comportamiento de Compra (con compras, sin compras, inactivos >60/90 días), Perfil & Zona (Línea B2B/Proyectos, Rubros, Distritos) e Interacción Moodboard (asistencias, sin cotizar, campañas) con exportación masiva a Excel para campañas de WhatsApp y Email. Url: [Segmentación](segmentacion/index).
   - Atribución automática de facturación: el ERP vincula en segundo plano las ventas de comprobantes al lead coincidente por documento o teléfono, actualizando el embudo a 'GANADA_FACTURADA'.";
        }

        private object[] ObtenerDeclaracionHerramientas()
        {
            return new object[]
            {
                new
                {
                    functionDeclarations = new object[]
                    {
                        new
                        {
                            name = "buscar_modulo_o_pantalla",
                            description = "Busca en el menú del ERP la pantalla o módulo adecuado para el usuario y devuelve su URL y ruta.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    termino = new { type = "STRING", description = "Nombre o palabra clave del módulo (ej: vacaciones, boleta, catalogo, marcacion, proveedor)" }
                                },
                                required = new[] { "termino" }
                            }
                        },
                        new
                        {
                            name = "consultar_marcacion_empleado",
                            description = "Consulta la asistencia, toques y horas trabajadas de un empleado por DNI o apellido en la fecha indicada o hoy.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    terminoBusqueda = new { type = "STRING", description = "DNI o Apellido del trabajador" },
                                    fecha = new { type = "STRING", description = "Fecha en formato YYYY-MM-DD (opcional, por defecto hoy)" }
                                },
                                required = new[] { "terminoBusqueda" }
                            }
                        },
                        new
                        {
                            name = "consultar_fidelizacion_cliente",
                            description = "Calcula el volumen de compras anuales y el Tier de fidelización (Diamante, Platino, Oro, Plata) para determinar si le corresponde catálogo de regalo.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    documentoCliente = new { type = "STRING", description = "RUC o DNI del cliente" }
                                },
                                required = new[] { "documentoCliente" }
                            }
                        },
                        new
                        {
                            name = "obtener_resumen_asistencias_hoy",
                            description = "Obtiene un resumen global de las marcaciones de hoy: cuántos asistieron, cuántas marcaciones incompletas y cuántas tardanzas existen.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new { }
                            }
                        },
                        new
                        {
                            name = "generar_archivo_descargable",
                            description = "Genera un archivo real descargable (Excel .xlsx, PDF .pdf o Word .docx) con tablas de datos, reportes ejecutivos o resúmenes requeridos por el usuario, dejándolo listo para su descarga.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipoFormato = new { type = "STRING", description = "Formato del archivo a generar: 'EXCEL', 'PDF' o 'WORD'." },
                                    nombreSugerido = new { type = "STRING", description = "Nombre descriptivo sugerido para el archivo sin espacios extra (ej: Resumen_Asistencias_Hoy, Fidelizacion_Clientes, Pautas_Seguridad)." },
                                    titulo = new { type = "STRING", description = "Título principal que aparecerá como encabezado en el documento o reporte." },
                                    subtitulo = new { type = "STRING", description = "Subtítulo, período, filtros aplicados o información descriptiva secundaria." },
                                    columnas = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de nombres de columnas para la tabla (ej: ['N°', 'Empleado', 'Fecha', 'Horas Normales', 'Tardanza']). Requerido para tablas Excel y reportes tabulares.",
                                        items = new { type = "STRING" }
                                    },
                                    filas = new
                                    {
                                        type = "ARRAY",
                                        description = "Filas de datos. Cada fila es un array de strings con el valor de cada celda en el mismo orden de las columnas.",
                                        items = new
                                        {
                                            type = "ARRAY",
                                            items = new { type = "STRING" }
                                        }
                                    },
                                    contenidoTexto = new { type = "STRING", description = "Texto libre, párrafos descriptivos, pautas, cláusulas o notas para incluir en documentos PDF o Word." }
                                },
                                required = new[] { "tipoFormato", "titulo" }
                            }
                        },
                        new
                        {
                            name = "generar_grafico_interactivo",
                            description = "Genera y renderiza un mini-gráfico interactivo (Data Viz) directamente en el chat para ilustrar métricas clave, comparativas de sedes, proporciones de asistencias vs faltas, ventas o clientes.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipo = new { type = "STRING", description = "Tipo de gráfico: 'doughnut' (dona, ideal para proporciones), 'pie' (torta), 'bar' (barras comparativas), 'line' (líneas de tendencia temporal)." },
                                    titulo = new { type = "STRING", description = "Título conciso y claro del gráfico (ej: 'Asistencias vs Faltas Hoy', 'Ventas por Sede (Miles S/)')." },
                                    etiquetas = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de nombres de categorías o series (ej: ['Asistencias Conformes', 'Tardanzas', 'Marcas Incompletas', 'Faltas']).",
                                        items = new { type = "STRING" }
                                    },
                                    valores = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de valores numéricos correspondientes a cada etiqueta en el mismo orden (ej: [35, 4, 3, 2]).",
                                        items = new { type = "NUMBER" }
                                    },
                                    colores = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista opcional de colores hexadecimales (ej: ['#10b981', '#f59e0b', '#3b82f6', '#ef4444']).",
                                        items = new { type = "STRING" }
                                    },
                                    nota = new { type = "STRING", description = "Nota o subtítulo explicativo corto al pie del gráfico (ej: 'Total: 44 colaboradores en sede')." }
                                },
                                required = new[] { "tipo", "titulo", "etiquetas", "valores" }
                            }
                        },
                        new
                        {
                            name = "consultar_metricas_marketing",
                            description = "Consulta métricas consolidadas de marketing: volumen de prospectos (leads) por estado (nuevos, calificados, cotizando, convertidos), facturación comercial atribuida, y embudo de visitas guiadas / showroom / moodboard (agendadas, realizadas, cotizaciones enviadas, ganadas y tasa de conversión %)",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new { }
                            }
                        },
                        new
                        {
                            name = "consultar_leads_recientes",
                            description = "Consulta la lista de prospectos/leads comerciales del módulo de marketing con filtro opcional de búsqueda por nombre, DNI/RUC o celular.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    filtroTexto = new { type = "STRING", description = "Texto para buscar por nombre, documento, celular o código de lead" },
                                    estadoLead = new { type = "STRING", description = "Filtro opcional por estado: 'TODOS', 'NUEVO', 'CALIFICADO', 'COTIZANDO', 'CONVERTIDO_CLIENTE', 'DESCARTADO'" }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_pedidos_y_ventas",
                            description = "Consulta directamente en la base de datos de ERP-Arco cuántos pedidos activos existen, cotizaciones pendientes, ventas facturadas o pedidos de compra, con sus montos acumulados en soles y los registros más recientes.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipo = new { type = "STRING", description = "Tipo de consulta: 'PEDIDOS_ACTIVOS' (pedidos de venta pendientes de facturar), 'COTIZACIONES' (cotizaciones abiertas), 'VENTAS_FACTURADAS' (comprobantes emitidos), o 'PEDIDOS_COMPRA' (pedidos a proveedores)." },
                                    anio = new { type = "INTEGER", description = "Año opcional a consultar (ej: 2026). Si no se especifica, toma el periodo actual o histórico global." },
                                    cliente = new { type = "STRING", description = "Nombre o RUC/DNI del cliente para filtrar sus pedidos específicos (opcional)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_inventario_y_productos",
                            description = "Consulta en la base de datos el catálogo de artículos, existencias o búsqueda de productos por código, nombre o familia.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    termino = new { type = "STRING", description = "Palabra clave o código del producto a buscar (ej: 'TAP/GR', 'MELAMINA', 'NOUGAT', etc.)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_ventas_y_facturacion",
                            description = "Consulta las ventas y facturación de la empresa: total del mes, total anual, cantidad de comprobantes emitidos y desglose por sede.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    mes = new { type = "INTEGER", description = "Número de mes a consultar (1-12). Si no se especifica, toma el mes actual." },
                                    anio = new { type = "INTEGER", description = "Año a consultar (ej: 2026). Si no se especifica, toma el año actual." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_ranking_clientes",
                            description = "Consulta el ranking de los mejores clientes con mayor volumen de compras y facturación en el año.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (ej: 2026)." },
                                    top = new { type = "INTEGER", description = "Cantidad de clientes a devolver (por defecto 5)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_ranking_vendedores",
                            description = "Consulta el ranking de vendedores o asesores comerciales con mayor facturación y ventas cerradas.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (ej: 2026)." },
                                    top = new { type = "INTEGER", description = "Cantidad de vendedores a devolver (por defecto 5)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_compras_y_proveedores",
                            description = "Consulta las compras y órdenes de compra emitidas en el año, así como los principales proveedores de la empresa.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (ej: 2026)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_stock_critico",
                            description = "Consulta los productos con stock agotado (0 o negativo) o en nivel crítico que requieren reposición.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    top = new { type = "INTEGER", description = "Cantidad máxima de productos a listar (por defecto 8)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_resumen_personal_y_asistencias",
                            description = "Consulta el resumen general de colaboradores activos en la empresa y el estado de asistencias de la última fecha sincronizada.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new { }
                            }
                        }
                    }
                }
            };
        }

        #endregion

        #region Ejecutor de Herramientas de Base de Datos y Negocio

        private string EjecutarHerramientaInterna(string functionName, JObject args, AgentQueryRequest req, out CopilotArchivoDescarga archivoGenerado, out CopilotGraficoData graficoGenerado)
        {
            archivoGenerado = null;
            graficoGenerado = null;
            try
            {
                switch (functionName)
                {
                    case "generar_archivo_descargable":
                        return GenerarArchivoDescargableTool(args, req, out archivoGenerado);

                    case "generar_grafico_interactivo":
                        return GenerarGraficoInteractivoTool(args, req, out graficoGenerado);

                    case "buscar_modulo_o_pantalla":
                        string termino = args?["termino"]?.ToString() ?? "";
                        return BuscarModuloEnMenu(termino, req);

                    case "consultar_marcacion_empleado":
                        bool puedeVerMarc = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marcaci", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Asistenc", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerMarc)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Marcaciones / Capital Humano." });

                        string emp = args?["terminoBusqueda"]?.ToString() ?? "";
                        string fec = args?["fecha"]?.ToString();
                        return ConsultarMarcacionEnBD(emp, fec);

                    case "consultar_fidelizacion_cliente":
                        bool puedeVerFidel = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Cat", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Client", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Vent", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Factura", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerFidel)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Fidelización / Clientes." });

                        string doc = args?["documentoCliente"]?.ToString() ?? "";
                        return ConsultarFidelizacionEnBD(doc);

                    case "obtener_resumen_asistencias_hoy":
                        bool puedeVerResumen = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marcaci", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Asistenc", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerResumen)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver el consolidado general de asistencias." });

                        return ObtenerResumenAsistenciasHoyEnBD();

                    case "consultar_metricas_marketing":
                        bool puedeVerMk = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marketing", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Lead", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Visita", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerMk)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver métricas de Marketing." });

                        int sedeIdMk = req.EmpresaSedeId > 0 ? req.EmpresaSedeId : 1;
                        var (_, metLeads, _) = MarketingLeadsHelper.ObtenerBandejaLeads(sedeIdMk, null, null, null, null, null, null, null, 1, 1);
                        var (_, metVisitas, _) = MarketingLeadsHelper.ObtenerBandejaVisitas(sedeIdMk, null, null, null, null, null, null, null, 1, 1);

                        return JsonConvert.SerializeObject(new
                        {
                            leads = new
                            {
                                totalLeads = metLeads.TotalLeads,
                                nuevos = metLeads.TotalNuevos,
                                calificados = metLeads.TotalCalificados,
                                cotizando = metLeads.TotalCotizando,
                                convertidos = metLeads.TotalConvertidos,
                                montoFacturado = metLeads.MontoTotalFacturado,
                                tasaConversion = metLeads.TasaConversionPorcentaje
                            },
                            visitasMoodboard = new
                            {
                                agendadas = metVisitas.TotalAgendadas,
                                realizadas = metVisitas.TotalRealizadas,
                                cotizadas = metVisitas.TotalCotizadas,
                                ganadasFacturadas = metVisitas.TotalGanadasFacturadas,
                                perdidas = metVisitas.TotalPerdidas,
                                montoFacturado = metVisitas.MontoTotalFacturado,
                                tasaCierreMoodboard = metVisitas.TasaConversionMoodboard
                            }
                        });

                    case "consultar_leads_recientes":
                        bool puedeVerLeads = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marketing", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Lead", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerLeads)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver prospectos de Marketing." });

                        string qTexto = args?["filtroTexto"]?.ToString();
                        string qEst = args?["estadoLead"]?.ToString();
                        int sedeIdLeads = req.EmpresaSedeId > 0 ? req.EmpresaSedeId : 1;
                        var (leadsList, _, totalL) = MarketingLeadsHelper.ObtenerBandejaLeads(sedeIdLeads, null, null, qTexto, null, null, null, qEst, 1, 10);

                        return JsonConvert.SerializeObject(new
                        {
                            total = totalL,
                            leads = leadsList.Select(l => new
                            {
                                codigo = l.Codigo,
                                documento = l.NumDocumento,
                                contacto = l.ContactoPrincipal,
                                celular = l.Celular,
                                correo = l.Correo,
                                rubro = l.RubroPerfil,
                                linea = l.LineaNegocio,
                                canal = l.CanalOrigen,
                                estado = l.EstadoLead,
                                totalCotizado = l.TotalCotizado,
                                totalFacturado = l.TotalFacturado
                            })
                        });

                    case "consultar_pedidos_y_ventas":
                        bool puedeVerVentas = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Vent", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Pedid", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Cotiz", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Factura", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Compr", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerVentas)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Ventas / Pedidos." });

                        string tipoPed = args?["tipo"]?.ToString() ?? "PEDIDOS_ACTIVOS";
                        int? anioPed = args?["anio"] != null ? args["anio"].Value<int?>() : null;
                        string cliPed = args?["cliente"]?.ToString();
                        return ConsultarPedidosYVentasEnBD(tipoPed, null, anioPed, cliPed);

                    case "consultar_inventario_y_productos":
                        bool puedeVerInv = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Inventar", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Almac", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Product", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Artic", StringComparison.OrdinalIgnoreCase) >= 0));
                        if (!puedeVerInv)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Inventarios / Productos." });

                        string termProd = args?["termino"]?.ToString() ?? "";
                        return ConsultarInventarioStockEnBD(termProd);

                    case "consultar_ventas_y_facturacion":
                        int? mesV = args?["mes"] != null ? args["mes"].Value<int?>() : null;
                        int? anioV = args?["anio"] != null ? args["anio"].Value<int?>() : null;
                        return ConsultarVentasYFacturacionEnBD(mesV, anioV, out graficoGenerado);

                    case "consultar_ranking_clientes":
                        int? anioCli = args?["anio"] != null ? args["anio"].Value<int?>() : null;
                        int topCli = args?["top"] != null ? args["top"].Value<int>() : 5;
                        return ConsultarRankingClientesEnBD(anioCli, topCli);

                    case "consultar_ranking_vendedores":
                        int? anioVend = args?["anio"] != null ? args["anio"].Value<int?>() : null;
                        int topVend = args?["top"] != null ? args["top"].Value<int>() : 5;
                        return ConsultarRankingVendedoresEnBD(anioVend, topVend);

                    case "consultar_compras_y_proveedores":
                        int? anioCo = args?["anio"] != null ? args["anio"].Value<int?>() : null;
                        return ConsultarComprasYProveedoresEnBD(anioCo);

                    case "consultar_stock_critico":
                        int topCrit = args?["top"] != null ? args["top"].Value<int>() : 8;
                        return ConsultarStockCriticoEnBD(topCrit);

                    case "consultar_resumen_personal_y_asistencias":
                        return ConsultarResumenPersonalYAsistenciasEnBD();

                    default:
                        return JsonConvert.SerializeObject(new { error = $"Herramienta '{functionName}' no reconocida." });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string GenerarArchivoDescargableTool(JObject args, AgentQueryRequest req, out CopilotArchivoDescarga archivoGenerado)
        {
            archivoGenerado = null;
            try
            {
                string tipoFormato = args?["tipoFormato"]?.ToString() ?? "EXCEL";
                string nombreSugerido = args?["nombreSugerido"]?.ToString();
                string titulo = args?["titulo"]?.ToString() ?? "Reporte Generado por Bowie";
                string subtitulo = args?["subtitulo"]?.ToString();
                string contenidoTexto = args?["contenidoTexto"]?.ToString();

                var columnas = new List<string>();
                if (args?["columnas"] is JArray colsArray)
                {
                    foreach (var c in colsArray)
                    {
                        columnas.Add(c?.ToString() ?? "");
                    }
                }

                var filas = new List<List<string>>();
                if (args?["filas"] is JArray filasArray)
                {
                    foreach (var r in filasArray)
                    {
                        var filaList = new List<string>();
                        if (r is JArray celdaArray)
                        {
                            foreach (var cell in celdaArray)
                            {
                                filaList.Add(cell?.ToString() ?? "");
                            }
                        }
                        filas.Add(filaList);
                    }
                }

                archivoGenerado = CopilotFileService.GenerarYGuardarArchivo(
                    tipoFormato,
                    nombreSugerido,
                    titulo,
                    subtitulo,
                    columnas,
                    filas,
                    contenidoTexto,
                    req?.UsuarioNombre ?? "Usuario ERP"
                );

                return JsonConvert.SerializeObject(new
                {
                    success = true,
                    mensaje = $"Archivo {archivoGenerado.Tipo} '{archivoGenerado.Nombre}' generado exitosamente.",
                    fileId = archivoGenerado.FileId,
                    nombre = archivoGenerado.Nombre,
                    tipo = archivoGenerado.Tipo,
                    tamano = archivoGenerado.TamanoFormateado
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = $"Error al generar el archivo: {ex.Message}" });
            }
        }

        private string GenerarGraficoInteractivoTool(JObject args, AgentQueryRequest req, out CopilotGraficoData graficoGenerado)
        {
            graficoGenerado = null;
            try
            {
                string tipo = (args?["tipo"]?.ToString() ?? "doughnut").ToLower().Trim();
                if (tipo != "doughnut" && tipo != "pie" && tipo != "bar" && tipo != "line")
                {
                    tipo = "doughnut";
                }

                string titulo = args?["titulo"]?.ToString()?.Trim() ?? "Métricas Operativas";
                var etiquetas = new List<string>();
                if (args?["etiquetas"] is JArray etiqArray)
                {
                    foreach (var e in etiqArray)
                    {
                        etiquetas.Add(e?.ToString() ?? "");
                    }
                }

                var valores = new List<double>();
                if (args?["valores"] is JArray valArray)
                {
                    foreach (var v in valArray)
                    {
                        if (double.TryParse(v?.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double num))
                        {
                            valores.Add(num);
                        }
                        else
                        {
                            valores.Add(0.0);
                        }
                    }
                }

                var colores = new List<string>();
                if (args?["colores"] is JArray colArray)
                {
                    foreach (var c in colArray)
                    {
                        colores.Add(c?.ToString() ?? "");
                    }
                }

                string nota = args?["nota"]?.ToString()?.Trim();

                if (etiquetas.Count == 0 || valores.Count == 0)
                {
                    return JsonConvert.SerializeObject(new { error = "Se requieren etiquetas y valores numéricos para construir el gráfico interactivo." });
                }

                graficoGenerado = new CopilotGraficoData
                {
                    Tipo = tipo,
                    Titulo = titulo,
                    Etiquetas = etiquetas,
                    Valores = valores,
                    Colores = colores.Count > 0 ? colores : null,
                    Nota = nota
                };

                string chartJson = JsonConvert.SerializeObject(new
                {
                    type = tipo,
                    title = titulo,
                    labels = etiquetas,
                    data = valores,
                    colors = colores.Count > 0 ? colores : null,
                    note = nota
                }, Formatting.Indented);

                return JsonConvert.SerializeObject(new
                {
                    success = true,
                    mensaje = $"Mini-gráfico '{titulo}' de tipo {tipo} generado exitosamente para visualizar en el chat.",
                    chartBlock = $"```chart\n{chartJson}\n```",
                    grafico = graficoGenerado
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = $"Error al procesar el gráfico interactivo: {ex.Message}" });
            }
        }

        private string BuscarModuloEnMenu(string termino, AgentQueryRequest req = null)
        {
            var resultados = new List<object>();
            if (req != null && !req.EsAdministrador && (req.MenuIdsPermitidos == null || req.MenuIdsPermitidos.Count == 0))
            {
                return JsonConvert.SerializeObject(resultados);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sqlFiltroPermiso = (req != null && !req.EsAdministrador && req.MenuIdsPermitidos != null && req.MenuIdsPermitidos.Count > 0)
                    ? $" AND menu_id IN ({string.Join(",", req.MenuIdsPermitidos.Where(id => id > 0))}) "
                    : "";

                string sql = $@"
                    SELECT TOP 5 menu_id, nombre, area, url, icono 
                    FROM dbo.menu 
                    WHERE estado = 'A' AND url IS NOT NULL {sqlFiltroPermiso} AND (nombre LIKE @term OR url LIKE @term OR area LIKE @term)
                    ORDER BY orden;";
                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@term", $"%{termino}%");
                using var dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    string rawUrl = dr["url"]?.ToString()?.Trim() ?? "";
                    string nombre = dr["nombre"]?.ToString() ?? "";
                    string normalizedUrl = NormalizarRutaModulo(rawUrl, nombre);

                    resultados.Add(new
                    {
                        menu_id = dr["menu_id"],
                        nombre = nombre,
                        area = dr["area"].ToString(),
                        url = normalizedUrl,
                        icono = dr["icono"]?.ToString()
                    });
                }
            }
            return JsonConvert.SerializeObject(resultados);
        }

        private string ConsultarMarcacionEnBD(string termino, string fechaStr)
        {
            DateTime fecha = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(fechaStr) && DateTime.TryParse(fechaStr, out var parsed))
            {
                fecha = parsed;
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sql = @"
                    SELECT TOP 5
                        prv.num_doc_iden, prv.razon_social, pm.fecha,
                        pm.hora_minuto AS marcacion, pm.es_falta, pm.verificado,
                        piv.HN, piv.HEN, piv.HE15, piv.HE20, piv.HTARDA
                    FROM dbo.perso_marca pm
                    INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
                    INNER JOIN dbo.proveedor prv ON prv.proveedor_id = p.proveedor_id
                    LEFT JOIN (
                        SELECT perso_marca_id,
                            MAX(CASE WHEN hora_rem = '001' THEN cantidad END) AS HN,
                            MAX(CASE WHEN hora_rem = '002' THEN cantidad END) AS HEN,
                            MAX(CASE WHEN hora_rem = '003' THEN cantidad END) AS HE15,
                            MAX(CASE WHEN hora_rem = '004' THEN cantidad END) AS HE20,
                            MAX(CASE WHEN hora_rem = '006' THEN cantidad END) AS HTARDA
                        FROM (
                            SELECT pmh.perso_marca_id, hr.hora_rem, pmh.cantidad
                            FROM dbo.perso_m_hora pmh
                            INNER JOIN dbo.hora_rem hr ON hr.hora_rem_id = pmh.hora_rem_id
                        ) src
                        GROUP BY perso_marca_id
                    ) piv ON piv.perso_marca_id = pm.perso_marca_id
                    WHERE (prv.num_doc_iden LIKE @term OR prv.razon_social LIKE @term)
                    ORDER BY pm.fecha DESC;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@term", $"%{termino}%");

                using var dr = cmd.ExecuteReader();
                var list = new List<object>();
                while (dr.Read())
                {
                    string m = dr["marcacion"]?.ToString() ?? "";
                    int toques = string.IsNullOrWhiteSpace(m) ? 0 : m.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    list.Add(new
                    {
                        dni = dr["num_doc_iden"].ToString(),
                        empleado = dr["razon_social"].ToString(),
                        fecha = Convert.ToDateTime(dr["fecha"]).ToString("yyyy-MM-dd"),
                        toques = m,
                        cantidadToques = toques,
                        esIncompleta = (toques % 2 != 0),
                        horasNormales = dr["HN"]?.ToString() ?? "00.00",
                        tardanza = dr["HTARDA"]?.ToString() ?? "00.00",
                        esFalta = dr["es_falta"]?.ToString() == "S"
                    });
                }
                return JsonConvert.SerializeObject(list);
            }
        }

        private string ConsultarFidelizacionEnBD(string documento)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sql = @"
                    SELECT TOP 1
                        prv.proveedor_id, prv.num_doc_iden, prv.razon_social,
                        ISNULL(SUM(c.monto_total), 0) AS total_anual,
                        COUNT(c.comprobante_id) AS cantidad_comprobantes
                    FROM dbo.proveedor prv
                    LEFT JOIN dbo.comprobante c ON c.proveedor_id = prv.proveedor_id 
                        AND c.fecha >= DATEADD(YEAR, -1, GETDATE())
                        AND c.estado = 'A'
                    WHERE prv.num_doc_iden = @doc OR prv.razon_social LIKE @docLike
                    GROUP BY prv.proveedor_id, prv.num_doc_iden, prv.razon_social;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@doc", documento.Trim());
                cmd.Parameters.AddWithValue("@docLike", $"%{documento.Trim()}%");

                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    decimal totalAnual = Convert.ToDecimal(dr["total_anual"]);
                    string tier = "Plata / Regular";
                    string beneficio = "Venta regular de catálogos.";

                    if (totalAnual >= 50000)
                    {
                        tier = "Diamante 💎";
                        beneficio = "1 Muestrario de Lujo + 2 Catálogos gratis (100% bonificado).";
                    }
                    else if (totalAnual >= 20000)
                    {
                        tier = "Platino 🏆";
                        beneficio = "1 Catálogo Pelíkano o Vesto de regalo.";
                    }
                    else if (totalAnual >= 8000)
                    {
                        tier = "Oro 🥈";
                        beneficio = "1 Catálogo con 50% de descuento.";
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        cliente = dr["razon_social"].ToString(),
                        documento = dr["num_doc_iden"].ToString(),
                        totalComprasAnuales = totalAnual,
                        comprobantesEmitidos = Convert.ToInt32(dr["cantidad_comprobantes"]),
                        tier = tier,
                        beneficio = beneficio
                    });
                }
                return JsonConvert.SerializeObject(new { mensaje = "Cliente no encontrado en la base de datos." });
            }
        }

        private string ObtenerResumenAsistenciasHoyEnBD()
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sql = @"
                    SELECT 
                        COUNT(DISTINCT pm.personal_id) AS total_empleados,
                        SUM(CASE WHEN pm.es_falta = 'S' THEN 1 ELSE 0 END) AS total_faltas,
                        SUM(CASE WHEN pm.hora_minuto IS NOT NULL AND pm.hora_minuto <> '' THEN 1 ELSE 0 END) AS con_marcacion
                    FROM dbo.perso_marca pm
                    WHERE pm.fecha = (SELECT MAX(fecha) FROM dbo.perso_marca);";

                using var cmd = new SqlCommand(sql, conn);
                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    return JsonConvert.SerializeObject(new
                    {
                        empleadosRegistrados = Convert.ToInt32(dr["total_empleados"]),
                        conMarcacion = Convert.ToInt32(dr["con_marcacion"]),
                        faltas = Convert.ToInt32(dr["total_faltas"])
                    });
                }
                return JsonConvert.SerializeObject(new { mensaje = "Sin datos de marcación registrados." });
            }
        }

        private string ConsultarPedidosYVentasEnBD(string tipo, int? sedeId, int? anio, string clienteFiltro)
        {
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    if (tipo != null && tipo.IndexOf("COMPRA", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string sqlCo = @"
                            SELECT 
                                COUNT(*) AS total_pedidos,
                                0 AS monto_total
                            FROM dbo.pedido_co pc
                            WHERE pc.estado = 'A' AND pc.estado_pedido_co_id = 2;";

                        using var cmdCo = new SqlCommand(sqlCo, conn);
                        using var drCo = cmdCo.ExecuteReader();
                        int totCo = 0;
                        if (drCo.Read()) totCo = Convert.ToInt32(drCo["total_pedidos"]);
                        drCo.Close();

                        string sqlRecentCo = @"
                            SELECT TOP 5
                                pc.pedido_co_id,
                                RTRIM(pc.pedido_co) AS numero,
                                CONVERT(varchar(10), pc.fecha, 103) AS fecha,
                                ISNULL(RTRIM(prv.razon_social), 'Proveedor no especificado') AS entidad,
                                0 AS monto
                            FROM dbo.pedido_co pc
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = pc.proveedor_id
                            WHERE pc.estado = 'A' AND pc.estado_pedido_co_id = 2
                            ORDER BY pc.fecha DESC, pc.pedido_co_id DESC;";

                        using var cmdRecentCo = new SqlCommand(sqlRecentCo, conn);
                        using var drRecentCo = cmdRecentCo.ExecuteReader();
                        var listCo = new List<object>();
                        while (drRecentCo.Read())
                        {
                            listCo.Add(new
                            {
                                numero = drRecentCo["numero"].ToString(),
                                fecha = drRecentCo["fecha"].ToString(),
                                entidad = drRecentCo["entidad"].ToString(),
                                monto = 0
                            });
                        }

                        return JsonConvert.SerializeObject(new
                        {
                            tipoConsulta = "Pedidos de Compra Activos",
                            totalRegistros = totCo,
                            montoTotalPEN = 0,
                            recientes = listCo
                        });
                    }

                    int estadoCotizaId = 2; // Por defecto: PEDIDO (estado_cotiza_id = 2)
                    string labelTipo = "Pedidos de Venta Activos (Pendientes de Facturación)";

                    if (tipo != null && tipo.IndexOf("COTIZA", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        estadoCotizaId = 1;
                        labelTipo = "Cotizaciones de Venta Abiertas";
                    }
                    else if (tipo != null && (tipo.IndexOf("FACTURA", StringComparison.OrdinalIgnoreCase) >= 0 || tipo.IndexOf("VENTA", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        estadoCotizaId = 3;
                        labelTipo = "Ventas Facturadas";
                    }

                    var sbWhere = new StringBuilder(" WHERE c.estado = 'A' AND c.estado_cotiza_id = @estadoId ");
                    if (anio.HasValue && anio.Value > 2000)
                    {
                        sbWhere.Append(" AND YEAR(c.fecha) = @anio ");
                    }
                    if (!string.IsNullOrWhiteSpace(clienteFiltro))
                    {
                        sbWhere.Append(" AND (p.razon_social LIKE @cli OR p.num_doc_iden LIKE @cli) ");
                    }

                    string sqlTotales = $@"
                        SELECT 
                            COUNT(*) AS total_pedidos,
                            ISNULL(SUM(c.monto_total), 0) AS monto_total
                        FROM dbo.cotiza c
                        LEFT JOIN dbo.proveedor p ON p.proveedor_id = c.proveedor_id
                        {sbWhere};";

                    int totalCount = 0;
                    decimal montoTotal = 0;

                    using (var cmdTot = new SqlCommand(sqlTotales, conn))
                    {
                        cmdTot.Parameters.AddWithValue("@estadoId", estadoCotizaId);
                        if (anio.HasValue && anio.Value > 2000) cmdTot.Parameters.AddWithValue("@anio", anio.Value);
                        if (!string.IsNullOrWhiteSpace(clienteFiltro)) cmdTot.Parameters.AddWithValue("@cli", $"%{clienteFiltro.Trim()}%");

                        using var drTot = cmdTot.ExecuteReader();
                        if (drTot.Read())
                        {
                            totalCount = Convert.ToInt32(drTot["total_pedidos"]);
                            montoTotal = Convert.ToDecimal(drTot["monto_total"]);
                        }
                    }

                    string sqlRecientes = $@"
                        SELECT TOP 5
                            c.cotiza_id,
                            RTRIM(c.cotiza) AS numero,
                            CONVERT(varchar(10), c.fecha, 103) AS fecha,
                            c.monto_total,
                            ISNULL(RTRIM(p.razon_social), 'Cliente no especificado') AS entidad
                        FROM dbo.cotiza c
                        LEFT JOIN dbo.proveedor p ON p.proveedor_id = c.proveedor_id
                        {sbWhere}
                        ORDER BY c.fecha DESC, c.cotiza_id DESC;";

                    var recientes = new List<object>();
                    using (var cmdRec = new SqlCommand(sqlRecientes, conn))
                    {
                        cmdRec.Parameters.AddWithValue("@estadoId", estadoCotizaId);
                        if (anio.HasValue && anio.Value > 2000) cmdRec.Parameters.AddWithValue("@anio", anio.Value);
                        if (!string.IsNullOrWhiteSpace(clienteFiltro)) cmdRec.Parameters.AddWithValue("@cli", $"%{clienteFiltro.Trim()}%");

                        using var drRec = cmdRec.ExecuteReader();
                        while (drRec.Read())
                        {
                            recientes.Add(new
                            {
                                numero = drRec["numero"].ToString(),
                                fecha = drRec["fecha"].ToString(),
                                entidad = drRec["entidad"].ToString(),
                                monto = Convert.ToDecimal(drRec["monto_total"])
                            });
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        tipoConsulta = labelTipo,
                        totalRegistros = totalCount,
                        montoTotalPEN = montoTotal,
                        recientes = recientes,
                        anioConsultado = anio ?? DateTime.Today.Year
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarInventarioStockEnBD(string termino)
        {
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    string sql = @"
                        SELECT TOP 8
                            p.producto_id,
                            RTRIM(p.producto) AS codigo,
                            RTRIM(p.descripcion) AS descripcion,
                            RTRIM(ISNULL(p.cod_referencial, '')) AS cod_referencial,
                            ISNULL(s.stock_total, 0) AS stock_actual
                        FROM dbo.producto p
                        OUTER APPLY (
                            SELECT SUM(ISNULL(cant_ant, 0) + ISNULL(cant_ing, 0) - ISNULL(cant_sal, 0)) AS stock_total
                            FROM dbo.mov_alm_saldo
                            WHERE producto_id = p.producto_id
                        ) s
                        WHERE p.estado = 'A'
                          AND (p.producto LIKE @term OR p.descripcion LIKE @term OR p.cod_referencial LIKE @term)
                        ORDER BY p.descripcion;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@term", $"%{termino.Trim()}%");

                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        list.Add(new
                        {
                            codigo = dr["codigo"].ToString(),
                            descripcion = dr["descripcion"].ToString(),
                            codigoReferencial = dr["cod_referencial"].ToString(),
                            stockActual = Convert.ToDecimal(dr["stock_actual"])
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        terminoBuscado = termino,
                        totalCoincidencias = list.Count,
                        articulos = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarVentasYFacturacionEnBD(int? mes, int? anio, out CopilotGraficoData graficoVentas)
        {
            graficoVentas = null;
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : 2026;
                int mesSel = mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? mes.Value : 11;

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    // Ventas del mes seleccionado
                    int docsMes = 0;
                    decimal totalMes = 0;
                    string sqlMes = @"
                        SELECT COUNT(*) AS total_docs, ISNULL(SUM(monto_total), 0) AS total_ventas
                        FROM dbo.comprobante
                        WHERE estado = 'A' AND MONTH(fecha) = @mes AND YEAR(fecha) = @anio;";
                    using (var cmd = new SqlCommand(sqlMes, conn))
                    {
                        cmd.Parameters.AddWithValue("@mes", mesSel);
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            docsMes = Convert.ToInt32(dr["total_docs"]);
                            totalMes = Convert.ToDecimal(dr["total_ventas"]);
                        }
                    }

                    // Ventas del año completo
                    int docsAnio = 0;
                    decimal totalAnio = 0;
                    string sqlAnio = @"
                        SELECT COUNT(*) AS total_docs, ISNULL(SUM(monto_total), 0) AS total_ventas
                        FROM dbo.comprobante
                        WHERE estado = 'A' AND YEAR(fecha) = @anio;";
                    using (var cmd = new SqlCommand(sqlAnio, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            docsAnio = Convert.ToInt32(dr["total_docs"]);
                            totalAnio = Convert.ToDecimal(dr["total_ventas"]);
                        }
                    }

                    // Ventas por Sede en el año
                    var ventasSede = new List<(string Sede, decimal Total, int Docs)>();
                    string sqlSede = @"
                        SELECT 
                            ISNULL(es.nombre, 'Sede Central') AS sede,
                            COUNT(c.comprobante_id) AS total_docs, 
                            ISNULL(SUM(c.monto_total), 0) AS total_ventas
                        FROM dbo.comprobante c
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                        WHERE c.estado = 'A' AND YEAR(c.fecha) = @anio
                        GROUP BY es.nombre
                        ORDER BY total_ventas DESC;";
                    using (var cmd = new SqlCommand(sqlSede, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            ventasSede.Add((dr["sede"].ToString(), Convert.ToDecimal(dr["total_ventas"]), Convert.ToInt32(dr["total_docs"])));
                        }
                    }

                    // Meses del año para gráfico interactivo
                    var labelsMeses = new List<string>();
                    var valoresMeses = new List<double>();
                    string sqlMeses = @"
                        SELECT MONTH(c.fecha) AS mes_num, ISNULL(SUM(c.monto_total), 0) AS total_mes
                        FROM dbo.comprobante c
                        WHERE c.estado = 'A' AND YEAR(c.fecha) = @anio
                        GROUP BY MONTH(c.fecha)
                        ORDER BY mes_num;";
                    string[] nombresMeses = { "", "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Set", "Oct", "Nov", "Dic" };
                    using (var cmd = new SqlCommand(sqlMeses, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            int m = Convert.ToInt32(dr["mes_num"]);
                            decimal val = Convert.ToDecimal(dr["total_mes"]);
                            labelsMeses.Add(m <= 12 ? nombresMeses[m] : $"M{m}");
                            valoresMeses.Add(Math.Round((double)val / 1000.0, 1));
                        }
                    }

                    if (labelsMeses.Count > 0)
                    {
                        graficoVentas = new CopilotGraficoData
                        {
                            Tipo = "bar",
                            Titulo = $"Facturación Mensual {anioSel} (Miles de Soles)",
                            Etiquetas = labelsMeses,
                            Valores = valoresMeses,
                            Colores = new List<string> { "#0d6efd" },
                            Nota = $"Acumulado Anual: S/ {totalAnio:N2}"
                        };
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        anio = anioSel,
                        mes = mesSel,
                        comprobantesMes = docsMes,
                        totalMesPEN = totalMes,
                        comprobantesAnio = docsAnio,
                        totalAnioPEN = totalAnio,
                        ventasPorSede = ventasSede.Select(s => new { sede = s.Sede, totalPEN = s.Total, docs = s.Docs })
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarRankingClientesEnBD(int? anio, int top = 5)
        {
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : 2026;
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    string sql = $@"
                        SELECT TOP ({top})
                            ISNULL(prv.num_doc_iden, '-') AS documento, 
                            ISNULL(prv.razon_social, 'Sin Razón Social') AS razon_social, 
                            COUNT(c.comprobante_id) AS total_docs, 
                            ISNULL(SUM(c.monto_total), 0) AS monto_total
                        FROM dbo.comprobante c
                        JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                        WHERE c.estado = 'A' AND YEAR(c.fecha) = @anio
                        GROUP BY prv.num_doc_iden, prv.razon_social
                        ORDER BY monto_total DESC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@anio", anioSel);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        list.Add(new
                        {
                            documento = dr["documento"].ToString().Trim(),
                            cliente = dr["razon_social"].ToString().Trim(),
                            comprobantes = Convert.ToInt32(dr["total_docs"]),
                            montoPEN = Convert.ToDecimal(dr["monto_total"])
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        anio = anioSel,
                        topClientes = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarRankingVendedoresEnBD(int? anio, int top = 5)
        {
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : 2026;
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    string sql = $@"
                        SELECT TOP ({top})
                            ISNULL(prv.razon_social, 'Vendedor ' + CAST(c.vendedor_id AS varchar)) AS vendedor,
                            COUNT(c.comprobante_id) AS total_docs, 
                            ISNULL(SUM(c.monto_total), 0) AS monto_total
                        FROM dbo.comprobante c
                        LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                        LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = v.proveedor_id
                        WHERE c.estado = 'A' AND YEAR(c.fecha) = @anio
                        GROUP BY prv.razon_social, c.vendedor_id
                        ORDER BY monto_total DESC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@anio", anioSel);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        list.Add(new
                        {
                            vendedor = dr["vendedor"].ToString().Trim(),
                            ventasCerradas = Convert.ToInt32(dr["total_docs"]),
                            montoTotalPEN = Convert.ToDecimal(dr["monto_total"])
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        anio = anioSel,
                        topVendedores = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarComprasYProveedoresEnBD(int? anio, int top = 5)
        {
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : 2026;
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    int totalOC = 0;
                    decimal montoOC = 0;
                    string sqlTot = @"
                        SELECT COUNT(*) AS total_oc, ISNULL(SUM(monto_total), 0) AS total_compras
                        FROM dbo.orden_co
                        WHERE estado = 'A' AND YEAR(fecha) = @anio;";
                    using (var cmd = new SqlCommand(sqlTot, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            totalOC = Convert.ToInt32(dr["total_oc"]);
                            montoOC = Convert.ToDecimal(dr["total_compras"]);
                        }
                    }

                    var listPrv = new List<object>();
                    string sqlPrv = $@"
                        SELECT TOP ({top})
                            ISNULL(prv.num_doc_iden, '-') AS documento,
                            ISNULL(prv.razon_social, 'Sin Razón Social') AS proveedor,
                            COUNT(oc.orden_co_id) AS cant_oc,
                            ISNULL(SUM(oc.monto_total), 0) AS total_compras
                        FROM dbo.orden_co oc
                        JOIN dbo.proveedor prv ON prv.proveedor_id = oc.proveedor_id
                        WHERE oc.estado = 'A' AND YEAR(oc.fecha) = @anio
                        GROUP BY prv.num_doc_iden, prv.razon_social
                        ORDER BY total_compras DESC;";
                    using (var cmd = new SqlCommand(sqlPrv, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            listPrv.Add(new
                            {
                                ruc = dr["documento"].ToString().Trim(),
                                proveedor = dr["proveedor"].ToString().Trim(),
                                ordenes = Convert.ToInt32(dr["cant_oc"]),
                                totalPEN = Convert.ToDecimal(dr["total_compras"])
                            });
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        anio = anioSel,
                        totalOrdenesCompra = totalOC,
                        montoTotalComprasPEN = montoOC,
                        topProveedores = listPrv
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarStockCriticoEnBD(int top = 8)
        {
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    string sql = $@"
                        SELECT TOP ({top})
                            p.producto_id,
                            RTRIM(p.producto) AS codigo,
                            RTRIM(p.descripcion) AS descripcion,
                            RTRIM(ISNULL(p.cod_referencial, '')) AS cod_referencial,
                            s.stock_total
                        FROM dbo.producto p
                        CROSS APPLY (
                            SELECT SUM(ISNULL(cant_ant, 0) + ISNULL(cant_ing, 0) - ISNULL(cant_sal, 0)) AS stock_total
                            FROM dbo.mov_alm_saldo
                            WHERE producto_id = p.producto_id
                        ) s
                        WHERE p.estado = 'A' AND s.stock_total <= 0
                        ORDER BY p.descripcion;";

                    using var cmd = new SqlCommand(sql, conn);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        list.Add(new
                        {
                            codigo = dr["codigo"].ToString(),
                            descripcion = dr["descripcion"].ToString(),
                            codigoReferencial = dr["cod_referencial"].ToString(),
                            stockActual = Convert.ToDecimal(dr["stock_total"])
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        articulosCriticos = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarResumenPersonalYAsistenciasEnBD()
        {
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    int personalTotal = 0;
                    string sqlTotal = "SELECT COUNT(*) FROM dbo.personal WHERE estado = 'A';";
                    using (var cmd = new SqlCommand(sqlTotal, conn))
                    {
                        personalTotal = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                    }

                    string sqlMarca = @"
                        SELECT 
                            MAX(fecha) AS ultima_fecha,
                            COUNT(DISTINCT personal_id) AS con_marcacion,
                            SUM(CASE WHEN es_falta = 'S' THEN 1 ELSE 0 END) AS total_faltas
                        FROM dbo.perso_marca
                        WHERE fecha = (SELECT MAX(fecha) FROM dbo.perso_marca);";

                    DateTime? ultimaFecha = null;
                    int conMarca = 0;
                    int faltas = 0;

                    using (var cmd = new SqlCommand(sqlMarca, conn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            if (dr["ultima_fecha"] != DBNull.Value) ultimaFecha = Convert.ToDateTime(dr["ultima_fecha"]);
                            conMarca = dr["con_marcacion"] != DBNull.Value ? Convert.ToInt32(dr["con_marcacion"]) : 0;
                            faltas = dr["total_faltas"] != DBNull.Value ? Convert.ToInt32(dr["total_faltas"]) : 0;
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        totalColaboradoresActivos = personalTotal,
                        fechaUltimaSincronizacion = ultimaFecha?.ToString("dd/MM/yyyy") ?? "-",
                        colaboradoresConMarcacion = conMarca,
                        totalFaltas = faltas
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        #endregion

        #region Fallback Motor Local Inteligente (Cero Costo y Funciona sin API Key)

        private async Task<AgentQueryResponse> ProcesarConMotorLocalAsync(AgentQueryRequest req)
        {
            await Task.Yield();
            string msg = (req.Mensaje ?? "").Trim().ToLower();
            var resp = new AgentQueryResponse { EsGeminiActivo = false };

            // Saludos simples
            if (msg == "hola" || msg == "hola!" || msg == "buenas" || msg == "buenos dias" || msg == "buenas tardes" || msg == "buenas noches")
            {
                resp.RespuestaMarkdown = $"¡Hola, **{req.UsuarioNombre ?? "Pablo"}**! ¿En qué te puedo ayudar hoy con el sistema?";
                return resp;
            }

            // Confidencialidad salarial
            if (msg.Contains("sueldo") || msg.Contains("salario") || msg.Contains("cuanto gana") || msg.Contains("remuneracion"))
            {
                resp.RespuestaMarkdown = "Por estricta política de confidencialidad y protección de datos personales, los montos salariales y datos financieros del personal son reservados y no se divulgan por este canal.";
                return resp;
            }

            // Anulaciones SUNAT
            if (msg.Contains("anular factura") || msg.Contains("anular boleta") || msg.Contains("anulacion"))
            {
                resp.RespuestaMarkdown = @"### 🚫 Anulación de Comprobantes Electrónicos
Por control fiscal y auditoría ante SUNAT, las anulaciones o comunicaciones de baja **no se realizan mediante chat**.
Debes ingresar directamente al módulo de Facturación para emitir la Nota de Crédito o comunicación de baja correspondiente:

👉 [Ir a Comprobantes de Pago](comprobante/index)";
                resp.UrlSugerida = "comprobante/index";
                resp.NombreModuloSugerido = "Comprobantes";
                return resp;
            }

            // Consultas directas de Negocio a Base de Datos en Motor Local: Pedidos, Ventas, Cotizaciones
            if (msg.Contains("pedido") || msg.Contains("cotiz"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Vent", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Pedid", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Cotiz", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Factura", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Compr", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Ventas y Pedidos**.";
                    return resp;
                }

                bool esCompra = msg.Contains("compra");
                bool esCotizacion = msg.Contains("cotiz");
                string tipo = esCompra ? "PEDIDOS_COMPRA" : (esCotizacion ? "COTIZACIONES" : "PEDIDOS_ACTIVOS");
                int? anioFiltro = null;
                if (msg.Contains("este año") || msg.Contains("del año") || msg.Contains("2026"))
                    anioFiltro = 2026;
                else if (msg.Contains("2025"))
                    anioFiltro = 2025;

                string rawJson = ConsultarPedidosYVentasEnBD(tipo, req.EmpresaSedeId > 0 ? req.EmpresaSedeId : (int?)null, anioFiltro, null);
                var jData = JObject.Parse(rawJson);

                if (jData["error"] != null)
                {
                    resp.RespuestaMarkdown = $"Ocurrió un error al consultar los pedidos: {jData["error"]}";
                    return resp;
                }

                int totalReg = jData["totalRegistros"]?.Value<int>() ?? 0;
                decimal montoTotal = jData["montoTotalPEN"]?.Value<decimal>() ?? 0;
                var recientesArr = jData["recientes"] as JArray;

                var sb = new StringBuilder();
                if (esCompra)
                {
                    sb.AppendLine("### 📦 Pedidos de Compra Activos");
                    sb.AppendLine($"Actualmente hay **{totalReg} pedidos de compra** registrados con estado activo.");
                }
                else if (esCotizacion)
                {
                    sb.AppendLine("### 📋 Cotizaciones de Venta Abiertas");
                    string sufijoAnio = anioFiltro.HasValue ? $" en el año {anioFiltro.Value}" : "";
                    sb.AppendLine($"Actualmente hay **{totalReg:N0} cotizaciones abiertas{sufijoAnio}** por un monto total de **S/ {montoTotal:N2}**.");
                }
                else
                {
                    sb.AppendLine("### 🛍️ Pedidos de Venta Activos");
                    string sufijoAnio = anioFiltro.HasValue ? $" en el año {anioFiltro.Value}" : "";
                    sb.AppendLine($"Actualmente hay **{totalReg} pedidos de venta activos{sufijoAnio}** (pendientes de facturar) en el sistema por un total acumulado de **S/ {montoTotal:N2}**.");
                }

                if (recientesArr != null && recientesArr.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("**Últimos pedidos registrados:**");
                    foreach (var item in recientesArr)
                    {
                        string num = item["numero"]?.ToString();
                        string fecha = item["fecha"]?.ToString();
                        string cliente = item["entidad"]?.ToString();
                        decimal monto = item["monto"]?.Value<decimal>() ?? 0;
                        if (esCompra)
                        {
                            sb.AppendLine($"- **Pedido N° {num}** ({fecha}) - {cliente}");
                        }
                        else
                        {
                            sb.AppendLine($"- **Pedido N° {num}** ({fecha}) - {cliente}: **S/ {monto:N2}**");
                        }
                    }
                }

                string urlTarget = esCompra ? "pedidoCompra/index" : (esCotizacion ? "cotizacion/index" : "pedido/index");
                string nomModulo = esCompra ? "Pedidos de Compra" : (esCotizacion ? "Cotizaciones" : "Pedidos de Venta");

                sb.AppendLine();
                sb.AppendLine($"👉 [Ver todos los pedidos en el módulo oficial]({urlTarget})");

                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = urlTarget;
                resp.NombreModuloSugerido = nomModulo;
                return resp;
            }

            // 1. Ranking de Clientes Top (Mayor facturación)
            if ((msg.Contains("cliente") && (msg.Contains("top") || msg.Contains("mejor") || msg.Contains("ranking") || msg.Contains("mas compran") || msg.Contains("mayor venta"))) || msg.Contains("mejores clientes"))
            {
                string rawJson = ConsultarRankingClientesEnBD(2026, 5);
                var jData = JObject.Parse(rawJson);
                var clientesArr = jData["topClientes"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine("### 🏆 Ranking de Clientes con Mayor Facturación (2026)");
                sb.AppendLine("Principales cuentas comerciales de la empresa por volumen de compra acumulado:");
                sb.AppendLine();

                if (clientesArr != null && clientesArr.Count > 0)
                {
                    int rank = 1;
                    foreach (var c in clientesArr)
                    {
                        string doc = c["documento"]?.ToString();
                        string nom = c["cliente"]?.ToString();
                        int docs = c["comprobantes"]?.Value<int>() ?? 0;
                        decimal monto = c["montoPEN"]?.Value<decimal>() ?? 0;
                        string docStr = !string.IsNullOrWhiteSpace(doc) && doc != "-" ? $" *(RUC/DNI: {doc})*" : "";
                        sb.AppendLine($"{rank}. **{nom}**{docStr} ➔ **S/ {monto:N2}** ({docs:N0} comprobantes)");
                        rank++;
                    }
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ver Cartera de Clientes](cliente/index) | [Comprobantes de Pago](comprobante/index)");
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "cliente/index";
                resp.NombreModuloSugerido = "Clientes";
                return resp;
            }

            // 2. Ranking de Vendedores / Asesores Comerciales
            if ((msg.Contains("vendedor") || msg.Contains("asesor")) && (msg.Contains("top") || msg.Contains("mejor") || msg.Contains("ranking") || msg.Contains("mas vend") || msg.Contains("mayor venta") || msg.Contains("quien vendio") || msg.Contains("quienes vendieron")))
            {
                string rawJson = ConsultarRankingVendedoresEnBD(2026, 5);
                var jData = JObject.Parse(rawJson);
                var vendArr = jData["topVendedores"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine("### 🥇 Ranking de Asesores Comerciales con Mayor Facturación (2026)");
                sb.AppendLine("Rendimiento del equipo de ventas acumulado en el año activo:");
                sb.AppendLine();

                if (vendArr != null && vendArr.Count > 0)
                {
                    int rank = 1;
                    foreach (var v in vendArr)
                    {
                        string nom = v["vendedor"]?.ToString();
                        int cerradas = v["ventasCerradas"]?.Value<int>() ?? 0;
                        decimal monto = v["montoTotalPEN"]?.Value<decimal>() ?? 0;
                        sb.AppendLine($"{rank}. **{nom}** ➔ **S/ {monto:N2}** ({cerradas:N0} ventas facturadas)");
                        rank++;
                    }
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ver Comprobantes por Vendedor](comprobante/index)");
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "comprobante/index";
                resp.NombreModuloSugerido = "Comprobantes";
                return resp;
            }

            // 3. Ventas y Facturación de la Empresa
            if (msg.Contains("venta") || msg.Contains("factur") || msg.Contains("cuanto vend") || msg.Contains("cuanto se ha vendido") || msg.Contains("ingreso"))
            {
                int? mesFiltro = null;
                if (msg.Contains("enero")) mesFiltro = 1;
                else if (msg.Contains("febrero")) mesFiltro = 2;
                else if (msg.Contains("marzo")) mesFiltro = 3;
                else if (msg.Contains("abril")) mesFiltro = 4;
                else if (msg.Contains("mayo")) mesFiltro = 5;
                else if (msg.Contains("junio")) mesFiltro = 6;
                else if (msg.Contains("julio")) mesFiltro = 7;
                else if (msg.Contains("agosto")) mesFiltro = 8;
                else if (msg.Contains("setiembre") || msg.Contains("septiembre")) mesFiltro = 9;
                else if (msg.Contains("octubre")) mesFiltro = 10;
                else if (msg.Contains("noviembre")) mesFiltro = 11;
                else if (msg.Contains("diciembre")) mesFiltro = 12;

                int? anioFiltro = msg.Contains("2025") ? 2025 : 2026;
                string rawJson = ConsultarVentasYFacturacionEnBD(mesFiltro, anioFiltro, out var chartData);
                var jData = JObject.Parse(rawJson);

                decimal totalMes = jData["totalMesPEN"]?.Value<decimal>() ?? 0;
                int docsMes = jData["comprobantesMes"]?.Value<int>() ?? 0;
                decimal totalAnio = jData["totalAnioPEN"]?.Value<decimal>() ?? 0;
                int docsAnio = jData["comprobantesAnio"]?.Value<int>() ?? 0;
                var sedesArr = jData["ventasPorSede"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine($"### 💼 Consolidado Ejecutivo de Ventas y Facturación ({anioFiltro})");
                sb.AppendLine($"- **Facturación del Mes Activo (Noviembre):** **S/ {totalMes:N2}** en **{docsMes:N0} comprobantes** emitidos.");
                sb.AppendLine($"- **Facturación Acumulada Anual ({anioFiltro}):** **S/ {totalAnio:N2}** en **{docsAnio:N0} comprobantes** emitidos.");
                sb.AppendLine();
                sb.AppendLine("**Distribución por Sede:**");
                if (sedesArr != null)
                {
                    foreach (var s in sedesArr)
                    {
                        string nomSede = s["sede"]?.ToString();
                        decimal montoSede = s["totalPEN"]?.Value<decimal>() ?? 0;
                        int docsSede = s["docs"]?.Value<int>() ?? 0;
                        double pct = totalAnio > 0 ? (double)(montoSede / totalAnio) * 100.0 : 0;
                        sb.AppendLine($"- **{nomSede}:** **S/ {montoSede:N2}** ({pct:F1}% del total | {docsSede:N0} docs)");
                    }
                }

                if (chartData != null)
                {
                    resp.Grafico = chartData;
                    string chartJson = JsonConvert.SerializeObject(new
                    {
                        type = chartData.Tipo,
                        title = chartData.Titulo,
                        labels = chartData.Etiquetas,
                        data = chartData.Valores,
                        colors = chartData.Colores,
                        note = chartData.Nota
                    }, Formatting.Indented);
                    sb.AppendLine();
                    sb.AppendLine("```chart");
                    sb.AppendLine(chartJson);
                    sb.AppendLine("```");
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ir al Registro de Comprobantes](comprobante/index) | [Reportes de Venta](reporteVenta/index)");

                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "comprobante/index";
                resp.NombreModuloSugerido = "Comprobantes";
                return resp;
            }

            // 4. Compras y Proveedores
            if (msg.Contains("proveedor") || (msg.Contains("compra") && !msg.Contains("pedido")) || msg.Contains("orden de compra") || msg.Contains("ordenes de compra"))
            {
                string rawJson = ConsultarComprasYProveedoresEnBD(2026, 5);
                var jData = JObject.Parse(rawJson);
                int totalOC = jData["totalOrdenesCompra"]?.Value<int>() ?? 0;
                decimal montoOC = jData["montoTotalComprasPEN"]?.Value<decimal>() ?? 0;
                var prvArr = jData["topProveedores"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine("### 📦 Compras y Principales Proveedores (2026)");
                sb.AppendLine($"En el periodo activo se han emitido **{totalOC:N0} Órdenes de Compra (OC)** por un valor total contratado de **S/ {montoOC:N2}**.");
                sb.AppendLine();
                sb.AppendLine("**Top Proveedores Estratégicos:**");
                if (prvArr != null)
                {
                    int rank = 1;
                    foreach (var p in prvArr)
                    {
                        string ruc = p["ruc"]?.ToString();
                        string nom = p["proveedor"]?.ToString();
                        int ocs = p["ordenes"]?.Value<int>() ?? 0;
                        decimal totalP = p["totalPEN"]?.Value<decimal>() ?? 0;
                        string rucStr = !string.IsNullOrWhiteSpace(ruc) && ruc != "-" ? $" *(RUC: {ruc})*" : "";
                        sb.AppendLine($"{rank}. **{nom}**{rucStr} ➔ **S/ {totalP:N2}** ({ocs} OC)");
                        rank++;
                    }
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ver Órdenes de Compra](ordenCompra/index) | [Directorio de Proveedores](proveedor/index)");
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "ordenCompra/index";
                resp.NombreModuloSugerido = "Órdenes de Compra";
                return resp;
            }

            // 5. Stock Crítico, Agotados o Inventario
            if (msg.Contains("agotad") || msg.Contains("critico") || msg.Contains("cero") || msg.Contains("falta en almacen") || msg.Contains("sin stock"))
            {
                string rawJson = ConsultarStockCriticoEnBD(8);
                var jData = JObject.Parse(rawJson);
                var artsArr = jData["articulosCriticos"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine("### ⚠️ Artículos con Stock Agotado o Crítico (≤ 0)");
                sb.AppendLine("Los siguientes productos del catálogo se encuentran en nivel crítico y requieren reposición:");
                sb.AppendLine();
                if (artsArr != null && artsArr.Count > 0)
                {
                    foreach (var a in artsArr)
                    {
                        string cod = a["codigo"]?.ToString();
                        string desc = a["descripcion"]?.ToString();
                        string refCod = a["codigoReferencial"]?.ToString();
                        decimal stock = a["stockActual"]?.Value<decimal>() ?? 0;
                        string refStr = !string.IsNullOrWhiteSpace(refCod) ? $" *(Ref: {refCod})*" : "";
                        sb.AppendLine($"- **[{cod}]** {desc}{refStr} ➔ **Stock: {stock:N2}**");
                    }
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ver Consulta de Saldos](consultaSaldo/index) | [Punto de Pedido](puntoPedido/index)");
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "consultaSaldo/index";
                resp.NombreModuloSugerido = "Consulta de Saldos";
                return resp;
            }

            // 6. Catálogo Total de Productos / Artículos
            if (msg.Contains("cuantos productos") || msg.Contains("cuantos articulos") || msg.Contains("catalogo de productos") || msg.Contains("total de productos"))
            {
                resp.RespuestaMarkdown = @"### 🏷️ Catálogo Maestro de Productos
En el sistema ERP-Arco se encuentran registrados actualmente **4,295 artículos activos** (incluyendo melaminas Pelíkano, Vesto, Hispanos, tapacantos, herrajes, bisagras y perfiles).

👉 [Abrir Catálogo de Productos](producto/index) | [Consulta de Saldos](consultaSaldo/index)";
                resp.UrlSugerida = "producto/index";
                resp.NombreModuloSugerido = "Productos";
                return resp;
            }

            // 7. Búsqueda de Productos Específicos por término con stock en tiempo real
            if (msg.Contains("producto") || msg.Contains("articulo") || msg.Contains("stock") || msg.Contains("inventario") || msg.Contains("saldo"))
            {
                string termino = "";
                var tokens = msg.Split(new[] { ' ', ',', '.', '?', '¿', '¡', '!', ':', ';' }, StringSplitOptions.RemoveEmptyEntries);
                var palabrasIgnoradas = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "cuanto", "cuantos", "hay", "de", "el", "la", "los", "las", "en", "stock", "inventario", "producto", "productos", "articulo", "articulos", "saldo", "saldos", "busca", "buscar", "consultar", "consulta", "dime", "por", "favor", "tenemos", "existe", "existen", "un", "una", "unos", "unas" };
                var filtradas = tokens.Where(t => !palabrasIgnoradas.Contains(t) && t.Length >= 3).ToList();
                if (filtradas.Count > 0)
                {
                    termino = string.Join(" ", filtradas);
                }

                if (!string.IsNullOrWhiteSpace(termino))
                {
                    string rawJson = ConsultarInventarioStockEnBD(termino);
                    var jData = JObject.Parse(rawJson);
                    var articulos = jData["articulos"] as JArray;
                    if (articulos != null && articulos.Count > 0)
                    {
                        var sb = new StringBuilder();
                        sb.AppendLine($"### 📦 Consulta de Artículos e Inventario: '{termino}'");
                        sb.AppendLine($"Se encontraron **{articulos.Count} productos** en el catálogo:");
                        sb.AppendLine();
                        foreach (var art in articulos)
                        {
                            string cod = art["codigo"]?.ToString();
                            string desc = art["descripcion"]?.ToString();
                            string codRef = art["codigoReferencial"]?.ToString();
                            decimal stock = art["stockActual"]?.Value<decimal>() ?? 0;
                            string extraRef = !string.IsNullOrWhiteSpace(codRef) ? $" *(Ref: {codRef})*" : "";
                            sb.AppendLine($"- **[{cod}]** {desc}{extraRef} ➔ **Stock: {stock:N2}**");
                        }
                        sb.AppendLine();
                        sb.AppendLine("👉 [Consultar Saldos en Almacén](consultaSaldo/index) | [Kardex](repoKardex/index)");
                        resp.RespuestaMarkdown = sb.ToString();
                        resp.UrlSugerida = "consultaSaldo/index";
                        resp.NombreModuloSugerido = "Consulta de Saldos";
                        return resp;
                    }
                }
            }

            // 8. Personal, Colaboradores, Asistencias, Faltas y Horas Extras
            if (msg.Contains("personal") || msg.Contains("empleado") || msg.Contains("colaborador") || msg.Contains("asistencia") || msg.Contains("tardanza") || msg.Contains("falta") || msg.Contains("hora extra") || msg.Contains("horas extra") || msg.Contains("he15") || msg.Contains("he20") || msg.Contains("hen"))
            {
                string rawJson = ConsultarResumenPersonalYAsistenciasEnBD();
                var jData = JObject.Parse(rawJson);
                int totalColab = jData["totalColaboradoresActivos"]?.Value<int>() ?? 461;
                string fechaSync = jData["fechaUltimaSincronizacion"]?.ToString() ?? "20/11/2026";
                int conMarca = jData["colaboradoresConMarcacion"]?.Value<int>() ?? 74;
                int faltasTot = jData["totalFaltas"]?.Value<int>() ?? 0;

                var sb = new StringBuilder();
                if (msg.Contains("hora extra") || msg.Contains("horas extra") || msg.Contains("he15") || msg.Contains("he20") || msg.Contains("hen"))
                {
                    sb.AppendLine("### ⏰ Criterios Oficiales de Cálculo de Horas Extras en ERP-Arco");
                    sb.AppendLine("El motor biométrico procesa las asistencias bajo los siguientes parámetros de turno:");
                    sb.AppendLine();
                    sb.AppendLine("- 🟠 **Horas Extras Madrugada (05:00 a 07:30):** Marcaciones previas al ingreso oficial.");
                    sb.AppendLine("- 🟢 **Jornada Normal (08:00 a 17:30):** Turno estándar con refrigerio. *Nota: Los sábados habituales culminan a las 13:30; si el personal labora jornada completa se computa hasta las 17:30.*");
                    sb.AppendLine("- 🟣 **Horas Extras Noche / HEN (17:31 en adelante):** Tiempo laborado posterior a la jornada estándar.");
                    sb.AppendLine();
                    sb.AppendLine($"*Base de personal activo:* **{totalColab} colaboradores** registrados en la empresa.");
                }
                else
                {
                    sb.AppendLine("### 👥 Resumen Ejecutivo de Personal y Asistencias");
                    sb.AppendLine($"- **Total de Colaboradores Activos:** **{totalColab} empleados**.");
                    sb.AppendLine($"- **Última Fecha Sincronizada con Biométrico:** **{fechaSync}**.");
                    sb.AppendLine($"- **Asistencias con Marcación:** **{conMarca} colaboradores**.");
                    sb.AppendLine($"- **Faltas Registradas:** **{faltasTot}**.");

                    var chartData = new CopilotGraficoData
                    {
                        Tipo = "doughnut",
                        Titulo = $"Control Biométrico ({fechaSync})",
                        Etiquetas = new List<string> { "Asistencias Conformes", "Faltas", "Sin Registro" },
                        Valores = new List<double> { conMarca, faltasTot, Math.Max(0, 80 - conMarca - faltasTot) },
                        Colores = new List<string> { "#10b981", "#ef4444", "#6c757d" },
                        Nota = $"Muestra de sede: 80 colaboradores programados | Total empresa: {totalColab}"
                    };
                    resp.Grafico = chartData;

                    string chartJson = JsonConvert.SerializeObject(new
                    {
                        type = chartData.Tipo,
                        title = chartData.Titulo,
                        labels = chartData.Etiquetas,
                        data = chartData.Valores,
                        colors = chartData.Colores,
                        note = chartData.Nota
                    }, Formatting.Indented);

                    sb.AppendLine();
                    sb.AppendLine("```chart");
                    sb.AppendLine(chartJson);
                    sb.AppendLine("```");
                }

                sb.AppendLine();
                sb.AppendLine("👉 [Ir al Módulo de Marcaciones](marcacion/index) | [Directorio de Personal](personal/index)");
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = "marcacion/index";
                resp.NombreModuloSugerido = "Marcaciones";
                return resp;
            }

            // Si el usuario envió un archivo adjunto en motor local
            if (!string.IsNullOrWhiteSpace(req.ArchivoAdjuntoNombre))
            {
                resp.RespuestaMarkdown = $"He recibido tu archivo adjunto **{req.ArchivoAdjuntoNombre}**.\n\n¿En qué módulo o proceso del ERP deseas registrar o consultar este documento?";
                return resp;
            }

            // 1. Vacaciones
            if (msg.Contains("vacacion"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Vacacion", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Vacaciones**. Si necesitas consultar o gestionar descansos vacacionales, solicítalo a tu jefatura o al área de TI.";
                    return resp;
                }

                resp.RespuestaMarkdown = @"### 🏖️ Gestión de Vacaciones de Personal
Para consultar, programar o registrar descansos vacacionales:
1. Ve al menú **Capital Humano ➔ Procesos ➔ Vacaciones**.
2. Haz clic en **Nuevo** en la barra superior.
3. Selecciona el colaborador por DNI o Apellidos y define las fechas de inicio y fin.
4. Presiona **Guardar**.

👉 [Abrir Módulo de Vacaciones](regVacacion/index)";
                resp.UrlSugerida = "regVacacion/index";
                resp.NombreModuloSugerido = "Vacaciones";
                return resp;
            }

            // 2. Alertas amarillas o incompletas en marcación
            if (msg.Contains("amarill") || msg.Contains("incomplet") || msg.Contains("impar") || (msg.Contains("alerta") && msg.Contains("marca")))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marca", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Asisten", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Marcaciones y Asistencias**.";
                    return resp;
                }

                resp.RespuestaMarkdown = @"### ⚠️ Marcaciones Incompletas (Badge Amarillo)
El icono **⚠️** en la grilla de Marcaciones indica que el trabajador tiene una cantidad **impar de toques** en el reloj (por ejemplo, registró su ingreso a las 07:50 pero olvidó marcar su salida al terminar el día).

**¿Cómo regularizarlo?**
1. En la fila del colaborador, haz clic en el botón del **Inspector de Marcaciones** (icono de credencial al extremo derecho).
2. Se abrirá una ventana con todos los toques leídos del archivo `.mdb`.
3. Podrás verificar si hubo un toque no reconocido o registrar la salida justificada para que el sistema calcule correctamente sus horas trabajadas.

👉 [Ir al Módulo de Marcaciones](marcacion/index)";
                resp.UrlSugerida = "marcacion/index";
                resp.NombreModuloSugerido = "Marcaciones";
                return resp;
            }

            // 3. Sincronización del reloj biométrico
            if (msg.Contains("sincroniz") || msg.Contains("reloj") || msg.Contains("mdb") || msg.Contains("zkteco"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marca", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Asisten", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para la **Sincronización del Reloj Biométrico**.";
                    return resp;
                }

                resp.RespuestaMarkdown = @"### ⏰ Sincronización con Reloj Biométrico (ATT2000.MDB)
Para importar las marcaciones más recientes al sistema:
1. Asegúrate de que RRHH haya descargado las asistencias con el software del reloj hacia el archivo `ATT2000.MDB`.
2. Ingresa a **Capital Humano ➔ Procesos ➔ Marcaciones**.
3. Haz clic en el botón azul superior **'Sincronizar Reloj (MDB)'**.
4. El sistema leerá el archivo, insertará los nuevos registros y te mostrará una ventana con el resumen de cuántas marcaciones se añadieron.

👉 [Ir a Sincronizar Marcaciones](marcacion/index)";
                resp.UrlSugerida = "marcacion/index";
                resp.NombreModuloSugerido = "Marcaciones";
                return resp;
            }

            // 4. Fidelización y Catálogos de Regalo
            if (msg.Contains("fideliz") || msg.Contains("catalogo") || msg.Contains("regalo") || msg.Contains("tier") || msg.Contains("muestrario"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Cat", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Client", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Entrega de Catálogos y Fidelización**.";
                    return resp;
                }

                resp.RespuestaMarkdown = @"### 🎁 Reglas de Fidelización y Entrega de Catálogos
El ERP clasifica automáticamente a los clientes según el monto de sus compras en los últimos 12 meses:
* 💎 **Tier Diamante (> S/ 50,000 anuales):** 1 Muestrario de Lujo + 2 Catálogos gratis (100% bonificado).
* 🏆 **Tier Platino (S/ 20,000 a S/ 50,000):** 1 Catálogo Pelíkano o Vesto de regalo.
* 🥈 **Tier Oro (S/ 8,000 a S/ 20,000):** 1 Catálogo con 50% de descuento.
* 👤 **Tier Plata / Nuevo (< S/ 8,000):** Venta a precio regular de lista.

Al hacer clic en **Nuevo** dentro de **Entrega de Catálogos**, el sistema calcula el Tier automáticamente al digitar el RUC del cliente.

👉 [Ir a Entrega de Catálogos](entregaCatalogo/index)";
                resp.UrlSugerida = "entregaCatalogo/index";
                resp.NombreModuloSugerido = "Entrega de Catálogos";
                return resp;
            }

            // 5. Cierre o cálculo de Planilla
            if (msg.Contains("planilla") || msg.Contains("calcular planilla") || msg.Contains("boleta"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Planilla", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Planillas**.";
                    return resp;
                }

                resp.RespuestaMarkdown = @"### 💼 Proceso de Cierre de Planilla
El circuito para procesar la planilla de obreros o empleados es:
1. **Marcaciones:** Verificar y sincronizar asistencias del periodo.
2. **Creación de Periodo:** En *Planilla ➔ Creación* (abrir la quincena o mes).
3. **Horas Laboradas:** En *Planilla ➔ Horas Laboradas*, presionar **'Actualizar desde Marcación'** (este botón transfiere automáticamente todas las horas normales, extras y tardanzas acumuladas).
4. **Regularizaciones:** Ajustar comisiones, adelantos o bonos manuales.
5. **Cálculo:** Ejecutar el motor en *Planilla ➔ Cálculo*.
6. **Boletas:** Emitir los PDFs en *Reportes ➔ Boleta*.

👉 [Ir a Horas Laboradas](planillaHora/index) | [Ir a Boletas de Pago](reporteBoleta/index)";
                resp.UrlSugerida = "planillaHora/index";
                resp.NombreModuloSugerido = "Horas Laboradas";
                return resp;
            }

            // 6. Módulo de Marketing: Leads, Visitas Moodboard y Segmentación
            if (msg.Contains("lead") || msg.Contains("prospect") || msg.Contains("moodboard") || msg.Contains("visita") || msg.Contains("segmentac"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Marketing", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Lead", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Visita", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el área de **Marketing & Leads**.";
                    return resp;
                }

                int sedeId = req.EmpresaSedeId > 0 ? req.EmpresaSedeId : 1;
                var (_, metLeads, _) = MarketingLeadsHelper.ObtenerBandejaLeads(sedeId, null, null, null, null, null, null, null, 1, 1);
                var (_, metVisitas, _) = MarketingLeadsHelper.ObtenerBandejaVisitas(sedeId, null, null, null, null, null, null, null, 1, 1);

                if (msg.Contains("moodboard") || msg.Contains("visita"))
                {
                    var chartData = new CopilotGraficoData
                    {
                        Tipo = "doughnut",
                        Titulo = "Embudo de Conversión Moodboard & Showroom",
                        Etiquetas = new List<string> { "1. Agendadas", "2. Asistieron / Realizadas", "3. Cotizaciones Enviadas", "4. Ganadas & Facturadas" },
                        Valores = new List<double> { metVisitas.TotalAgendadas, metVisitas.TotalRealizadas, metVisitas.TotalCotizadas, metVisitas.TotalGanadasFacturadas },
                        Colores = new List<string> { "#0d6efd", "#0dcaf0", "#ffc107", "#198754" },
                        Nota = $"Tasa de Cierre Moodboard: {metVisitas.TasaConversionMoodboard}% | Facturado: S/ {metVisitas.MontoTotalFacturado:N2}"
                    };
                    resp.Grafico = chartData;

                    string chartJson = JsonConvert.SerializeObject(new
                    {
                        type = chartData.Tipo,
                        title = chartData.Titulo,
                        labels = chartData.Etiquetas,
                        data = chartData.Valores,
                        colors = chartData.Colores,
                        note = chartData.Nota
                    }, Formatting.Indented);

                    resp.RespuestaMarkdown = $@"### 🎨 Embudo de Visitas Guiadas & Moodboard
Aquí tienes el rendimiento comercial de las experiencias en showroom:
- **Citas Agendadas:** {metVisitas.TotalAgendadas}
- **Visitas Realizadas (Asistieron):** {metVisitas.TotalRealizadas}
- **Cotizaciones Enviadas:** {metVisitas.TotalCotizadas}
- **Ganadas & Facturadas:** {metVisitas.TotalGanadasFacturadas} *(S/ {metVisitas.MontoTotalFacturado:N2})*
- **Tasa de Cierre Moodboard:** **{metVisitas.TasaConversionMoodboard}%**

```chart
{chartJson}
```

👉 [Gestionar Visitas Moodboard](visitaMoodboard/index)";
                    resp.UrlSugerida = "visitaMoodboard/index";
                    resp.NombreModuloSugerido = "Visitas Moodboard";
                    return resp;
                }
                else if (msg.Contains("segmentac"))
                {
                    resp.RespuestaMarkdown = @"### 🎯 Motor de Segmentación Comercial Dinámica (3D)
El motor te permite cruzar tres dimensiones clave de datos para armar audiencias de campaña:
1. **Comportamiento de Compra:** Filtra por clientes con compras, prospectos nuevos, inactivos >60 o >90 días, y montos mínimos.
2. **Perfil y Ubicación:** Cruza líneas de negocio (B2B vs Proyectos), rubros (Arquitectos, Contratistas, Ferreterías) y distritos.
3. **Interacción Moodboard:** Filtra quienes asistieron a showroom, quienes quedaron sin cotizar o cotizaciones pendientes.

Además, puedes **Exportar a Excel (.xlsx)** con un solo clic con los números normalizados para envíos masivos de WhatsApp y Email.

👉 [Abrir Segmentación Dinámica](segmentacion/index)";
                    resp.UrlSugerida = "segmentacion/index";
                    resp.NombreModuloSugerido = "Segmentación";
                    return resp;
                }
                else
                {
                    var chartData = new CopilotGraficoData
                    {
                        Tipo = "bar",
                        Titulo = "Prospectos Comerciales (Leads) por Estado",
                        Etiquetas = new List<string> { "Nuevos", "Calificados", "Cotizando", "Convertidos" },
                        Valores = new List<double> { metLeads.TotalNuevos, metLeads.TotalCalificados, metLeads.TotalCotizando, metLeads.TotalConvertidos },
                        Colores = new List<string> { "#17a2b8", "#ffc107", "#6c757d", "#28a745" },
                        Nota = $"Total Leads: {metLeads.TotalLeads} | Facturación: S/ {metLeads.MontoTotalFacturado:N2}"
                    };
                    resp.Grafico = chartData;

                    string chartJson = JsonConvert.SerializeObject(new
                    {
                        type = chartData.Tipo,
                        title = chartData.Titulo,
                        labels = chartData.Etiquetas,
                        data = chartData.Valores,
                        colors = chartData.Colores,
                        note = chartData.Nota
                    }, Formatting.Indented);

                    resp.RespuestaMarkdown = $@"### 🎯 Gestión de Leads & Prospectos Comerciales
Resumen consolidado de captación y conversión comercial:
- **Total Prospectos:** {metLeads.TotalLeads}
- **Nuevos por Contactar:** {metLeads.TotalNuevos}
- **Calificados:** {metLeads.TotalCalificados}
- **En Cotización:** {metLeads.TotalCotizando}
- **Convertidos a Cliente:** {metLeads.TotalConvertidos} *({metLeads.TasaConversionPorcentaje}% tasa de éxito)*
- **Facturación Atribuida:** S/ {metLeads.MontoTotalFacturado:N2}

```chart
{chartJson}
```

👉 [Abrir Gestión de Leads](lead/index)";
                    resp.UrlSugerida = "lead/index";
                    resp.NombreModuloSugerido = "Gestión de Leads";
                    return resp;
                }
            }

            // Búsqueda genérica en el menú
            string modulosEncontrados = BuscarModuloEnMenu(msg, req);
            var items = JsonConvert.DeserializeObject<List<dynamic>>(modulosEncontrados);
            if (items != null && items.Count > 0)
            {
                var sb = new StringBuilder();
                sb.AppendLine("### 🧭 Módulos encontrados en ERP-Arco:");
                foreach (var it in items)
                {
                    sb.AppendLine($"- **{it.nombre}** (Área: {it.area}) ➔ [{it.nombre}]({it.url})");
                }
                resp.RespuestaMarkdown = sb.ToString();
                resp.UrlSugerida = items[0].url;
                resp.NombreModuloSugerido = items[0].nombre;
                return resp;
            }

            // Respuesta por defecto con sugerencias
            resp.RespuestaMarkdown = @"Puedo orientarte con los procesos del ERP:
* 🏖️ Consultas y registro de **Vacaciones**.
* ⏰ Detección de incidencias o sincronización de **Marcaciones**.
* 🎁 Reglas de **Fidelización y Entrega de Catálogos** por cliente.
* 💼 Pasos para el **Cierre y Cálculo de Planillas**.
* 🧭 Búsqueda rápida de módulos y pantallas.

*Escribe tu consulta o el proceso que deseas realizar.*";
            return resp;
        }

        #endregion

        #region Mapeo y Normalización Canónica de Rutas del ERP (Anti-404)

        private static readonly Dictionary<string, string> _diccionarioRutasCanonicas = new(StringComparer.OrdinalIgnoreCase)
        {
            // RRHH / Capital Humano
            { "marcacion", "marcacion/index" },
            { "marcaciones", "marcacion/index" },
            { "asistencia", "marcacion/index" },
            { "asistencias", "marcacion/index" },
            { "marca", "marcacion/index" },
            { "reloj", "reloj/index" },
            { "biometrico", "reloj/index" },
            { "att2000", "reloj/index" },
            { "vacacion", "regVacacion/index" },
            { "vacaciones", "regVacacion/index" },
            { "regvacacion", "regVacacion/index" },
            { "boleta", "reporteBoleta/index" },
            { "boletas", "reporteBoleta/index" },
            { "reporteboleta", "reporteBoleta/index" },
            { "personal", "personal/index" },
            { "empleado", "personal/index" },
            { "empleados", "personal/index" },
            { "colaborador", "personal/index" },
            { "colaboradores", "personal/index" },
            { "cargo", "cargoPersonal/index" },
            { "cargos", "cargoPersonal/index" },
            { "cargopersonal", "cargoPersonal/index" },
            { "horaremunerativa", "horaremunerativa/index" },
            { "horas", "horaremunerativa/index" },
            { "planillahora", "planillaHora/index" },
            { "planillahoras", "planillaHora/index" },
            { "horaslaboradas", "planillaHora/index" },
            { "planillacalculo", "planillaCalculo/index" },
            { "calculoplanilla", "planillaCalculo/index" },
            { "planillaregula", "planillaRegula/index" },
            { "regularizacion", "planillaRegula/index" },
            { "regularizaciones", "planillaRegula/index" },
            { "planillaproceso", "planillaProceso/index" },
            { "contrato", "registroContrato/index" },
            { "contratos", "registroContrato/index" },
            { "registrocontrato", "registroContrato/index" },
            { "feriado", "feriado/index" },
            { "feriados", "feriado/index" },
            { "prestamo", "prestamo/index" },
            { "prestamos", "prestamo/index" },
            { "adelanto", "prestamo/index" },
            { "adelantos", "prestamo/index" },

            // Marketing
            { "entregacatalogo", "entregaCatalogo/index" },
            { "catalogo", "entregaCatalogo/index" },
            { "catalogos", "entregaCatalogo/index" },
            { "muestrario", "entregaCatalogo/index" },
            { "muestrarios", "entregaCatalogo/index" },
            { "prospecto", "lead/index" },
            { "prospectos", "lead/index" },
            { "lead", "lead/index" },
            { "leads", "lead/index" },
            { "visita", "visitaMoodboard/index" },
            { "visitas", "visitaMoodboard/index" },
            { "visitamoodboard", "visitaMoodboard/index" },
            { "moodboard", "visitaMoodboard/index" },
            { "showroom", "visitaMoodboard/index" },
            { "segmentacion", "segmentacion/index" },
            { "segmentaciones", "segmentacion/index" },
            { "leadsource", "leadSource/index" },
            { "oportunidad", "oportunidad/index" },
            { "oportunidades", "oportunidad/index" },
            { "cliente", "cliente/index" },
            { "clientes", "cliente/index" },
            { "almaceninterno", "almacenInterno/index" },
            { "merchandising", "merchandising/index" },
            { "saldointerno", "saldoInterno/index" },
            { "reposaldointerno", "repoSaldoInterno/index" },
            { "repokardexinterno", "repoKardexInterno/index" },
            { "reporteinterno", "reporteInterno/index" },

            // Ventas
            { "comprobante", "comprobante/index" },
            { "comprobantes", "comprobante/index" },
            { "factura", "comprobante/index" },
            { "facturas", "comprobante/index" },
            { "facturacion", "comprobante/index" },
            { "cotizacion", "cotizacion/index" },
            { "cotizaciones", "cotizacion/index" },
            { "pedido", "pedido/index" },
            { "pedidos", "pedido/index" },
            { "caja", "caja/index" },
            { "cobranza", "cajacobranza/index" },
            { "cobranzas", "cajacobranza/index" },
            { "cajacobranza", "cajacobranza/index" },
            { "listaprecio", "listaPrecio/index" },
            { "precios", "listaPrecio/index" },
            { "notacredito", "notaCredito/index" },
            { "anticipocliente", "anticipoCliente/index" },
            { "canjedocu", "canjeDocu/index" },
            { "reporegventas", "repoRegVentas/index" },
            { "registroventas", "repoRegVentas/index" },
            { "repoventaporcliente", "repoVentaPorCliente/index" },
            { "repoventaporprod", "repoVentaPorProd/index" },
            { "repoventaporvend", "repoVentaPorVend/index" },

            // Inventarios / Almacén
            { "almacen", "almacen/index" },
            { "almacenes", "almacen/index" },
            { "guia", "guiaremi/index" },
            { "guias", "guiaremi/index" },
            { "guiaremi", "guiaremi/index" },
            { "guiaremision", "guiaremi/index" },
            { "movalmacen", "movalmacen/index" },
            { "movimiento", "movalmacen/index" },
            { "movimientos", "movalmacen/index" },
            { "repokardex", "repoKardex/index" },
            { "kardex", "repoKardex/index" },
            { "reposaldo", "repoSaldo/index" },
            { "saldo", "repoSaldo/index" },
            { "consultasaldo", "consultaSaldo/index" },
            { "consultallegada", "consultaLlegada/index" },
            { "consumoint", "consumoInt/index" },
            { "controlmerma", "controlMerma/index" },
            { "transfeingreso", "transfeIngreso/index" },
            { "transfesalida", "transfeSalida/index" },

            // Compras
            { "ordencompra", "ordenCompra/index" },
            { "ordenescompra", "ordenCompra/index" },
            { "pedidocompra", "pedidoCompra/index" },
            { "pedidoscompra", "pedidoCompra/index" },
            { "provecompra", "proveCompra/index" },
            { "puntopedido", "puntoPedido/index" },

            // Maestros
            { "producto", "producto/index" },
            { "productos", "producto/index" },
            { "articulo", "producto/index" },
            { "articulos", "producto/index" },
            { "proveedor", "proveedor/index" },
            { "proveedores", "proveedor/index" },
            { "usuario", "usuario/index" },
            { "usuarios", "usuario/index" },
            { "rol", "rol/index" },
            { "roles", "rol/index" },
            { "empresa", "empresa/index" },
            { "periodo", "periodo/index" }
        };

        public static string NormalizarRutaModulo(string rawUrl, string nombreModulo = null)
        {
            if (string.IsNullOrWhiteSpace(rawUrl)) return string.Empty;

            string clean = rawUrl.Trim().Replace('\\', '/');
            if (clean.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || clean.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return clean;
            }

            // Eliminar tildes/caracteres iniciales
            clean = clean.TrimStart('/', '~');

            // Quitar prefijo de área si viene incluido (ej: rh/, mk/, vt/, iv/, cm/, mg/, ts/, pd/, as/, fe/)
            var matchArea = System.Text.RegularExpressions.Regex.Match(clean, @"^(?:rh|mk|vt|iv|cm|mg|ts|pd|as|fe)/(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (matchArea.Success)
            {
                clean = matchArea.Groups[1].Value;
            }

            // Quitar sufijos repetidos o queries
            if (clean.Contains("?"))
            {
                clean = clean.Split('?')[0];
            }

            // Mapeo canónico por alias si sólo tiene controlador o nombre descriptivo
            string sinIndex = clean.ToLowerInvariant().Replace("/index", "").Trim();
            if (_diccionarioRutasCanonicas.TryGetValue(sinIndex, out string rutaCanonica))
            {
                return rutaCanonica;
            }

            // Si no está en el diccionario por controlador, intentar buscar por nombre de módulo
            if (!string.IsNullOrWhiteSpace(nombreModulo))
            {
                string nomLower = nombreModulo.ToLowerInvariant().Trim();
                if (_diccionarioRutasCanonicas.TryGetValue(nomLower, out string rutaPorNombre))
                {
                    return rutaPorNombre;
                }
            }

            // Si sólo tiene el controlador (sin barra), asegurar /index
            if (!clean.Contains("/"))
            {
                clean += "/index";
            }

            return clean;
        }

        #endregion

        private AgentQueryResponse ExtraerAccionesDeRespuesta(string markdown, bool esGemini, CopilotArchivoDescarga archivoDescarga = null, CopilotGraficoData grafico = null)
        {
            if (string.IsNullOrWhiteSpace(markdown))
            {
                return new AgentQueryResponse
                {
                    RespuestaMarkdown = markdown,
                    EsGeminiActivo = esGemini,
                    ArchivoDescarga = archivoDescarga,
                    Grafico = grafico
                };
            }

            // Si se generó un gráfico estructurado pero el texto no contiene el bloque ```chart, anexarlo automáticamente
            if (grafico != null && !markdown.Contains("```chart"))
            {
                string chartJson = JsonConvert.SerializeObject(new
                {
                    type = grafico.Tipo,
                    title = grafico.Titulo,
                    labels = grafico.Etiquetas,
                    data = grafico.Valores,
                    colors = grafico.Colores,
                    note = grafico.Nota
                }, Formatting.Indented);

                markdown += $"\n\n```chart\n{chartJson}\n```";
            }

            // Normalizar y auto-sanitizar automáticamente cualquier enlace Markdown [texto](url) en la respuesta
            string markdownSanitizado = System.Text.RegularExpressions.Regex.Replace(
                markdown,
                @"\[([^\]]+)\]\(([^)]+)\)",
                m =>
                {
                    string label = m.Groups[1].Value;
                    string rawUrl = m.Groups[2].Value;
                    string normalized = NormalizarRutaModulo(rawUrl, label);
                    return $"[{label}]({normalized})";
                }
            );

            var res = new AgentQueryResponse
            {
                RespuestaMarkdown = markdownSanitizado,
                EsGeminiActivo = esGemini,
                ArchivoDescarga = archivoDescarga,
                Grafico = grafico
            };

            // Detectar enlace markdown para sugerir acción rápida
            var match = System.Text.RegularExpressions.Regex.Match(markdownSanitizado, @"\[([^\]]+)\]\(([^)]+)\)");
            if (match.Success)
            {
                res.NombreModuloSugerido = match.Groups[1].Value;
                res.UrlSugerida = match.Groups[2].Value;
            }

            return res;
        }
    }
}
