using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ESD.ERP.Web.Infrastructure
{
    public class GeminiAgentService : IGeminiAgentService
    {
        private readonly IConfiguration _config;
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        private static readonly ConcurrentDictionary<string, DateTime> _cooldownModelos = new(StringComparer.OrdinalIgnoreCase);
        private static readonly string[] _modelosRespaldoPorDefecto = { "gemini-3.8-flash", "gemini-3.6-flash", "gemini-3.5-flash-lite" };

        public GeminiAgentService(IConfiguration config)
        {
            _config = config;
        }

        private string ObtenerApiKey()
        {
            string envKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                         ?? Environment.GetEnvironmentVariable("GeminiApi__ApiKey");
            if (!string.IsNullOrWhiteSpace(envKey) && envKey != "TU_API_KEY_AQUI")
            {
                return envKey.Trim();
            }

            string cfgKey = _config?["GeminiApi:ApiKey"];
            if (!string.IsNullOrWhiteSpace(cfgKey) && cfgKey != "TU_API_KEY_AQUI")
            {
                return cfgKey.Trim();
            }

            return null;
        }

        public bool TieneApiKeyConfigurada()
        {
            return !string.IsNullOrWhiteSpace(ObtenerApiKey());
        }

        public string ObtenerModeloActivo()
        {
            return _config["GeminiApi:Model"] ?? "gemini-3.5-flash-lite";
        }

        private List<string> ObtenerModelosCandidatos(string modeloPrincipal)
        {
            var ordenados = new List<string>();
            void AgregarSiValido(string nombre)
            {
                if (string.IsNullOrWhiteSpace(nombre)) return;
                string limpio = nombre.Trim();
                if (!ordenados.Any(m => string.Equals(m, limpio, StringComparison.OrdinalIgnoreCase)))
                {
                    ordenados.Add(limpio);
                }
            }

            AgregarSiValido(modeloPrincipal);
            var fallbackSection = _config?.GetSection("GeminiApi:FallbackModels");
            if (fallbackSection != null)
            {
                foreach (var child in fallbackSection.GetChildren())
                {
                    AgregarSiValido(child.Value);
                }
            }
            foreach (var defModel in _modelosRespaldoPorDefecto)
            {
                AgregarSiValido(defModel);
            }

            DateTime ahoraUtc = DateTime.UtcNow;
            var disponibles = new List<string>();
            var enCooldown = new List<(string Modelo, DateTime Hasta)>();

            foreach (var mod in ordenados)
            {
                if (_cooldownModelos.TryGetValue(mod, out DateTime hastaUtc))
                {
                    if (hastaUtc > ahoraUtc)
                    {
                        enCooldown.Add((mod, hastaUtc));
                        continue;
                    }
                    _cooldownModelos.TryRemove(mod, out _);
                }
                disponibles.Add(mod);
            }

            if (disponibles.Count == 0 && enCooldown.Count > 0)
            {
                // Si todos entraron en cooldown recientemente, reintentar ordenando por el vencimiento más próximo
                disponibles.AddRange(enCooldown.OrderBy(x => x.Hasta).Select(x => x.Modelo));
            }

            return disponibles;
        }

        private static void RegistrarCooldownModelo(string modelo, int statusCode)
        {
            if (string.IsNullOrWhiteSpace(modelo)) return;
            // 404/429 (cuota 0 o retirado) descansan más tiempo; 503/timeout se reintentan cada 5 min
            TimeSpan duracion = (statusCode == 404 || statusCode == 429)
                ? TimeSpan.FromMinutes(15)
                : TimeSpan.FromMinutes(5);
            _cooldownModelos[modelo] = DateTime.UtcNow.Add(duracion);
        }

        private static bool EsErrorElegibleFallback(int statusCode)
        {
            return statusCode == 404
                || statusCode == 408
                || statusCode == 429
                || (statusCode >= 500 && statusCode <= 599);
        }

        private static bool EsErrorTransitorioReintento(int statusCode)
        {
            return statusCode == 408
                || statusCode == 500
                || statusCode == 502
                || statusCode == 503
                || statusCode == 504;
        }

        private string GetConnectionString()
        {
            return DatabaseConnectionHelper.GetConnectionString(_config);
        }

        private static string DeterminarNivelThinking(AgentQueryRequest req)
        {
            if (req == null) return "medium";
            if (!string.IsNullOrWhiteSpace(req.ArchivoAdjuntoBase64)) return "high";

            string msg = (req.Mensaje ?? string.Empty).Trim().ToLowerInvariant();
            if (msg.Length == 0) return "medium";

            // Saludos o navegación simple -> mínima latencia
            int palabras = msg.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
            if (palabras <= 4 && (msg.StartsWith("hola") || msg.StartsWith("buenas") || msg.StartsWith("ir a ") || msg.StartsWith("abrir ")))
            {
                return "low";
            }

            // Auditorías, cruces multi-módulo, márgenes o comparativas -> máximo razonamiento
            string[] palabrasComplejas =
            {
                "analiz", "audita", "compar", "cruc", "margen", "rentabil", "concili", "ficha",
                "traza", "por que", "porqué", "desglosa", "extenso", "gerencial", "resumen ejecutivo", "diferencia", "inconsisten"
            };
            if (palabrasComplejas.Any(k => msg.Contains(k, StringComparison.Ordinal)))
            {
                return "high";
            }

            return "medium";
        }

        private static object ConstruirGenerationConfig(string modelName, int maxOutputTokens = 8192, string nivelThinkingOverride = null)
        {
            string m = (modelName ?? string.Empty).ToLowerInvariant();
            if (m.StartsWith("gemini-3") || m.StartsWith("gemini-4"))
            {
                // En modelos Gemini 3.5 Flash-Lite / 3.6+ / 3.8+, temperature es obsoleto; se usa thinkingConfig.
                // Si el fallback cae en un modelo -lite, elevamos el nivel a "high" para compensar profundidad analítica.
                string thinkingLevel = m.Contains("-lite")
                    ? "high"
                    : (!string.IsNullOrWhiteSpace(nivelThinkingOverride) ? nivelThinkingOverride : "medium");
                return new
                {
                    maxOutputTokens = maxOutputTokens,
                    thinkingConfig = new
                    {
                        thinkingLevel = thinkingLevel
                    }
                };
            }

            return new
            {
                temperature = 0.2,
                maxOutputTokens = maxOutputTokens
            };
        }

        private static string ObtenerEtiquetaFuente(string funcName)
        {
            return funcName switch
            {
                "consultar_ventas_y_facturacion" => "Facturación y Ventas BD",
                "consultar_ranking_clientes" => "Ranking de Clientes BD",
                "consultar_ranking_vendedores" => "Ranking de Vendedores BD",
                "consultar_compras_y_proveedores" => "Compras y Proveedores BD",
                "consultar_pedidos_y_ventas" => "Pedidos y Cotizaciones BD",
                "consultar_inventario_y_productos" => "Catálogo y Saldos Almacén BD",
                "consultar_stock_critico" => "Stock Crítico BD",
                "consultar_documento_detalle" => "Detalle de Documento BD",
                "consultar_ficha_entidad" => "Ficha 360° Entidad BD",
                "consultar_operaciones_y_produccion" => "Producción, Guías y Mermas BD",
                "consultar_cobranzas_y_caja" => "Cobranzas, Créditos y Caja BD",
                "consultar_rentabilidad_y_margenes" => "Márgenes y Cotizaciones BD",
                "consultar_baja_rotacion_y_valorizacion" => "Valorización y Baja Rotación BD",
                "consultar_facturacion_electronica" => "Estado SUNAT / FE BD",
                "consultar_planilla_y_vacaciones_rh" => "Planillas, Préstamos y EPPs BD",
                "exportar_reporte_sql_completo" => "Exportador Masivo SQL BD",
                "consultar_marcacion_empleado" => "Marcaciones Biométricas BD",
                "obtener_resumen_asistencias_hoy" => "Asistencias del Día BD",
                "consultar_resumen_personal_y_asistencias" => "Personal y Asistencia BD",
                "consultar_fidelizacion_cliente" => "Reglas de Fidelización BD",
                "consultar_metricas_marketing" => "Métricas Marketing / Moodboard BD",
                "consultar_leads_recientes" => "Prospectos / Leads BD",
                "buscar_modulo_o_pantalla" => "Menú del Sistema",
                "generar_archivo_descargable" => "Generador de Documentos",
                "generar_grafico_interactivo" => "Visualizador de Gráficos",
                _ => funcName
            };
        }

        // La API key viaja en el header (no en la URL) para que no quede en logs ni en mensajes de excepción.
        private static async Task<(bool Ok, int StatusCode, string Body, string ErrorDetalle)> PostGeminiAsync(string endpoint, string apiKey, string jsonBody, int timeoutSegundos = 25)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSegundos));
            using var msg = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };
            msg.Headers.Add("x-goog-api-key", apiKey);

            try
            {
                using var resp = await _httpClient.SendAsync(msg, cts.Token);
                string body = await resp.Content.ReadAsStringAsync();
                return (resp.IsSuccessStatusCode, (int)resp.StatusCode, body, resp.IsSuccessStatusCode ? null : body);
            }
            catch (TaskCanceledException)
            {
                return (false, (int)HttpStatusCode.RequestTimeout, null, $"Timeout tras {timeoutSegundos}s esperando respuesta de Gemini API.");
            }
            catch (HttpRequestException ex)
            {
                return (false, (int)HttpStatusCode.ServiceUnavailable, null, $"Error de red contra Gemini API: {ex.Message}");
            }
        }

        private async Task<(bool Ok, string ModeloUsado, string ResponseBody)> EnviarConReintentoYFallbackAsync(
            string modeloPreferido,
            string apiKey,
            object systemInstruction,
            List<object> contents,
            object tools,
            int turno,
            string nivelThinking = "medium")
        {
            var candidatos = ObtenerModelosCandidatos(modeloPreferido);

            for (int idx = 0; idx < candidatos.Count; idx++)
            {
                string modeloPrueba = candidatos[idx];
                string endpointPrueba = $"https://generativelanguage.googleapis.com/v1beta/models/{modeloPrueba}:generateContent";
                var payloadDict = new Dictionary<string, object>
                {
                    ["system_instruction"] = systemInstruction,
                    ["contents"] = contents,
                    ["tools"] = tools,
                    ["generationConfig"] = ConstruirGenerationConfig(modeloPrueba, 8192, nivelThinking)
                };

                string modLower = modeloPrueba.ToLowerInvariant();
                if (modLower.StartsWith("gemini-3") || modLower.StartsWith("gemini-4"))
                {
                    // Decodificación restringida para validar enum y tipos de parámetros de herramientas
                    payloadDict["toolConfig"] = new
                    {
                        functionCallingConfig = new
                        {
                            mode = "VALIDATED"
                        }
                    };
                }

                string jsonBody = JsonConvert.SerializeObject(payloadDict);

                // Si hay más respaldos detrás, saltar rápido ante 503 sin perder tiempo reintentando el mismo pool saturado;
                // solo reintentar una vez en el último candidato disponible.
                bool esUltimoCandidato = idx == candidatos.Count - 1;
                int maxIntentosModelo = esUltimoCandidato ? 2 : 1;
                int timeoutModelo = esUltimoCandidato ? 28 : 18;
                for (int intento = 1; intento <= maxIntentosModelo; intento++)
                {
                    var res = await PostGeminiAsync(endpointPrueba, apiKey, jsonBody, timeoutSegundos: timeoutModelo);
                    if (res.Ok)
                    {
                        _cooldownModelos.TryRemove(modeloPrueba, out _);
                        return (true, modeloPrueba, res.Body);
                    }

                    System.Diagnostics.Trace.TraceWarning($"[Bowie Gemini HTTP {res.StatusCode}] Modelo={modeloPrueba}, Turno={turno}, Intento={intento}, Detalle={res.ErrorDetalle}");

                    if (intento < maxIntentosModelo && EsErrorTransitorioReintento(res.StatusCode))
                    {
                        await Task.Delay(450);
                        continue;
                    }

                    if (!EsErrorElegibleFallback(res.StatusCode))
                    {
                        // Errores no recuperables cambiando de modelo (ej. 401/403 API key inválida)
                        return (false, modeloPrueba, null);
                    }

                    RegistrarCooldownModelo(modeloPrueba, res.StatusCode);
                    break;
                }
            }

            return (false, modeloPreferido, null);
        }

        private static async Task NotificarProgresoAsync(AgentQueryRequest req, string paso)
        {
            if (req?.OnProgressAsync == null || string.IsNullOrWhiteSpace(paso)) return;
            try
            {
                await req.OnProgressAsync(paso);
            }
            catch { }
        }

        public async Task<AgentQueryResponse> ProcesarConsultaAsync(AgentQueryRequest request)
        {
            var response = new AgentQueryResponse();

            try
            {
                if (request == null || !request.EsAdministrador)
                {
                    response.Success = false;
                    response.ErrorMessage = "Acceso restringido: BOWIE es de uso exclusivo para usuarios con rol de Administrador.";
                    response.RespuestaMarkdown = "⛔ Acceso restringido: BOWIE es de uso exclusivo para usuarios con rol de Administrador.";
                    return response;
                }

                if (TieneApiKeyConfigurada())
                {
                    // Ejecución Agéntica vía Gemini API con Function Calling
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

        #region Motor Agéntico Gemini (Function Calling)

        private async Task<AgentQueryResponse> ProcesarConGeminiAsync(AgentQueryRequest request)
        {
            string apiKey = ObtenerApiKey();
            string model = ObtenerModeloActivo();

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

            // Si hay historial previo de la conversación, agregarlo alternado (hasta 14 mensajes)
            if (request.Historial != null && request.Historial.Count > 0)
            {
                var ultimos = request.Historial.TakeLast(14);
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
            var fuentesConsultadas = new List<string>();
            var resultadosEjecutados = new List<(string FuncName, string ResultJson)>();

            int maxTurnos = 6;
            int turno = 0;
            string modeloActivoEnTurnos = model;
            string nivelThinking = DeterminarNivelThinking(request);

            while (turno < maxTurnos)
            {
                turno++;
                await NotificarProgresoAsync(request, turno == 1
                    ? "Analizando tu consulta y seleccionando fuentes..."
                    : "Cruzando información y redactando análisis...");

                var apiCall = await EnviarConReintentoYFallbackAsync(
                    modeloActivoEnTurnos,
                    apiKey,
                    systemInstruction,
                    contents,
                    tools,
                    turno,
                    nivelThinking);

                if (!apiCall.Ok)
                {
                    if (turno == 1 && resultadosEjecutados.Count == 0)
                    {
                        var localResp = await ProcesarConMotorLocalAsync(request);
                        localResp.ArchivoDescarga = archivoGenerado;
                        localResp.Grafico = graficoGenerado;
                        return localResp;
                    }

                    // Error en turno posterior después de haber ejecutado herramientas: salir a formateo real de datos obtenidos
                    break;
                }

                modeloActivoEnTurnos = apiCall.ModeloUsado;
                string respContent = apiCall.ResponseBody;

                var jObj = JObject.Parse(respContent);
                var candidate = jObj["candidates"]?[0];
                var candidateParts = candidate?["content"]?["parts"] as JArray;

                // 1. Inspeccionar todas las partes por si Gemini envía texto + functionCall o múltiples functionCalls en paralelo
                var functionCallParts = candidateParts?
                    .Where(p => p?["functionCall"] != null)
                    .ToList();

                if (functionCallParts != null && functionCallParts.Count > 0)
                {
                    var modelPartsObj = candidateParts.ToObject<List<object>>();
                    var responseParts = new List<object>();

                    foreach (var fcPart in functionCallParts)
                    {
                        string funcName = fcPart["functionCall"]["name"]?.ToString();
                        var funcArgs = fcPart["functionCall"]["args"] as JObject;

                        string etiquetaFuente = ObtenerEtiquetaFuente(funcName);
                        await NotificarProgresoAsync(request, $"Consultando {etiquetaFuente}...");

                        // Ejecutar la herramienta en SQL Server / Negocio del ERP o generación de archivo / gráfico
                        string toolResultJson = EjecutarHerramientaInterna(funcName, funcArgs, request, out var docItem, out var chartItem);
                        resultadosEjecutados.Add((funcName, toolResultJson));

                        if (!string.IsNullOrWhiteSpace(etiquetaFuente) && !fuentesConsultadas.Contains(etiquetaFuente))
                        {
                            fuentesConsultadas.Add(etiquetaFuente);
                        }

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

                        responseParts.Add(new
                        {
                            functionResponse = new
                            {
                                name = funcName,
                                response = responseObj
                            }
                        });
                    }

                    // Enviar todas las llamadas del modelo y todas sus respuestas de vuelta en el historial
                    contents.Add(new
                    {
                        role = "model",
                        parts = modelPartsObj
                    });

                    contents.Add(new
                    {
                        role = "user", // En Gemini API REST v1beta el rol para functionResponse DEBE ser "user"
                        parts = responseParts.ToArray()
                    });

                    // Continuar al siguiente turno para que Gemini formule la respuesta final o llame otra herramienta
                    continue;
                }

                // 2. Respuesta directa de Gemini
                string directText = ExtraerTextoDeCandidato(candidate);
                if (!string.IsNullOrWhiteSpace(directText))
                {
                    var finalResp = ExtraerAccionesDeRespuesta(directText, true, archivoGenerado, graficoGenerado);
                    finalResp.ModeloUsado = modeloActivoEnTurnos;
                    finalResp.FuentesConsultadas = fuentesConsultadas;
                    return finalResp;
                }

                string finishReason = candidate?["finishReason"]?.ToString();
                if (!string.IsNullOrWhiteSpace(finishReason))
                {
                    System.Diagnostics.Trace.TraceWarning($"[Bowie Gemini sin texto] Modelo={modeloActivoEnTurnos}, finishReason={finishReason}");
                }
                break;
            }

            // Si se completó el flujo y se generó un archivo descargable
            if (archivoGenerado != null)
            {
                var docResp = ExtraerAccionesDeRespuesta($"Listo, he generado tu archivo **{archivoGenerado.Tipo}** (**{archivoGenerado.Nombre}**). Puedes descargarlo directamente mediante la tarjeta adjunta a continuación.", true, archivoGenerado, graficoGenerado);
                docResp.ModeloUsado = modeloActivoEnTurnos;
                docResp.FuentesConsultadas = fuentesConsultadas;
                return docResp;
            }

            // Si no hubo texto final pero se ejecutaron una o más herramientas reales, sintetizar desde los datos devueltos sin inventar
            if (resultadosEjecutados.Count > 0)
            {
                var sbFallbackTools = new StringBuilder();
                foreach (var execItem in resultadosEjecutados)
                {
                    string formatted = FormatearResultadoHerramientaFallback(execItem.FuncName, execItem.ResultJson, request);
                    if (!string.IsNullOrWhiteSpace(formatted))
                    {
                        if (sbFallbackTools.Length > 0) sbFallbackTools.AppendLine("\n\n---\n");
                        sbFallbackTools.Append(formatted.Trim());
                    }
                }
                if (sbFallbackTools.Length > 0)
                {
                    var toolFbResp = ExtraerAccionesDeRespuesta(sbFallbackTools.ToString(), true, archivoGenerado, graficoGenerado);
                    toolFbResp.ModeloUsado = modeloActivoEnTurnos;
                    toolFbResp.FuentesConsultadas = fuentesConsultadas;
                    return toolFbResp;
                }
            }

            var fallbackLocalDef = await ProcesarConMotorLocalAsync(request);
            fallbackLocalDef.ArchivoDescarga = archivoGenerado;
            fallbackLocalDef.Grafico = graficoGenerado;
            if (fuentesConsultadas.Count > 0) fallbackLocalDef.FuentesConsultadas = fuentesConsultadas;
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
                if (p?["thought"]?.Value<bool>() == true) continue;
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

        private static bool IntentarExtraerNumeroCeldaExcel(object rawVal, string formattedText, out decimal valor)
        {
            valor = 0m;
            if (rawVal != null && rawVal != DBNull.Value)
            {
                if (rawVal is decimal d) { valor = d; return true; }
                if (rawVal is double dbl && !double.IsNaN(dbl) && !double.IsInfinity(dbl)) { valor = Convert.ToDecimal(dbl); return true; }
                if (rawVal is float flt && !float.IsNaN(flt) && !float.IsInfinity(flt)) { valor = Convert.ToDecimal(flt); return true; }
                if (rawVal is int || rawVal is long || rawVal is short) { valor = Convert.ToDecimal(rawVal); return true; }
            }
            if (string.IsNullOrWhiteSpace(formattedText)) return false;
            string clean = formattedText.Trim()
                .Replace("S/", "", StringComparison.OrdinalIgnoreCase)
                .Replace("PEN", "", StringComparison.OrdinalIgnoreCase)
                .Replace("USD", "", StringComparison.OrdinalIgnoreCase)
                .Replace("$", "")
                .Replace("%", "")
                .Replace(" ", "");
            return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out valor)
                || decimal.TryParse(clean, NumberStyles.Any, new CultureInfo("es-PE"), out valor);
        }

        private string ExtraerContenidoExcel(string base64Data, string nombre)
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(base64Data);
                using var ms = new MemoryStream(bytes);
                using var package = new ExcelPackage(ms);

                var sb = new StringBuilder();
                const int maxCharsTotal = 32000;
                bool huboTruncamiento = false;

                foreach (var ws in package.Workbook.Worksheets)
                {
                    int totalRows = ws.Dimension?.Rows ?? 0;
                    int totalCols = ws.Dimension?.Columns ?? 0;
                    sb.AppendLine($"### Hoja: '{ws.Name}' (Total real: {totalRows} filas x {totalCols} columnas)");
                    if (ws.Dimension == null || totalRows == 0 || totalCols == 0) continue;

                    // 1. Detectar fila de encabezados (primera fila con >= 2 celdas o la fila 1) y perfilar el 100% de filas en servidor
                    int colsPerfil = Math.Min(totalCols, 40);
                    var headers = new string[colsPerfil + 1];
                    var numCount = new int[colsPerfil + 1];
                    var numSum = new decimal[colsPerfil + 1];
                    var numMin = new decimal[colsPerfil + 1];
                    var numMax = new decimal[colsPerfil + 1];
                    var catCounts = new Dictionary<string, int>[colsPerfil + 1];
                    for (int c = 1; c <= colsPerfil; c++)
                    {
                        string h = ws.Cells[1, c].Text?.Trim();
                        headers[c] = string.IsNullOrWhiteSpace(h) ? $"Columna_{c}" : h;
                        numMin[c] = decimal.MaxValue;
                        numMax[c] = decimal.MinValue;
                        catCounts[c] = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    }

                    int filasDatosNoVacias = 0;
                    for (int r = 2; r <= totalRows; r++)
                    {
                        bool filaTieneDato = false;
                        for (int c = 1; c <= colsPerfil; c++)
                        {
                            var cell = ws.Cells[r, c];
                            string txt = cell.Text?.Trim() ?? "";
                            object val = cell.Value;
                            if (!string.IsNullOrWhiteSpace(txt) || val != null) filaTieneDato = true;
                            if (string.IsNullOrWhiteSpace(txt) && val == null) continue;

                            if (IntentarExtraerNumeroCeldaExcel(val, txt, out decimal numVal))
                            {
                                // Evitar promediar códigos/RUC largos si son textos o > 10 dígitos enteros sin decimales
                                bool pareceIdentificadorTexto = val is string && Math.Abs(numVal) >= 10000000m && numVal == Math.Truncate(numVal);
                                if (!pareceIdentificadorTexto)
                                {
                                    numCount[c]++;
                                    numSum[c] += numVal;
                                    if (numVal < numMin[c]) numMin[c] = numVal;
                                    if (numVal > numMax[c]) numMax[c] = numVal;
                                }
                            }
                            else if (txt.Length <= 45 && catCounts[c].Count <= 30)
                            {
                                catCounts[c][txt] = catCounts[c].TryGetValue(txt, out int curCnt) ? curCnt + 1 : 1;
                            }
                        }
                        if (filaTieneDato) filasDatosNoVacias++;
                    }

                    sb.AppendLine($"[PERFIL ESTADÍSTICO EXACTO DEL 100% DE FILAS DE '{ws.Name}' (calculado en servidor con EPPlus, sin truncar)]");
                    sb.AppendLine($"- Filas de datos con contenido (excluyendo fila 1 de encabezado): {filasDatosNoVacias}");
                    bool tuvoMetricasNumericas = false;
                    for (int c = 1; c <= colsPerfil; c++)
                    {
                        if (numCount[c] >= 1 && (numCount[c] >= filasDatosNoVacias * 0.3m || numCount[c] >= 3))
                        {
                            tuvoMetricasNumericas = true;
                            decimal prom = Math.Round(numSum[c] / numCount[c], 4);
                            sb.AppendLine($"  * Columna '{headers[c]}': N={numCount[c]} | SumaExacta={numSum[c]:N2} | Promedio={prom:N2} | Mín={numMin[c]:N2} | Máx={numMax[c]:N2}");
                        }
                    }
                    if (!tuvoMetricasNumericas)
                    {
                        sb.AppendLine("  * (No se detectaron columnas numéricas acumulables principales en esta hoja.)");
                    }

                    int catsReportadas = 0;
                    for (int c = 1; c <= colsPerfil && catsReportadas < 4; c++)
                    {
                        if (numCount[c] == 0 && catCounts[c].Count >= 2 && catCounts[c].Count <= 20)
                        {
                            catsReportadas++;
                            var topCats = catCounts[c].OrderByDescending(kv => kv.Value).Take(8)
                                .Select(kv => $"{kv.Key}: {kv.Value}");
                            sb.AppendLine($"  * Distribución '{headers[c]}': {string.Join(" | ", topCats)}");
                        }
                    }

                    // 2. Vista previa de filas reales (primeras filas + últimas 10 si excede el tope)
                    int maxCols = Math.Min(totalCols, 30);
                    int maxRowsPreview = Math.Min(totalRows, 180);
                    if (totalRows > maxRowsPreview || totalCols > maxCols) huboTruncamiento = true;

                    sb.AppendLine("[VISTA PREVIA DE FILAS]");
                    int rowsLeidas = 0;
                    for (int r = 1; r <= maxRowsPreview; r++)
                    {
                        var rowVals = new List<string>(maxCols);
                        for (int c = 1; c <= maxCols; c++)
                        {
                            rowVals.Add(ws.Cells[r, c].Text?.Trim() ?? "");
                        }
                        string line = string.Join(" | ", rowVals);
                        if (sb.Length + line.Length > maxCharsTotal)
                        {
                            huboTruncamiento = true;
                            break;
                        }
                        sb.AppendLine(line);
                        rowsLeidas++;
                    }

                    if (totalRows > rowsLeidas && totalRows - rowsLeidas > 0)
                    {
                        int inicioCola = Math.Max(rowsLeidas + 1, totalRows - 9);
                        if (sb.Length + 600 < maxCharsTotal)
                        {
                            sb.AppendLine($"... [Se omitieron filas intermedias {rowsLeidas + 1}..{inicioCola - 1}; totales globales reales arriba en PERFIL ESTADÍSTICO EXACTO] ...");
                            for (int r = inicioCola; r <= totalRows; r++)
                            {
                                var rowVals = new List<string>(maxCols);
                                for (int c = 1; c <= maxCols; c++)
                                {
                                    rowVals.Add(ws.Cells[r, c].Text?.Trim() ?? "");
                                }
                                string line = string.Join(" | ", rowVals);
                                if (sb.Length + line.Length > maxCharsTotal) break;
                                sb.AppendLine(line);
                            }
                        }
                        sb.AppendLine($"[NOTA DE VISTA PREVIA: Detalle individual mostrado parcialmente ({rowsLeidas} primeras + cola); los totales globales y conteos del PERFIL ESTADÍSTICO SÍ cubren el 100% de las {totalRows} filas reales. No inventes nombres ni valores de filas individuales no mostradas.]");
                    }
                    sb.AppendLine();
                }

                if (huboTruncamiento)
                {
                    sb.AppendLine("[NOTA DE INTEGRIDAD EXCEL: Puedes reportar con total certeza las sumas, promedios, mínimos, máximos y conteos del bloque PERFIL ESTADÍSTICO EXACTO porque fueron calculados en C# sobre el 100% de filas del archivo.]");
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
                    var token = JToken.Parse(toolResultJson);
                    var lista = token is JObject jo && jo["marcaciones"] is JArray arr
                        ? arr.ToObject<List<JObject>>()
                        : token as JArray != null ? token.ToObject<List<JObject>>() : null;

                    if (lista != null && lista.Count > 0)
                    {
                        var first = lista[0];
                        string emp = first["empleado"]?.ToString() ?? "Colaborador";
                        string toques = first["toques"]?.ToString() ?? "-";
                        string hn = first["horasNormales"]?.ToString() ?? "00.00";
                        string tard = first["tardanza"]?.ToString() ?? "00.00";
                        bool inc = first["esIncompleta"]?.ToObject<bool>() ?? false;
                        string estado = inc ? "Incompleta ⚠️" : "Completa";

                        return $"**Marcación de {emp} ({first["fecha"]}):**\n- Estado: **{estado}**\n- Toques: `{toques}`\n- Horas Normales: **{hn}** | Tardanza: **{tard}**";
                    }
                    return "No se encontraron marcaciones registradas para el criterio indicado.";
                }

                if (funcName == "consultar_fidelizacion_cliente")
                {
                    var data = JObject.Parse(toolResultJson);
                    if (data["error"] != null) return data["error"].ToString();
                    if (data["mensaje"] != null && data["tier"] == null) return data["mensaje"].ToString();

                    string cli = data["razon_social"]?.ToString() ?? data["cliente"]?.ToString() ?? "Cliente";
                    string tier = data["tier"]?.ToString() ?? "-";
                    string beneficio = data["beneficio"]?.ToString() ?? "-";
                    decimal compras = data["totalComprasAnuales"]?.Value<decimal>() ?? 0m;
                    return $"**Fidelización de {cli}:**\n- Nivel: **{tier}**\n- Compras 12m: **S/ {compras:N2}**\n- Detalle: {beneficio}";
                }

                if (funcName == "consultar_ventas_y_facturacion")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    return $"**Facturación Neta ({d["mesNombre"]} {d["anio"]}):**\n- Mes: **S/ {(d["totalMesPEN"]?.Value<decimal>() ?? 0m):N2}** ({d["comprobantesMes"]} comprobantes)\n- Acumulado Anual: **S/ {(d["totalAnioPEN"]?.Value<decimal>() ?? 0m):N2}** ({d["comprobantesAnio"]} comprobantes)\n\n👉 [Ver Comprobantes](comprobante/index)";
                }

                if (funcName == "consultar_ranking_clientes")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    var arr = d["topClientes"] as JArray;
                    if (arr == null || arr.Count == 0) return $"No se encontraron clientes facturados para el año {d["anio"]}.";
                    var sb = new StringBuilder($"**Top Clientes ({d["anio"]}):**\n");
                    int i = 1;
                    foreach (var c in arr)
                    {
                        sb.AppendLine($"{i++}. **{c["cliente"]}** *(Doc: {c["documento"]})* ➔ **S/ {(c["montoPEN"]?.Value<decimal>() ?? 0m):N2}** ({c["comprobantes"]} docs)");
                    }
                    return sb.ToString();
                }

                if (funcName == "consultar_ranking_vendedores")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    var arr = d["topVendedores"] as JArray;
                    if (arr == null || arr.Count == 0) return $"No se encontraron ventas por vendedor para el año {d["anio"]}.";
                    var sb = new StringBuilder($"**Top Asesores Comerciales ({d["anio"]}):**\n");
                    int i = 1;
                    foreach (var v in arr)
                    {
                        sb.AppendLine($"{i++}. **{v["vendedor"]}** ➔ **S/ {(v["montoTotalPEN"]?.Value<decimal>() ?? 0m):N2}** ({v["ventasCerradas"]} docs)");
                    }
                    return sb.ToString();
                }

                if (funcName == "consultar_compras_y_proveedores")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    return $"**Compras y Proveedores ({d["anio"]}):**\n- Órdenes emitidas: **{d["totalOrdenesCompra"]}** por **S/ {(d["montoTotalComprasPEN"]?.Value<decimal>() ?? 0m):N2}**\n\n👉 [Ver Órdenes de Compra](ordenCompra/index)";
                }

                if (funcName == "consultar_inventario_y_productos")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    var arr = d["articulos"] as JArray;
                    if (arr == null || arr.Count == 0) return $"No se encontraron productos activos que coincidan con **'{d["terminoBuscado"]}'** en el catálogo.";
                    var sb = new StringBuilder($"**Productos encontrados para '{d["terminoBuscado"]}':**\n");
                    foreach (var a in arr)
                    {
                        sb.AppendLine($"- **[{a["codigo"]}]** {a["descripcion"]} ➔ Stock: **{a["stockActual"]}** *({a["detalleAlmacenes"]})*");
                    }
                    return sb.ToString();
                }

                if (funcName == "consultar_stock_critico")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    var arr = d["articulosCriticos"] as JArray;
                    if (arr == null || arr.Count == 0) return "No se detectaron artículos comerciales con stock crítico (<= 0).";
                    var sb = new StringBuilder($"**Artículos con Stock Crítico / Agotado (Total universo: {d["totalProductosCriticosEnCatalogo"]}):**\n");
                    foreach (var a in arr)
                    {
                        sb.AppendLine($"- **[{a["codigo"]}]** {a["descripcion"]} ➔ **Stock: {a["stockActual"]}**");
                    }
                    return sb.ToString();
                }

                if (funcName == "consultar_pedidos_y_ventas")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    return $"**{d["tipoConsulta"]}:**\n- Registros encontrados: **{d["totalRegistros"]}**\n- Monto acumulado: **S/ {(d["montoTotalPEN"]?.Value<decimal>() ?? 0m):N2}**";
                }

                if (funcName == "consultar_documento_detalle"
                    || funcName == "consultar_operaciones_y_produccion"
                    || funcName == "consultar_cobranzas_y_caja"
                    || funcName == "consultar_rentabilidad_y_margenes"
                    || funcName == "consultar_baja_rotacion_y_valorizacion"
                    || funcName == "consultar_facturacion_electronica"
                    || funcName == "consultar_planilla_y_vacaciones_rh"
                    || funcName == "exportar_reporte_sql_completo")
                {
                    var d = JObject.Parse(toolResultJson);
                    if (d["error"] != null) return d["error"].ToString();
                    if (d["mensaje"] != null) return d["mensaje"].ToString();
                    if (funcName == "consultar_cobranzas_y_caja")
                    {
                        return $"**Cuentas por Cobrar a Crédito:** **{d["totalDocumentosCreditoPendientes"]}** documentos pendientes | Saldo por cobrar: **S/ {(d["saldoTotalCreditoPendientePEN"]?.Value<decimal>() ?? 0m):N2}**.";
                    }
                    if (funcName == "consultar_facturacion_electronica")
                    {
                        return $"**Estado SUNAT ({d["anio"]}):** **{d["documentosConAlerta"]}** comprobantes requieren atención o seguimiento electrónico.";
                    }
                    if (funcName == "exportar_reporte_sql_completo" && d["archivoGenerado"]?.Value<bool>() == true)
                    {
                        return $"Reporte **{d["tipoReporte"]}** generado con **{d["totalFilasExportadas"]}** filas reales de BD (**{d["nombreArchivo"]}**).";
                    }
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
            int periodoActivo = ResolverAnio(null, req);
            string alcanceAcceso = req.EsAdministrador
                ? @"ACCESO EJECUTIVO Y AUTORIZACIÓN PLENA:
- Eres el copiloto analítico exclusivo de los ADMINISTRADORES del sistema ERP-Arco (roles S0001, S0002, 00020).
- Cuentas con acceso autorizado para analizar y reportar métricas reales de: Ventas y Facturación, Márgenes y Cotizaciones, Tesorería/Cobranzas/Notas de Crédito/Detracciones, Ficha 360° de Clientes y Proveedores, Ranking de Clientes y Vendedores, Compras y Proveedores, Pedidos, Detalle de Documentos (Comprobantes, NC, Guías, Cotizaciones, Pedidos y OC), Facturación Electrónica SUNAT, Inventarios (Saldos, Críticos, Valorización y Baja Rotación), Operaciones (Producción, Guías de Remisión, Consumos Internos y Mermas), Capital Humano (Personal, Marcaciones, Planillas, Préstamos y EPPs) y Marketing (Leads y Visitas Moodboard)."
                : $@"ACCESO CONTROLADO POR ROL:
- El usuario tiene acceso mediante su rol ({req.RolNombre ?? "Usuario"}) a módulos específicos de ERP-Arco.
- Solo puedes consultar y mostrar información de los módulos autorizados a su perfil. Si una herramienta devuelve acceso restringido, indícalo con claridad sin inventar cifras.";

            return $@"Eres BOWIE, Copiloto Agéntico e Inteligencia de Negocios de ERP-Arco (SIGANET 6) para Grupo Arco.
Fecha actual del sistema: {DateTime.Today:dd/MM/yyyy} (Año calendario: {DateTime.Today.Year}, Mes actual: {DateTime.Today.Month}).
Año/Periodo activo en la barra superior del usuario: {periodoActivo} | Sede activa del usuario: '{req.SedeNombre ?? "Sede Central"}' (EmpresaSedeId: {req.EmpresaSedeId}) | Empresa: '{req.EmpresaNombre ?? "Grupo Arco"}'.
Catálogo oficial de Sedes activas (`sedeId`): `1` = SEDE CENTRAL, `2` = SEDE ILO (omitir `sedeId` o enviar `0` consulta consolidado Grupo Arco).
Usuario activo: {req.UsuarioNombre ?? "Usuario"} (Rol: {req.RolNombre ?? "Colaborador"}).
Pantalla actual: '{req.ModuloActual ?? "Inicio"}' (Ruta: {req.RutaActual ?? "/"}).

{alcanceAcceso}

REGLA CERO DE VERACIDAD Y ANTI-ALUCINACIÓN (OBLIGATORIA E INQUEBRANTABLE):
1. NUNCA inventes, supongas ni completes nombres de empresas/clientes/proveedores, nombres de personas/colaboradores/vendedores, RUCs, DNIs, códigos de producto, números de comprobante/pedido/OC/guía/NC, fechas ni montos monetarios.
2. Toda entidad y cifra numérica que reportes DEBE provenir literalmente de:
   - Una herramienta de base de datos ejecutada en este turno o en el historial real de la conversación, o
   - Un archivo/imagen adjunto enviado por el usuario.
3. PROHIBIDO usar datos ficticios de relleno o 'ejemplos ilustrativos' con nombres o cifras inventadas como si fueran de la empresa.
4. Si una herramienta devuelve lista vacía, `totalCoincidencias == 0`, `sinDatos == true`, o `encontrado == false`:
   - Infórmalo de frente y con transparencia sin maquillar ni estimar.
   - Si devuelve `multiplesCoincidencias == true` (en documentos, clientes o productos), **NO elijas arbitrariamente uno**: muestra las opciones exactas devueltas (serie-número, RUC, razón social o código) para que el usuario confirme cuál necesita.
5. Si alguna herramienta reporta alertas de integridad (`avisoTruncamiento`, `docsUsdSinTcOrigen > 0`, `skusSinCostoMensual > 0`, `productosSinCostoMensual`), DEBES declarar esa precisión/salvedad brevemente al pie de tu respuesta (transparencia contable).
6. Si el usuario solicita datos de un módulo o tabla sin herramienta SQL directa (por ejemplo: movimientos en tiempo real dentro de extractos bancarios o asientos contables):
   - Declara explícitamente que no cuentas con consulta directa a esa tabla para ese detalle, NUNCA inventes importes, y proporciona el enlace Markdown a la pantalla del ERP.
7. En archivos Excel extensos: si existe el bloque `PERFIL ESTADÍSTICO EXACTO DEL 100% DE FILAS`, sus sumas, promedios, mínimos, máximos y conteos SÍ corresponden al 100% del archivo; nunca inventes valores de filas individuales omitidas en la vista previa.

GLOSARIO CONTABLE Y CRITERIOS OFICIALES DEL ERP-ARCO (MÁXIMA EXACTITUD):
- **Facturación Neta (`consultar_ventas_y_facturacion`, `consultar_ranking_*`):** suma comprobantes emitidos (incluye IGV) MENOS Notas de Crédito activas del mismo alcance, convertidos a PEN (`monto_tc` o `dbo.tipo_camb_dia`).
- **Márgenes y Rentabilidad (`consultar_rentabilidad_y_margenes`):** usa Valor Venta NETO **sin IGV** (menos NC de valor/devolución) cruzado con costo promedio mensual ponderado en `dbo.mov_alm_s_con`.
- **Almacenes y Stock:** distingue stock comercial vendible (`es_venta = 'S'`: `ALMACEN ASESOR`, `ALMACEN ILO`, `ALMACEN MDB SI`) de almacenes no comerciales (`es_venta = 'N'`: `ALMACEN SURGE`).
- **Alcance de consultas y seguimiento:** por defecto, `anio` toma el periodo activo ({periodoActivo}); omitir `sedeId` consulta todo Grupo Arco, mientras que si piden 'esta sede', 'mi sede', 'Central' o 'Ilo' DEBES pasar `sedeId` (`1` o `2`). En preguntas de seguimiento (*'¿y el mes pasado?'*, *'¿y de esa sede?'*), mantén explícitamente la misma `sedeId`, año o rango del turno anterior. Si la herramienta devuelve `filtroAplicado`, cita siempre el alcance exacto (periodo/fechas, sede y moneda) en tu respuesta.

PROFUNDIDAD Y EXTENSIÓN ADAPTATIVA SEGÚN CONTEXTO:
- Consulta rápida o saludo puntual: responde directo, claro y preciso.
- Si piden un día, semana o rango puntual (*'hoy'*, *'ayer'*, *'esta semana'*, *'últimos 7 días'*, *'del 1 al 15'*), usa `fechaDesde` / `fechaHasta` (`yyyy-MM-dd`) en las herramientas que lo soportan.
- Consulta analítica, comparativa, de auditoría, Ficha 360° de cliente o diagnóstico de adjuntos:
  * Entrega una respuesta **extensa, ejecutiva, bien estructurada y profunda** usando Markdown rico (`##`/`###`, tablas comparativas `| Columna | ... |`, variaciones %, participaciones y tickets promedio).
  * Para listados masivos (>30 registros) en Excel o PDF, usa `exportar_reporte_sql_completo`.

CONSULTAS DE NEGOCIO Y HERRAMIENTAS DISPONIBLES (PROHIBIDO DERIVAR SIN CONSULTAR PRIMERO):
- Ante cualquier consulta de datos de la empresa, DEBES invocar INMEDIATAMENTE las herramientas correspondientes:
  - `consultar_ventas_y_facturacion`: facturación neta mensual, anual o por rango diario/semanal (`fechaDesde`/`fechaHasta`), comparativo vs periodo anterior y año anterior YTD, desglose por tipo de comprobante y sede (`sedeId`).
  - `consultar_ficha_entidad`: radiografía 360° de un cliente o proveedor (por RUC, DNI o nombre): ventas netas período y 12M, deuda crédito pendiente/vencida, cotizaciones/pedidos abiertos, órdenes de compra y elegibilidad de fidelización/catálogo.
  - `consultar_rentabilidad_y_margenes`: margen bruto y utilidad real por producto (cruce neto sin IGV vs costo mensual en `dbo.mov_alm_s_con`), SKUs sin costo y embudo de cotizaciones.
  - `consultar_cobranzas_y_caja`: cuentas por cobrar a crédito pendientes/vencidas por antigüedad (0-30, 31-60, 61-90, >90 días), top deudores, notas de crédito, detracciones, medios de pago y cuentas bancarias.
  - `consultar_facturacion_electronica`: estado SUNAT de comprobantes electrónicos y detalle de documentos con alerta en el año, mes o rango indicado.
  - `consultar_ranking_clientes` / `consultar_ranking_vendedores`: rankings NETOS (descontando Notas de Crédito) por año, mes, rango `fechaDesde`/`fechaHasta` y `sedeId`.
  - `consultar_pedidos_y_ventas`: pedidos de venta activos, cotizaciones abiertas, ventas facturadas o pedidos de compra internos con filtro de `sedeId` y fechas.
  - `consultar_compras_y_proveedores`: órdenes de compra PEN/USD (con `tipo_cambio` real), serie mensual y ranking de proveedores por año/rango y sede.
  - `consultar_documento_detalle`: búsqueda puntual de Comprobante, Nota de Crédito, Guía de Remisión, Cotización, Pedido u Orden de Compra (detecta `multiplesCoincidencias` sin adivinar).
  - `consultar_inventario_y_productos`: búsqueda exacta o multi-palabra con total real de coincidencias y separación de stock comercial (`es_venta = 'S'`) vs almacenes internos (`es_venta = 'N'`).
  - `consultar_stock_critico` / `consultar_baja_rotacion_y_valorizacion`: productos agotados (<= 0) y capital inmovilizado/valorización por sede/almacén.
  - `consultar_operaciones_y_produccion`: órdenes de producción, guías de remisión emitidas, consumos internos y mermas por rango de fechas o mes y sede.
  - `consultar_resumen_personal_y_asistencias` / `obtener_resumen_asistencias_hoy` / `consultar_marcacion_empleado` / `consultar_planilla_y_vacaciones_rh`: asistencias biométricas, tardanzas, HE, planillas, préstamos, EPPs y vacaciones.
  - `consultar_fidelizacion_cliente` / `consultar_metricas_marketing` / `consultar_leads_recientes`: reglas de catálogo, leads y Showroom / Moodboard (filtrables por `sedeId`).
  - `exportar_reporte_sql_completo`: exportación directa masiva desde SQL Server hasta 2,000 filas reales en Excel o PDF.

CAPACIDAD DE GENERACIÓN DE ARCHIVOS Y GRÁFICOS:
- Usa `exportar_reporte_sql_completo` para listados masivos SQL y `generar_archivo_descargable` para resúmenes ejecutivos redactados.
- Usa `generar_grafico_interactivo` (`doughnut`, `pie`, `bar`, `line`) pasando EXCLUSIVAMENTE valores reales devueltos en la sesión.

DIRECTIVAS ESTRICTAS DE ESTILO Y TONO:
- NUNCA menciones qué modelo o proveedor de IA utilizas ni te autopresentes al inicio ('Hola soy BOWIE...'). Ve directo al análisis.
- Si el usuario solo saluda, responde cordial y brevemente ('¡Hola, {req.UsuarioNombre ?? "Administrador"}! ¿En qué análisis o gestión del ERP te apoyo hoy?').
- Si te piden modificar registros maestros, comprobantes o stock desde el chat, aclara que BOWIE opera en solo lectura e indica la pantalla exacta del ERP.

DIRECTORIO OFICIAL DE RUTAS Y ENLACES (ANTI-404):
- Usa el formato `[Nombre de pantalla](controlador/index)` SIN prefijos de área (`rh/`, `mk/`, `vt/`, `iv/`, `cm/`, `mg/`, `ts/`, `pd/`, `as/`, `fe/`):
  * Marcaciones: [Marcaciones](marcacion/index) | Reloj Biométrico: [Reloj Marcador](reloj/index) | Vacaciones: [Vacaciones](regVacacion/index) | Préstamos: [Préstamos](prestamo/index) | EPPs y Uniformes: [Control EPPs](entregaEpp/index)
  * Boletas: [Boletas de Pago](reporteBoleta/index) | Personal: [Personal](personal/index) | Planilla Horas: [Horas Laboradas](planillaHora/index) | Planilla Cálculo: [Cálculo de Planilla](planillaCalculo/index)
  * Gestión de Leads: [Gestión de Leads](lead/index) | Visitas Moodboard: [Visitas Moodboard](visitaMoodboard/index) | Segmentación: [Segmentación](segmentacion/index) | Entrega de Catálogos: [Entrega de Catálogos](entregaCatalogo/index)
  * Comprobantes: [Comprobantes](comprobante/index) | Docs Electrónicos SUNAT: [Documentos Emitidos FE](docEmitido/index) | Resumen Diario FE: [Resumen Diario FE](resumenDiario/index) | Márgenes: [Márgenes Unitarios](repoMargenUnitario/index)
  * Notas de Crédito: [Notas de Crédito](notaCredito/index) | Cotizaciones: [Cotizaciones](cotizacion/index) | Pedidos: [Pedidos](pedido/index) | Caja: [Caja](caja/index) | Cobranzas: [Cobranza](cajacobranza/index) | Cuentas Bancarias: [Cuentas Banco](cuentaBanco/index) | Detracciones: [Detracciones](detraccion/index)
  * Productos: [Productos](producto/index) | Consulta Saldos: [Consulta de Saldos](consultaSaldo/index) | Kardex: [Kardex Unidades](repoKardex/index) | Saldo Unidades: [Saldo Unidades](repoSaldo/index) | Saldo Valorizado: [Saldo Valorizado](repoSaldoVal/index) | Guías: [Guías de Remisión](guiaremi/index) | Consumo Interno: [Consumo Interno](consumoInt/index) | Control Mermas: [Control de Mermas](controlMerma/index)
  * Órdenes de Compra: [Órdenes de Compra](ordenCompra/index) | Pedidos de Compra: [Pedidos de Compra](pedidoCompra/index) | Proveedores: [Proveedores](proveedor/index) | Clientes: [Clientes](cliente/index)
  * Órdenes de Producción: [Órdenes de Producción](ordenProdu/index) | Calendario: [Calendario](calendario/index)

CONOCIMIENTO OPERATIVO DEL ERP-ARCO:
- Capital Humano: Reloj biométrico ATT2000.MDB; alertas amarillas = cantidad impar de toques; flujo planilla = Sincronizar Reloj -> Horas Laboradas -> Regularizaciones -> Cálculo Planilla -> Boletas.
- Marketing y Fidelización: Reglas dinámicas desde `dbo.entrega_catalogo_regla` (compras últimos 12 meses + recurrencia) consultables en tiempo real mediante `consultar_fidelizacion_cliente` o `consultar_ficha_entidad`.";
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
                            description = "Calcula el volumen real de compras en los últimos 12 meses, recurrencia y el nivel de fidelización vigente en dbo.entrega_catalogo_regla para determinar si le corresponde catálogo de regalo.",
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
                            description = "Obtiene un resumen consolidado de marcaciones de la última fecha biométrica: asistencias, puntualidad %, marcaciones incompletas (con nombres), tardanzas (con nombres) y faltas.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new { }
                            }
                        },
                        new
                        {
                            name = "generar_archivo_descargable",
                            description = "Genera un archivo real descargable (Excel .xlsx, PDF .pdf o Word .docx) con tablas de datos, reportes ejecutivos o resúmenes verificados por el usuario, dejándolo listo para descarga.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipoFormato = new { type = "STRING", @enum = new[] { "EXCEL", "PDF", "WORD" }, description = "Formato del archivo a generar." },
                                    nombreSugerido = new { type = "STRING", description = "Nombre descriptivo sugerido para el archivo sin espacios extra (ej: Reporte_Ventas_2026)." },
                                    titulo = new { type = "STRING", description = "Título principal que aparecerá como encabezado en el documento o reporte." },
                                    subtitulo = new { type = "STRING", description = "Subtítulo, período, filtros aplicados o información descriptiva secundaria." },
                                    columnas = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de nombres de columnas para la tabla.",
                                        items = new { type = "STRING" }
                                    },
                                    filas = new
                                    {
                                        type = "ARRAY",
                                        description = "Filas de datos reales obtenidos de herramientas. Cada fila es un array de strings.",
                                        items = new
                                        {
                                            type = "ARRAY",
                                            items = new { type = "STRING" }
                                        }
                                    },
                                    contenidoTexto = new { type = "STRING", description = "Texto libre, párrafos descriptivos, análisis o notas para documentos PDF o Word." }
                                },
                                required = new[] { "tipoFormato", "titulo" }
                            }
                        },
                        new
                        {
                            name = "generar_grafico_interactivo",
                            description = "Genera y renderiza un gráfico interactivo directamente en el chat usando EXCLUSIVAMENTE etiquetas y valores numéricos reales obtenidos previamente desde las herramientas.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipo = new { type = "STRING", @enum = new[] { "doughnut", "pie", "bar", "line" }, description = "Tipo de gráfico." },
                                    titulo = new { type = "STRING", description = "Título conciso y real del gráfico." },
                                    etiquetas = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de categorías o periodos reales.",
                                        items = new { type = "STRING" }
                                    },
                                    valores = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista de valores numéricos reales correspondientes a cada etiqueta en el mismo orden.",
                                        items = new { type = "NUMBER" }
                                    },
                                    colores = new
                                    {
                                        type = "ARRAY",
                                        description = "Lista opcional de colores hexadecimales (ej: ['#10b981', '#f59e0b', '#3b82f6', '#ef4444']).",
                                        items = new { type = "STRING" }
                                    },
                                    nota = new { type = "STRING", description = "Nota o subtítulo explicativo basado en el total real calculado." }
                                },
                                required = new[] { "tipo", "titulo", "etiquetas", "valores" }
                            }
                        },
                        new
                        {
                            name = "consultar_metricas_marketing",
                            description = "Consulta métricas consolidadas de marketing: volumen de prospectos (leads) por estado, facturación atribuida y embudo de visitas guiadas / showroom / moodboard.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_leads_recientes",
                            description = "Consulta la lista de prospectos/leads comerciales del módulo de marketing con filtro opcional por búsqueda, estado y sede.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    filtroTexto = new { type = "STRING", description = "Texto para buscar por nombre, documento, celular o código de lead" },
                                    estadoLead = new { type = "STRING", @enum = new[] { "TODOS", "NUEVO", "CALIFICADO", "COTIZANDO", "CONVERTIDO_CLIENTE", "DESCARTADO" }, description = "Filtro opcional por estado del lead." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_pedidos_y_ventas",
                            description = "Consulta pedidos de venta activos (pendientes de facturar), cotizaciones abiertas, ventas facturadas o pedidos de compra internos, con desglose por sede y filtro de fechas/cliente.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipo = new { type = "STRING", @enum = new[] { "PEDIDOS_ACTIVOS", "COTIZACIONES", "VENTAS_FACTURADAS", "PEDIDOS_COMPRA" }, description = "Tipo de consulta." },
                                    anio = new { type = "INTEGER", description = "Año opcional a consultar (por defecto periodo activo)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    cliente = new { type = "STRING", description = "Nombre o RUC/DNI del cliente o proveedor para filtrar (opcional)." },
                                    top = new { type = "INTEGER", description = "Cantidad de registros recientes a devolver (por defecto 10, máx 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_inventario_y_productos",
                            description = "Busca artículos en el catálogo activo (por código exacto, código referencial o múltiples palabras), reportando total real de coincidencias y stock separado entre almacenes comerciales (es_venta='S') y almacenes internos/no comerciales (es_venta='N').",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    termino = new { type = "STRING", description = "Palabras clave o código exacto del producto a buscar." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." }
                                },
                                required = new[] { "termino" }
                            }
                        },
                        new
                        {
                            name = "consultar_ventas_y_facturacion",
                            description = "Consulta facturación neta de la empresa (comprobantes emitidos menos notas de crédito): mes, año o rango exacto de fechas (fechaDesde/fechaHasta para hoy, ayer, esta semana o rango específico), comparativo vs periodo anterior y YTD, desglose por tipo de documento y participación por sede.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    mes = new { type = "INTEGER", description = "Número de mes (1-12). Por defecto el mes actual." },
                                    anio = new { type = "INTEGER", description = "Año a consultar (ej: 2026). Por defecto periodo activo." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio exacta (yyyy-MM-dd) para consultar hoy, semana o rango puntual." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin exacta (yyyy-MM-dd) para consultar hoy, semana o rango puntual." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_ranking_clientes",
                            description = "Consulta el ranking NETO de clientes con mayor facturación (comprobantes emitidos menos Notas de Crédito), documento, comprobantes, monto bruto/NC/neto PEN, ticket promedio, participación % y última compra.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (por defecto periodo activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    top = new { type = "INTEGER", description = "Cantidad de clientes a devolver (por defecto 10, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_ranking_vendedores",
                            description = "Consulta el ranking NETO de vendedores/asesores comerciales (descontando Notas de Crédito), ventas cerradas, ticket promedio, participación % y última venta.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (por defecto periodo activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    top = new { type = "INTEGER", description = "Cantidad de vendedores a devolver (por defecto 10, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_compras_y_proveedores",
                            description = "Consulta órdenes de compra emitidas (PEN y USD convertidos con tipo_cambio real), serie mensual y ranking de principales proveedores con participación %.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a consultar (por defecto periodo activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    top = new { type = "INTEGER", description = "Cantidad de proveedores a listar (por defecto 10, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_stock_critico",
                            description = "Consulta los productos activos con stock agotado (<= 0) incluyendo conteo total, desglose por sede y stock comercial vs total.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    top = new { type = "INTEGER", description = "Cantidad máxima de productos a listar (por defecto 15, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_resumen_personal_y_asistencias",
                            description = "Consulta el resumen general de colaboradores activos, marcaciones de la última fecha sincronizada, tardanzas, marcas incompletas y faltas.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new { }
                            }
                        },
                        new
                        {
                            name = "consultar_documento_detalle",
                            description = "Busca un documento específico por número o serie-número (Comprobante, Nota de Crédito, Guía de Remisión, Cotización, Pedido u Orden de Compra). Si hay varias coincidencias devuelve la lista para desambiguar; si es único devuelve cabecera e ítems.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    numeroDocumento = new { type = "STRING", description = "Número o código parcial/completo del documento (ej: 'F001-000123', 'NC01-000012', 'T001-000045', '0062919', 'OC-00015')." },
                                    tipoDocumento = new { type = "STRING", @enum = new[] { "TODOS", "COMPROBANTE", "NOTA_CREDITO", "GUIA_REMISION", "COTIZACION", "PEDIDO", "ORDEN_COMPRA" }, description = "Tipo específico de documento." }
                                },
                                required = new[] { "numeroDocumento" }
                            }
                        },
                        new
                        {
                            name = "consultar_ficha_entidad",
                            description = "Consulta la Ficha 360° integral de un Cliente o Proveedor por RUC, DNI o razón social: datos maestros, ventas netas del año y 12M, saldo crédito vencido/vigente, cotizaciones/pedidos abiertos, órdenes de compra y elegibilidad de catálogo.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    entidad = new { type = "STRING", description = "RUC, DNI o nombre/razón social del cliente o proveedor." },
                                    anio = new { type = "INTEGER", description = "Año opcional (por defecto periodo activo)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." }
                                },
                                required = new[] { "entidad" }
                            }
                        },
                        new
                        {
                            name = "consultar_operaciones_y_produccion",
                            description = "Consulta indicadores reales y registros recientes de Órdenes de Producción, Guías de Remisión emitidas, Salidas por Consumo Interno e Ingresos/Salidas por Merma, por mes, rango de fechas y sede.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12). Por defecto el mes actual." },
                                    anio = new { type = "INTEGER", description = "Año opcional (por defecto periodo activo)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo; omitir o 0 = Todas." },
                                    modulo = new { type = "STRING", @enum = new[] { "TODOS", "PRODUCCION", "GUIAS", "MERMAS_CONSUMO" }, description = "Submódulo operativo a consultar." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_cobranzas_y_caja",
                            description = "Consulta cuentas por cobrar a crédito pendientes/vencidas con antigüedad de cartera (0-30, 31-60, 61-90, >90 días), top clientes deudores, notas de crédito, detracciones, medios de pago y cuentas bancarias.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año para notas de crédito, detracciones y medios de pago (por defecto periodo activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12) para filtrar detracciones, NC y medios de pago." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd) para NC, detracciones y medios de pago." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd) para NC, detracciones y medios de pago." },
                                    cliente = new { type = "STRING", description = "Filtro opcional por RUC o razón social del cliente deudor." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId (ej: 1 Central, 2 Ilo)." },
                                    limite = new { type = "INTEGER", description = "Top deudores y documentos a devolver (por defecto 15, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_rentabilidad_y_margenes",
                            description = "Calcula ventas netas sin IGV vs costo unitario mensual real (dbo.mov_alm_s_con) para obtener margen bruto %, SKUs sin costo y embudo real de cotizaciones.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a analizar (por defecto año activo)." },
                                    mes = new { type = "INTEGER", description = "Mes a analizar (1-12, por defecto último mes con ventas/costos)." },
                                    grupo = new { type = "STRING", description = "Filtro opcional por grupo o familia de producto." },
                                    orden = new { type = "STRING", @enum = new[] { "MAYOR_MARGEN", "MENOR_MARGEN", "MAYOR_VENTA" }, description = "Criterio de ordenamiento." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." },
                                    top = new { type = "INTEGER", description = "Cantidad de productos (por defecto 15, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_baja_rotacion_y_valorizacion",
                            description = "Calcula la valorización estimada de inventario por almacén y lista productos con stock positivo sin salidas en el último mes contable activo (baja rotación / capital inmovilizado).",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." },
                                    familia = new { type = "STRING", description = "Filtro opcional por familia de producto." },
                                    soloSinMovimiento = new { type = "BOOLEAN", description = "Si true, prioriza productos sin ingresos ni salidas recientes." },
                                    top = new { type = "INTEGER", description = "Top artículos de baja rotación a devolver (por defecto 15, máximo 30)." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_facturacion_electronica",
                            description = "Consulta el estado SUNAT de comprobantes electrónicos emitidos y lista los documentos con alerta o pendientes de envío.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    anio = new { type = "INTEGER", description = "Año a verificar (por defecto año activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." }
                                }
                            }
                        },
                        new
                        {
                            name = "consultar_planilla_y_vacaciones_rh",
                            description = "Consulta indicadores ejecutivos de RRHH: procesos de planilla activos, préstamos al personal y cuotas vencidas, entregas/renovaciones de EPPs y uniformes (vencidos y próximos a 30 días), y registro de vacaciones.",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId." }
                                }
                            }
                        },
                        new
                        {
                            name = "exportar_reporte_sql_completo",
                            description = "Exporta masivamente datos reales directo desde SQL Server hacia un archivo Excel (.xlsx) o PDF (.pdf) descargable (hasta 2,000 filas sin truncar).",
                            parameters = new
                            {
                                type = "OBJECT",
                                properties = new
                                {
                                    tipoReporte = new { type = "STRING", @enum = new[] { "COBRANZAS_PENDIENTES", "STOCK_CRITICO", "BAJA_ROTACION", "VENTAS_DETALLE", "RANKING_CLIENTES", "FE_OBSERVADOS", "ORDENES_PRODUCCION", "MARGEN_PRODUCTOS" }, description = "Dataset a exportar." },
                                    tipoFormato = new { type = "STRING", @enum = new[] { "EXCEL", "PDF" }, description = "Formato de exportación." },
                                    anio = new { type = "INTEGER", description = "Año opcional (por defecto periodo activo)." },
                                    mes = new { type = "INTEGER", description = "Mes opcional (1-12)." },
                                    fechaDesde = new { type = "STRING", description = "Fecha inicio opcional (yyyy-MM-dd)." },
                                    fechaHasta = new { type = "STRING", description = "Fecha fin opcional (yyyy-MM-dd)." },
                                    sedeId = new { type = "INTEGER", description = "Opcional EmpresaSedeId: 1 = Sede Central, 2 = Sede Ilo." },
                                    top = new { type = "INTEGER", description = "Límite máximo de filas (por defecto 500, máximo 2000)." }
                                },
                                required = new[] { "tipoReporte" }
                            }
                        }
                    }
                }
            };
        }

        #endregion

        #region Ejecutor de Herramientas de Base de Datos y Negocio

        private static List<string> TokenizarTextoPermiso(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return new List<string>();
            string decomposed = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(ch));
            }
            return sb.ToString()
                .Split(new[] { ' ', '\t', '/', '\\', '-', '_', '.', ',', ':', ';', '(', ')', '[', ']' }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        }

        private static bool TienePermisoModulo(AgentQueryRequest req, params string[] palabrasClave)
        {
            if (req == null) return false;
            if (req.EsAdministrador) return true;
            if (req.ModulosPermitidos == null || req.ModulosPermitidos.Count == 0) return false;
            if (palabrasClave == null || palabrasClave.Length == 0) return true;

            var keywordsNorm = palabrasClave
                .Where(k => !string.IsNullOrWhiteSpace(k))
                .Select(TokenizarTextoPermiso)
                .Where(tks => tks.Count > 0)
                .ToList();

            foreach (string mod in req.ModulosPermitidos)
            {
                var tokens = TokenizarTextoPermiso(mod);
                if (tokens.Count == 0) continue;

                foreach (var kwTokens in keywordsNorm)
                {
                    if (kwTokens.Count == 1)
                    {
                        string kw = kwTokens[0];
                        if (tokens.Any(t => t.StartsWith(kw, StringComparison.Ordinal)))
                            return true;
                    }
                    else
                    {
                        if (kwTokens.All(kwt => tokens.Any(t => t.StartsWith(kwt, StringComparison.Ordinal))))
                            return true;
                    }
                }
            }
            return false;
        }

        private static bool TienePermisoVentasOPedidos(AgentQueryRequest req, bool esCompra)
        {
            if (esCompra) return TienePermisoModulo(req, "Compra");
            if (TienePermisoModulo(req, "Venta", "Cotiz", "Factur", "Comprob")) return true;
            if (req == null || req.ModulosPermitidos == null) return false;
            return req.ModulosPermitidos.Any(m =>
            {
                var tks = TokenizarTextoPermiso(m);
                return tks.Any(t => t.StartsWith("pedid", StringComparison.Ordinal))
                    && !tks.Any(t => t.StartsWith("compra", StringComparison.Ordinal))
                    && !tks.Any(t => t.StartsWith("punto", StringComparison.Ordinal));
            });
        }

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
                        if (!TienePermisoModulo(req, "Marcaci", "Asistenc"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Marcaciones / Capital Humano." });

                        string emp = args?["terminoBusqueda"]?.ToString() ?? "";
                        string fec = args?["fecha"]?.ToString();
                        return ConsultarMarcacionEnBD(emp, fec);

                    case "consultar_fidelizacion_cliente":
                        if (!TienePermisoModulo(req, "Catalog", "Client", "Venta", "Factur"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Fidelización / Clientes." });

                        string doc = args?["documentoCliente"]?.ToString() ?? "";
                        return ConsultarFidelizacionEnBD(doc);

                    case "obtener_resumen_asistencias_hoy":
                        if (!TienePermisoModulo(req, "Marcaci", "Asistenc"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver el consolidado general de asistencias." });

                        return ObtenerResumenAsistenciasHoyEnBD();

                    case "consultar_metricas_marketing":
                        if (!TienePermisoModulo(req, "Marketing", "Lead", "Visita"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver métricas de Marketing." });

                        int? sedeMkArg = args?["sedeId"]?.Value<int?>();
                        int sedeIdMk = sedeMkArg.HasValue && sedeMkArg.Value > 0 ? sedeMkArg.Value : (req.EmpresaSedeId > 0 ? req.EmpresaSedeId : 1);
                        var (_, metLeads, _) = MarketingLeadsHelper.ObtenerBandejaLeads(sedeIdMk, null, null, null, null, null, null, null, 1, 1);
                        var (_, metVisitas, _) = MarketingLeadsHelper.ObtenerBandejaVisitas(sedeIdMk, null, null, null, null, null, null, null, 1, 1);

                        return JsonConvert.SerializeObject(new
                        {
                            filtroAplicado = new { sedeId = sedeIdMk, sede = ObtenerNombreSedeFiltro(sedeIdMk) },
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
                        if (!TienePermisoModulo(req, "Marketing", "Lead"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos para ver prospectos de Marketing." });

                        string qTexto = args?["filtroTexto"]?.ToString();
                        string qEst = args?["estadoLead"]?.ToString();
                        int? sedeLeadArg = args?["sedeId"]?.Value<int?>();
                        int sedeIdLeads = sedeLeadArg.HasValue && sedeLeadArg.Value > 0 ? sedeLeadArg.Value : (req.EmpresaSedeId > 0 ? req.EmpresaSedeId : 1);
                        var (leadsList, _, totalL) = MarketingLeadsHelper.ObtenerBandejaLeads(sedeIdLeads, null, null, qTexto, null, null, null, qEst, 1, 10);

                        return JsonConvert.SerializeObject(new
                        {
                            filtroAplicado = new { sedeId = sedeIdLeads, sede = ObtenerNombreSedeFiltro(sedeIdLeads), estadoLead = qEst ?? "TODOS" },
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
                        string tipoPed = args?["tipo"]?.ToString() ?? "PEDIDOS_ACTIVOS";
                        bool esCompraTool = tipoPed.IndexOf("COMPRA", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!TienePermisoVentasOPedidos(req, esCompraTool))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura para consultar este tipo de pedidos." });

                        int anioPed = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? sedePed = args?["sedeId"]?.Value<int?>();
                        string fDesdePed = args?["fechaDesde"]?.ToString();
                        string fHastaPed = args?["fechaHasta"]?.ToString();
                        string cliPed = args?["cliente"]?.ToString();
                        int topPed = args?["top"]?.Value<int?>() ?? 10;
                        return ConsultarPedidosYVentasEnBD(tipoPed, sedePed, anioPed, cliPed, topPed, fDesdePed, fHastaPed);

                    case "consultar_inventario_y_productos":
                        if (!TienePermisoModulo(req, "Inventar", "Almac", "Product", "Artic", "Saldo", "Kardex"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Inventarios / Productos." });

                        string termProd = args?["termino"]?.ToString() ?? "";
                        int? sedeProd = args?["sedeId"]?.Value<int?>();
                        return ConsultarInventarioStockEnBD(termProd, sedeProd);

                    case "consultar_ventas_y_facturacion":
                        if (!TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Cotiz"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Ventas y Facturación." });

                        int? mesV = args?["mes"]?.Value<int?>();
                        int anioV = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? sedeV = args?["sedeId"]?.Value<int?>();
                        string fDesdeV = args?["fechaDesde"]?.ToString();
                        string fHastaV = args?["fechaHasta"]?.ToString();
                        return ConsultarVentasYFacturacionEnBD(mesV, anioV, out graficoGenerado, sedeV, fDesdeV, fHastaV);

                    case "consultar_ranking_clientes":
                        if (!TienePermisoModulo(req, "Client", "Venta", "Factur", "Comprob"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura para consultar el ranking de clientes." });

                        int anioCli = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesCli = args?["mes"]?.Value<int?>();
                        int? sedeCli = args?["sedeId"]?.Value<int?>();
                        string fDesdeCli = args?["fechaDesde"]?.ToString();
                        string fHastaCli = args?["fechaHasta"]?.ToString();
                        int topCli = args?["top"]?.Value<int?>() ?? 10;
                        return ConsultarRankingClientesEnBD(anioCli, topCli, mesCli, fDesdeCli, fHastaCli, sedeCli);

                    case "consultar_ranking_vendedores":
                        if (!TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Vended"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura para consultar el ranking de vendedores." });

                        int anioVend = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesVend = args?["mes"]?.Value<int?>();
                        int? sedeVend = args?["sedeId"]?.Value<int?>();
                        string fDesdeVend = args?["fechaDesde"]?.ToString();
                        string fHastaVend = args?["fechaHasta"]?.ToString();
                        int topVend = args?["top"]?.Value<int?>() ?? 10;
                        return ConsultarRankingVendedoresEnBD(anioVend, topVend, mesVend, fDesdeVend, fHastaVend, sedeVend);

                    case "consultar_compras_y_proveedores":
                        if (!TienePermisoModulo(req, "Compra"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Compras y Proveedores." });

                        int anioCo = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesCo = args?["mes"]?.Value<int?>();
                        int? sedeCo = args?["sedeId"]?.Value<int?>();
                        string fDesdeCo = args?["fechaDesde"]?.ToString();
                        string fHastaCo = args?["fechaHasta"]?.ToString();
                        int topCo = args?["top"]?.Value<int?>() ?? 10;
                        return ConsultarComprasYProveedoresEnBD(anioCo, topCo, mesCo, fDesdeCo, fHastaCo, sedeCo);

                    case "consultar_stock_critico":
                        if (!TienePermisoModulo(req, "Inventar", "Almac", "Product", "Saldo", "Stock", "Artic"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en el módulo de Inventarios / Stock." });

                        int? sedeCrit = args?["sedeId"]?.Value<int?>();
                        int topCrit = args?["top"]?.Value<int?>() ?? 15;
                        return ConsultarStockCriticoEnBD(topCrit, sedeCrit);

                    case "consultar_resumen_personal_y_asistencias":
                        if (!TienePermisoModulo(req, "Marcaci", "Asistenc", "Personal", "Planilla", "Humano"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil de usuario no cuenta con permisos de lectura en Capital Humano / Asistencias." });

                        return ConsultarResumenPersonalYAsistenciasEnBD();

                    case "consultar_documento_detalle":
                        string numDoc = (args?["numeroDocumento"] ?? args?["numero"])?.ToString() ?? "";
                        string tipoDoc = (args?["tipoDocumento"] ?? args?["tipo_documento"] ?? args?["tipo"])?.ToString() ?? "TODOS";
                        bool esSoloCompraDoc = tipoDoc.Equals("ORDEN_COMPRA", StringComparison.OrdinalIgnoreCase);
                        bool tienePermDoc = esSoloCompraDoc
                            ? TienePermisoModulo(req, "Compra")
                            : (TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Cotiz", "Compra", "Guia") || TienePermisoVentasOPedidos(req, false));
                        if (!tienePermDoc)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no tiene permisos de lectura para consultar documentos comerciales." });

                        return ConsultarDocumentoDetalleEnBD(numDoc, tipoDoc, req);

                    case "consultar_ficha_entidad":
                        if (!TienePermisoModulo(req, "Client", "Proveed", "Venta", "Factur", "Cobran", "Compra"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Clientes / Proveedores / Ventas." });

                        string entidadQ = (args?["entidad"] ?? args?["cliente"] ?? args?["documento"])?.ToString() ?? "";
                        int anioEnt = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? sedeEnt = args?["sedeId"]?.Value<int?>();
                        return ConsultarFichaEntidadEnBD(entidadQ, anioEnt, sedeEnt, req);

                    case "consultar_operaciones_y_produccion":
                        if (!TienePermisoModulo(req, "Producc", "Guia", "Consumo", "Merma", "Inventar", "Almac"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Operaciones, Producción o Almacén." });

                        int? mesOp = args?["mes"]?.Value<int?>();
                        int anioOp = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? sedeOp = args?["sedeId"]?.Value<int?>();
                        string fDesdeOp = args?["fechaDesde"]?.ToString();
                        string fHastaOp = args?["fechaHasta"]?.ToString();
                        string modOp = args?["modulo"]?.ToString() ?? "TODOS";
                        return ConsultarOperacionesYProduccionEnBD(mesOp, anioOp, modOp, sedeOp, fDesdeOp, fHastaOp);

                    case "consultar_cobranzas_y_caja":
                        if (!TienePermisoModulo(req, "Caja", "Cobran", "Venta", "Factur", "Banco", "Tesor"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Cobranzas / Caja / Tesorería." });

                        int anioCob = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesCob = args?["mes"]?.Value<int?>();
                        string fDesdeCob = args?["fechaDesde"]?.ToString();
                        string fHastaCob = args?["fechaHasta"]?.ToString();
                        string cliCob = args?["cliente"]?.ToString();
                        int? sedeCob = args?["sedeId"]?.Value<int?>();
                        int limCob = args?["limite"]?.Value<int?>() ?? 15;
                        return ConsultarCobranzasYCajaEnBD(anioCob, mesCob, cliCob, sedeCob, limCob, fDesdeCob, fHastaCob);

                    case "consultar_rentabilidad_y_margenes":
                        if (!TienePermisoModulo(req, "Margen", "Costo", "Venta", "Cotiz", "Factur"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Márgenes / Ventas." });

                        int anioMar = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesMar = args?["mes"]?.Value<int?>();
                        string grpMar = args?["grupo"]?.ToString();
                        string ordMar = args?["orden"]?.ToString() ?? "MAYOR_MARGEN";
                        int? sedeMar = args?["sedeId"]?.Value<int?>();
                        int topMar = args?["top"]?.Value<int?>() ?? 15;
                        return ConsultarRentabilidadYMargenesEnBD(anioMar, mesMar, grpMar, ordMar, sedeMar, topMar);

                    case "consultar_baja_rotacion_y_valorizacion":
                        if (!TienePermisoModulo(req, "Inventar", "Almac", "Saldo", "Kardex", "Valoriz"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Inventarios / Valorización." });

                        int? sedeInv = args?["sedeId"]?.Value<int?>();
                        string famInv = args?["familia"]?.ToString();
                        bool soloSinMov = args?["soloSinMovimiento"]?.Value<bool>() ?? false;
                        int topRot = args?["top"]?.Value<int?>() ?? 15;
                        return ConsultarBajaRotacionYValorizacionEnBD(sedeInv, famInv, soloSinMov, topRot);

                    case "consultar_facturacion_electronica":
                        if (!TienePermisoModulo(req, "Emitido", "Resumen", "Factur", "Comprob", "Sunat", "FE"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Facturación Electrónica / Comprobantes." });

                        int anioFe = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesFe = args?["mes"]?.Value<int?>();
                        string fDesdeFe = args?["fechaDesde"]?.ToString();
                        string fHastaFe = args?["fechaHasta"]?.ToString();
                        int? sedeFe = args?["sedeId"]?.Value<int?>();
                        return ConsultarFacturacionElectronicaEnBD(anioFe, mesFe, sedeFe, fDesdeFe, fHastaFe);

                    case "consultar_planilla_y_vacaciones_rh":
                        if (!TienePermisoModulo(req, "Planilla", "Vacaci", "Prestamo", "EPP", "Personal", "Humano"))
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido: Tu perfil no cuenta con permisos de lectura en Planillas / Préstamos / EPPs / Vacaciones." });

                        int? sedeRh = args?["sedeId"]?.Value<int?>();
                        return ConsultarPlanillaYVacacionesRhEnBD(sedeRh);

                    case "exportar_reporte_sql_completo":
                        string repTipo = (args?["tipoReporte"]?.ToString() ?? "").Trim().ToUpperInvariant();
                        bool permRep = repTipo switch
                        {
                            "COBRANZAS_PENDIENTES" => TienePermisoModulo(req, "Caja", "Cobran", "Venta", "Factur"),
                            "STOCK_CRITICO" or "BAJA_ROTACION" => TienePermisoModulo(req, "Inventar", "Almac", "Product", "Saldo", "Valoriz"),
                            "VENTAS_DETALLE" or "RANKING_CLIENTES" => TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Client"),
                            "MARGEN_PRODUCTOS" => TienePermisoModulo(req, "Margen", "Costo", "Venta", "Cotiz"),
                            "FE_OBSERVADOS" => TienePermisoModulo(req, "Emitido", "Resumen", "Factur", "Comprob", "Sunat"),
                            "ORDENES_PRODUCCION" => TienePermisoModulo(req, "Producc", "Orden"),
                            _ => false
                        };
                        if (!permRep)
                            return JsonConvert.SerializeObject(new { error = "Acceso restringido o tipoReporte no autorizado para tu perfil." });

                        string fmtRep = args?["tipoFormato"]?.ToString() ?? "EXCEL";
                        int anioRep = ResolverAnio(args?["anio"]?.Value<int?>(), req);
                        int? mesRep = args?["mes"]?.Value<int?>();
                        string fDesdeRep = args?["fechaDesde"]?.ToString();
                        string fHastaRep = args?["fechaHasta"]?.ToString();
                        int? sedeRep = args?["sedeId"]?.Value<int?>();
                        int topRep = args?["top"]?.Value<int?>() ?? 500;
                        return ExportarReporteSqlCompletoEnBD(repTipo, fmtRep, anioRep, mesRep, sedeRep, topRep, req, out archivoGenerado, fDesdeRep, fHastaRep);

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
                    req?.UsuarioNombre ?? "Usuario ERP",
                    req?.UsuarioId ?? 0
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

        private static int ResolverAnio(int? anioArg, AgentQueryRequest req)
        {
            if (anioArg.HasValue && anioArg.Value > 2000) return anioArg.Value;
            if (req != null && req.PeriodoAnio > 2000) return req.PeriodoAnio;
            return DateTime.Today.Year;
        }

        private static string ObtenerNombreSedeFiltro(int? sedeId)
        {
            if (!sedeId.HasValue || sedeId.Value <= 0) return "Todas las sedes (Grupo Arco)";
            return sedeId.Value switch
            {
                1 => "SEDE CENTRAL (1)",
                2 => "SEDE ILO (2)",
                _ => $"Sede {sedeId.Value}"
            };
        }

        private static DateTime? ParsearFechaSqlOpcional(string fechaStr)
        {
            if (string.IsNullOrWhiteSpace(fechaStr)) return null;
            string s = fechaStr.Trim();
            if (DateTime.TryParseExact(s, new[] { "yyyy-MM-dd", "dd/MM/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtExact))
                return dtExact.Date;
            if (DateTime.TryParse(s, new CultureInfo("es-PE"), DateTimeStyles.None, out var dtPe))
                return dtPe.Date;
            return null;
        }

        private static void NormalizarRangoFechas(string fechaDesdeStr, string fechaHastaStr, out DateTime? fechaDesde, out DateTime? fechaHasta)
        {
            fechaDesde = ParsearFechaSqlOpcional(fechaDesdeStr);
            fechaHasta = ParsearFechaSqlOpcional(fechaHastaStr);
            if (fechaDesde.HasValue && !fechaHasta.HasValue) fechaHasta = fechaDesde.Value;
            if (!fechaDesde.HasValue && fechaHasta.HasValue) fechaDesde = fechaHasta.Value;
            if (fechaDesde.HasValue && fechaHasta.HasValue && fechaDesde.Value > fechaHasta.Value)
            {
                var tmp = fechaDesde;
                fechaDesde = fechaHasta;
                fechaHasta = tmp;
            }
        }

        private static string ConstruirApplyTcDoc(string docAlias, string applyAlias = "tc", string colTc = "monto_tc")
        {
            return $@"
            OUTER APPLY (
                SELECT TOP 1 tcd.monto_v
                FROM dbo.tipo_camb_dia tcd
                WHERE {docAlias}.moneda_id = 2 AND ISNULL({docAlias}.{colTc}, 0) <= 0
                  AND tcd.moneda_id = 2 AND tcd.estado = 'A'
                ORDER BY CASE WHEN tcd.fecha <= {docAlias}.fecha THEN 0 ELSE 1 END,
                         CASE WHEN tcd.fecha <= {docAlias}.fecha THEN tcd.fecha END DESC,
                         tcd.fecha ASC
            ) {applyAlias}";
        }

        private static string ExprTasaDoc(string docAlias = "c", string applyAlias = "tc", string colTc = "monto_tc")
        {
            return $"(CASE WHEN {docAlias}.moneda_id = 2 THEN COALESCE(NULLIF({docAlias}.{colTc}, 0), NULLIF({applyAlias}.monto_v, 0), 1) ELSE 1 END)";
        }

        private const string SqlApplyTcNc = @"
            OUTER APPLY (
                SELECT TOP 1 tcd.monto_v
                FROM dbo.tipo_camb_dia tcd
                WHERE c.moneda_id = 2 AND ISNULL(c.monto_tc, 0) <= 0
                  AND tcd.moneda_id = 2 AND tcd.estado = 'A'
                ORDER BY CASE WHEN tcd.fecha <= ISNULL(nc.fecha, c.fecha) THEN 0 ELSE 1 END,
                         CASE WHEN tcd.fecha <= ISNULL(nc.fecha, c.fecha) THEN tcd.fecha END DESC,
                         tcd.fecha ASC
            ) tcnc";

        private static readonly string SqlTasaNcEnSoles = @"(CASE WHEN c.moneda_id = 2 THEN COALESCE(NULLIF(c.monto_tc, 0), NULLIF(tcnc.monto_v, 0), 1) ELSE 1 END)";

        private static readonly string SqlTipoCambioApply = ConstruirApplyTcDoc("c", "tc", "monto_tc");

        private static readonly string SqlMontoEnSoles = $@"(CASE WHEN c.moneda_id = 2 THEN c.monto_total * {ExprTasaDoc("c", "tc", "monto_tc")} ELSE c.monto_total END)";

        private string ConsultarMarcacionEnBD(string termino, string fechaStr)
        {
            DateTime? fechaFiltro = null;
            if (!string.IsNullOrWhiteSpace(fechaStr))
            {
                if (DateTime.TryParseExact(fechaStr.Trim(), new[] { "yyyy-MM-dd", "dd/MM/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedExact))
                {
                    fechaFiltro = parsedExact.Date;
                }
                else if (DateTime.TryParse(fechaStr.Trim(), new CultureInfo("es-PE"), DateTimeStyles.None, out var parsedPe))
                {
                    fechaFiltro = parsedPe.Date;
                }
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sql = @"
                    SELECT TOP 15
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
                      AND (@fechaFiltro IS NULL OR CAST(pm.fecha AS DATE) = @fechaFiltro)
                    ORDER BY pm.fecha DESC;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@term", $"%{(termino ?? "").Trim()}%");
                cmd.Parameters.Add("@fechaFiltro", SqlDbType.Date).Value = fechaFiltro.HasValue ? (object)fechaFiltro.Value : DBNull.Value;

                using var dr = cmd.ExecuteReader();
                var list = new List<object>();
                decimal sumHN = 0m, sumTard = 0m, sumHE15 = 0m, sumHE20 = 0m, sumHEN = 0m;
                int incompletas = 0, faltas = 0;

                while (dr.Read())
                {
                    string m = dr["marcacion"]?.ToString() ?? "";
                    int toques = string.IsNullOrWhiteSpace(m) ? 0 : m.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                    bool inc = (toques % 2 != 0);
                    bool falta = dr["es_falta"]?.ToString() == "S";
                    decimal hn = dr["HN"] != DBNull.Value ? Convert.ToDecimal(dr["HN"]) : 0m;
                    decimal tard = dr["HTARDA"] != DBNull.Value ? Convert.ToDecimal(dr["HTARDA"]) : 0m;
                    decimal he15 = dr["HE15"] != DBNull.Value ? Convert.ToDecimal(dr["HE15"]) : 0m;
                    decimal he20 = dr["HE20"] != DBNull.Value ? Convert.ToDecimal(dr["HE20"]) : 0m;
                    decimal hen = dr["HEN"] != DBNull.Value ? Convert.ToDecimal(dr["HEN"]) : 0m;

                    if (inc) incompletas++;
                    if (falta) faltas++;
                    sumHN += hn; sumTard += tard; sumHE15 += he15; sumHE20 += he20; sumHEN += hen;

                    list.Add(new
                    {
                        dni = dr["num_doc_iden"]?.ToString()?.Trim(),
                        empleado = dr["razon_social"]?.ToString()?.Trim(),
                        fecha = Convert.ToDateTime(dr["fecha"]).ToString("yyyy-MM-dd"),
                        toques = m,
                        cantidadToques = toques,
                        esIncompleta = inc,
                        verificado = dr["verificado"]?.ToString() == "S",
                        horasNormales = hn.ToString("0.00", CultureInfo.InvariantCulture),
                        tardanza = tard.ToString("0.00", CultureInfo.InvariantCulture),
                        horasExtras15 = he15.ToString("0.00", CultureInfo.InvariantCulture),
                        horasExtras20 = he20.ToString("0.00", CultureInfo.InvariantCulture),
                        horasExtrasNocturnas = hen.ToString("0.00", CultureInfo.InvariantCulture),
                        esFalta = falta
                    });
                }
                return JsonConvert.SerializeObject(new
                {
                    terminoBuscado = termino,
                    fechaFiltro = fechaFiltro?.ToString("yyyy-MM-dd"),
                    totalRegistros = list.Count,
                    sinDatos = list.Count == 0,
                    resumenPeriodo = new
                    {
                        diasIncompletos = incompletas,
                        diasFalta = faltas,
                        totalHorasNormales = Math.Round(sumHN, 2),
                        totalTardanza = Math.Round(sumTard, 2),
                        totalHE15 = Math.Round(sumHE15, 2),
                        totalHE20 = Math.Round(sumHE20, 2),
                        totalHEN = Math.Round(sumHEN, 2)
                    },
                    marcaciones = list
                });
            }
        }

        private string ConsultarFidelizacionEnBD(string documento)
        {
            string connStr = GetConnectionString();
            string docClean = (documento ?? string.Empty).Trim();

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string sql = @"
                    SELECT TOP 1
                        prv.proveedor_id,
                        RTRIM(ISNULL(prv.num_doc_iden, '')) AS num_doc_iden,
                        RTRIM(ISNULL(prv.razon_social, '')) AS razon_social
                    FROM dbo.proveedor prv
                    WHERE prv.num_doc_iden = @doc OR prv.razon_social LIKE @docLike
                    ORDER BY CASE WHEN prv.num_doc_iden = @doc THEN 0 ELSE 1 END, prv.proveedor_id DESC;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@doc", docClean);
                cmd.Parameters.AddWithValue("@docLike", $"%{docClean}%");

                using var dr = cmd.ExecuteReader();
                if (dr.Read())
                {
                    int proveedorId = Convert.ToInt32(dr["proveedor_id"]);
                    string numDoc = dr["num_doc_iden"].ToString();
                    string razonSocial = dr["razon_social"].ToString();
                    dr.Close();

                    var perfil = EntregaCatalogoHelper.ObtenerPerfilFidelizacionCliente(connStr, proveedorId);
                    return JsonConvert.SerializeObject(new
                    {
                        cliente = razonSocial,
                        razon_social = razonSocial,
                        documento = numDoc,
                        totalComprasAnuales = perfil.MontoComprasAnual,
                        mesesRecurrencia = perfil.MesesRecurrencia,
                        comprobantesEmitidos = perfil.TotalFacturas,
                        ultimaCompra = perfil.UltimaCompraFecha,
                        entregasRecibidasAnio = perfil.EntregasRecibidasAnio,
                        cupoDisponible = perfil.CupoDisponible,
                        tier = perfil.TierNombre,
                        tierCodigo = perfil.TierCodigo,
                        esElegibleObsequio = perfil.EsElegibleObsequio,
                        beneficio = perfil.MensajeRegla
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
                    DECLARE @ultimaFecha DATE = (SELECT CAST(MAX(fecha) AS DATE) FROM dbo.perso_marca);
                    SELECT
                        @ultimaFecha AS fecha_ref,
                        COUNT(DISTINCT pm.personal_id) AS total_empleados,
                        ISNULL(SUM(CASE WHEN pm.es_falta = 'S' THEN 1 ELSE 0 END), 0) AS total_faltas,
                        ISNULL(SUM(CASE WHEN pm.hora_minuto IS NOT NULL AND LTRIM(RTRIM(pm.hora_minuto)) <> '' THEN 1 ELSE 0 END), 0) AS con_marcacion,
                        ISNULL(SUM(CASE WHEN ISNULL(tard.tiene_tardanza, 0) = 1 THEN 1 ELSE 0 END), 0) AS tardanzas
                    FROM dbo.perso_marca pm
                    LEFT JOIN (
                        SELECT DISTINCT pmh.perso_marca_id, 1 AS tiene_tardanza
                        FROM dbo.perso_m_hora pmh
                        INNER JOIN dbo.hora_rem hr ON hr.hora_rem_id = pmh.hora_rem_id
                        WHERE hr.hora_rem = '006'
                          AND ISNULL(pmh.cantidad, 0) > 0
                    ) tard ON tard.perso_marca_id = pm.perso_marca_id
                    WHERE @ultimaFecha IS NOT NULL AND CAST(pm.fecha AS DATE) = @ultimaFecha;";

                int totalEmpleados = 0, totalFaltas = 0, conMarcacion = 0, tardanzas = 0, incompletas = 0;
                DateTime? fechaRef = null;

                using (var cmd = new SqlCommand(sql, conn))
                using (var dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        if (dr["fecha_ref"] != DBNull.Value) fechaRef = Convert.ToDateTime(dr["fecha_ref"]);
                        totalEmpleados = dr["total_empleados"] != DBNull.Value ? Convert.ToInt32(dr["total_empleados"]) : 0;
                        totalFaltas = dr["total_faltas"] != DBNull.Value ? Convert.ToInt32(dr["total_faltas"]) : 0;
                        conMarcacion = dr["con_marcacion"] != DBNull.Value ? Convert.ToInt32(dr["con_marcacion"]) : 0;
                        tardanzas = dr["tardanzas"] != DBNull.Value ? Convert.ToInt32(dr["tardanzas"]) : 0;
                    }
                }

                if (fechaRef.HasValue)
                {
                    var ejemplosIncompletas = new List<object>();
                    string sqlToques = @"
                        SELECT pm.hora_minuto, RTRIM(ISNULL(prv.num_doc_iden, '')) AS dni, RTRIM(ISNULL(prv.razon_social, '')) AS empleado
                        FROM dbo.perso_marca pm
                        INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
                        INNER JOIN dbo.proveedor prv ON prv.proveedor_id = p.proveedor_id
                        WHERE CAST(pm.fecha AS DATE) = @f
                          AND pm.hora_minuto IS NOT NULL AND LTRIM(RTRIM(pm.hora_minuto)) <> ''
                        ORDER BY prv.razon_social;";
                    using (var cmdT = new SqlCommand(sqlToques, conn))
                    {
                        cmdT.Parameters.Add("@f", SqlDbType.Date).Value = fechaRef.Value;
                        using var drT = cmdT.ExecuteReader();
                        while (drT.Read())
                        {
                            string hm = drT["hora_minuto"]?.ToString() ?? "";
                            int toques = hm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
                            if (toques % 2 != 0)
                            {
                                incompletas++;
                                if (ejemplosIncompletas.Count < 10)
                                {
                                    ejemplosIncompletas.Add(new
                                    {
                                        dni = drT["dni"]?.ToString(),
                                        empleado = drT["empleado"]?.ToString(),
                                        toques = hm,
                                        cantidadToques = toques
                                    });
                                }
                            }
                        }
                    }

                    var ejemplosTardanzas = new List<object>();
                    string sqlTardDet = @"
                        SELECT TOP 10
                            RTRIM(ISNULL(prv.num_doc_iden, '')) AS dni,
                            RTRIM(ISNULL(prv.razon_social, '')) AS empleado,
                            pmh.cantidad AS tardanza
                        FROM dbo.perso_marca pm
                        INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
                        INNER JOIN dbo.proveedor prv ON prv.proveedor_id = p.proveedor_id
                        INNER JOIN dbo.perso_m_hora pmh ON pmh.perso_marca_id = pm.perso_marca_id
                        INNER JOIN dbo.hora_rem hr ON hr.hora_rem_id = pmh.hora_rem_id
                        WHERE CAST(pm.fecha AS DATE) = @f
                          AND hr.hora_rem = '006' AND ISNULL(pmh.cantidad, 0) > 0
                        ORDER BY pmh.cantidad DESC;";
                    using (var cmdTd = new SqlCommand(sqlTardDet, conn))
                    {
                        cmdTd.Parameters.Add("@f", SqlDbType.Date).Value = fechaRef.Value;
                        using var drTd = cmdTd.ExecuteReader();
                        while (drTd.Read())
                        {
                            ejemplosTardanzas.Add(new
                            {
                                dni = drTd["dni"]?.ToString(),
                                empleado = drTd["empleado"]?.ToString(),
                                tardanza = Convert.ToDecimal(drTd["tardanza"])
                            });
                        }
                    }

                    double puntualidadPct = conMarcacion > 0 ? Math.Round(((double)(conMarcacion - tardanzas) / conMarcacion) * 100.0, 1) : 0.0;

                    return JsonConvert.SerializeObject(new
                    {
                        fecha = fechaRef.Value.ToString("dd/MM/yyyy"),
                        empleadosRegistrados = totalEmpleados,
                        total_asistencias = conMarcacion,
                        conMarcacion = conMarcacion,
                        marcas_incompletas = incompletas,
                        tardanzas = tardanzas,
                        faltas = totalFaltas,
                        puntualidadPct = puntualidadPct,
                        detalleIncompletas = ejemplosIncompletas,
                        detalleTardanzas = ejemplosTardanzas
                    });
                }

                return JsonConvert.SerializeObject(new
                {
                    empleadosRegistrados = 0,
                    total_asistencias = 0,
                    conMarcacion = 0,
                    marcas_incompletas = 0,
                    tardanzas = 0,
                    faltas = 0,
                    mensaje = "Sin datos de marcación registrados."
                });
            }
        }

        private string ConsultarPedidosYVentasEnBD(string tipo, int? sedeId, int? anio, string clienteFiltro, int top = 10, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            int topClamp = Math.Clamp(top, 1, 30);
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    if (tipo != null && tipo.IndexOf("COMPRA", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        var sbWhereCo = new StringBuilder(" WHERE pc.estado = 'A' AND pc.estado_pedido_co_id = 2 ");
                        if (sedeId.HasValue && sedeId.Value > 0) sbWhereCo.Append(" AND pes.empresa_sede_id = @sedeId ");
                        if (fDesde.HasValue && fHasta.HasValue)
                        {
                            sbWhereCo.Append(" AND CAST(pc.fecha AS DATE) BETWEEN @fDesde AND @fHasta ");
                        }
                        else if (anio.HasValue && anio.Value > 2000)
                        {
                            sbWhereCo.Append(" AND YEAR(pc.fecha) = @anio ");
                        }
                        if (!string.IsNullOrWhiteSpace(clienteFiltro))
                        {
                            sbWhereCo.Append(" AND (prv.razon_social LIKE @cli OR prv.num_doc_iden LIKE @cli OR prv.numero_ruc LIKE @cli) ");
                        }

                        string sqlCo = $@"
                            SELECT COUNT(*) AS total_pedidos
                            FROM dbo.pedido_co pc
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = pc.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = pc.periodo_emp_sede_id
                            {sbWhereCo};";

                        void BindParamsCo(SqlCommand c)
                        {
                            if (sedeId.HasValue && sedeId.Value > 0) c.Parameters.AddWithValue("@sedeId", sedeId.Value);
                            if (fDesde.HasValue && fHasta.HasValue)
                            {
                                c.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                                c.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                            }
                            else if (anio.HasValue && anio.Value > 2000) c.Parameters.AddWithValue("@anio", anio.Value);
                            if (!string.IsNullOrWhiteSpace(clienteFiltro)) c.Parameters.AddWithValue("@cli", $"%{clienteFiltro.Trim()}%");
                        }

                        using var cmdCo = new SqlCommand(sqlCo, conn);
                        BindParamsCo(cmdCo);
                        using var drCo = cmdCo.ExecuteReader();
                        int totCo = 0;
                        if (drCo.Read()) totCo = Convert.ToInt32(drCo["total_pedidos"]);
                        drCo.Close();

                        string sqlRecentCo = $@"
                            SELECT TOP (@top)
                                pc.pedido_co_id,
                                RTRIM(pc.pedido_co) AS numero,
                                CONVERT(varchar(10), pc.fecha, 103) AS fecha,
                                ISNULL(RTRIM(prv.razon_social), 'Proveedor no especificado') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                (SELECT COUNT(*) FROM dbo.pedido_c_prod pcp WHERE pcp.pedido_co_id = pc.pedido_co_id AND pcp.estado = 'A') AS total_items,
                                (SELECT ISNULL(SUM(pcp.cantidad), 0) FROM dbo.pedido_c_prod pcp WHERE pcp.pedido_co_id = pc.pedido_co_id AND pcp.estado = 'A') AS suma_cantidades
                            FROM dbo.pedido_co pc
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = pc.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = pc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            {sbWhereCo}
                            ORDER BY pc.fecha DESC, pc.pedido_co_id DESC;";

                        using var cmdRecentCo = new SqlCommand(sqlRecentCo, conn);
                        cmdRecentCo.Parameters.AddWithValue("@top", topClamp);
                        BindParamsCo(cmdRecentCo);
                        using var drRecentCo = cmdRecentCo.ExecuteReader();
                        var listCo = new List<object>();
                        while (drRecentCo.Read())
                        {
                            listCo.Add(new
                            {
                                numero = drRecentCo["numero"].ToString(),
                                fecha = drRecentCo["fecha"].ToString(),
                                entidad = drRecentCo["entidad"].ToString(),
                                sede = drRecentCo["sede"].ToString(),
                                totalItems = Convert.ToInt32(drRecentCo["total_items"]),
                                totalUnidades = Math.Round(Convert.ToDecimal(drRecentCo["suma_cantidades"]), 2)
                            });
                        }

                        return JsonConvert.SerializeObject(new
                        {
                            filtroAplicado = new
                            {
                                anio = anio,
                                rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                                sede = ObtenerNombreSedeFiltro(sedeId)
                            },
                            tipoConsulta = "Pedidos de Compra Activos",
                            totalRegistros = totCo,
                            sinDatos = totCo == 0,
                            montoNoAplicaEnCabecera = true,
                            notaMonto = "Los pedidos de compra internos registran cantidades solicitadas sin monto valorizado en cabecera hasta su conversión a Orden de Compra.",
                            recientes = listCo
                        });
                    }

                    string condicionEstado = " c.es_pedido = 'S' AND c.estado_cotiza_id IN (2, 4) ";
                    string labelTipo = "Pedidos de Venta Activos (Pendientes de Facturación)";

                    if (tipo != null && tipo.IndexOf("COTIZA", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        condicionEstado = " c.es_pedido = 'N' AND c.estado_cotiza_id = 1 ";
                        labelTipo = "Cotizaciones de Venta Abiertas";
                    }
                    else if (tipo != null && (tipo.IndexOf("FACTURA", StringComparison.OrdinalIgnoreCase) >= 0 || tipo.IndexOf("VENTA", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        condicionEstado = " c.estado_cotiza_id = 3 ";
                        labelTipo = "Ventas Facturadas";
                    }

                    var sbWhere = new StringBuilder($" WHERE c.estado = 'A' AND {condicionEstado} ");
                    if (sedeId.HasValue && sedeId.Value > 0)
                    {
                        sbWhere.Append(" AND pes.empresa_sede_id = @sedeId ");
                    }
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        sbWhere.Append(" AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta ");
                    }
                    else if (anio.HasValue && anio.Value > 2000)
                    {
                        sbWhere.Append(" AND YEAR(c.fecha) = @anio ");
                    }
                    if (!string.IsNullOrWhiteSpace(clienteFiltro))
                    {
                        sbWhere.Append(" AND (p.razon_social LIKE @cli OR p.num_doc_iden LIKE @cli OR p.numero_ruc LIKE @cli) ");
                    }

                    void BindParamsVta(SqlCommand c)
                    {
                        if (sedeId.HasValue && sedeId.Value > 0) c.Parameters.AddWithValue("@sedeId", sedeId.Value);
                        if (fDesde.HasValue && fHasta.HasValue)
                        {
                            c.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                            c.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                        }
                        else if (anio.HasValue && anio.Value > 2000) c.Parameters.AddWithValue("@anio", anio.Value);
                        if (!string.IsNullOrWhiteSpace(clienteFiltro)) c.Parameters.AddWithValue("@cli", $"%{clienteFiltro.Trim()}%");
                    }

                    string sqlTotales = $@"
                        SELECT 
                            COUNT(*) AS total_pedidos,
                            ISNULL(SUM({SqlMontoEnSoles}), 0) AS monto_total
                        FROM dbo.cotiza c
                        LEFT JOIN dbo.proveedor p ON p.proveedor_id = c.proveedor_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        {SqlTipoCambioApply}
                        {sbWhere};";

                    int totalCount = 0;
                    decimal montoTotal = 0;

                    using (var cmdTot = new SqlCommand(sqlTotales, conn))
                    {
                        BindParamsVta(cmdTot);
                        using var drTot = cmdTot.ExecuteReader();
                        if (drTot.Read())
                        {
                            totalCount = Convert.ToInt32(drTot["total_pedidos"]);
                            montoTotal = Convert.ToDecimal(drTot["monto_total"]);
                        }
                    }

                    string sqlSedes = $@"
                        SELECT
                            ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                            COUNT(*) AS registros,
                            ISNULL(SUM({SqlMontoEnSoles}), 0) AS monto_soles
                        FROM dbo.cotiza c
                        LEFT JOIN dbo.proveedor p ON p.proveedor_id = c.proveedor_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                        {SqlTipoCambioApply}
                        {sbWhere}
                        GROUP BY ISNULL(RTRIM(es.nombre), 'Sede Central')
                        ORDER BY monto_soles DESC;";

                    var desgloseSede = new List<object>();
                    using (var cmdSed = new SqlCommand(sqlSedes, conn))
                    {
                        BindParamsVta(cmdSed);
                        using var drSed = cmdSed.ExecuteReader();
                        while (drSed.Read())
                        {
                            desgloseSede.Add(new
                            {
                                sede = drSed["sede"].ToString(),
                                registros = Convert.ToInt32(drSed["registros"]),
                                montoPEN = Math.Round(Convert.ToDecimal(drSed["monto_soles"]), 2)
                            });
                        }
                    }

                    string sqlRecientes = $@"
                        SELECT TOP (@top)
                            c.cotiza_id,
                            RTRIM(c.cotiza) AS numero,
                            CONVERT(varchar(10), c.fecha, 103) AS fecha,
                            {SqlMontoEnSoles} AS monto_soles,
                            ISNULL(RTRIM(p.razon_social), 'Cliente no especificado') AS entidad,
                            ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                            ISNULL(RTRIM(vend_prv.razon_social), 'Sin vendedor') AS vendedor
                        FROM dbo.cotiza c
                        LEFT JOIN dbo.proveedor p ON p.proveedor_id = c.proveedor_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                        LEFT JOIN dbo.vendedor vend ON vend.vendedor_id = c.vendedor_id
                        LEFT JOIN dbo.proveedor vend_prv ON vend_prv.proveedor_id = vend.proveedor_id
                        {SqlTipoCambioApply}
                        {sbWhere}
                        ORDER BY c.fecha DESC, c.cotiza_id DESC;";

                    var recientes = new List<object>();
                    using (var cmdRec = new SqlCommand(sqlRecientes, conn))
                    {
                        cmdRec.Parameters.AddWithValue("@top", topClamp);
                        BindParamsVta(cmdRec);
                        using var drRec = cmdRec.ExecuteReader();
                        while (drRec.Read())
                        {
                            recientes.Add(new
                            {
                                numero = drRec["numero"].ToString(),
                                fecha = drRec["fecha"].ToString(),
                                entidad = drRec["entidad"].ToString(),
                                sede = drRec["sede"].ToString(),
                                vendedor = drRec["vendedor"].ToString(),
                                monto = Math.Round(Convert.ToDecimal(drRec["monto_soles"]), 2)
                            });
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            anio = anio,
                            rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            monedaBase = "PEN"
                        },
                        tipoConsulta = labelTipo,
                        totalRegistros = totalCount,
                        sinDatos = totalCount == 0,
                        montoTotalPEN = Math.Round(montoTotal, 2),
                        ticketPromedioPEN = totalCount > 0 ? Math.Round(montoTotal / totalCount, 2) : 0m,
                        desglosePorSede = desgloseSede,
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

        private string ConsultarInventarioStockEnBD(string termino, int? sedeId = null)
        {
            try
            {
                string termClean = (termino ?? "").Trim();
                var tokens = termClean
                    .Split(new[] { ' ', ',', ';', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(t => t.Length >= 2)
                    .Take(5)
                    .ToList();
                if (tokens.Count == 0 && !string.IsNullOrWhiteSpace(termClean))
                {
                    tokens.Add(termClean);
                }

                var sbMatch = new StringBuilder();
                if (tokens.Count > 0)
                {
                    for (int i = 0; i < tokens.Count; i++)
                    {
                        sbMatch.Append($" AND (p.producto LIKE @tok{i} OR p.descripcion LIKE @tok{i} OR p.cod_referencial LIKE @tok{i}) ");
                    }
                }
                else
                {
                    sbMatch.Append(" AND 1 = 0 ");
                }

                string filtroSedeAlm = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId " : "";

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    // Total real sin truncar + ranking por coincidencia exacta / stock comercial + detalle comercial vs no venta
                    string sql = $@"
                        ;WITH ProductosCandidatos AS (
                            SELECT
                                p.producto_id,
                                RTRIM(p.producto) AS codigo,
                                RTRIM(p.descripcion) AS descripcion,
                                RTRIM(ISNULL(p.cod_referencial, '')) AS cod_referencial,
                                ISNULL(RTRIM(fp.nombre), 'Sin familia') AS familia,
                                ISNULL(RTRIM(COALESCE(NULLIF(um.abrev, ''), um.nombre)), 'UND') AS unidad_medida,
                                ISNULL(p.valor_repo, 0) AS valor_repo,
                                COUNT(*) OVER() AS total_coincidencias_reales,
                                CASE WHEN RTRIM(p.producto) = @exactTerm OR RTRIM(ISNULL(p.cod_referencial, '')) = @exactTerm THEN 0
                                     WHEN RTRIM(p.producto) LIKE @prefTerm OR RTRIM(ISNULL(p.cod_referencial, '')) LIKE @prefTerm THEN 1
                                     ELSE 2 END AS prioridad_codigo
                            FROM dbo.producto p
                            LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                            LEFT JOIN dbo.unidad_medida um ON um.unidad_medida_id = p.unidad_medida_id
                            WHERE p.estado = 'A'
                              {sbMatch}
                        ),
                        UltimoSaldoAlmacen AS (
                            SELECT
                                s.producto_id,
                                s.almacen_id,
                                a.nombre AS almacen_nombre,
                                a.es_venta,
                                (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo_alm,
                                ROW_NUMBER() OVER (
                                    PARTITION BY s.producto_id, s.almacen_id
                                    ORDER BY pes.periodo_id DESC, s.mes_contable_id DESC
                                ) AS rn
                            FROM dbo.mov_alm_saldo s
                            INNER JOIN ProductosCandidatos pm ON pm.producto_id = s.producto_id
                            INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                            INNER JOIN dbo.almacen a ON a.almacen_id = s.almacen_id
                            WHERE a.estado = 'A'
                              AND a.es_venta IN ('S', 'N')
                              {filtroSedeAlm}
                        ),
                        StockPorProducto AS (
                            SELECT
                                producto_id,
                                SUM(CASE WHEN es_venta = 'S' THEN saldo_alm ELSE 0 END) AS stock_comercial,
                                SUM(CASE WHEN es_venta <> 'S' THEN saldo_alm ELSE 0 END) AS stock_interno,
                                SUM(saldo_alm) AS stock_total,
                                STUFF((
                                    SELECT ' | ' + RTRIM(u2.almacen_nombre) + CASE WHEN u2.es_venta = 'S' THEN ' [Comercial]: ' ELSE ' [No venta]: ' END + CAST(CAST(u2.saldo_alm AS DECIMAL(18,2)) AS VARCHAR(30))
                                    FROM UltimoSaldoAlmacen u2
                                    WHERE u2.producto_id = u1.producto_id AND u2.rn = 1 AND u2.saldo_alm <> 0
                                    ORDER BY CASE WHEN u2.es_venta = 'S' THEN 0 ELSE 1 END, u2.almacen_id
                                    FOR XML PATH(''), TYPE
                                ).value('.', 'NVARCHAR(MAX)'), 1, 3, '') AS detalle_almacenes
                            FROM UltimoSaldoAlmacen u1
                            WHERE rn = 1
                            GROUP BY producto_id
                        )
                        SELECT TOP 15
                            pm.total_coincidencias_reales,
                            pm.codigo,
                            pm.descripcion,
                            pm.cod_referencial,
                            pm.familia,
                            pm.unidad_medida,
                            pm.valor_repo,
                            ISNULL(sp.stock_comercial, 0) AS stock_comercial,
                            ISNULL(sp.stock_interno, 0) AS stock_interno,
                            ISNULL(sp.stock_total, 0) AS stock_actual,
                            ISNULL(sp.detalle_almacenes, 'Sin existencias en almacenes activos') AS detalle_almacenes
                        FROM ProductosCandidatos pm
                        LEFT JOIN StockPorProducto sp ON sp.producto_id = pm.producto_id
                        ORDER BY pm.prioridad_codigo ASC, ISNULL(sp.stock_comercial, 0) DESC, pm.descripcion ASC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@exactTerm", termClean);
                    cmd.Parameters.AddWithValue("@prefTerm", $"{termClean}%");
                    if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    for (int i = 0; i < tokens.Count; i++)
                    {
                        cmd.Parameters.AddWithValue($"@tok{i}", $"%{tokens[i]}%");
                    }

                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    int totalCoincidenciasReales = 0;
                    while (dr.Read())
                    {
                        if (totalCoincidenciasReales == 0) totalCoincidenciasReales = Convert.ToInt32(dr["total_coincidencias_reales"]);
                        list.Add(new
                        {
                            codigo = dr["codigo"].ToString(),
                            descripcion = dr["descripcion"].ToString(),
                            codigoReferencial = dr["cod_referencial"].ToString(),
                            familia = dr["familia"].ToString(),
                            unidadMedida = dr["unidad_medida"].ToString(),
                            valorReposicion = Math.Round(Convert.ToDecimal(dr["valor_repo"]), 2),
                            stockComercial = Convert.ToDecimal(dr["stock_comercial"]),
                            stockNoComercial = Convert.ToDecimal(dr["stock_interno"]),
                            stockActual = Convert.ToDecimal(dr["stock_actual"]),
                            detalleAlmacenes = dr["detalle_almacenes"].ToString()
                        });
                    }

                    string avisoTruncamiento = totalCoincidenciasReales > list.Count
                        ? $"Se encontraron {totalCoincidenciasReales} artículos activos coincidentes; se muestran los {list.Count} más relevantes (exactos y con mayor stock comercial). Si buscas uno específico fuera de esta lista, indica su código exacto."
                        : null;

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            terminoBuscado = termino,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            almacenes = "Separado entre Comercial (es_venta='S') y No Comercial (es_venta='N')"
                        },
                        terminoBuscado = termino,
                        totalCoincidencias = totalCoincidenciasReales,
                        coincidenciasMostradas = list.Count,
                        sinDatos = list.Count == 0,
                        avisoTruncamiento = avisoTruncamiento,
                        articulos = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private (int Docs, decimal TotalPEN) ObtenerFacturacionNetaPeriodo(
            SqlConnection conn,
            int? anio,
            int? mesDesde,
            int? mesHasta,
            int? sedeId,
            DateTime? fechaDesde = null,
            DateTime? fechaHasta = null)
        {
            string filtroFechaC = (fechaDesde.HasValue && fechaHasta.HasValue)
                ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                : @" AND YEAR(c.fecha) = @anio
                     AND (@mesDesde IS NULL OR MONTH(c.fecha) >= @mesDesde)
                     AND (@mesHasta IS NULL OR MONTH(c.fecha) <= @mesHasta) ";
            string filtroFechaNc = (fechaDesde.HasValue && fechaHasta.HasValue)
                ? " AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                : @" AND YEAR(nc.fecha) = @anio
                     AND (@mesDesde IS NULL OR MONTH(nc.fecha) >= @mesDesde)
                     AND (@mesHasta IS NULL OR MONTH(nc.fecha) <= @mesHasta) ";

            string sql = $@"
                SELECT
                    ISNULL(SUM(CASE WHEN es_nc = 0 THEN 1 ELSE 0 END), 0) AS total_docs,
                    ISNULL(SUM(monto_neto), 0) AS total_ventas
                FROM (
                    SELECT 0 AS es_nc, {SqlMontoEnSoles} AS monto_neto
                    FROM dbo.comprobante c
                    INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    {SqlTipoCambioApply}
                    WHERE c.estado = 'A'
                      AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                      {filtroFechaC}
                      AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                    UNION ALL
                    SELECT 1 AS es_nc, -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS monto_neto
                    FROM dbo.nota_credito nc
                    LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                    {SqlApplyTcNc}
                    WHERE nc.estado = 'A'
                      {filtroFechaNc}
                      AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                ) t;";

            using var cmd = new SqlCommand(sql, conn);
            if (fechaDesde.HasValue && fechaHasta.HasValue)
            {
                cmd.Parameters.Add("@fDesde", SqlDbType.Date).Value = fechaDesde.Value;
                cmd.Parameters.Add("@fHasta", SqlDbType.Date).Value = fechaHasta.Value;
            }
            else
            {
                cmd.Parameters.AddWithValue("@anio", anio ?? DateTime.Today.Year);
                cmd.Parameters.AddWithValue("@mesDesde", (object)mesDesde ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@mesHasta", (object)mesHasta ?? DBNull.Value);
            }
            cmd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
            using var dr = cmd.ExecuteReader();
            if (dr.Read())
            {
                return (
                    Convert.ToInt32(dr["total_docs"]),
                    Math.Round(Convert.ToDecimal(dr["total_ventas"]), 2)
                );
            }
            return (0, 0m);
        }

        private string ConsultarVentasYFacturacionEnBD(int? mes, int? anio, out CopilotGraficoData graficoVentas, int? sedeId = null, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            graficoVentas = null;
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            try
            {
                DateTime hoy = DateTime.Today;
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : hoy.Year);

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    // MODO RANGO EXACTO (hoy, ayer, semana, últimos N días, fechas específicas)
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        int diasRango = Math.Max(1, (fHasta.Value - fDesde.Value).Days + 1);
                        DateTime fHastaAnt = fDesde.Value.AddDays(-1);
                        DateTime fDesdeAnt = fHastaAnt.AddDays(-(diasRango - 1));

                        var (docsRango, totalRango) = ObtenerFacturacionNetaPeriodo(conn, null, null, null, sedeId, fDesde.Value, fHasta.Value);
                        var (docsRangoAnt, totalRangoAnt) = ObtenerFacturacionNetaPeriodo(conn, null, null, null, sedeId, fDesdeAnt, fHastaAnt);
                        double? varRangoPct = totalRangoAnt > 0m ? Math.Round((double)((totalRango - totalRangoAnt) / totalRangoAnt) * 100.0, 2) : null;
                        decimal ticketPromRango = docsRango > 0 ? Math.Round(totalRango / docsRango, 2) : 0m;

                        var ventasSedeR = new List<object>();
                        string sqlSedeR = $@"
                            SELECT sede, ISNULL(SUM(CASE WHEN es_nc = 0 THEN 1 ELSE 0 END), 0) AS total_docs, ISNULL(SUM(monto_neto), 0) AS total_ventas
                            FROM (
                                SELECT ISNULL(es.nombre, 'Sede Central') AS sede, 0 AS es_nc, {SqlMontoEnSoles} AS monto_neto
                                FROM dbo.comprobante c
                                INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                                LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                                LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                                {SqlTipoCambioApply}
                                WHERE c.estado = 'A'
                                  AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                                  AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta
                                  AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                                UNION ALL
                                SELECT ISNULL(es.nombre, 'Sede Central') AS sede, 1 AS es_nc, -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS monto_neto
                                FROM dbo.nota_credito nc
                                LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                                LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                                LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                                {SqlApplyTcNc}
                                WHERE nc.estado = 'A'
                                  AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta
                                  AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            ) t
                            GROUP BY sede
                            ORDER BY total_ventas DESC;";
                        using (var cmd = new SqlCommand(sqlSedeR, conn))
                        {
                            cmd.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                            cmd.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                            cmd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                decimal totS = Math.Round(Convert.ToDecimal(dr["total_ventas"]), 2);
                                ventasSedeR.Add(new
                                {
                                    sede = dr["sede"].ToString(),
                                    totalPEN = totS,
                                    docs = Convert.ToInt32(dr["total_docs"]),
                                    participacionPct = totalRango > 0m ? Math.Round((double)(totS / totalRango) * 100.0, 2) : 0.0
                                });
                            }
                        }

                        var porTipoDocR = new List<object>();
                        string sqlTdR = $@"
                            SELECT ISNULL(NULLIF(RTRIM(tdc.nombre), ''), 'OTRO') AS tipo_doc, COUNT(c.comprobante_id) AS docs, ISNULL(SUM({SqlMontoEnSoles}), 0) AS total_pen
                            FROM dbo.comprobante c
                            INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            {SqlTipoCambioApply}
                            WHERE c.estado = 'A'
                              AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                              AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            GROUP BY ISNULL(NULLIF(RTRIM(tdc.nombre), ''), 'OTRO')
                            ORDER BY total_pen DESC;";
                        using (var cmdTd = new SqlCommand(sqlTdR, conn))
                        {
                            cmdTd.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                            cmdTd.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                            cmdTd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                            using var drTd = cmdTd.ExecuteReader();
                            while (drTd.Read())
                            {
                                porTipoDocR.Add(new
                                {
                                    tipoDocumento = drTd["tipo_doc"].ToString(),
                                    comprobantes = Convert.ToInt32(drTd["docs"]),
                                    montoBrutoPEN = Math.Round(Convert.ToDecimal(drTd["total_pen"]), 2)
                                });
                            }
                        }

                        var serieDiaria = new List<object>();
                        var labelsDias = new List<string>();
                        var valsDias = new List<double>();
                        if (diasRango <= 45)
                        {
                            string sqlDia = $@"
                                SELECT fecha_dia, ISNULL(SUM(CASE WHEN es_nc = 0 THEN 1 ELSE 0 END), 0) AS docs, ISNULL(SUM(monto_neto), 0) AS total_pen
                                FROM (
                                    SELECT CAST(c.fecha AS DATE) AS fecha_dia, 0 AS es_nc, {SqlMontoEnSoles} AS monto_neto
                                    FROM dbo.comprobante c
                                    INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                                    {SqlTipoCambioApply}
                                    WHERE c.estado = 'A'
                                      AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                                      AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta
                                      AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                                    UNION ALL
                                    SELECT CAST(nc.fecha AS DATE) AS fecha_dia, 1 AS es_nc, -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS monto_neto
                                    FROM dbo.nota_credito nc
                                    LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                                    {SqlApplyTcNc}
                                    WHERE nc.estado = 'A'
                                      AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta
                                      AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                                ) t
                                GROUP BY fecha_dia
                                ORDER BY fecha_dia;";
                            using var cmdDia = new SqlCommand(sqlDia, conn);
                            cmdDia.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                            cmdDia.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                            cmdDia.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                            using var drDia = cmdDia.ExecuteReader();
                            while (drDia.Read())
                            {
                                DateTime fd = Convert.ToDateTime(drDia["fecha_dia"]);
                                decimal tdVal = Math.Round(Convert.ToDecimal(drDia["total_pen"]), 2);
                                string lbl = fd.ToString("dd/MM");
                                labelsDias.Add(lbl);
                                valsDias.Add(Math.Round((double)tdVal, 2));
                                serieDiaria.Add(new { fecha = fd.ToString("dd/MM/yyyy"), comprobantes = Convert.ToInt32(drDia["docs"]), totalNetoPEN = tdVal });
                            }

                            if (labelsDias.Count > 1)
                            {
                                graficoVentas = new CopilotGraficoData
                                {
                                    Tipo = "line",
                                    Titulo = $"Facturación Neta Diaria ({fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy})",
                                    Etiquetas = labelsDias,
                                    Valores = valsDias,
                                    Colores = new List<string> { "#0d6efd" },
                                    Nota = $"Total Neto del Rango: S/ {totalRango:N2}"
                                };
                            }
                        }

                        return JsonConvert.SerializeObject(new
                        {
                            modoConsulta = "RANGO_FECHAS",
                            filtroAplicado = new
                            {
                                fechaDesde = fDesde.Value.ToString("yyyy-MM-dd"),
                                fechaHasta = fHasta.Value.ToString("yyyy-MM-dd"),
                                dias = diasRango,
                                sede = ObtenerNombreSedeFiltro(sedeId),
                                monedaBase = "PEN",
                                incluyeIGV = true,
                                notasCreditoRestadas = true
                            },
                            sinDatos = docsRango == 0 && totalRango == 0m,
                            comprobantesRango = docsRango,
                            totalNetoRangoPEN = totalRango,
                            ticketPromedioRangoPEN = ticketPromRango,
                            comparativoPeriodoInmediatoAnterior = new
                            {
                                fechaDesde = fDesdeAnt.ToString("yyyy-MM-dd"),
                                fechaHasta = fHastaAnt.ToString("yyyy-MM-dd"),
                                comprobantes = docsRangoAnt,
                                totalPEN = totalRangoAnt,
                                variacionPct = varRangoPct
                            },
                            desglosePorTipoDocumento = porTipoDocR,
                            ventasPorSede = ventasSedeR,
                            serieDiaria = serieDiaria
                        });
                    }

                    // MODO MENSUAL / ANUAL ESTÁNDAR
                    int mesSel = mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? mes.Value : (anioSel == hoy.Year ? hoy.Month : 12);
                    int mesAnt = mesSel > 1 ? mesSel - 1 : 12;
                    int anioMesAnt = mesSel > 1 ? anioSel : anioSel - 1;

                    var (docsMes, totalMes) = ObtenerFacturacionNetaPeriodo(conn, anioSel, mesSel, mesSel, sedeId);
                    var (docsMesAnt, totalMesAnt) = ObtenerFacturacionNetaPeriodo(conn, anioMesAnt, mesAnt, mesAnt, sedeId);
                    var (docsAnio, totalAnio) = ObtenerFacturacionNetaPeriodo(conn, anioSel, null, null, sedeId);
                    var (docsAnioAntYtd, totalAnioAntYtd) = ObtenerFacturacionNetaPeriodo(conn, anioSel - 1, 1, mesSel, sedeId);
                    var (docsAnioAntFull, totalAnioAntFull) = ObtenerFacturacionNetaPeriodo(conn, anioSel - 1, null, null, sedeId);

                    double? varMesAntPct = totalMesAnt > 0m ? Math.Round((double)((totalMes - totalMesAnt) / totalMesAnt) * 100.0, 2) : null;
                    double? varAnualYtdPct = totalAnioAntYtd > 0m ? Math.Round((double)((totalAnio - totalAnioAntYtd) / totalAnioAntYtd) * 100.0, 2) : null;
                    decimal ticketPromMes = docsMes > 0 ? Math.Round(totalMes / docsMes, 2) : 0m;

                    var ventasSede = new List<(string Sede, decimal Total, int Docs)>();
                    string sqlSede = $@"
                        SELECT 
                            sede,
                            ISNULL(SUM(CASE WHEN es_nc = 0 THEN 1 ELSE 0 END), 0) AS total_docs,
                            ISNULL(SUM(monto_neto), 0) AS total_ventas
                        FROM (
                            SELECT
                                ISNULL(es.nombre, 'Sede Central') AS sede,
                                0 AS es_nc,
                                {SqlMontoEnSoles} AS monto_neto
                            FROM dbo.comprobante c
                            INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            {SqlTipoCambioApply}
                            WHERE c.estado = 'A'
                              AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                              AND YEAR(c.fecha) = @anio
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            UNION ALL
                            SELECT
                                ISNULL(es.nombre, 'Sede Central') AS sede,
                                1 AS es_nc,
                                -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS monto_neto
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            {SqlApplyTcNc}
                            WHERE nc.estado = 'A'
                              AND YEAR(nc.fecha) = @anio
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                        ) t
                        GROUP BY sede
                        ORDER BY total_ventas DESC;";
                    using (var cmd = new SqlCommand(sqlSede, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        cmd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            ventasSede.Add((dr["sede"].ToString(), Math.Round(Convert.ToDecimal(dr["total_ventas"]), 2), Convert.ToInt32(dr["total_docs"])));
                        }
                    }

                    var porTipoDoc = new List<object>();
                    string sqlTipoDoc = $@"
                        SELECT
                            ISNULL(NULLIF(RTRIM(tdc.nombre), ''), 'OTRO') AS tipo_doc,
                            COUNT(c.comprobante_id) AS docs,
                            ISNULL(SUM({SqlMontoEnSoles}), 0) AS total_pen
                        FROM dbo.comprobante c
                        INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                        LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        {SqlTipoCambioApply}
                        WHERE c.estado = 'A'
                          AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                          AND YEAR(c.fecha) = @anio
                          AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                        GROUP BY ISNULL(NULLIF(RTRIM(tdc.nombre), ''), 'OTRO')
                        ORDER BY total_pen DESC;";
                    using (var cmdTd = new SqlCommand(sqlTipoDoc, conn))
                    {
                        cmdTd.Parameters.AddWithValue("@anio", anioSel);
                        cmdTd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                        using var drTd = cmdTd.ExecuteReader();
                        while (drTd.Read())
                        {
                            porTipoDoc.Add(new
                            {
                                tipoDocumento = drTd["tipo_doc"].ToString(),
                                comprobantes = Convert.ToInt32(drTd["docs"]),
                                montoBrutoPEN = Math.Round(Convert.ToDecimal(drTd["total_pen"]), 2)
                            });
                        }
                    }

                    var labelsMeses = new List<string>();
                    var valoresMeses = new List<double>();
                    var serieMensual = new List<object>();
                    string sqlMeses = $@"
                        SELECT
                            mes_num,
                            ISNULL(SUM(CASE WHEN es_nc = 0 THEN 1 ELSE 0 END), 0) AS docs_mes,
                            ISNULL(SUM(monto_neto), 0) AS total_mes
                        FROM (
                            SELECT MONTH(c.fecha) AS mes_num, 0 AS es_nc, {SqlMontoEnSoles} AS monto_neto
                            FROM dbo.comprobante c
                            INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            {SqlTipoCambioApply}
                            WHERE c.estado = 'A'
                              AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                              AND YEAR(c.fecha) = @anio
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            UNION ALL
                            SELECT MONTH(nc.fecha) AS mes_num, 1 AS es_nc, -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS monto_neto
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            {SqlApplyTcNc}
                            WHERE nc.estado = 'A'
                              AND YEAR(nc.fecha) = @anio
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                        ) t
                        GROUP BY mes_num
                        ORDER BY mes_num;";
                    string[] nombresMeses = { "", "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Set", "Oct", "Nov", "Dic" };
                    using (var cmd = new SqlCommand(sqlMeses, conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        cmd.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            int m = Convert.ToInt32(dr["mes_num"]);
                            int dMes = Convert.ToInt32(dr["docs_mes"]);
                            decimal val = Math.Round(Convert.ToDecimal(dr["total_mes"]), 2);
                            string labelM = m <= 12 ? nombresMeses[m] : $"M{m}";
                            labelsMeses.Add(labelM);
                            valoresMeses.Add(Math.Round((double)val / 1000.0, 1));
                            serieMensual.Add(new
                            {
                                mes = m,
                                mesNombre = labelM,
                                comprobantes = dMes,
                                totalNetoPEN = val
                            });
                        }
                    }

                    if (labelsMeses.Count > 0)
                    {
                        graficoVentas = new CopilotGraficoData
                        {
                            Tipo = "bar",
                            Titulo = $"Facturación Neta Mensual {anioSel} (Miles de Soles)",
                            Etiquetas = labelsMeses,
                            Valores = valoresMeses,
                            Colores = new List<string> { "#0d6efd" },
                            Nota = $"Acumulado Anual Neto: S/ {totalAnio:N2} ({ObtenerNombreSedeFiltro(sedeId)})"
                        };
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        modoConsulta = "MENSUAL_ANUAL",
                        filtroAplicado = new
                        {
                            anio = anioSel,
                            mes = mesSel,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            monedaBase = "PEN",
                            incluyeIGV = true,
                            notasCreditoRestadas = true
                        },
                        anio = anioSel,
                        mes = mesSel,
                        mesNombre = CultureInfo.GetCultureInfo("es-PE").TextInfo.ToTitleCase(new DateTime(anioSel, mesSel, 1).ToString("MMMM", new CultureInfo("es-PE"))),
                        comprobantesMes = docsMes,
                        totalMesPEN = totalMes,
                        ticketPromedioMesPEN = ticketPromMes,
                        comparativoMesAnterior = new
                        {
                            anio = anioMesAnt,
                            mes = mesAnt,
                            comprobantes = docsMesAnt,
                            totalPEN = totalMesAnt,
                            variacionPct = varMesAntPct
                        },
                        comprobantesAnio = docsAnio,
                        totalAnioPEN = totalAnio,
                        comparativoAnioAnterior = new
                        {
                            anio = anioSel - 1,
                            ytdHastaMes = mesSel,
                            totalYtdPEN = totalAnioAntYtd,
                            docsYtd = docsAnioAntYtd,
                            variacionYtdPct = varAnualYtdPct,
                            totalAnioCompletoPEN = totalAnioAntFull,
                            docsAnioCompleto = docsAnioAntFull
                        },
                        desglosePorTipoDocumento = porTipoDoc,
                        serieMensual = serieMensual,
                        ventasPorSede = ventasSede.Select(s => new
                        {
                            sede = s.Sede,
                            totalPEN = s.Total,
                            docs = s.Docs,
                            participacionPct = totalAnio > 0m ? Math.Round((double)(s.Total / totalAnio) * 100.0, 2) : 0.0
                        })
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarRankingClientesEnBD(int? anio, int top = 10, int? mes = null, string fechaDesdeStr = null, string fechaHastaStr = null, int? sedeId = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : DateTime.Today.Year);
                int topClamp = Math.Clamp(top, 1, 30);

                string filtroFechaC = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes " : " AND YEAR(c.fecha) = @anio ");
                string filtroFechaNc = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(nc.fecha) = @anio AND MONTH(nc.fecha) = @mes " : " AND YEAR(nc.fecha) = @anio ");

                void BindFiltros(SqlCommand c)
                {
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        c.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                        c.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                    }
                    else
                    {
                        c.Parameters.AddWithValue("@anio", anioSel);
                        if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) c.Parameters.AddWithValue("@mes", mes.Value);
                    }
                    c.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                }

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    string cteMovs = $@"
                        ;WITH MovsCliente AS (
                            SELECT
                                c.proveedor_id,
                                1 AS es_doc,
                                {SqlMontoEnSoles} AS bruto_pen,
                                0.0 AS nc_pen,
                                {SqlMontoEnSoles} AS neto_pen,
                                c.fecha AS fecha_doc
                            FROM dbo.comprobante c
                            INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            {SqlTipoCambioApply}
                            WHERE c.estado = 'A'
                              AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                              {filtroFechaC}
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            UNION ALL
                            SELECT
                                c.proveedor_id,
                                0 AS es_doc,
                                0.0 AS bruto_pen,
                                (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS nc_pen,
                                -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS neto_pen,
                                nc.fecha AS fecha_doc
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            {SqlApplyTcNc}
                            WHERE nc.estado = 'A'
                              {filtroFechaNc}
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                        )";

                    decimal totalUniverso = 0m, totalBruto = 0m, totalNc = 0m;
                    int totalDocsUniverso = 0;
                    string sqlTot = cteMovs + @"
                        SELECT ISNULL(SUM(es_doc), 0) AS docs, ISNULL(SUM(bruto_pen), 0) AS bruto, ISNULL(SUM(nc_pen), 0) AS nc, ISNULL(SUM(neto_pen), 0) AS neto
                        FROM MovsCliente;";
                    using (var cmdT = new SqlCommand(sqlTot, conn))
                    {
                        BindFiltros(cmdT);
                        using var drT = cmdT.ExecuteReader();
                        if (drT.Read())
                        {
                            totalDocsUniverso = Convert.ToInt32(drT["docs"]);
                            totalBruto = Convert.ToDecimal(drT["bruto"]);
                            totalNc = Convert.ToDecimal(drT["nc"]);
                            totalUniverso = Convert.ToDecimal(drT["neto"]);
                        }
                    }

                    string sql = cteMovs + @"
                        SELECT TOP (@top)
                            ISNULL(NULLIF(RTRIM(prv.numero_ruc), ''), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS documento,
                            ISNULL(RTRIM(prv.razon_social), 'Sin Razón Social') AS razon_social,
                            ISNULL(SUM(m.es_doc), 0) AS total_docs,
                            ISNULL(SUM(m.bruto_pen), 0) AS monto_bruto,
                            ISNULL(SUM(m.nc_pen), 0) AS monto_nc,
                            ISNULL(SUM(m.neto_pen), 0) AS monto_neto,
                            MAX(CASE WHEN m.es_doc = 1 THEN m.fecha_doc END) AS ultima_compra
                        FROM MovsCliente m
                        LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = m.proveedor_id
                        GROUP BY ISNULL(NULLIF(RTRIM(prv.numero_ruc), ''), ISNULL(RTRIM(prv.num_doc_iden), '-')), ISNULL(RTRIM(prv.razon_social), 'Sin Razón Social')
                        HAVING ISNULL(SUM(m.es_doc), 0) > 0 OR ISNULL(SUM(m.neto_pen), 0) <> 0
                        ORDER BY monto_neto DESC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@top", topClamp);
                    BindFiltros(cmd);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    decimal acumuladoTop = 0m;
                    while (dr.Read())
                    {
                        int docs = Convert.ToInt32(dr["total_docs"]);
                        decimal bruto = Math.Round(Convert.ToDecimal(dr["monto_bruto"]), 2);
                        decimal ncVal = Math.Round(Convert.ToDecimal(dr["monto_nc"]), 2);
                        decimal monto = Math.Round(Convert.ToDecimal(dr["monto_neto"]), 2);
                        acumuladoTop += monto;
                        list.Add(new
                        {
                            documento = dr["documento"].ToString().Trim(),
                            cliente = dr["razon_social"].ToString().Trim(),
                            comprobantes = docs,
                            montoBrutoPEN = bruto,
                            notasCreditoPEN = ncVal,
                            montoNetoPEN = monto,
                            montoPEN = monto,
                            ticketPromedioPEN = docs > 0 ? Math.Round(monto / docs, 2) : 0m,
                            participacionPct = totalUniverso > 0m ? Math.Round((double)(monto / totalUniverso) * 100.0, 2) : 0.0,
                            ultimaCompra = dr["ultima_compra"] != DBNull.Value ? Convert.ToDateTime(dr["ultima_compra"]).ToString("dd/MM/yyyy") : "-"
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            anio = anioSel,
                            mes = mes,
                            rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            monedaBase = "PEN",
                            incluyeIGV = true,
                            notasCreditoRestadas = true
                        },
                        anio = anioSel,
                        sinDatos = list.Count == 0,
                        totalBrutoPEN = Math.Round(totalBruto, 2),
                        totalNotasCreditoPEN = Math.Round(totalNc, 2),
                        totalFacturadoNetoAnioPEN = Math.Round(totalUniverso, 2),
                        totalComprobantesAnio = totalDocsUniverso,
                        concentracionTopPct = totalUniverso > 0m ? Math.Round((double)(acumuladoTop / totalUniverso) * 100.0, 2) : 0.0,
                        topClientes = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarRankingVendedoresEnBD(int? anio, int top = 10, int? mes = null, string fechaDesdeStr = null, string fechaHastaStr = null, int? sedeId = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : DateTime.Today.Year);
                int topClamp = Math.Clamp(top, 1, 30);

                string filtroFechaC = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes " : " AND YEAR(c.fecha) = @anio ");
                string filtroFechaNc = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(nc.fecha) = @anio AND MONTH(nc.fecha) = @mes " : " AND YEAR(nc.fecha) = @anio ");

                void BindFiltros(SqlCommand c)
                {
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        c.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                        c.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                    }
                    else
                    {
                        c.Parameters.AddWithValue("@anio", anioSel);
                        if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) c.Parameters.AddWithValue("@mes", mes.Value);
                    }
                    c.Parameters.AddWithValue("@sede", (object)sedeId ?? DBNull.Value);
                }

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    string cteMovs = $@"
                        ;WITH MovsVendedor AS (
                            SELECT
                                c.vendedor_id,
                                1 AS es_doc,
                                {SqlMontoEnSoles} AS bruto_pen,
                                0.0 AS nc_pen,
                                {SqlMontoEnSoles} AS neto_pen,
                                c.fecha AS fecha_doc
                            FROM dbo.comprobante c
                            INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            {SqlTipoCambioApply}
                            WHERE c.estado = 'A'
                              AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                              {filtroFechaC}
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                            UNION ALL
                            SELECT
                                COALESCE(NULLIF(nc.vendedor_id, 0), c.vendedor_id) AS vendedor_id,
                                0 AS es_doc,
                                0.0 AS bruto_pen,
                                (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS nc_pen,
                                -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS neto_pen,
                                nc.fecha AS fecha_doc
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            {SqlApplyTcNc}
                            WHERE nc.estado = 'A'
                              {filtroFechaNc}
                              AND (@sede IS NULL OR @sede = 0 OR pes.empresa_sede_id = @sede)
                        )";

                    decimal totalUniverso = 0m;
                    string sqlTot = cteMovs + " SELECT ISNULL(SUM(neto_pen), 0) AS total_pen FROM MovsVendedor;";
                    using (var cmdT = new SqlCommand(sqlTot, conn))
                    {
                        BindFiltros(cmdT);
                        totalUniverso = Convert.ToDecimal(cmdT.ExecuteScalar() ?? 0m);
                    }

                    string sql = cteMovs + @"
                        SELECT TOP (@top)
                            ISNULL(RTRIM(prv.razon_social), 'Vendedor ' + CAST(ISNULL(m.vendedor_id, 0) AS varchar)) AS vendedor,
                            ISNULL(SUM(m.es_doc), 0) AS total_docs,
                            ISNULL(SUM(m.bruto_pen), 0) AS monto_bruto,
                            ISNULL(SUM(m.nc_pen), 0) AS monto_nc,
                            ISNULL(SUM(m.neto_pen), 0) AS monto_neto,
                            MAX(CASE WHEN m.es_doc = 1 THEN m.fecha_doc END) AS ultima_venta
                        FROM MovsVendedor m
                        LEFT JOIN dbo.vendedor v ON v.vendedor_id = m.vendedor_id
                        LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = v.proveedor_id
                        GROUP BY prv.razon_social, m.vendedor_id
                        HAVING ISNULL(SUM(m.es_doc), 0) > 0 OR ISNULL(SUM(m.neto_pen), 0) <> 0
                        ORDER BY monto_neto DESC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@top", topClamp);
                    BindFiltros(cmd);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        int docs = Convert.ToInt32(dr["total_docs"]);
                        decimal bruto = Math.Round(Convert.ToDecimal(dr["monto_bruto"]), 2);
                        decimal ncVal = Math.Round(Convert.ToDecimal(dr["monto_nc"]), 2);
                        decimal monto = Math.Round(Convert.ToDecimal(dr["monto_neto"]), 2);
                        list.Add(new
                        {
                            vendedor = dr["vendedor"].ToString().Trim(),
                            ventasCerradas = docs,
                            montoBrutoPEN = bruto,
                            notasCreditoPEN = ncVal,
                            montoTotalPEN = monto,
                            ticketPromedioPEN = docs > 0 ? Math.Round(monto / docs, 2) : 0m,
                            participacionPct = totalUniverso > 0m ? Math.Round((double)(monto / totalUniverso) * 100.0, 2) : 0.0,
                            ultimaVenta = dr["ultima_venta"] != DBNull.Value ? Convert.ToDateTime(dr["ultima_venta"]).ToString("dd/MM/yyyy") : "-"
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            anio = anioSel,
                            mes = mes,
                            rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            monedaBase = "PEN",
                            incluyeIGV = true,
                            notasCreditoRestadas = true
                        },
                        anio = anioSel,
                        sinDatos = list.Count == 0,
                        totalFacturadoNetoPEN = Math.Round(totalUniverso, 2),
                        topVendedores = list
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarComprasYProveedoresEnBD(int? anio, int top = 10, int? mes = null, string fechaDesdeStr = null, string fechaHastaStr = null, int? sedeId = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            try
            {
                int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : DateTime.Today.Year);
                int topClamp = Math.Clamp(top, 1, 30);

                string sqlTcOcApply = ConstruirApplyTcDoc("oc", "tc", "tipo_cambio");
                string sqlOcMontoSoles = $@"(CASE WHEN oc.moneda_id = 2 THEN oc.monto_total * {ExprTasaDoc("oc", "tc", "tipo_cambio")} ELSE oc.monto_total END)";
                string filtroFecha = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(oc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(oc.fecha) = @anio AND MONTH(oc.fecha) = @mes " : " AND YEAR(oc.fecha) = @anio ");
                string filtroSede = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId " : "";

                void BindFiltros(SqlCommand c)
                {
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        c.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                        c.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                    }
                    else
                    {
                        c.Parameters.AddWithValue("@anio", anioSel);
                        if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) c.Parameters.AddWithValue("@mes", mes.Value);
                    }
                    if (sedeId.HasValue && sedeId.Value > 0) c.Parameters.AddWithValue("@sedeId", sedeId.Value);
                }

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    int totalOC = 0, ordenesPEN = 0, ordenesUSD = 0;
                    decimal montoOC = 0;
                    string sqlTot = $@"
                        SELECT
                            COUNT(*) AS total_oc,
                            ISNULL(SUM(CASE WHEN oc.moneda_id = 2 THEN 1 ELSE 0 END), 0) AS oc_usd,
                            ISNULL(SUM(CASE WHEN oc.moneda_id <> 2 THEN 1 ELSE 0 END), 0) AS oc_pen,
                            ISNULL(SUM({sqlOcMontoSoles}), 0) AS total_compras
                        FROM dbo.orden_co oc
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                        {sqlTcOcApply}
                        WHERE oc.estado = 'A' {filtroFecha} {filtroSede};";
                    using (var cmd = new SqlCommand(sqlTot, conn))
                    {
                        BindFiltros(cmd);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            totalOC = Convert.ToInt32(dr["total_oc"]);
                            ordenesUSD = Convert.ToInt32(dr["oc_usd"]);
                            ordenesPEN = Convert.ToInt32(dr["oc_pen"]);
                            montoOC = Math.Round(Convert.ToDecimal(dr["total_compras"]), 2);
                        }
                    }

                    string[] nombresMeses = { "", "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Set", "Oct", "Nov", "Dic" };
                    var serieMensual = new List<object>();
                    string sqlMes = $@"
                        SELECT MONTH(oc.fecha) AS mes_num, COUNT(*) AS cant_oc, ISNULL(SUM({sqlOcMontoSoles}), 0) AS total_pen
                        FROM dbo.orden_co oc
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                        {sqlTcOcApply}
                        WHERE oc.estado = 'A' {filtroFecha} {filtroSede}
                        GROUP BY MONTH(oc.fecha)
                        ORDER BY mes_num;";
                    using (var cmdM = new SqlCommand(sqlMes, conn))
                    {
                        BindFiltros(cmdM);
                        using var drM = cmdM.ExecuteReader();
                        while (drM.Read())
                        {
                            int m = Convert.ToInt32(drM["mes_num"]);
                            serieMensual.Add(new
                            {
                                mes = m,
                                mesNombre = m <= 12 ? nombresMeses[m] : $"M{m}",
                                ordenes = Convert.ToInt32(drM["cant_oc"]),
                                totalPEN = Math.Round(Convert.ToDecimal(drM["total_pen"]), 2)
                            });
                        }
                    }

                    var listPrv = new List<object>();
                    string sqlPrv = $@"
                        SELECT TOP (@top)
                            ISNULL(NULLIF(RTRIM(prv.numero_ruc), ''), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS documento,
                            ISNULL(RTRIM(prv.razon_social), 'Sin Razón Social') AS proveedor,
                            COUNT(oc.orden_co_id) AS cant_oc,
                            ISNULL(SUM({sqlOcMontoSoles}), 0) AS total_compras,
                            MAX(oc.fecha) AS ultima_oc
                        FROM dbo.orden_co oc
                        JOIN dbo.proveedor prv ON prv.proveedor_id = oc.proveedor_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                        {sqlTcOcApply}
                        WHERE oc.estado = 'A' {filtroFecha} {filtroSede}
                        GROUP BY ISNULL(NULLIF(RTRIM(prv.numero_ruc), ''), ISNULL(RTRIM(prv.num_doc_iden), '-')), ISNULL(RTRIM(prv.razon_social), 'Sin Razón Social')
                        ORDER BY total_compras DESC;";
                    using (var cmd = new SqlCommand(sqlPrv, conn))
                    {
                        cmd.Parameters.AddWithValue("@top", topClamp);
                        BindFiltros(cmd);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            decimal totP = Math.Round(Convert.ToDecimal(dr["total_compras"]), 2);
                            listPrv.Add(new
                            {
                                ruc = dr["documento"].ToString().Trim(),
                                proveedor = dr["proveedor"].ToString().Trim(),
                                ordenes = Convert.ToInt32(dr["cant_oc"]),
                                totalPEN = totP,
                                participacionPct = montoOC > 0m ? Math.Round((double)(totP / montoOC) * 100.0, 2) : 0.0,
                                ultimaCompra = dr["ultima_oc"] != DBNull.Value ? Convert.ToDateTime(dr["ultima_oc"]).ToString("dd/MM/yyyy") : "-"
                            });
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            anio = anioSel,
                            mes = mes,
                            rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            monedaBase = "PEN"
                        },
                        anio = anioSel,
                        sinDatos = totalOC == 0,
                        totalOrdenesCompra = totalOC,
                        ordenesPEN = ordenesPEN,
                        ordenesUSD = ordenesUSD,
                        montoTotalComprasPEN = montoOC,
                        ticketPromedioOCPEN = totalOC > 0 ? Math.Round(montoOC / totalOC, 2) : 0m,
                        serieMensual = serieMensual,
                        topProveedores = listPrv
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarStockCriticoEnBD(int top = 15, int? sedeId = null)
        {
            try
            {
                int topClamp = Math.Clamp(top, 1, 30);
                string filtroSedeAlm = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId " : "";

                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();
                    string cteSaldo = $@"
                        ;WITH UltimoSaldo AS (
                            SELECT
                                s.producto_id,
                                s.almacen_id,
                                a.es_venta,
                                (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo_alm,
                                ROW_NUMBER() OVER (
                                    PARTITION BY s.producto_id, s.almacen_id
                                    ORDER BY pes.periodo_id DESC, s.mes_contable_id DESC
                                ) AS rn
                            FROM dbo.mov_alm_saldo s
                            INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                            INNER JOIN dbo.almacen a ON a.almacen_id = s.almacen_id
                            WHERE a.estado = 'A'
                              AND a.es_venta IN ('S', 'N')
                              {filtroSedeAlm}
                        ),
                        StockConsolidado AS (
                            SELECT
                                producto_id,
                                SUM(CASE WHEN es_venta = 'S' THEN saldo_alm ELSE 0 END) AS stock_comercial,
                                SUM(saldo_alm) AS stock_total
                            FROM UltimoSaldo
                            WHERE rn = 1
                            GROUP BY producto_id
                        )";

                    int totalCriticos = 0;
                    string sqlCount = cteSaldo + @"
                        SELECT COUNT(*)
                        FROM dbo.producto p
                        INNER JOIN StockConsolidado sc ON sc.producto_id = p.producto_id
                        WHERE p.estado = 'A' AND p.producto NOT LIKE 'INT%' AND sc.stock_total <= 0;";
                    using (var cmdC = new SqlCommand(sqlCount, conn))
                    {
                        if (sedeId.HasValue && sedeId.Value > 0) cmdC.Parameters.AddWithValue("@sedeId", sedeId.Value);
                        totalCriticos = Convert.ToInt32(cmdC.ExecuteScalar() ?? 0);
                    }

                    string sql = cteSaldo + @"
                        SELECT TOP (@top)
                            p.producto_id,
                            RTRIM(p.producto) AS codigo,
                            RTRIM(p.descripcion) AS descripcion,
                            RTRIM(ISNULL(p.cod_referencial, '')) AS cod_referencial,
                            ISNULL(RTRIM(fp.nombre), 'Sin familia') AS familia,
                            ISNULL(RTRIM(COALESCE(NULLIF(um.abrev, ''), um.nombre)), 'UND') AS unidad_medida,
                            sc.stock_comercial,
                            sc.stock_total
                        FROM dbo.producto p
                        INNER JOIN StockConsolidado sc ON sc.producto_id = p.producto_id
                        LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                        LEFT JOIN dbo.unidad_medida um ON um.unidad_medida_id = p.unidad_medida_id
                        WHERE p.estado = 'A'
                          AND p.producto NOT LIKE 'INT%'
                          AND sc.stock_total <= 0
                        ORDER BY sc.stock_total ASC, p.descripcion ASC;";

                    using var cmd = new SqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@top", topClamp);
                    if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var dr = cmd.ExecuteReader();
                    var list = new List<object>();
                    while (dr.Read())
                    {
                        list.Add(new
                        {
                            codigo = dr["codigo"].ToString(),
                            descripcion = dr["descripcion"].ToString(),
                            codigoReferencial = dr["cod_referencial"].ToString(),
                            familia = dr["familia"].ToString(),
                            unidadMedida = dr["unidad_medida"].ToString(),
                            stockComercial = Convert.ToDecimal(dr["stock_comercial"]),
                            stockActual = Convert.ToDecimal(dr["stock_total"])
                        });
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            almacenes = "Almacenes activos Comercial + No venta (excluido marketing/EPP)"
                        },
                        totalProductosCriticosEnCatalogo = totalCriticos,
                        coincidenciasMostradas = list.Count,
                        sinDatos = list.Count == 0,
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
                        DECLARE @ultimaFecha DATE = (SELECT CAST(MAX(fecha) AS DATE) FROM dbo.perso_marca);
                        SELECT 
                            @ultimaFecha AS ultima_fecha,
                            COUNT(DISTINCT pm.personal_id) AS con_marcacion,
                            ISNULL(SUM(CASE WHEN pm.es_falta = 'S' THEN 1 ELSE 0 END), 0) AS total_faltas,
                            ISNULL(SUM(CASE WHEN ISNULL(tard.tiene_tardanza, 0) = 1 THEN 1 ELSE 0 END), 0) AS tardanzas
                        FROM dbo.perso_marca pm
                        LEFT JOIN (
                            SELECT DISTINCT pmh.perso_marca_id, 1 AS tiene_tardanza
                            FROM dbo.perso_m_hora pmh
                            INNER JOIN dbo.hora_rem hr ON hr.hora_rem_id = pmh.hora_rem_id
                            WHERE hr.hora_rem = '006' AND ISNULL(pmh.cantidad, 0) > 0
                        ) tard ON tard.perso_marca_id = pm.perso_marca_id
                        WHERE @ultimaFecha IS NOT NULL AND CAST(pm.fecha AS DATE) = @ultimaFecha;";

                    DateTime? ultimaFecha = null;
                    int conMarca = 0, faltas = 0, tardanzas = 0;

                    using (var cmd = new SqlCommand(sqlMarca, conn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            if (dr["ultima_fecha"] != DBNull.Value) ultimaFecha = Convert.ToDateTime(dr["ultima_fecha"]);
                            conMarca = dr["con_marcacion"] != DBNull.Value ? Convert.ToInt32(dr["con_marcacion"]) : 0;
                            faltas = dr["total_faltas"] != DBNull.Value ? Convert.ToInt32(dr["total_faltas"]) : 0;
                            tardanzas = dr["tardanzas"] != DBNull.Value ? Convert.ToInt32(dr["tardanzas"]) : 0;
                        }
                    }

                    int incompletas = 0;
                    if (ultimaFecha.HasValue)
                    {
                        using var cmdInc = new SqlCommand("SELECT hora_minuto FROM dbo.perso_marca WHERE CAST(fecha AS DATE) = @f AND hora_minuto IS NOT NULL AND LTRIM(RTRIM(hora_minuto)) <> ''", conn);
                        cmdInc.Parameters.Add("@f", SqlDbType.Date).Value = ultimaFecha.Value;
                        using var drInc = cmdInc.ExecuteReader();
                        while (drInc.Read())
                        {
                            string hm = drInc["hora_minuto"]?.ToString() ?? "";
                            if (hm.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length % 2 != 0) incompletas++;
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        totalColaboradoresActivos = personalTotal,
                        fechaUltimaSincronizacion = ultimaFecha?.ToString("dd/MM/yyyy") ?? "-",
                        colaboradoresConMarcacion = conMarca,
                        tardanzas = tardanzas,
                        marcasIncompletas = incompletas,
                        totalFaltas = faltas
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private sealed class DocCandidatoMatch
        {
            public string TipoRegistro { get; set; }
            public string TipoDocumento { get; set; }
            public int DocId { get; set; }
            public string Numero { get; set; }
            public string Fecha { get; set; }
            public DateTime FechaSort { get; set; }
            public string Estado { get; set; }
            public string Entidad { get; set; }
            public string Sede { get; set; }
            public string Moneda { get; set; }
            public decimal MontoTotal { get; set; }
            public bool EsExacto { get; set; }
        }

        private string ConsultarDocumentoDetalleEnBD(string numeroDocumento, string tipoDocumento, AgentQueryRequest req)
        {
            string rawNum = (numeroDocumento ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(rawNum))
            {
                return JsonConvert.SerializeObject(new { encontrado = false, sinDatos = true, mensaje = "Debes proporcionar el número o código del documento a consultar." });
            }

            string tipoNorm = (tipoDocumento ?? "TODOS").Trim().ToUpperInvariant();
            string cleanRaw = rawNum.Replace(" ", "");
            string cleanLike = $"%{cleanRaw}%";
            string onlyNumPart = cleanRaw.Contains('-') ? cleanRaw.Split('-').Last().Trim() : cleanRaw;

            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    bool puedeVentas = TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Cotiz") || TienePermisoVentasOPedidos(req, false);
                    bool puedeCompras = TienePermisoModulo(req, "Compra");
                    bool puedeGuias = puedeVentas || TienePermisoModulo(req, "Guia", "Inventar", "Almac", "Producc");

                    var candidatos = new List<DocCandidatoMatch>();

                    // 1. Comprobantes (Factura, Boleta, Ticket, etc.)
                    if (puedeVentas && (tipoNorm == "TODOS" || tipoNorm == "COMPROBANTE"))
                    {
                        string sqlCompCand = @"
                            SELECT TOP 10
                                c.comprobante_id,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS numero_doc,
                                RTRIM(ISNULL(c.numero, '')) AS solo_num,
                                ISNULL(RTRIM(tdc.nombre), 'Comprobante') AS tipo_doc,
                                c.fecha,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha_str,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_doc,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(c.monto_total, 0) AS monto_total
                            FROM dbo.comprobante c
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE c.estado = 'A'
                              AND (
                                  RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) LIKE @likeNum
                                  OR RTRIM(ISNULL(c.numero, '')) = @exactNum
                                  OR RTRIM(ISNULL(c.numero, '')) LIKE @likeOnlyNum
                              )
                            ORDER BY CASE WHEN RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) = @rawExact THEN 0 ELSE 1 END,
                                     c.fecha DESC, c.comprobante_id DESC;";

                        using var cmd = new SqlCommand(sqlCompCand, conn);
                        cmd.Parameters.AddWithValue("@rawExact", cleanRaw);
                        cmd.Parameters.AddWithValue("@likeNum", cleanLike);
                        cmd.Parameters.AddWithValue("@exactNum", onlyNumPart);
                        cmd.Parameters.AddWithValue("@likeOnlyNum", $"%{onlyNumPart}");
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            string numFull = dr["numero_doc"].ToString();
                            string soloNum = dr["solo_num"].ToString();
                            bool exacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                                       || (string.Equals(soloNum, cleanRaw, StringComparison.OrdinalIgnoreCase) && !cleanRaw.Contains('-'));
                            candidatos.Add(new DocCandidatoMatch
                            {
                                TipoRegistro = "COMPROBANTE",
                                TipoDocumento = dr["tipo_doc"].ToString(),
                                DocId = Convert.ToInt32(dr["comprobante_id"]),
                                Numero = numFull,
                                Fecha = dr["fecha_str"].ToString(),
                                FechaSort = dr["fecha"] != DBNull.Value ? Convert.ToDateTime(dr["fecha"]) : DateTime.MinValue,
                                Estado = dr["estado_doc"].ToString(),
                                Entidad = dr["entidad"].ToString(),
                                Sede = dr["sede"].ToString(),
                                Moneda = dr["moneda"].ToString(),
                                MontoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2),
                                EsExacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }

                    // 2. Notas de Crédito
                    if (puedeVentas && (tipoNorm == "TODOS" || tipoNorm == "NOTA_CREDITO"))
                    {
                        string sqlNcCand = @"
                            SELECT TOP 10
                                nc.nota_credito_id,
                                RTRIM(ISNULL(nc.serie, '')) + '-' + RTRIM(ISNULL(nc.numero, '')) AS numero_doc,
                                ISNULL('Nota de Crédito - ' + RTRIM(tnc.nombre), 'Nota de Crédito') AS tipo_doc,
                                nc.fecha,
                                CONVERT(varchar(10), nc.fecha, 103) AS fecha_str,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_doc,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(nc.monto_total, 0) AS monto_total
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.tipo_nota_c tnc ON tnc.tipo_nota_c_id = nc.tipo_nota_c_id
                            LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = nc.estado_compro_id
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE nc.estado = 'A'
                              AND (
                                  RTRIM(ISNULL(nc.serie, '')) + '-' + RTRIM(ISNULL(nc.numero, '')) LIKE @likeNum
                                  OR RTRIM(ISNULL(nc.numero, '')) = @exactNum
                                  OR RTRIM(ISNULL(nc.numero, '')) LIKE @likeOnlyNum
                              )
                            ORDER BY CASE WHEN RTRIM(ISNULL(nc.serie, '')) + '-' + RTRIM(ISNULL(nc.numero, '')) = @rawExact THEN 0 ELSE 1 END,
                                     nc.fecha DESC, nc.nota_credito_id DESC;";

                        using var cmd = new SqlCommand(sqlNcCand, conn);
                        cmd.Parameters.AddWithValue("@rawExact", cleanRaw);
                        cmd.Parameters.AddWithValue("@likeNum", cleanLike);
                        cmd.Parameters.AddWithValue("@exactNum", onlyNumPart);
                        cmd.Parameters.AddWithValue("@likeOnlyNum", $"%{onlyNumPart}");
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            string numFull = dr["numero_doc"].ToString();
                            candidatos.Add(new DocCandidatoMatch
                            {
                                TipoRegistro = "NOTA_CREDITO",
                                TipoDocumento = dr["tipo_doc"].ToString(),
                                DocId = Convert.ToInt32(dr["nota_credito_id"]),
                                Numero = numFull,
                                Fecha = dr["fecha_str"].ToString(),
                                FechaSort = dr["fecha"] != DBNull.Value ? Convert.ToDateTime(dr["fecha"]) : DateTime.MinValue,
                                Estado = dr["estado_doc"].ToString(),
                                Entidad = dr["entidad"].ToString(),
                                Sede = dr["sede"].ToString(),
                                Moneda = dr["moneda"].ToString(),
                                MontoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2),
                                EsExacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }

                    // 3. Guías de Remisión
                    if (puedeGuias && (tipoNorm == "TODOS" || tipoNorm == "GUIA_REMISION"))
                    {
                        string sqlGuiaCand = @"
                            SELECT TOP 10
                                g.guia_remision_id,
                                RTRIM(ISNULL(g.serie, '')) + '-' + RTRIM(ISNULL(g.numero, '')) AS numero_doc,
                                ISNULL('Guía Remisión (' + RTRIM(mt.nombre) + ')', 'Guía de Remisión') AS tipo_doc,
                                g.fecha,
                                CONVERT(varchar(10), g.fecha, 103) AS fecha_str,
                                ISNULL(RTRIM(egr.nombre), '-') AS estado_doc,
                                ISNULL(RTRIM(prv.razon_social), 'Traslado / Destinatario interno') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede
                            FROM dbo.guia_remision g
                            LEFT JOIN dbo.estado_guia_r egr ON egr.estado_guia_r_id = g.estado_guia_r_id
                            LEFT JOIN dbo.motivo_trasla mt ON mt.motivo_trasla_id = g.motivo_trasla_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = g.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = g.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE g.estado = 'A'
                              AND (
                                  RTRIM(ISNULL(g.serie, '')) + '-' + RTRIM(ISNULL(g.numero, '')) LIKE @likeNum
                                  OR RTRIM(ISNULL(g.numero, '')) = @exactNum
                                  OR RTRIM(ISNULL(g.numero, '')) LIKE @likeOnlyNum
                              )
                            ORDER BY CASE WHEN RTRIM(ISNULL(g.serie, '')) + '-' + RTRIM(ISNULL(g.numero, '')) = @rawExact THEN 0 ELSE 1 END,
                                     g.fecha DESC, g.guia_remision_id DESC;";

                        using var cmd = new SqlCommand(sqlGuiaCand, conn);
                        cmd.Parameters.AddWithValue("@rawExact", cleanRaw);
                        cmd.Parameters.AddWithValue("@likeNum", cleanLike);
                        cmd.Parameters.AddWithValue("@exactNum", onlyNumPart);
                        cmd.Parameters.AddWithValue("@likeOnlyNum", $"%{onlyNumPart}");
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            string numFull = dr["numero_doc"].ToString();
                            candidatos.Add(new DocCandidatoMatch
                            {
                                TipoRegistro = "GUIA_REMISION",
                                TipoDocumento = dr["tipo_doc"].ToString(),
                                DocId = Convert.ToInt32(dr["guia_remision_id"]),
                                Numero = numFull,
                                Fecha = dr["fecha_str"].ToString(),
                                FechaSort = dr["fecha"] != DBNull.Value ? Convert.ToDateTime(dr["fecha"]) : DateTime.MinValue,
                                Estado = dr["estado_doc"].ToString(),
                                Entidad = dr["entidad"].ToString(),
                                Sede = dr["sede"].ToString(),
                                Moneda = "-",
                                MontoTotal = 0m,
                                EsExacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }

                    // 4. Cotización o Pedido de Venta
                    if (puedeVentas && (tipoNorm == "TODOS" || tipoNorm == "COTIZACION" || tipoNorm == "PEDIDO"))
                    {
                        string filtroEsPed = tipoNorm == "PEDIDO" ? " AND c.es_pedido = 'S' " : (tipoNorm == "COTIZACION" ? " AND c.es_pedido = 'N' " : "");
                        string sqlCotCand = $@"
                            SELECT TOP 10
                                c.cotiza_id,
                                RTRIM(ISNULL(c.cotiza, '')) AS numero_doc,
                                CASE WHEN c.es_pedido = 'S' THEN 'Pedido de Venta' ELSE 'Cotización' END AS tipo_doc,
                                c.fecha,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha_str,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_doc,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(c.monto_total, 0) AS monto_total
                            FROM dbo.cotiza c
                            LEFT JOIN dbo.estado_cotiza ec ON ec.estado_cotiza_id = c.estado_cotiza_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE c.estado = 'A' {filtroEsPed}
                              AND (RTRIM(ISNULL(c.cotiza, '')) LIKE @likeNum OR RTRIM(ISNULL(c.cotiza, '')) = @exactNum)
                            ORDER BY CASE WHEN RTRIM(ISNULL(c.cotiza, '')) = @exactNum THEN 0 ELSE 1 END,
                                     c.fecha DESC, c.cotiza_id DESC;";

                        using var cmd = new SqlCommand(sqlCotCand, conn);
                        cmd.Parameters.AddWithValue("@likeNum", cleanLike);
                        cmd.Parameters.AddWithValue("@exactNum", cleanRaw);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            string numFull = dr["numero_doc"].ToString();
                            candidatos.Add(new DocCandidatoMatch
                            {
                                TipoRegistro = "COTIZACION_PEDIDO",
                                TipoDocumento = dr["tipo_doc"].ToString(),
                                DocId = Convert.ToInt32(dr["cotiza_id"]),
                                Numero = numFull,
                                Fecha = dr["fecha_str"].ToString(),
                                FechaSort = dr["fecha"] != DBNull.Value ? Convert.ToDateTime(dr["fecha"]) : DateTime.MinValue,
                                Estado = dr["estado_doc"].ToString(),
                                Entidad = dr["entidad"].ToString(),
                                Sede = dr["sede"].ToString(),
                                Moneda = dr["moneda"].ToString(),
                                MontoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2),
                                EsExacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }

                    // 5. Orden de Compra
                    if (puedeCompras && (tipoNorm == "TODOS" || tipoNorm == "ORDEN_COMPRA"))
                    {
                        string sqlOcCand = @"
                            SELECT TOP 10
                                oc.orden_co_id,
                                RTRIM(ISNULL(oc.orden_co, '')) AS numero_doc,
                                'Orden de Compra' AS tipo_doc,
                                oc.fecha,
                                CONVERT(varchar(10), oc.fecha, 103) AS fecha_str,
                                ISNULL(RTRIM(eoc.nombre), '-') AS estado_doc,
                                ISNULL(RTRIM(prv.razon_social), 'Proveedor no especificado') AS entidad,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN oc.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(oc.monto_total, 0) AS monto_total
                            FROM dbo.orden_co oc
                            LEFT JOIN dbo.estado_orden_co eoc ON eoc.estado_orden_co_id = oc.estado_orden_co_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = oc.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE oc.estado = 'A'
                              AND (RTRIM(ISNULL(oc.orden_co, '')) LIKE @likeNum OR RTRIM(ISNULL(oc.orden_co, '')) = @exactNum)
                            ORDER BY CASE WHEN RTRIM(ISNULL(oc.orden_co, '')) = @exactNum THEN 0 ELSE 1 END,
                                     oc.fecha DESC, oc.orden_co_id DESC;";

                        using var cmd = new SqlCommand(sqlOcCand, conn);
                        cmd.Parameters.AddWithValue("@likeNum", cleanLike);
                        cmd.Parameters.AddWithValue("@exactNum", cleanRaw);
                        using var dr = cmd.ExecuteReader();
                        while (dr.Read())
                        {
                            string numFull = dr["numero_doc"].ToString();
                            candidatos.Add(new DocCandidatoMatch
                            {
                                TipoRegistro = "ORDEN_COMPRA",
                                TipoDocumento = dr["tipo_doc"].ToString(),
                                DocId = Convert.ToInt32(dr["orden_co_id"]),
                                Numero = numFull,
                                Fecha = dr["fecha_str"].ToString(),
                                FechaSort = dr["fecha"] != DBNull.Value ? Convert.ToDateTime(dr["fecha"]) : DateTime.MinValue,
                                Estado = dr["estado_doc"].ToString(),
                                Entidad = dr["entidad"].ToString(),
                                Sede = dr["sede"].ToString(),
                                Moneda = dr["moneda"].ToString(),
                                MontoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2),
                                EsExacto = string.Equals(numFull, cleanRaw, StringComparison.OrdinalIgnoreCase)
                            });
                        }
                    }

                    if (candidatos.Count == 0)
                    {
                        return JsonConvert.SerializeObject(new
                        {
                            encontrado = false,
                            sinDatos = true,
                            numeroBuscado = numeroDocumento,
                            tipoBuscado = tipoNorm,
                            mensaje = $"No se encontró ningún documento activo con número '{numeroDocumento}'."
                        });
                    }

                    var exactos = candidatos.Where(c => c.EsExacto).ToList();
                    DocCandidatoMatch elegido = exactos.Count == 1
                        ? exactos[0]
                        : (candidatos.Count == 1 ? candidatos[0] : null);

                    if (elegido == null)
                    {
                        var listaDesambiguar = (exactos.Count > 1 ? exactos : candidatos)
                            .OrderByDescending(c => c.EsExacto)
                            .ThenByDescending(c => c.FechaSort)
                            .Take(12)
                            .Select(c => new
                            {
                                tipoRegistro = c.TipoRegistro,
                                tipoDocumento = c.TipoDocumento,
                                numero = c.Numero,
                                fecha = c.Fecha,
                                entidad = c.Entidad,
                                sede = c.Sede,
                                moneda = c.Moneda,
                                montoTotal = c.MontoTotal,
                                estado = c.Estado
                            })
                            .ToList();

                        return JsonConvert.SerializeObject(new
                        {
                            encontrado = false,
                            multiplesCoincidencias = true,
                            numeroBuscado = numeroDocumento,
                            totalCoincidencias = candidatos.Count,
                            mensaje = $"Se encontraron {candidatos.Count} documentos coincidentes con '{numeroDocumento}'. Confirma con el número exacto o indica el tipoDocumento.",
                            coincidencias = listaDesambiguar
                        });
                    }

                    // Cargar detalle completo del documento único elegido
                    if (elegido.TipoRegistro == "COMPROBANTE")
                    {
                        string sqlComp = @"
                            SELECT
                                c.comprobante_id,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS numero_doc,
                                ISNULL(RTRIM(tdc.nombre), 'Comprobante') AS tipo_doc,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_comprobante,
                                ISNULL(RTRIM(esu.nombre), '-') AS estado_sunat,
                                ISNULL(RTRIM(tcp.nombre), '-') AS condicion_pago,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_cliente,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS cliente,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(c.monto_tc, 0) AS tc,
                                ISNULL(c.monto_bruto, 0) AS monto_bruto,
                                ISNULL(c.monto_igv, 0) AS monto_igv,
                                ISNULL(c.monto_total, 0) AS monto_total,
                                (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0)) AS pagado_doc,
                                ISNULL(RTRIM(vprv.razon_social), 'No asignado') AS vendedor,
                                ISNULL(RTRIM(c.observa), '') AS observacion
                            FROM dbo.comprobante c
                            OUTER APPLY (SELECT ISNULL(SUM(cc.monto), 0) AS cobrado FROM dbo.compro_cobra cc WHERE cc.comprobante_id = c.comprobante_id AND cc.estado = 'A') x
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                            LEFT JOIN dbo.estado_sunat esu ON esu.estado_sunat_id = c.estado_sunat_id
                            LEFT JOIN dbo.tipo_c_pago tcp ON tcp.tipo_c_pago_id = c.tipo_c_pago_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                            LEFT JOIN dbo.proveedor vprv ON vprv.proveedor_id = v.proveedor_id
                            WHERE c.comprobante_id = @id;";

                        using var cmd = new SqlCommand(sqlComp, conn);
                        cmd.Parameters.AddWithValue("@id", elegido.DocId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            decimal mTotal = Convert.ToDecimal(dr["monto_total"]);
                            decimal pagado = Convert.ToDecimal(dr["pagado_doc"]);
                            var cab = new
                            {
                                tipoRegistro = "COMPROBANTE",
                                tipoDocumento = dr["tipo_doc"].ToString(),
                                numero = dr["numero_doc"].ToString(),
                                fecha = dr["fecha"].ToString(),
                                estado = dr["estado_comprobante"].ToString(),
                                estadoSunat = dr["estado_sunat"].ToString(),
                                condicionPago = dr["condicion_pago"].ToString(),
                                cliente = dr["cliente"].ToString(),
                                documentoCliente = dr["doc_cliente"].ToString(),
                                sede = dr["sede"].ToString(),
                                vendedor = dr["vendedor"].ToString(),
                                moneda = dr["moneda"].ToString(),
                                tipoCambio = Convert.ToDecimal(dr["tc"]),
                                montoBruto = Math.Round(Convert.ToDecimal(dr["monto_bruto"]), 2),
                                igv = Math.Round(Convert.ToDecimal(dr["monto_igv"]), 2),
                                montoTotal = Math.Round(mTotal, 2),
                                pagado = Math.Round(pagado, 2),
                                saldoPendiente = Math.Round(Math.Max(0m, mTotal - pagado), 2),
                                observacion = dr["observacion"].ToString()
                            };
                            dr.Close();

                            var items = new List<object>();
                            string sqlDet = @"
                                SELECT TOP 40
                                    ISNULL(RTRIM(p.producto), '-') AS codigo,
                                    ISNULL(RTRIM(cp.descripcion), RTRIM(ISNULL(p.descripcion, ''))) AS descripcion,
                                    cp.cantidad,
                                    cp.precio_unitario,
                                    cp.monto_total
                                FROM dbo.comprob_prod cp
                                LEFT JOIN dbo.producto p ON p.producto_id = cp.producto_id
                                WHERE cp.comprobante_id = @id AND cp.estado = 'A'
                                ORDER BY cp.comprob_prod_id;";
                            using (var cmdD = new SqlCommand(sqlDet, conn))
                            {
                                cmdD.Parameters.AddWithValue("@id", elegido.DocId);
                                using var drD = cmdD.ExecuteReader();
                                while (drD.Read())
                                {
                                    items.Add(new
                                    {
                                        codigo = drD["codigo"].ToString(),
                                        descripcion = drD["descripcion"].ToString(),
                                        cantidad = Convert.ToDecimal(drD["cantidad"]),
                                        precioUnitario = Math.Round(Convert.ToDecimal(drD["precio_unitario"]), 2),
                                        montoTotal = Math.Round(Convert.ToDecimal(drD["monto_total"]), 2)
                                    });
                                }
                            }

                            var ncAsociadas = new List<object>();
                            using (var cmdNc = new SqlCommand(@"
                                SELECT RTRIM(ISNULL(nc.serie,'')) + '-' + RTRIM(ISNULL(nc.numero,'')) AS num_nc,
                                       CONVERT(varchar(10), nc.fecha, 103) AS fecha,
                                       ISNULL(RTRIM(tnc.nombre), 'NC') AS motivo,
                                       nc.monto_total
                                FROM dbo.nota_credito nc
                                LEFT JOIN dbo.tipo_nota_c tnc ON tnc.tipo_nota_c_id = nc.tipo_nota_c_id
                                WHERE nc.comprobante_id = @id AND nc.estado = 'A';", conn))
                            {
                                cmdNc.Parameters.AddWithValue("@id", elegido.DocId);
                                using var drNc = cmdNc.ExecuteReader();
                                while (drNc.Read())
                                {
                                    ncAsociadas.Add(new
                                    {
                                        numero = drNc["num_nc"].ToString(),
                                        fecha = drNc["fecha"].ToString(),
                                        motivo = drNc["motivo"].ToString(),
                                        montoTotal = Math.Round(Convert.ToDecimal(drNc["monto_total"]), 2)
                                    });
                                }
                            }

                            return JsonConvert.SerializeObject(new { encontrado = true, documento = cab, notasCreditoAsociadas = ncAsociadas, totalItemsMostrados = items.Count, items = items });
                        }
                    }
                    else if (elegido.TipoRegistro == "NOTA_CREDITO")
                    {
                        string sqlNcDet = @"
                            SELECT
                                RTRIM(ISNULL(nc.serie, '')) + '-' + RTRIM(ISNULL(nc.numero, '')) AS numero_doc,
                                ISNULL('Nota de Crédito - ' + RTRIM(tnc.nombre), 'Nota de Crédito') AS tipo_doc,
                                CONVERT(varchar(10), nc.fecha, 103) AS fecha,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_nc,
                                ISNULL(RTRIM(esu.nombre), '-') AS estado_sunat,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS comp_ref,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_cliente,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS cliente,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(nc.monto_bruto, 0) AS monto_bruto,
                                ISNULL(nc.monto_igv, 0) AS monto_igv,
                                ISNULL(nc.monto_total, 0) AS monto_total,
                                ISNULL(RTRIM(nc.observa), '') AS observacion
                            FROM dbo.nota_credito nc
                            LEFT JOIN dbo.tipo_nota_c tnc ON tnc.tipo_nota_c_id = nc.tipo_nota_c_id
                            LEFT JOIN dbo.estado_compro ec ON ec.estado_compro_id = nc.estado_compro_id
                            LEFT JOIN dbo.estado_sunat esu ON esu.estado_sunat_id = nc.estado_sunat_id
                            LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE nc.nota_credito_id = @id;";

                        using var cmd = new SqlCommand(sqlNcDet, conn);
                        cmd.Parameters.AddWithValue("@id", elegido.DocId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            var cab = new
                            {
                                tipoRegistro = "NOTA_CREDITO",
                                tipoDocumento = dr["tipo_doc"].ToString(),
                                numero = dr["numero_doc"].ToString(),
                                comprobanteReferencia = dr["comp_ref"].ToString(),
                                fecha = dr["fecha"].ToString(),
                                estado = dr["estado_nc"].ToString(),
                                estadoSunat = dr["estado_sunat"].ToString(),
                                cliente = dr["cliente"].ToString(),
                                documentoCliente = dr["doc_cliente"].ToString(),
                                sede = dr["sede"].ToString(),
                                moneda = dr["moneda"].ToString(),
                                montoBruto = Math.Round(Convert.ToDecimal(dr["monto_bruto"]), 2),
                                igv = Math.Round(Convert.ToDecimal(dr["monto_igv"]), 2),
                                montoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2),
                                observacion = dr["observacion"].ToString()
                            };
                            dr.Close();

                            var items = new List<object>();
                            string sqlDet = @"
                                SELECT TOP 40
                                    ISNULL(RTRIM(p.producto), '-') AS codigo,
                                    ISNULL(RTRIM(ncp.descripcion), RTRIM(ISNULL(p.descripcion, ''))) AS descripcion,
                                    ncp.cantidad,
                                    ncp.precio_unitario,
                                    ncp.monto_total
                                FROM dbo.nota_c_prod ncp
                                LEFT JOIN dbo.producto p ON p.producto_id = ncp.producto_id
                                WHERE ncp.nota_credito_id = @id AND ncp.estado = 'A'
                                ORDER BY ncp.nota_c_prod_id;";
                            using var cmdD = new SqlCommand(sqlDet, conn);
                            cmdD.Parameters.AddWithValue("@id", elegido.DocId);
                            using var drD = cmdD.ExecuteReader();
                            while (drD.Read())
                            {
                                items.Add(new
                                {
                                    codigo = drD["codigo"].ToString(),
                                    descripcion = drD["descripcion"].ToString(),
                                    cantidad = Convert.ToDecimal(drD["cantidad"]),
                                    precioUnitario = Math.Round(Convert.ToDecimal(drD["precio_unitario"]), 2),
                                    montoTotal = Math.Round(Convert.ToDecimal(drD["monto_total"]), 2)
                                });
                            }

                            return JsonConvert.SerializeObject(new { encontrado = true, documento = cab, totalItemsMostrados = items.Count, items = items });
                        }
                    }
                    else if (elegido.TipoRegistro == "GUIA_REMISION")
                    {
                        string sqlGDet = @"
                            SELECT
                                RTRIM(ISNULL(g.serie, '')) + '-' + RTRIM(ISNULL(g.numero, '')) AS numero_doc,
                                ISNULL('Guía Remisión (' + RTRIM(mt.nombre) + ')', 'Guía de Remisión') AS tipo_doc,
                                CONVERT(varchar(10), g.fecha, 103) AS fecha,
                                ISNULL(CONVERT(varchar(10), g.fec_ini_tra, 103), '-') AS fecha_traslado,
                                ISNULL(RTRIM(egr.nombre), '-') AS estado_guia,
                                ISNULL(RTRIM(esu.nombre), '-') AS estado_sunat,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_destinatario,
                                ISNULL(RTRIM(prv.razon_social), 'Traslado / Destinatario interno') AS destinatario,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                ISNULL(RTRIM(g.punto_partida), '-') AS punto_partida,
                                ISNULL(RTRIM(g.punto_llegada), '-') AS punto_llegada,
                                ISNULL(g.peso_b_total, 0) AS peso_total,
                                RTRIM(ISNULL(g.serie_d_ref, '')) + '-' + RTRIM(ISNULL(g.numero_d_ref, '')) AS doc_ref,
                                ISNULL(RTRIM(g.observa), '') AS observacion
                            FROM dbo.guia_remision g
                            LEFT JOIN dbo.estado_guia_r egr ON egr.estado_guia_r_id = g.estado_guia_r_id
                            LEFT JOIN dbo.estado_sunat esu ON esu.estado_sunat_id = g.estado_sunat_id
                            LEFT JOIN dbo.motivo_trasla mt ON mt.motivo_trasla_id = g.motivo_trasla_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = g.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = g.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE g.guia_remision_id = @id;";

                        using var cmd = new SqlCommand(sqlGDet, conn);
                        cmd.Parameters.AddWithValue("@id", elegido.DocId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            var cab = new
                            {
                                tipoRegistro = "GUIA_REMISION",
                                tipoDocumento = dr["tipo_doc"].ToString(),
                                numero = dr["numero_doc"].ToString(),
                                fecha = dr["fecha"].ToString(),
                                fechaInicioTraslado = dr["fecha_traslado"].ToString(),
                                estado = dr["estado_guia"].ToString(),
                                estadoSunat = dr["estado_sunat"].ToString(),
                                destinatario = dr["destinatario"].ToString(),
                                documentoDestinatario = dr["doc_destinatario"].ToString(),
                                sede = dr["sede"].ToString(),
                                puntoPartida = dr["punto_partida"].ToString(),
                                puntoLlegada = dr["punto_llegada"].ToString(),
                                pesoBrutoTotal = Math.Round(Convert.ToDecimal(dr["peso_total"]), 2),
                                documentoReferencia = dr["doc_ref"].ToString().Trim('-'),
                                observacion = dr["observacion"].ToString()
                            };
                            dr.Close();

                            var items = new List<object>();
                            string sqlDet = @"
                                SELECT TOP 40
                                    ISNULL(RTRIM(gp.cod_produ), '-') AS codigo,
                                    ISNULL(RTRIM(gp.descripcion), '') AS descripcion,
                                    ISNULL(gp.cantidad, 0) AS cantidad,
                                    ISNULL(gp.peso_bruto, 0) AS peso_bruto
                                FROM dbo.guia_r_prod gp
                                WHERE gp.guia_remision_id = @id AND gp.estado = 'A'
                                ORDER BY gp.guia_r_prod_id;";
                            using var cmdD = new SqlCommand(sqlDet, conn);
                            cmdD.Parameters.AddWithValue("@id", elegido.DocId);
                            using var drD = cmdD.ExecuteReader();
                            while (drD.Read())
                            {
                                items.Add(new
                                {
                                    codigo = drD["codigo"].ToString(),
                                    descripcion = drD["descripcion"].ToString(),
                                    cantidad = Convert.ToDecimal(drD["cantidad"]),
                                    pesoBruto = Math.Round(Convert.ToDecimal(drD["peso_bruto"]), 2)
                                });
                            }

                            return JsonConvert.SerializeObject(new { encontrado = true, documento = cab, totalItemsMostrados = items.Count, items = items });
                        }
                    }
                    else if (elegido.TipoRegistro == "COTIZACION_PEDIDO")
                    {
                        string sqlCot = @"
                            SELECT
                                RTRIM(ISNULL(c.cotiza, '')) AS numero_doc,
                                CASE WHEN c.es_pedido = 'S' THEN 'Pedido de Venta' ELSE 'Cotización' END AS tipo_doc,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha,
                                ISNULL(RTRIM(ec.nombre), '-') AS estado_cot,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_cliente,
                                ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS cliente,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(c.monto_tc, 0) AS tc,
                                ISNULL(c.monto_total, 0) AS monto_total,
                                ISNULL(RTRIM(vprv.razon_social), 'No asignado') AS vendedor
                            FROM dbo.cotiza c
                            LEFT JOIN dbo.estado_cotiza ec ON ec.estado_cotiza_id = c.estado_cotiza_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                            LEFT JOIN dbo.proveedor vprv ON vprv.proveedor_id = v.proveedor_id
                            WHERE c.cotiza_id = @id;";

                        using var cmd = new SqlCommand(sqlCot, conn);
                        cmd.Parameters.AddWithValue("@id", elegido.DocId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            var cab = new
                            {
                                tipoRegistro = "COTIZACION_PEDIDO",
                                tipoDocumento = dr["tipo_doc"].ToString(),
                                numero = dr["numero_doc"].ToString(),
                                fecha = dr["fecha"].ToString(),
                                estado = dr["estado_cot"].ToString(),
                                cliente = dr["cliente"].ToString(),
                                documentoCliente = dr["doc_cliente"].ToString(),
                                sede = dr["sede"].ToString(),
                                vendedor = dr["vendedor"].ToString(),
                                moneda = dr["moneda"].ToString(),
                                tipoCambio = Convert.ToDecimal(dr["tc"]),
                                montoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2)
                            };
                            dr.Close();

                            var items = new List<object>();
                            string sqlDet = @"
                                SELECT TOP 40
                                    ISNULL(RTRIM(p.producto), '-') AS codigo,
                                    ISNULL(RTRIM(cp.descripcion), RTRIM(ISNULL(p.descripcion, ''))) AS descripcion,
                                    cp.cantidad,
                                    cp.precio_unitario,
                                    cp.monto_total
                                FROM dbo.cotiza_prod cp
                                LEFT JOIN dbo.producto p ON p.producto_id = cp.producto_id
                                WHERE cp.cotiza_id = @id AND cp.estado = 'A'
                                ORDER BY cp.cotiza_prod_id;";
                            using var cmdD = new SqlCommand(sqlDet, conn);
                            cmdD.Parameters.AddWithValue("@id", elegido.DocId);
                            using var drD = cmdD.ExecuteReader();
                            while (drD.Read())
                            {
                                items.Add(new
                                {
                                    codigo = drD["codigo"].ToString(),
                                    descripcion = drD["descripcion"].ToString(),
                                    cantidad = Convert.ToDecimal(drD["cantidad"]),
                                    precioUnitario = Math.Round(Convert.ToDecimal(drD["precio_unitario"]), 2),
                                    montoTotal = Math.Round(Convert.ToDecimal(drD["monto_total"]), 2)
                                });
                            }

                            return JsonConvert.SerializeObject(new { encontrado = true, documento = cab, totalItemsMostrados = items.Count, items = items });
                        }
                    }
                    else if (elegido.TipoRegistro == "ORDEN_COMPRA")
                    {
                        string sqlOc = @"
                            SELECT
                                RTRIM(ISNULL(oc.orden_co, '')) AS numero_doc,
                                'Orden de Compra' AS tipo_doc,
                                CONVERT(varchar(10), oc.fecha, 103) AS fecha,
                                ISNULL(RTRIM(eoc.nombre), '-') AS estado_oc,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_prov,
                                ISNULL(RTRIM(prv.razon_social), 'Proveedor no especificado') AS proveedor,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                CASE WHEN oc.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                ISNULL(oc.tipo_cambio, 0) AS tc,
                                ISNULL(oc.monto_total, 0) AS monto_total
                            FROM dbo.orden_co oc
                            LEFT JOIN dbo.estado_orden_co eoc ON eoc.estado_orden_co_id = oc.estado_orden_co_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = oc.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE oc.orden_co_id = @id;";

                        using var cmd = new SqlCommand(sqlOc, conn);
                        cmd.Parameters.AddWithValue("@id", elegido.DocId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            var cab = new
                            {
                                tipoRegistro = "ORDEN_COMPRA",
                                tipoDocumento = dr["tipo_doc"].ToString(),
                                numero = dr["numero_doc"].ToString(),
                                fecha = dr["fecha"].ToString(),
                                estado = dr["estado_oc"].ToString(),
                                proveedor = dr["proveedor"].ToString(),
                                documentoProveedor = dr["doc_prov"].ToString(),
                                sede = dr["sede"].ToString(),
                                moneda = dr["moneda"].ToString(),
                                tipoCambio = Convert.ToDecimal(dr["tc"]),
                                montoTotal = Math.Round(Convert.ToDecimal(dr["monto_total"]), 2)
                            };
                            dr.Close();

                            var items = new List<object>();
                            string sqlDet = @"
                                SELECT TOP 40
                                    ISNULL(RTRIM(p.producto), '-') AS codigo,
                                    ISNULL(RTRIM(ocp.descripcion), RTRIM(ISNULL(p.descripcion, ''))) AS descripcion,
                                    ocp.cantidad,
                                    ISNULL(ocp.cant_ing, 0) AS cantidad_ingresada,
                                    ocp.precio_unitario,
                                    ocp.monto_total
                                FROM dbo.orden_c_prod ocp
                                LEFT JOIN dbo.producto p ON p.producto_id = ocp.producto_id
                                WHERE ocp.orden_co_id = @id AND ocp.estado = 'A'
                                ORDER BY ocp.orden_c_prod_id;";
                            using var cmdD = new SqlCommand(sqlDet, conn);
                            cmdD.Parameters.AddWithValue("@id", elegido.DocId);
                            using var drD = cmdD.ExecuteReader();
                            while (drD.Read())
                            {
                                items.Add(new
                                {
                                    codigo = drD["codigo"].ToString(),
                                    descripcion = drD["descripcion"].ToString(),
                                    cantidadSolicitada = Convert.ToDecimal(drD["cantidad"]),
                                    cantidadIngresada = Convert.ToDecimal(drD["cantidad_ingresada"]),
                                    precioUnitario = Math.Round(Convert.ToDecimal(drD["precio_unitario"]), 2),
                                    montoTotal = Math.Round(Convert.ToDecimal(drD["monto_total"]), 2)
                                });
                            }

                            return JsonConvert.SerializeObject(new { encontrado = true, documento = cab, totalItemsMostrados = items.Count, items = items });
                        }
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        encontrado = false,
                        sinDatos = true,
                        numeroBuscado = numeroDocumento,
                        mensaje = $"No se pudo leer el detalle de '{numeroDocumento}'."
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarFichaEntidadEnBD(string entidadFiltro, int anioSel, int? sedeId, AgentQueryRequest req)
        {
            string qTrim = (entidadFiltro ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(qTrim))
            {
                return JsonConvert.SerializeObject(new { encontrado = false, sinDatos = true, mensaje = "Debes indicar el RUC, DNI o nombre de la empresa/persona a consultar." });
            }

            try
            {
                string connStr = GetConnectionString();
                using var conn = new SqlConnection(connStr);
                conn.Open();

                var candidatos = new List<(int Id, string RucDni, string Ruc, string Dni, string Razon, string Tel, string Email, string Dir, bool EsExacto, int DocsHistoricos)>();
                string sqlFind = @"
                    SELECT TOP 10
                        prv.proveedor_id,
                        RTRIM(ISNULL(NULLIF(prv.numero_ruc, ''), ISNULL(prv.num_doc_iden, '-'))) AS doc_principal,
                        RTRIM(ISNULL(prv.numero_ruc, '')) AS ruc,
                        RTRIM(ISNULL(prv.num_doc_iden, '')) AS dni,
                        RTRIM(ISNULL(prv.razon_social, 'Sin Razón Social')) AS razon_social,
                        RTRIM(ISNULL(prv.telefono, '')) AS telefono,
                        RTRIM(ISNULL(prv.email, '')) AS email,
                        RTRIM(ISNULL(prv.nombre_via, '')) AS direccion,
                        (
                            (SELECT COUNT(*) FROM dbo.comprobante c2 WHERE c2.proveedor_id = prv.proveedor_id AND c2.estado = 'A')
                            + (SELECT COUNT(*) FROM dbo.orden_co o2 WHERE o2.proveedor_id = prv.proveedor_id AND o2.estado = 'A')
                        ) AS docs_historicos
                    FROM dbo.proveedor prv
                    WHERE prv.estado = 'A'
                      AND (
                          RTRIM(ISNULL(prv.numero_ruc, '')) = @exact
                          OR RTRIM(ISNULL(prv.num_doc_iden, '')) = @exact
                          OR RTRIM(ISNULL(prv.razon_social, '')) = @exact
                          OR RTRIM(ISNULL(prv.razon_social, '')) LIKE @like
                          OR RTRIM(ISNULL(prv.numero_ruc, '')) LIKE @like
                          OR RTRIM(ISNULL(prv.num_doc_iden, '')) LIKE @like
                      )
                    ORDER BY CASE WHEN RTRIM(ISNULL(prv.numero_ruc, '')) = @exact AND RTRIM(ISNULL(prv.num_doc_iden, '')) = @exact THEN 0
                                  WHEN RTRIM(ISNULL(prv.numero_ruc, '')) = @exact OR RTRIM(ISNULL(prv.num_doc_iden, '')) = @exact THEN 1
                                  WHEN RTRIM(ISNULL(prv.razon_social, '')) = @exact THEN 2
                                  ELSE 3 END,
                             docs_historicos DESC,
                             prv.proveedor_id DESC;";

                using (var cmdF = new SqlCommand(sqlFind, conn))
                {
                    cmdF.Parameters.AddWithValue("@exact", qTrim);
                    cmdF.Parameters.AddWithValue("@like", $"%{qTrim}%");
                    using var drF = cmdF.ExecuteReader();
                    while (drF.Read())
                    {
                        string ruc = drF["ruc"].ToString();
                        string dni = drF["dni"].ToString();
                        string rs = drF["razon_social"].ToString();
                        bool exacto = string.Equals(ruc, qTrim, StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(dni, qTrim, StringComparison.OrdinalIgnoreCase)
                                   || string.Equals(rs, qTrim, StringComparison.OrdinalIgnoreCase);
                        candidatos.Add((
                            Convert.ToInt32(drF["proveedor_id"]),
                            drF["doc_principal"].ToString(),
                            ruc,
                            dni,
                            rs,
                            drF["telefono"].ToString(),
                            drF["email"].ToString(),
                            drF["direccion"].ToString(),
                            exacto,
                            Convert.ToInt32(drF["docs_historicos"])
                        ));
                    }
                }

                if (candidatos.Count == 0)
                {
                    return JsonConvert.SerializeObject(new
                    {
                        encontrado = false,
                        sinDatos = true,
                        entidadBuscada = entidadFiltro,
                        mensaje = $"No se encontró ningún cliente o proveedor activo con '{entidadFiltro}'."
                    });
                }

                var exactos = candidatos.Where(c => c.EsExacto).ToList();
                if (exactos.Count == 0 && candidatos.Count > 1)
                {
                    return JsonConvert.SerializeObject(new
                    {
                        encontrado = false,
                        multiplesCoincidencias = true,
                        entidadBuscada = entidadFiltro,
                        totalCoincidencias = candidatos.Count,
                        mensaje = $"Se encontraron {candidatos.Count} entidades que coinciden con '{entidadFiltro}'. Precisa cuál RUC o razón social deseas consultar.",
                        coincidencias = candidatos.Select(c => new
                        {
                            documento = c.RucDni,
                            razonSocial = c.Razon,
                            telefono = c.Tel,
                            email = c.Email
                        })
                    });
                }

                var ent = exactos.Count >= 1 ? exactos[0] : candidatos[0];
                string filtroSedePes = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId " : "";

                // 1. Ventas netas (año consultado y 12M móviles)
                decimal brutoAnio = 0m, ncAnio = 0m, netoAnio = 0m, neto12m = 0m;
                int docsAnio = 0, docs12m = 0;
                string ultCompra = "-";
                string sqlVtasEnt = $@"
                    SELECT
                        ISNULL(SUM(CASE WHEN en_anio = 1 AND es_doc = 1 THEN 1 ELSE 0 END), 0) AS docs_anio,
                        ISNULL(SUM(CASE WHEN en_anio = 1 THEN bruto_pen ELSE 0 END), 0) AS bruto_anio,
                        ISNULL(SUM(CASE WHEN en_anio = 1 THEN nc_pen ELSE 0 END), 0) AS nc_anio,
                        ISNULL(SUM(CASE WHEN en_anio = 1 THEN neto_pen ELSE 0 END), 0) AS neto_anio,
                        ISNULL(SUM(CASE WHEN en_12m = 1 AND es_doc = 1 THEN 1 ELSE 0 END), 0) AS docs_12m,
                        ISNULL(SUM(CASE WHEN en_12m = 1 THEN neto_pen ELSE 0 END), 0) AS neto_12m,
                        CONVERT(varchar(10), MAX(CASE WHEN es_doc = 1 THEN fecha_doc END), 103) AS ult_compra
                    FROM (
                        SELECT
                            1 AS es_doc,
                            CASE WHEN YEAR(c.fecha) = @anio THEN 1 ELSE 0 END AS en_anio,
                            CASE WHEN c.fecha >= DATEADD(MONTH, -12, CAST(GETDATE() AS DATE)) THEN 1 ELSE 0 END AS en_12m,
                            {SqlMontoEnSoles} AS bruto_pen,
                            0.0 AS nc_pen,
                            {SqlMontoEnSoles} AS neto_pen,
                            c.fecha AS fecha_doc
                        FROM dbo.comprobante c
                        INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        {SqlTipoCambioApply}
                        WHERE c.estado = 'A' AND c.proveedor_id = @prvId
                          AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                          {filtroSedePes}
                        UNION ALL
                        SELECT
                            0 AS es_doc,
                            CASE WHEN YEAR(nc.fecha) = @anio THEN 1 ELSE 0 END AS en_anio,
                            CASE WHEN nc.fecha >= DATEADD(MONTH, -12, CAST(GETDATE() AS DATE)) THEN 1 ELSE 0 END AS en_12m,
                            0.0 AS bruto_pen,
                            (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS nc_pen,
                            -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS neto_pen,
                            nc.fecha AS fecha_doc
                        FROM dbo.nota_credito nc
                        INNER JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                        {SqlApplyTcNc}
                        WHERE nc.estado = 'A' AND c.proveedor_id = @prvId
                          {filtroSedePes}
                    ) mv;";
                using (var cmdV = new SqlCommand(sqlVtasEnt, conn))
                {
                    cmdV.Parameters.AddWithValue("@prvId", ent.Id);
                    cmdV.Parameters.AddWithValue("@anio", anioSel);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdV.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drV = cmdV.ExecuteReader();
                    if (drV.Read())
                    {
                        docsAnio = Convert.ToInt32(drV["docs_anio"]);
                        brutoAnio = Math.Round(Convert.ToDecimal(drV["bruto_anio"]), 2);
                        ncAnio = Math.Round(Convert.ToDecimal(drV["nc_anio"]), 2);
                        netoAnio = Math.Round(Convert.ToDecimal(drV["neto_anio"]), 2);
                        docs12m = Convert.ToInt32(drV["docs_12m"]);
                        neto12m = Math.Round(Convert.ToDecimal(drV["neto_12m"]), 2);
                        ultCompra = drV["ult_compra"] != DBNull.Value ? drV["ult_compra"].ToString() : "-";
                    }
                }

                // 2. Cartera crédito pendiente del cliente
                int docsDeuda = 0;
                decimal saldoDeuda = 0m, saldoVenc30 = 0m;
                var deudaDetalle = new List<object>();
                string sqlDeudaEnt = $@"
                    SELECT
                        RTRIM(ISNULL(c.serie,'')) + '-' + RTRIM(ISNULL(c.numero,'')) AS numero,
                        CONVERT(varchar(10), c.fecha, 103) AS fecha,
                        DATEDIFF(DAY, c.fecha, CAST(GETDATE() AS DATE)) AS dias,
                        ROUND((c.monto_total - (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0))) * {ExprTasaDoc("c", "tc", "monto_tc")}, 2) AS saldo_pen
                    FROM dbo.comprobante c
                    OUTER APPLY (SELECT ISNULL(SUM(cc.monto), 0) AS cobrado FROM dbo.compro_cobra cc WHERE cc.comprobante_id = c.comprobante_id AND cc.estado = 'A') x
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    {SqlTipoCambioApply}
                    WHERE c.estado = 'A' AND c.estado_compro_id <> 4 AND c.tipo_c_pago_id = 2
                      AND c.proveedor_id = @prvId
                      AND c.monto_total > (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0) + 0.01)
                      {filtroSedePes}
                    ORDER BY c.fecha ASC;";
                using (var cmdDeu = new SqlCommand(sqlDeudaEnt, conn))
                {
                    cmdDeu.Parameters.AddWithValue("@prvId", ent.Id);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdDeu.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drD = cmdDeu.ExecuteReader();
                    while (drD.Read())
                    {
                        docsDeuda++;
                        decimal sPen = Convert.ToDecimal(drD["saldo_pen"]);
                        int dias = Convert.ToInt32(drD["dias"]);
                        saldoDeuda += sPen;
                        if (dias > 30) saldoVenc30 += sPen;
                        if (deudaDetalle.Count < 5)
                        {
                            deudaDetalle.Add(new { numero = drD["numero"].ToString(), fecha = drD["fecha"].ToString(), diasAntiguedad = dias, saldoPEN = sPen });
                        }
                    }
                }

                // 3. Cotizaciones y Pedidos abiertos
                int cotizAbiertas = 0, pedActivos = 0;
                decimal montoCotAb = 0m, montoPedAct = 0m;
                string sqlCotEnt = $@"
                    SELECT
                        SUM(CASE WHEN c.es_pedido = 'N' AND c.estado_cotiza_id = 1 THEN 1 ELSE 0 END) AS cot_cant,
                        ISNULL(SUM(CASE WHEN c.es_pedido = 'N' AND c.estado_cotiza_id = 1 THEN {SqlMontoEnSoles} ELSE 0 END), 0) AS cot_pen,
                        SUM(CASE WHEN c.es_pedido = 'S' AND c.estado_cotiza_id IN (2, 4) THEN 1 ELSE 0 END) AS ped_cant,
                        ISNULL(SUM(CASE WHEN c.es_pedido = 'S' AND c.estado_cotiza_id IN (2, 4) THEN {SqlMontoEnSoles} ELSE 0 END), 0) AS ped_pen
                    FROM dbo.cotiza c
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    {SqlTipoCambioApply}
                    WHERE c.estado = 'A' AND c.proveedor_id = @prvId {filtroSedePes};";
                using (var cmdCE = new SqlCommand(sqlCotEnt, conn))
                {
                    cmdCE.Parameters.AddWithValue("@prvId", ent.Id);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdCE.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drCE = cmdCE.ExecuteReader();
                    if (drCE.Read())
                    {
                        cotizAbiertas = Convert.ToInt32(drCE["cot_cant"]);
                        montoCotAb = Math.Round(Convert.ToDecimal(drCE["cot_pen"]), 2);
                        pedActivos = Convert.ToInt32(drCE["ped_cant"]);
                        montoPedAct = Math.Round(Convert.ToDecimal(drCE["ped_pen"]), 2);
                    }
                }

                // 4. Órdenes de Compra como proveedor (si tiene permiso de Compras)
                int ocCant = 0;
                decimal ocMontoPen = 0m;
                string ultOc = "-";
                if (TienePermisoModulo(req, "Compra"))
                {
                    string sqlTcOcApply = ConstruirApplyTcDoc("oc", "tc", "tipo_cambio");
                    string sqlOcMonto = $@"(CASE WHEN oc.moneda_id = 2 THEN oc.monto_total * {ExprTasaDoc("oc", "tc", "tipo_cambio")} ELSE oc.monto_total END)";
                    string sqlOcEnt = $@"
                        SELECT COUNT(*) AS cnt, ISNULL(SUM({sqlOcMonto}), 0) AS tot, CONVERT(varchar(10), MAX(oc.fecha), 103) AS ult
                        FROM dbo.orden_co oc
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = oc.periodo_emp_sede_id
                        {sqlTcOcApply}
                        WHERE oc.estado = 'A' AND oc.proveedor_id = @prvId AND YEAR(oc.fecha) = @anio {filtroSedePes};";
                    using var cmdOc = new SqlCommand(sqlOcEnt, conn);
                    cmdOc.Parameters.AddWithValue("@prvId", ent.Id);
                    cmdOc.Parameters.AddWithValue("@anio", anioSel);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdOc.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drOc = cmdOc.ExecuteReader();
                    if (drOc.Read())
                    {
                        ocCant = Convert.ToInt32(drOc["cnt"]);
                        ocMontoPen = Math.Round(Convert.ToDecimal(drOc["tot"]), 2);
                        ultOc = drOc["ult"] != DBNull.Value ? drOc["ult"].ToString() : "-";
                    }
                }

                // 5. Fidelización catálogo
                object fidelizacionObj = null;
                try
                {
                    var perf = EntregaCatalogoHelper.ObtenerPerfilFidelizacionCliente(connStr, ent.Id);
                    if (perf != null)
                    {
                        fidelizacionObj = new
                        {
                            tier = perf.TierNombre,
                            mesesRecurrencia = perf.MesesRecurrencia,
                            cupoDisponible = perf.CupoDisponible,
                            esElegibleObsequio = perf.EsElegibleObsequio,
                            beneficio = perf.MensajeRegla
                        };
                    }
                }
                catch { }

                var otrosExactos = exactos.Count > 1
                    ? exactos.Skip(1).Select(o => (object)new
                    {
                        documento = o.RucDni,
                        ruc = o.Ruc,
                        dni = o.Dni,
                        razonSocial = o.Razon,
                        documentosHistoricos = o.DocsHistoricos
                    }).ToList()
                    : null;

                return JsonConvert.SerializeObject(new
                {
                    encontrado = true,
                    filtroAplicado = new { anio = anioSel, sede = ObtenerNombreSedeFiltro(sedeId), monedaBase = "PEN" },
                    entidad = new
                    {
                        documento = ent.RucDni,
                        ruc = ent.Ruc,
                        dni = ent.Dni,
                        razonSocial = ent.Razon,
                        telefono = ent.Tel,
                        email = ent.Email,
                        direccion = ent.Dir
                    },
                    otrosRegistrosMismoDocumento = otrosExactos,
                    ventasCliente = new
                    {
                        anio = anioSel,
                        comprobantesEmitidosAnio = docsAnio,
                        ventasBrutasAnioPEN = brutoAnio,
                        notasCreditoAnioPEN = ncAnio,
                        ventasNetasAnioPEN = netoAnio,
                        ventasNetasUltimos12MesesPEN = neto12m,
                        comprobantesUltimos12Meses = docs12m,
                        ultimaCompra = ultCompra
                    },
                    carteraCredito = new
                    {
                        documentosPendientes = docsDeuda,
                        saldoPendienteTotalPEN = Math.Round(saldoDeuda, 2),
                        saldoVencidoMas30DiasPEN = Math.Round(saldoVenc30, 2),
                        topComprobantesPendientes = deudaDetalle
                    },
                    pipelineAbierto = new
                    {
                        cotizacionesAbiertas = cotizAbiertas,
                        montoCotizacionesPEN = montoCotAb,
                        pedidosPendientesFacturar = pedActivos,
                        montoPedidosPEN = montoPedAct
                    },
                    comprasComoProveedorAnio = new
                    {
                        ordenesCompra = ocCant,
                        montoTotalPEN = ocMontoPen,
                        ultimaOrdenCompra = ultOc
                    },
                    fidelizacionCatalogo = fidelizacionObj
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarOperacionesYProduccionEnBD(int? mes, int? anio, string modulo, int? sedeId = null, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            DateTime hoy = DateTime.Today;
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : hoy.Year);
            int mesSel = mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? mes.Value : (anioSel == hoy.Year ? hoy.Month : 12);
            string modNorm = (modulo ?? "TODOS").Trim().ToUpperInvariant();

            string filtroFecha(string alias) => (fDesde.HasValue && fHasta.HasValue)
                ? $" AND CAST({alias}.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                : $" AND YEAR({alias}.fecha) = @anio AND MONTH({alias}.fecha) = @mes ";
            string filtroSedePes = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId " : "";
            string filtroSedeAlm = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId " : "";

            void BindFiltros(SqlCommand cmd, bool esMovAlm = false)
            {
                if (fDesde.HasValue && fHasta.HasValue)
                {
                    cmd.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                    cmd.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                }
                else
                {
                    cmd.Parameters.AddWithValue("@anio", anioSel);
                    cmd.Parameters.AddWithValue("@mes", mesSel);
                }
                if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
            }

            try
            {
                using (var conn = new SqlConnection(GetConnectionString()))
                {
                    conn.Open();

                    object produccionData = null;
                    if (modNorm == "TODOS" || modNorm == "PRODUCCION")
                    {
                        var estadosOp = new List<object>();
                        string sqlOpEst = $@"
                            SELECT ISNULL(RTRIM(e.nombre), 'SIN ESTADO') AS estado_nombre, COUNT(*) AS cant
                            FROM dbo.orden_pro o
                            LEFT JOIN dbo.estado_orden_p e ON e.estado_orden_p_id = o.estado_orden_p_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = o.periodo_emp_sede_id
                            WHERE ISNULL(o.estado, 'A') <> 'I'
                              {filtroFecha("o")} {filtroSedePes}
                            GROUP BY ISNULL(RTRIM(e.nombre), 'SIN ESTADO')
                            ORDER BY cant DESC;";
                        using (var cmdE = new SqlCommand(sqlOpEst, conn))
                        {
                            BindFiltros(cmdE);
                            using var drE = cmdE.ExecuteReader();
                            while (drE.Read())
                            {
                                estadosOp.Add(new { estado = drE["estado_nombre"].ToString(), ordenes = Convert.ToInt32(drE["cant"]) });
                            }
                        }

                        var recientesOp = new List<object>();
                        string sqlOpRec = $@"
                            SELECT TOP 10
                                RTRIM(ISNULL(o.orden_pro, '')) AS codigo,
                                CONVERT(varchar(10), o.fecha, 103) AS fecha,
                                ISNULL(RTRIM(e.nombre), '-') AS estado_nombre,
                                ISNULL(RTRIM(prv.razon_social), 'Uso interno / Stock') AS cliente,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede
                            FROM dbo.orden_pro o
                            LEFT JOIN dbo.estado_orden_p e ON e.estado_orden_p_id = o.estado_orden_p_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = o.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = o.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE ISNULL(o.estado, 'A') <> 'I'
                              {filtroFecha("o")} {filtroSedePes}
                            ORDER BY o.fecha DESC, o.orden_pro_id DESC;";
                        using (var cmdR = new SqlCommand(sqlOpRec, conn))
                        {
                            BindFiltros(cmdR);
                            using var drR = cmdR.ExecuteReader();
                            while (drR.Read())
                            {
                                recientesOp.Add(new
                                {
                                    numero = drR["codigo"].ToString(),
                                    fecha = drR["fecha"].ToString(),
                                    estado = drR["estado_nombre"].ToString(),
                                    cliente = drR["cliente"].ToString(),
                                    sede = drR["sede"].ToString()
                                });
                            }
                        }

                        produccionData = new { resumenPorEstadoMes = estadosOp, recientes = recientesOp };
                    }

                    object guiasData = null;
                    if (modNorm == "TODOS" || modNorm == "GUIAS")
                    {
                        int totalGuiasEmitidasMes = 0;
                        string sqlG = $@"
                            SELECT COUNT(*)
                            FROM dbo.guia_remision g
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = g.periodo_emp_sede_id
                            WHERE g.estado = 'A' AND g.estado_guia_r_id = 2
                              {filtroFecha("g")} {filtroSedePes};";
                        using (var cmdG = new SqlCommand(sqlG, conn))
                        {
                            BindFiltros(cmdG);
                            totalGuiasEmitidasMes = Convert.ToInt32(cmdG.ExecuteScalar() ?? 0);
                        }

                        var recientesGuias = new List<object>();
                        string sqlGRec = $@"
                            SELECT TOP 10
                                RTRIM(ISNULL(g.serie, '')) + '-' + RTRIM(ISNULL(g.numero, '')) AS numero,
                                CONVERT(varchar(10), g.fecha, 103) AS fecha,
                                ISNULL(RTRIM(egr.nombre), '-') AS estado_nombre,
                                ISNULL(RTRIM(prv.razon_social), 'Sin destinatario') AS destinatario,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede
                            FROM dbo.guia_remision g
                            LEFT JOIN dbo.estado_guia_r egr ON egr.estado_guia_r_id = g.estado_guia_r_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = g.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = g.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE g.estado = 'A'
                              {filtroFecha("g")} {filtroSedePes}
                            ORDER BY g.fecha DESC, g.guia_remision_id DESC;";
                        using (var cmdGR = new SqlCommand(sqlGRec, conn))
                        {
                            BindFiltros(cmdGR);
                            using var drGR = cmdGR.ExecuteReader();
                            while (drGR.Read())
                            {
                                recientesGuias.Add(new
                                {
                                    numero = drGR["numero"].ToString(),
                                    fecha = drGR["fecha"].ToString(),
                                    estado = drGR["estado_nombre"].ToString(),
                                    destinatario = drGR["destinatario"].ToString(),
                                    sede = drGR["sede"].ToString()
                                });
                            }
                        }

                        guiasData = new { emitidasMes = totalGuiasEmitidasMes, recientes = recientesGuias };
                    }

                    object mermasConsumoData = null;
                    if (modNorm == "TODOS" || modNorm == "MERMAS_CONSUMO")
                    {
                        var conteosMov = new List<object>();
                        string sqlM = $@"
                            SELECT ISNULL(RTRIM(ta.nombre), 'Movimiento') AS tipo, COUNT(*) AS cant
                            FROM dbo.mov_almacen m
                            LEFT JOIN dbo.trans_alma ta ON ta.trans_alma_id = m.trans_alma_id
                            LEFT JOIN dbo.almacen a ON a.almacen_id = m.almacen_id
                            WHERE m.estado = 'A'
                              AND ISNULL(m.estado_mov_alm_id, 0) <> 3
                              AND m.estado_aproba_id = 2
                              AND m.trans_alma_id IN (7, 8, 9)
                              {filtroFecha("m")} {filtroSedeAlm}
                            GROUP BY ISNULL(RTRIM(ta.nombre), 'Movimiento');";
                        using (var cmdM = new SqlCommand(sqlM, conn))
                        {
                            BindFiltros(cmdM, true);
                            using var drM = cmdM.ExecuteReader();
                            while (drM.Read())
                            {
                                conteosMov.Add(new { tipoMovimiento = drM["tipo"].ToString(), cantidadAprobadosMes = Convert.ToInt32(drM["cant"]) });
                            }
                        }

                        var recientesMov = new List<object>();
                        string sqlMRec = $@"
                            SELECT TOP 10
                                RTRIM(ISNULL(m.mov_almacen, '')) AS codigo,
                                CONVERT(varchar(10), m.fecha, 103) AS fecha,
                                ISNULL(RTRIM(ta.nombre), 'Movimiento') AS tipo,
                                ISNULL(RTRIM(a.nombre), '-') AS almacen,
                                ISNULL(RTRIM(m.observacion), '') AS observacion
                            FROM dbo.mov_almacen m
                            LEFT JOIN dbo.trans_alma ta ON ta.trans_alma_id = m.trans_alma_id
                            LEFT JOIN dbo.almacen a ON a.almacen_id = m.almacen_id
                            WHERE m.estado = 'A'
                              AND ISNULL(m.estado_mov_alm_id, 0) <> 3
                              AND m.estado_aproba_id = 2
                              AND m.trans_alma_id IN (7, 8, 9)
                              {filtroFecha("m")} {filtroSedeAlm}
                            ORDER BY m.fecha DESC, m.mov_almacen_id DESC;";
                        using (var cmdMR = new SqlCommand(sqlMRec, conn))
                        {
                            BindFiltros(cmdMR, true);
                            using var drMR = cmdMR.ExecuteReader();
                            while (drMR.Read())
                            {
                                recientesMov.Add(new
                                {
                                    codigo = drMR["codigo"].ToString(),
                                    fecha = drMR["fecha"].ToString(),
                                    tipo = drMR["tipo"].ToString(),
                                    almacen = drMR["almacen"].ToString(),
                                    observacion = drMR["observacion"].ToString()
                                });
                            }
                        }

                        mermasConsumoData = new { resumenMes = conteosMov, recientes = recientesMov };
                    }

                    return JsonConvert.SerializeObject(new
                    {
                        filtroAplicado = new
                        {
                            anio = anioSel,
                            mes = fDesde.HasValue ? (int?)null : mesSel,
                            rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                            sede = ObtenerNombreSedeFiltro(sedeId),
                            modulo = modNorm
                        },
                        anio = anioSel,
                        mes = mesSel,
                        produccion = produccionData,
                        guiasRemision = guiasData,
                        consumosYMermasAprobados = mermasConsumoData
                    });
                }
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarCobranzasYCajaEnBD(int? anio, int? mes, string cliente, int? sedeId, int limite, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : DateTime.Today.Year);
            int limClamp = Math.Clamp(limite, 1, 30);
            string cliTrim = (cliente ?? string.Empty).Trim();

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                string filtroCli = string.IsNullOrEmpty(cliTrim) ? "" : " AND (prv.razon_social LIKE @cli OR prv.num_doc_iden LIKE @cli OR prv.numero_ruc LIKE @cli)";
                string filtroSede = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId" : "";

                // 1. Resumen global y tramos de antiguedad de cartera a credito (tipo_c_pago_id = 2) con TC real en USD
                string cteCred = $@"
                    ;WITH CarteraCred AS (
                        SELECT
                            c.comprobante_id,
                            RTRIM(ISNULL(tdc.nombre, 'Comprobante')) AS tipo_doc,
                            RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS numero_doc,
                            c.fecha,
                            DATEDIFF(DAY, c.fecha, CAST(GETDATE() AS DATE)) AS dias_antiguedad,
                            c.proveedor_id,
                            RTRIM(ISNULL(NULLIF(prv.numero_ruc, ''), ISNULL(prv.num_doc_iden, ''))) AS doc_cliente,
                            ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS cliente,
                            ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                            ISNULL(RTRIM(vprv.razon_social), 'Sin vendedor') AS vendedor,
                            CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                            CASE WHEN c.moneda_id = 2 AND ISNULL(c.monto_tc, 0) <= 0 THEN 1 ELSE 0 END AS usd_sin_tc_origen,
                            ROUND((c.monto_total - (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0))) * {ExprTasaDoc("c", "tc", "monto_tc")}, 2) AS saldo_pen
                        FROM dbo.comprobante c
                        OUTER APPLY (
                            SELECT ISNULL(SUM(cc.monto), 0) AS cobrado
                            FROM dbo.compro_cobra cc
                            WHERE cc.comprobante_id = c.comprobante_id AND cc.estado = 'A'
                        ) x
                        {SqlTipoCambioApply}
                        LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                        LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                        LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                        LEFT JOIN dbo.proveedor vprv ON vprv.proveedor_id = v.proveedor_id
                        WHERE c.estado = 'A'
                          AND c.estado_compro_id <> 4
                          AND c.tipo_c_pago_id = 2
                          AND c.monto_total > (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0) + 0.01)
                          {filtroCli}
                          {filtroSede}
                    )";

                int totalDocsPend = 0, docsUsdSinTc = 0;
                decimal totalSaldoPend = 0m;
                decimal b0a30 = 0m, b31a60 = 0m, b61a90 = 0m, bMas90 = 0m;
                int c0a30 = 0, c31a60 = 0, c61a90 = 0, cMas90 = 0;

                string sqlTot = cteCred + @"
                    SELECT
                        COUNT(*) AS docs,
                        ISNULL(SUM(saldo_pen), 0) AS total_saldo,
                        ISNULL(SUM(usd_sin_tc_origen), 0) AS usd_sin_tc,
                        SUM(CASE WHEN dias_antiguedad <= 30 THEN 1 ELSE 0 END) AS c_0_30,
                        ISNULL(SUM(CASE WHEN dias_antiguedad <= 30 THEN saldo_pen ELSE 0 END), 0) AS s_0_30,
                        SUM(CASE WHEN dias_antiguedad BETWEEN 31 AND 60 THEN 1 ELSE 0 END) AS c_31_60,
                        ISNULL(SUM(CASE WHEN dias_antiguedad BETWEEN 31 AND 60 THEN saldo_pen ELSE 0 END), 0) AS s_31_60,
                        SUM(CASE WHEN dias_antiguedad BETWEEN 61 AND 90 THEN 1 ELSE 0 END) AS c_61_90,
                        ISNULL(SUM(CASE WHEN dias_antiguedad BETWEEN 61 AND 90 THEN saldo_pen ELSE 0 END), 0) AS s_61_90,
                        SUM(CASE WHEN dias_antiguedad > 90 THEN 1 ELSE 0 END) AS c_mas_90,
                        ISNULL(SUM(CASE WHEN dias_antiguedad > 90 THEN saldo_pen ELSE 0 END), 0) AS s_mas_90
                    FROM CarteraCred;";

                using (var cmd = new SqlCommand(sqlTot, conn))
                {
                    if (!string.IsNullOrEmpty(cliTrim)) cmd.Parameters.AddWithValue("@cli", $"%{cliTrim}%");
                    if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var dr = cmd.ExecuteReader();
                    if (dr.Read())
                    {
                        totalDocsPend = Convert.ToInt32(dr["docs"]);
                        docsUsdSinTc = Convert.ToInt32(dr["usd_sin_tc"]);
                        totalSaldoPend = Math.Round(Convert.ToDecimal(dr["total_saldo"]), 2);
                        c0a30 = Convert.ToInt32(dr["c_0_30"]);
                        b0a30 = Math.Round(Convert.ToDecimal(dr["s_0_30"]), 2);
                        c31a60 = Convert.ToInt32(dr["c_31_60"]);
                        b31a60 = Math.Round(Convert.ToDecimal(dr["s_31_60"]), 2);
                        c61a90 = Convert.ToInt32(dr["c_61_90"]);
                        b61a90 = Math.Round(Convert.ToDecimal(dr["s_61_90"]), 2);
                        cMas90 = Convert.ToInt32(dr["c_mas_90"]);
                        bMas90 = Math.Round(Convert.ToDecimal(dr["s_mas_90"]), 2);
                    }
                }

                // 2. Top clientes deudores
                var topDeudores = new List<object>();
                string sqlDeud = cteCred + @"
                    SELECT TOP (@lim)
                        doc_cliente,
                        cliente,
                        COUNT(*) AS documentos,
                        ISNULL(SUM(saldo_pen), 0) AS saldo_pen,
                        MAX(dias_antiguedad) AS max_dias_atraso,
                        CONVERT(varchar(10), MIN(fecha), 103) AS doc_mas_antiguo,
                        MAX(vendedor) AS vendedor_principal
                    FROM CarteraCred
                    GROUP BY doc_cliente, cliente
                    ORDER BY saldo_pen DESC;";
                using (var cmdD = new SqlCommand(sqlDeud, conn))
                {
                    cmdD.Parameters.AddWithValue("@lim", limClamp);
                    if (!string.IsNullOrEmpty(cliTrim)) cmdD.Parameters.AddWithValue("@cli", $"%{cliTrim}%");
                    if (sedeId.HasValue && sedeId.Value > 0) cmdD.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drD = cmdD.ExecuteReader();
                    while (drD.Read())
                    {
                        topDeudores.Add(new
                        {
                            documentoCliente = drD["doc_cliente"].ToString(),
                            cliente = drD["cliente"].ToString(),
                            documentosPendientes = Convert.ToInt32(drD["documentos"]),
                            saldoPendientePEN = Math.Round(Convert.ToDecimal(drD["saldo_pen"]), 2),
                            maxDiasAntiguedad = Convert.ToInt32(drD["max_dias_atraso"]),
                            comprobanteMasAntiguo = drD["doc_mas_antiguo"].ToString(),
                            vendedor = drD["vendedor_principal"].ToString()
                        });
                    }
                }

                // 3. Notas de credito y detracciones del periodo
                string filtroFechaNc = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(nc.fecha) = @anio AND MONTH(nc.fecha) = @mes " : " AND YEAR(nc.fecha) = @anio ");
                string filtroFechaComp = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes " : " AND YEAR(c.fecha) = @anio ");

                void BindPeriodoPer(SqlCommand cmdP)
                {
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        cmdP.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                        cmdP.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                    }
                    else
                    {
                        cmdP.Parameters.AddWithValue("@anio", anioSel);
                        if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) cmdP.Parameters.AddWithValue("@mes", mes.Value);
                    }
                    if (sedeId.HasValue && sedeId.Value > 0) cmdP.Parameters.AddWithValue("@sedeId", sedeId.Value);
                }

                int cantNc = 0;
                decimal montoNcPen = 0m;
                var tiposNc = new List<object>();
                string sqlNc = $@"
                    SELECT
                        ISNULL(RTRIM(tnc.nombre), 'Otro') AS tipo,
                        COUNT(*) AS cantidad,
                        ISNULL(SUM(nc.monto_total * {SqlTasaNcEnSoles}), 0) AS total_pen
                    FROM dbo.nota_credito nc
                    INNER JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                    LEFT JOIN dbo.tipo_nota_c tnc ON tnc.tipo_nota_c_id = nc.tipo_nota_c_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                    {SqlApplyTcNc}
                    WHERE nc.estado = 'A' AND nc.estado_compro_id <> 4
                      {filtroFechaNc}
                      {filtroSede}
                    GROUP BY tnc.nombre
                    ORDER BY total_pen DESC;";
                using (var cmdNc = new SqlCommand(sqlNc, conn))
                {
                    BindPeriodoPer(cmdNc);
                    using var drNc = cmdNc.ExecuteReader();
                    while (drNc.Read())
                    {
                        int q = Convert.ToInt32(drNc["cantidad"]);
                        decimal m = Math.Round(Convert.ToDecimal(drNc["total_pen"]), 2);
                        cantNc += q;
                        montoNcPen += m;
                        tiposNc.Add(new { tipo = drNc["tipo"].ToString(), cantidad = q, totalPEN = m });
                    }
                }

                int cantDetrac = 0;
                decimal sumDetrac = 0m;
                string sqlDetrac = $@"
                    SELECT COUNT(*) AS cnt, ISNULL(SUM(c.monto_detrac), 0) AS tot
                    FROM dbo.comprobante c
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    WHERE c.estado = 'A' AND c.estado_compro_id <> 4
                      AND ISNULL(c.monto_detrac, 0) > 0
                      {filtroFechaComp}
                      {filtroSede};";
                using (var cmdDet = new SqlCommand(sqlDetrac, conn))
                {
                    BindPeriodoPer(cmdDet);
                    using var drDet = cmdDet.ExecuteReader();
                    if (drDet.Read())
                    {
                        cantDetrac = Convert.ToInt32(drDet["cnt"]);
                        sumDetrac = Math.Round(Convert.ToDecimal(drDet["tot"]), 2);
                    }
                }

                // 4. Medios de pago del periodo y cuentas bancarias registradas
                var mediosPago = new List<object>();
                string sqlMp = $@"
                    SELECT
                        ISNULL(RTRIM(mp.nombre), ISNULL(RTRIM(tcp.nombre), 'No especificado')) AS medio,
                        COUNT(*) AS docs,
                        ISNULL(SUM({SqlMontoEnSoles}), 0) AS total_pen
                    FROM dbo.comprobante c
                    LEFT JOIN dbo.medio_pago mp ON mp.medio_pago_id = c.medio_pago_id
                    LEFT JOIN dbo.tipo_c_pago tcp ON tcp.tipo_c_pago_id = c.tipo_c_pago_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    {SqlTipoCambioApply}
                    WHERE c.estado = 'A' AND c.estado_compro_id <> 4
                      {filtroFechaComp}
                      {filtroSede}
                    GROUP BY mp.nombre, tcp.nombre
                    ORDER BY total_pen DESC;";
                using (var cmdMp = new SqlCommand(sqlMp, conn))
                {
                    BindPeriodoPer(cmdMp);
                    using var drMp = cmdMp.ExecuteReader();
                    while (drMp.Read())
                    {
                        mediosPago.Add(new
                        {
                            medio = drMp["medio"].ToString(),
                            comprobantes = Convert.ToInt32(drMp["docs"]),
                            totalPEN = Math.Round(Convert.ToDecimal(drMp["total_pen"]), 2)
                        });
                    }
                }

                var cuentasBanco = new List<object>();
                string sqlCtas = @"
                    SELECT
                        RTRIM(ec.nombre) AS aliasCuenta,
                        ISNULL(RTRIM(b.nombre), 'Banco') AS banco,
                        RTRIM(ISNULL(ec.cuenta, '-')) AS numeroCuenta,
                        CASE WHEN ec.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda
                    FROM dbo.empresa_cta ec
                    LEFT JOIN dbo.banco b ON b.banco_id = ec.banco_id
                    WHERE ec.estado = 'A'
                    ORDER BY ec.empresa_cta_id;";
                using (var cmdCta = new SqlCommand(sqlCtas, conn))
                using (var drCta = cmdCta.ExecuteReader())
                {
                    while (drCta.Read())
                    {
                        cuentasBanco.Add(new
                        {
                            aliasCuenta = drCta["aliasCuenta"].ToString(),
                            banco = drCta["banco"].ToString(),
                            numeroCuenta = drCta["numeroCuenta"].ToString(),
                            moneda = drCta["moneda"].ToString()
                        });
                    }
                }

                return JsonConvert.SerializeObject(new
                {
                    filtroAplicado = new
                    {
                        anio = anioSel,
                        mes = mes,
                        rangoFechasNCyPagos = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                        sede = ObtenerNombreSedeFiltro(sedeId),
                        cliente = string.IsNullOrEmpty(cliTrim) ? null : cliTrim,
                        monedaBase = "PEN"
                    },
                    anio = anioSel,
                    mes = mes,
                    docsUsdSinTcOrigen = docsUsdSinTc,
                    totalDocumentosCreditoPendientes = totalDocsPend,
                    saldoTotalCreditoPendientePEN = totalSaldoPend,
                    antiguedadCartera = new
                    {
                        de0a30Dias = new { documentos = c0a30, saldoPEN = b0a30 },
                        de31a60Dias = new { documentos = c31a60, saldoPEN = b31a60 },
                        de61a90Dias = new { documentos = c61a90, saldoPEN = b61a90 },
                        masDe90Dias = new { documentos = cMas90, saldoPEN = bMas90 }
                    },
                    topDeudores = topDeudores,
                    notasCreditoPeriodo = new { cantidad = cantNc, montoTotalPEN = montoNcPen, porTipo = tiposNc },
                    detraccionesPeriodo = new { comprobantes = cantDetrac, montoTotal = sumDetrac },
                    distribucionMediosPago = mediosPago,
                    cuentasBancariasCatalogo = cuentasBanco,
                    notaBancos = "Las cuentas bancarias mostradas corresponden al catálogo maestro activo; los saldos bancarios conciliados en línea no residen en empresa_cta."
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarRentabilidadYMargenesEnBD(int? anio, int? mes, string grupo, string orden, int? sedeId, int top)
        {
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : DateTime.Today.Year;
            int mesSel = mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? mes.Value : DateTime.Today.Month;
            int topClamp = Math.Clamp(top, 1, 30);
            string grpTrim = (grupo ?? string.Empty).Trim();
            string ordenNorm = (orden ?? "MAYOR_MARGEN").Trim().ToUpperInvariant();

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                // Si no especificaron mes y en el mes actual aun no hay cierre, usar el ultimo mes con ventas de ese anio
                if (!mes.HasValue)
                {
                    using var cmdMaxM = new SqlCommand("SELECT ISNULL(MAX(MONTH(fecha)), @mDef) FROM dbo.comprobante WHERE estado='A' AND estado_compro_id=3 AND YEAR(fecha)=@anio", conn);
                    cmdMaxM.Parameters.AddWithValue("@anio", anioSel);
                    cmdMaxM.Parameters.AddWithValue("@mDef", DateTime.Today.Month);
                    mesSel = Convert.ToInt32(cmdMaxM.ExecuteScalar() ?? DateTime.Today.Month);
                }

                int periodoId = 0;
                using (var cmdP = new SqlCommand("SELECT TOP 1 periodo_id FROM dbo.periodo WHERE estado='A' AND LTRIM(RTRIM(periodo)) = @anioStr", conn))
                {
                    cmdP.Parameters.AddWithValue("@anioStr", anioSel.ToString());
                    var pObj = cmdP.ExecuteScalar();
                    if (pObj != null && pObj != DBNull.Value) periodoId = Convert.ToInt32(pObj);
                }

                int mesContableId = 0;
                string mesContStr = mesSel.ToString("00");
                using (var cmdMc = new SqlCommand("SELECT TOP 1 mes_contable_id FROM dbo.mes_contable WHERE LTRIM(RTRIM(mes_contable)) = @mc", conn))
                {
                    cmdMc.Parameters.AddWithValue("@mc", mesContStr);
                    var mcObj = cmdMc.ExecuteScalar();
                    if (mcObj != null && mcObj != DBNull.Value) mesContableId = Convert.ToInt32(mcObj);
                }

                string filtroSede = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId" : "";
                string filtroGrp = string.IsNullOrEmpty(grpTrim) ? "" : " AND (gp.nombre LIKE @grp OR fp.nombre LIKE @grp)";
                string orderClause = ordenNorm switch
                {
                    "MENOR_MARGEN" => "ORDER BY porc_margen ASC, venta_neta_pen DESC",
                    "MAYOR_VENTA" => "ORDER BY venta_neta_pen DESC",
                    _ => "ORDER BY utilidad_pen DESC"
                };

                // Basado en sp_rptvt_margenUnitario usando costo mensual ponderado de mov_alm_s_con
                string sqlMargen = $@"
                    ;WITH VentasNetas AS (
                        SELECT
                            v.producto_id,
                            SUM(v.cantidad) AS cant_neta,
                            SUM(v.monto_neto_pen) AS venta_neta_pen
                        FROM (
                            SELECT
                                cp.producto_id,
                                ISNULL(cp.cantidad, 0) AS cantidad,
                                CASE WHEN m.es_local = 'S' THEN ISNULL(cp.monto_neto, 0)
                                     ELSE ROUND(ISNULL(cp.monto_neto, 0) * COALESCE(NULLIF(tcm.monto_c, 0), NULLIF(c.monto_tc, 0), 1), 2) END AS monto_neto_pen
                            FROM dbo.comprob_prod cp
                            INNER JOIN dbo.comprobante c ON c.comprobante_id = cp.comprobante_id
                            INNER JOIN dbo.moneda m ON m.moneda_id = c.moneda_id
                            INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN (
                                SELECT tcd.fecha, tcd.moneda_id, tcd.monto_c
                                FROM dbo.tipo_camb_dia tcd
                                INNER JOIN dbo.tipo_cambio tc ON tc.tipo_cambio_id = tcd.tipo_cambio_id
                                WHERE tc.tipo_cambio = '02'
                            ) tcm ON tcm.fecha = c.fecha AND tcm.moneda_id = c.moneda_id
                            WHERE c.estado = 'A' AND cp.estado = 'A'
                              AND c.estado_compro_id = 3 AND c.emitido = 'S' AND c.tipo_c_pago_id <> 3
                              AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes
                              {filtroSede}
                            UNION ALL
                            SELECT
                                cp.producto_id,
                                (CASE WHEN nc.tipo_nota_c_id = 5 THEN 0 ELSE ISNULL(ncp.cantidad, 0) END) * -1 AS cantidad,
                                (CASE WHEN m.es_local = 'S' THEN ISNULL(ncp.monto_neto, 0)
                                      ELSE ROUND(ISNULL(ncp.monto_neto, 0) * COALESCE(NULLIF(tcm.monto_c, 0), NULLIF(c.monto_tc, 0), 1), 2) END) * -1 AS monto_neto_pen
                            FROM dbo.nota_c_prod ncp
                            INNER JOIN dbo.nota_credito nc ON nc.nota_credito_id = ncp.nota_credito_id
                            INNER JOIN dbo.comprob_prod cp ON cp.comprob_prod_id = ncp.comprob_prod_id
                            INNER JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                            INNER JOIN dbo.moneda m ON m.moneda_id = c.moneda_id
                            INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                            LEFT JOIN (
                                SELECT tcd.fecha, tcd.moneda_id, tcd.monto_c
                                FROM dbo.tipo_camb_dia tcd
                                INNER JOIN dbo.tipo_cambio tc ON tc.tipo_cambio_id = tcd.tipo_cambio_id
                                WHERE tc.tipo_cambio = '02'
                            ) tcm ON tcm.fecha = nc.fecha AND tcm.moneda_id = c.moneda_id
                            WHERE nc.estado = 'A' AND ncp.estado = 'A' AND nc.emitido = 'S'
                              AND YEAR(nc.fecha) = @anio AND MONTH(nc.fecha) = @mes
                              {filtroSede}
                        ) v
                        GROUP BY v.producto_id
                        HAVING SUM(v.cantidad) > 0 AND SUM(v.monto_neto_pen) > 0
                    ),
                    CostoMensual AS (
                        SELECT
                            s.producto_id,
                            COALESCE(
                                SUM(CASE WHEN ISNULL(s.cant_ant, 0) > 0 AND ISNULL(s.valor_unit, 0) > 0 THEN s.cant_ant * s.valor_unit ELSE 0 END)
                                / NULLIF(SUM(CASE WHEN ISNULL(s.cant_ant, 0) > 0 AND ISNULL(s.valor_unit, 0) > 0 THEN s.cant_ant ELSE 0 END), 0),
                                AVG(NULLIF(s.valor_unit, 0)),
                                0
                            ) AS valor_unit_costo
                        FROM dbo.mov_alm_s_con s
                        INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                        WHERE pes.periodo_id = @periodoId AND s.mes_contable_id = @mesContableId
                          {filtroSede}
                        GROUP BY s.producto_id
                    ),
                    MargenCalc AS (
                        SELECT
                            p.producto_id,
                            RTRIM(p.producto) AS codigo,
                            RTRIM(p.descripcion) AS descripcion,
                            ISNULL(RTRIM(gp.nombre), '-') AS grupo,
                            ISNULL(RTRIM(fp.nombre), '-') AS familia,
                            vn.cant_neta,
                            ROUND(vn.venta_neta_pen, 2) AS venta_neta_pen,
                            ROUND(vn.venta_neta_pen / vn.cant_neta, 4) AS valor_unit_venta,
                            ROUND(ISNULL(cm.valor_unit_costo, 0), 4) AS valor_unit_costo,
                            CASE WHEN ISNULL(cm.valor_unit_costo, 0) > 0 THEN 1 ELSE 0 END AS tiene_costo,
                            ROUND(vn.venta_neta_pen - (vn.cant_neta * ISNULL(cm.valor_unit_costo, 0)), 2) AS utilidad_pen,
                            CASE WHEN ISNULL(cm.valor_unit_costo, 0) > 0 AND vn.venta_neta_pen > 0
                                 THEN ROUND(((vn.venta_neta_pen - (vn.cant_neta * cm.valor_unit_costo)) / vn.venta_neta_pen) * 100.0, 2)
                                 ELSE 0 END AS porc_margen
                        FROM VentasNetas vn
                        INNER JOIN dbo.producto p ON p.producto_id = vn.producto_id
                        LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                        LEFT JOIN dbo.clase_producto cp ON cp.clase_producto_id = fp.clase_producto_id
                        LEFT JOIN dbo.grupo_producto gp ON gp.grupo_producto_id = cp.grupo_producto_id
                        LEFT JOIN CostoMensual cm ON cm.producto_id = vn.producto_id
                        WHERE 1=1 {filtroGrp}
                    )
                    SELECT TOP (@top) *
                    FROM MargenCalc
                    WHERE tiene_costo = 1
                    {orderClause};";

                // Totales del periodo (separando con costo valorizado vs sin costo mensual)
                string sqlResMargen = sqlMargen.Substring(0, sqlMargen.IndexOf("SELECT TOP (@top) *")) + @"
                    SELECT
                        COUNT(*) AS skus_vendidos,
                        SUM(CASE WHEN tiene_costo = 1 THEN 1 ELSE 0 END) AS skus_con_costo,
                        SUM(CASE WHEN tiene_costo = 0 THEN 1 ELSE 0 END) AS skus_sin_costo,
                        ISNULL(SUM(venta_neta_pen), 0) AS venta_neta_total_pen,
                        ISNULL(SUM(CASE WHEN tiene_costo = 1 THEN venta_neta_pen ELSE 0 END), 0) AS venta_con_costo_pen,
                        ISNULL(SUM(CASE WHEN tiene_costo = 1 THEN utilidad_pen ELSE 0 END), 0) AS utilidad_con_costo_pen
                    FROM MargenCalc;";

                int skusVendidos = 0, skusConCosto = 0, skusSinCosto = 0;
                decimal ventaNetaTot = 0m, ventaConCosto = 0m, utilidadTot = 0m;
                using (var cmdR = new SqlCommand(sqlResMargen, conn))
                {
                    cmdR.Parameters.AddWithValue("@anio", anioSel);
                    cmdR.Parameters.AddWithValue("@mes", mesSel);
                    cmdR.Parameters.AddWithValue("@periodoId", periodoId);
                    cmdR.Parameters.AddWithValue("@mesContableId", mesContableId);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdR.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(grpTrim)) cmdR.Parameters.AddWithValue("@grp", $"%{grpTrim}%");
                    using var drR = cmdR.ExecuteReader();
                    if (drR.Read())
                    {
                        skusVendidos = Convert.ToInt32(drR["skus_vendidos"]);
                        skusConCosto = Convert.ToInt32(drR["skus_con_costo"]);
                        skusSinCosto = Convert.ToInt32(drR["skus_sin_costo"]);
                        ventaNetaTot = Math.Round(Convert.ToDecimal(drR["venta_neta_total_pen"]), 2);
                        ventaConCosto = Math.Round(Convert.ToDecimal(drR["venta_con_costo_pen"]), 2);
                        utilidadTot = Math.Round(Convert.ToDecimal(drR["utilidad_con_costo_pen"]), 2);
                    }
                }

                var productos = new List<object>();
                using (var cmdList = new SqlCommand(sqlMargen, conn))
                {
                    cmdList.Parameters.AddWithValue("@anio", anioSel);
                    cmdList.Parameters.AddWithValue("@mes", mesSel);
                    cmdList.Parameters.AddWithValue("@periodoId", periodoId);
                    cmdList.Parameters.AddWithValue("@mesContableId", mesContableId);
                    cmdList.Parameters.AddWithValue("@top", topClamp);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdList.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(grpTrim)) cmdList.Parameters.AddWithValue("@grp", $"%{grpTrim}%");
                    using var dr = cmdList.ExecuteReader();
                    while (dr.Read())
                    {
                        productos.Add(new
                        {
                            codigo = dr["codigo"].ToString(),
                            descripcion = dr["descripcion"].ToString(),
                            grupo = dr["grupo"].ToString(),
                            familia = dr["familia"].ToString(),
                            cantidadNeta = Math.Round(Convert.ToDecimal(dr["cant_neta"]), 2),
                            ventaNetaPEN = Convert.ToDecimal(dr["venta_neta_pen"]),
                            valorUnitVentaPEN = Convert.ToDecimal(dr["valor_unit_venta"]),
                            costoUnitPEN = Convert.ToDecimal(dr["valor_unit_costo"]),
                            utilidadPEN = Convert.ToDecimal(dr["utilidad_pen"]),
                            margenPct = Convert.ToDecimal(dr["porc_margen"])
                        });
                    }
                }

                var skusSinCostoDetalle = new List<object>();
                if (skusSinCosto > 0)
                {
                    string sqlSinC = sqlMargen.Substring(0, sqlMargen.IndexOf("SELECT TOP (@top) *")) + @"
                        SELECT TOP 5 codigo, descripcion, venta_neta_pen
                        FROM MargenCalc
                        WHERE tiene_costo = 0
                        ORDER BY venta_neta_pen DESC;";
                    using var cmdSc = new SqlCommand(sqlSinC, conn);
                    cmdSc.Parameters.AddWithValue("@anio", anioSel);
                    cmdSc.Parameters.AddWithValue("@mes", mesSel);
                    cmdSc.Parameters.AddWithValue("@periodoId", periodoId);
                    cmdSc.Parameters.AddWithValue("@mesContableId", mesContableId);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdSc.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(grpTrim)) cmdSc.Parameters.AddWithValue("@grp", $"%{grpTrim}%");
                    using var drSc = cmdSc.ExecuteReader();
                    while (drSc.Read())
                    {
                        skusSinCostoDetalle.Add(new
                        {
                            codigo = drSc["codigo"].ToString(),
                            descripcion = drSc["descripcion"].ToString(),
                            ventaNetaPEN = Convert.ToDecimal(drSc["venta_neta_pen"])
                        });
                    }
                }

                // Embudo de cotizaciones del periodo
                var cotizacionesEmbudo = new List<object>();
                int totalCotiz = 0, cotizConvertidas = 0;
                string sqlCot = $@"
                    SELECT
                        ISNULL(RTRIM(ec.nombre), 'Otro') AS estado,
                        co.estado_cotiza_id,
                        COUNT(*) AS cantidad,
                        ISNULL(SUM(co.monto_total * {ExprTasaDoc("co", "tc", "monto_tc")}), 0) AS monto_pen
                    FROM dbo.cotiza co
                    LEFT JOIN dbo.estado_cotiza ec ON ec.estado_cotiza_id = co.estado_cotiza_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = co.periodo_emp_sede_id
                    {ConstruirApplyTcDoc("co", "tc", "monto_tc")}
                    WHERE co.estado = 'A' AND YEAR(co.fecha) = @anio AND MONTH(co.fecha) = @mes {filtroSede}
                    GROUP BY ec.nombre, co.estado_cotiza_id
                    ORDER BY cantidad DESC;";
                using (var cmdCot = new SqlCommand(sqlCot, conn))
                {
                    cmdCot.Parameters.AddWithValue("@anio", anioSel);
                    cmdCot.Parameters.AddWithValue("@mes", mesSel);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdCot.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drC = cmdCot.ExecuteReader();
                    while (drC.Read())
                    {
                        int q = Convert.ToInt32(drC["cantidad"]);
                        int estId = drC["estado_cotiza_id"] != DBNull.Value ? Convert.ToInt32(drC["estado_cotiza_id"]) : 0;
                        totalCotiz += q;
                        if (estId == 3 || estId == 4) cotizConvertidas += q;
                        cotizacionesEmbudo.Add(new
                        {
                            estado = drC["estado"].ToString(),
                            cantidad = q,
                            montoPEN = Math.Round(Convert.ToDecimal(drC["monto_pen"]), 2)
                        });
                    }
                }

                decimal margenPromPct = ventaConCosto > 0 ? Math.Round((utilidadTot / ventaConCosto) * 100m, 2) : 0m;
                decimal convCotizPct = totalCotiz > 0 ? Math.Round((decimal)cotizConvertidas / totalCotiz * 100m, 2) : 0m;

                return JsonConvert.SerializeObject(new
                {
                    filtroAplicado = new
                    {
                        anio = anioSel,
                        mes = mesSel,
                        sede = ObtenerNombreSedeFiltro(sedeId),
                        grupo = string.IsNullOrEmpty(grpTrim) ? null : grpTrim,
                        monedaBase = "PEN",
                        incluyeIGV = false,
                        notasCreditoRestadas = true,
                        fuenteCosto = "dbo.mov_alm_s_con (promedio mensual ponderado)"
                    },
                    anio = anioSel,
                    mes = mesSel,
                    sinDatos = skusVendidos == 0,
                    resumenMargen = new
                    {
                        skusVendidos = skusVendidos,
                        skusConCostoMensual = skusConCosto,
                        skusSinCostoMensual = skusSinCosto,
                        ventaNetaTotalPEN = ventaNetaTot,
                        ventaNetaConCostoPEN = ventaConCosto,
                        utilidadBrutaPEN = utilidadTot,
                        margenBrutoPromedioPct = margenPromPct
                    },
                    productos = productos,
                    productosSinCostoMensual = skusSinCostoDetalle,
                    embudoCotizacionesMes = new
                    {
                        totalCotizaciones = totalCotiz,
                        convertidasAFactura = cotizConvertidas,
                        tasaConversionPct = convCotizPct,
                        porEstado = cotizacionesEmbudo
                    }
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private static string ConstruirCteInventarioValorizado(string filtroSede, string filtroFam)
        {
            return $@"
                ;WITH UltCostoCon AS (
                    SELECT
                        s2.producto_id,
                        s2.valor_unit AS costo_con,
                        ROW_NUMBER() OVER (
                            PARTITION BY s2.producto_id
                            ORDER BY pes2.periodo_id DESC, s2.mes_contable_id DESC
                        ) AS rnc
                    FROM dbo.mov_alm_s_con s2
                    INNER JOIN dbo.periodo_emp_sede pes2 ON pes2.periodo_emp_sede_id = s2.periodo_emp_sede_id
                    WHERE ISNULL(s2.valor_unit, 0) > 0
                ),
                UltimoSaldo AS (
                    SELECT
                        s.producto_id,
                        s.almacen_id,
                        RTRIM(a.nombre) AS almacen_nombre,
                        pes.periodo_id,
                        s.mes_contable_id,
                        ISNULL(mc.nombre, '') AS mes_nombre,
                        (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo_alm,
                        ISNULL(s.cant_ing, 0) AS cant_ing_mes,
                        ISNULL(s.cant_sal, 0) AS cant_sal_mes,
                        COALESCE(NULLIF(s.valor_unit, 0), NULLIF(ucc.costo_con, 0), NULLIF(p.valor_repo, 0), 0) AS valor_unit_est,
                        ROW_NUMBER() OVER (
                            PARTITION BY s.producto_id, s.almacen_id
                            ORDER BY pes.periodo_id DESC, s.mes_contable_id DESC
                        ) AS rn
                    FROM dbo.mov_alm_saldo s
                    INNER JOIN dbo.producto p ON p.producto_id = s.producto_id
                    INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                    INNER JOIN dbo.almacen a ON a.almacen_id = s.almacen_id
                    LEFT JOIN dbo.mes_contable mc ON mc.mes_contable_id = s.mes_contable_id
                    LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                    LEFT JOIN UltCostoCon ucc ON ucc.producto_id = s.producto_id AND ucc.rnc = 1
                    WHERE a.estado = 'A'
                      AND p.estado = 'A'
                      AND p.producto NOT LIKE 'INT%'
                      {filtroSede}
                      {filtroFam}
                ),
                StockActivo AS (
                    SELECT * FROM UltimoSaldo WHERE rn = 1 AND saldo_alm > 0
                )";
        }

        private string ConsultarBajaRotacionYValorizacionEnBD(int? sedeId, string familia, bool soloSinMovimiento, int top)
        {
            int topClamp = Math.Clamp(top, 1, 30);
            string famTrim = (familia ?? string.Empty).Trim();

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                string filtroSede = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId" : "";
                string filtroFam = string.IsNullOrEmpty(famTrim) ? "" : " AND fp.nombre LIKE @fam";

                string cteBase = ConstruirCteInventarioValorizado(filtroSede, filtroFam);

                // 1. Valorizacion estimada por almacen
                var porAlmacen = new List<object>();
                decimal valorTotalInv = 0m;
                int skusUnicosConStock = 0;

                string sqlAlm = cteBase + @"
                    SELECT
                        almacen_nombre,
                        COUNT(*) AS items_con_stock,
                        SUM(CASE WHEN valor_unit_est > 0 THEN 1 ELSE 0 END) AS items_valorizados,
                        ISNULL(SUM(saldo_alm), 0) AS total_unidades,
                        ISNULL(SUM(saldo_alm * valor_unit_est), 0) AS valor_estimado_pen
                    FROM StockActivo
                    GROUP BY almacen_nombre
                    ORDER BY valor_estimado_pen DESC, total_unidades DESC;";

                using (var cmdA = new SqlCommand(sqlAlm, conn))
                {
                    if (sedeId.HasValue && sedeId.Value > 0) cmdA.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(famTrim)) cmdA.Parameters.AddWithValue("@fam", $"%{famTrim}%");
                    using var drA = cmdA.ExecuteReader();
                    while (drA.Read())
                    {
                        decimal v = Math.Round(Convert.ToDecimal(drA["valor_estimado_pen"]), 2);
                        valorTotalInv += v;
                        porAlmacen.Add(new
                        {
                            almacen = drA["almacen_nombre"].ToString(),
                            itemsConStock = Convert.ToInt32(drA["items_con_stock"]),
                            itemsValorizados = Convert.ToInt32(drA["items_valorizados"]),
                            totalUnidades = Math.Round(Convert.ToDecimal(drA["total_unidades"]), 2),
                            valorEstimadoPEN = v
                        });
                    }
                }

                // 2. Articulos con stock positivo y sin salidas en el ultimo mes contable
                string condSinMov = soloSinMovimiento ? "sa.cant_sal_mes = 0 AND sa.cant_ing_mes = 0" : "sa.cant_sal_mes = 0";
                string sqlSinRotCount = cteBase + $@"
                    SELECT COUNT(DISTINCT sa.producto_id) AS skus_tot,
                           ISNULL(SUM(sa.saldo_alm * sa.valor_unit_est), 0) AS val_inmov
                    FROM StockActivo sa
                    WHERE {condSinMov};";
                int totalSkusSinSalida = 0;
                decimal valorInmovilizado = 0m;
                using (var cmdC = new SqlCommand(sqlSinRotCount, conn))
                {
                    if (sedeId.HasValue && sedeId.Value > 0) cmdC.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(famTrim)) cmdC.Parameters.AddWithValue("@fam", $"%{famTrim}%");
                    using var drC = cmdC.ExecuteReader();
                    if (drC.Read())
                    {
                        totalSkusSinSalida = Convert.ToInt32(drC["skus_tot"]);
                        valorInmovilizado = Math.Round(Convert.ToDecimal(drC["val_inmov"]), 2);
                    }
                }

                string sqlTotSkus = cteBase + "SELECT COUNT(DISTINCT producto_id) FROM StockActivo;";
                using (var cmdTot = new SqlCommand(sqlTotSkus, conn))
                {
                    if (sedeId.HasValue && sedeId.Value > 0) cmdTot.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(famTrim)) cmdTot.Parameters.AddWithValue("@fam", $"%{famTrim}%");
                    skusUnicosConStock = Convert.ToInt32(cmdTot.ExecuteScalar() ?? 0);
                }

                var bajaRotacion = new List<object>();
                string sqlTopRot = cteBase + $@"
                    SELECT TOP (@top)
                        RTRIM(p.producto) AS codigo,
                        RTRIM(p.descripcion) AS descripcion,
                        ISNULL(RTRIM(fp.nombre), 'Sin familia') AS familia,
                        sa.almacen_nombre AS almacen,
                        sa.mes_nombre AS mes_corte,
                        sa.saldo_alm AS stock_actual,
                        sa.valor_unit_est AS valor_unitario,
                        ROUND(sa.saldo_alm * sa.valor_unit_est, 2) AS capital_inmovilizado_pen
                    FROM StockActivo sa
                    INNER JOIN dbo.producto p ON p.producto_id = sa.producto_id
                    LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                    WHERE {condSinMov}
                    ORDER BY (sa.saldo_alm * sa.valor_unit_est) DESC, sa.saldo_alm DESC;";

                using (var cmdTop = new SqlCommand(sqlTopRot, conn))
                {
                    cmdTop.Parameters.AddWithValue("@top", topClamp);
                    if (sedeId.HasValue && sedeId.Value > 0) cmdTop.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    if (!string.IsNullOrEmpty(famTrim)) cmdTop.Parameters.AddWithValue("@fam", $"%{famTrim}%");
                    using var drTop = cmdTop.ExecuteReader();
                    while (drTop.Read())
                    {
                        bajaRotacion.Add(new
                        {
                            codigo = drTop["codigo"].ToString(),
                            descripcion = drTop["descripcion"].ToString(),
                            familia = drTop["familia"].ToString(),
                            almacen = drTop["almacen"].ToString(),
                            mesCorte = drTop["mes_corte"].ToString(),
                            stockActual = Math.Round(Convert.ToDecimal(drTop["stock_actual"]), 2),
                            valorUnitarioPEN = Math.Round(Convert.ToDecimal(drTop["valor_unitario"]), 2),
                            capitalInmovilizadoPEN = Convert.ToDecimal(drTop["capital_inmovilizado_pen"])
                        });
                    }
                }

                return JsonConvert.SerializeObject(new
                {
                    sinDatos = skusUnicosConStock == 0,
                    skusActivosConStock = skusUnicosConStock,
                    valorTotalEstimadoPEN = Math.Round(valorTotalInv, 2),
                    valorizacionPorAlmacen = porAlmacen,
                    skusSinSalidaMesCorte = totalSkusSinSalida,
                    capitalSinSalidaMesPEN = valorInmovilizado,
                    articulosBajaRotacion = bajaRotacion
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarFacturacionElectronicaEnBD(int? anio, int? mes, int? sedeId, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : DateTime.Today.Year);
            string filtroFecha = (fDesde.HasValue && fHasta.HasValue)
                ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes " : " AND YEAR(c.fecha) = @anio ");
            string filtroSede = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId" : "";

            void BindFiltros(SqlCommand cmdF)
            {
                if (fDesde.HasValue && fHasta.HasValue)
                {
                    cmdF.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                    cmdF.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                }
                else
                {
                    cmdF.Parameters.AddWithValue("@anio", anioSel);
                    if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) cmdF.Parameters.AddWithValue("@mes", mes.Value);
                }
                if (sedeId.HasValue && sedeId.Value > 0) cmdF.Parameters.AddWithValue("@sedeId", sedeId.Value);
            }

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                var resumenEstados = new List<object>();
                int totalEmitidos = 0;
                int alertasCriticas = 0;
                int enVerificacion = 0;

                string sqlSum = $@"
                    SELECT
                        ISNULL(c.estado_sunat_id, 0) AS estado_id,
                        ISNULL(RTRIM(es.nombre), 'SIN ESTADO / POR GENERAR') AS estado_sunat,
                        COUNT(*) AS cantidad,
                        ISNULL(SUM({SqlMontoEnSoles}), 0) AS monto_pen
                    FROM dbo.comprobante c
                    LEFT JOIN dbo.estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    {SqlTipoCambioApply}
                    WHERE c.estado = 'A'
                      AND c.estado_compro_id <> 4
                      AND c.tipo_doc_com_id IN (1, 3, 7, 8)
                      {filtroFecha}
                      {filtroSede}
                    GROUP BY ISNULL(c.estado_sunat_id, 0), es.nombre
                    ORDER BY cantidad DESC;";

                using (var cmd = new SqlCommand(sqlSum, conn))
                {
                    BindFiltros(cmd);
                    using var dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        int id = Convert.ToInt32(dr["estado_id"]);
                        int cnt = Convert.ToInt32(dr["cantidad"]);
                        totalEmitidos += cnt;
                        if (id == 0 || id == 1 || id == 2 || id == 5 || id == 6 || id == 9) alertasCriticas += cnt;
                        if (id == 3 || id == 8) enVerificacion += cnt;
                        resumenEstados.Add(new
                        {
                            estadoId = id,
                            estadoSunat = dr["estado_sunat"].ToString(),
                            documentos = cnt,
                            montoTotalPEN = Math.Round(Convert.ToDecimal(dr["monto_pen"]), 2)
                        });
                    }
                }

                var docsAlerta = new List<object>();
                string sqlDet = $@"
                    SELECT TOP 15
                        ISNULL(RTRIM(tdc.nombre), 'Comprobante') AS tipo_doc,
                        RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS numero_doc,
                        CONVERT(varchar(10), c.fecha, 103) AS fecha,
                        ISNULL(RTRIM(esd.nombre), 'Sede Central') AS sede,
                        ISNULL(RTRIM(prv.razon_social), 'Cliente no especificado') AS cliente,
                        CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                        c.monto_total,
                        ISNULL(RTRIM(es.nombre), 'SIN ESTADO / POR GENERAR') AS estado_sunat
                    FROM dbo.comprobante c
                    LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                    LEFT JOIN dbo.estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id
                    LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                    LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                    LEFT JOIN dbo.empresa_sede esd ON esd.empresa_sede_id = pes.empresa_sede_id
                    WHERE c.estado = 'A'
                      AND c.estado_compro_id <> 4
                      AND c.tipo_doc_com_id IN (1, 3, 7, 8)
                      AND ISNULL(c.estado_sunat_id, 0) IN (0, 1, 2, 5, 6, 9)
                      {filtroFecha}
                      {filtroSede}
                    ORDER BY CASE WHEN ISNULL(c.estado_sunat_id, 0) IN (6, 9) THEN 0 ELSE 1 END, c.fecha DESC, c.comprobante_id DESC;";

                using (var cmdDet = new SqlCommand(sqlDet, conn))
                {
                    BindFiltros(cmdDet);
                    using var drD = cmdDet.ExecuteReader();
                    while (drD.Read())
                    {
                        docsAlerta.Add(new
                        {
                            tipoDocumento = drD["tipo_doc"].ToString(),
                            numero = drD["numero_doc"].ToString(),
                            fecha = drD["fecha"].ToString(),
                            sede = drD["sede"].ToString(),
                            cliente = drD["cliente"].ToString(),
                            moneda = drD["moneda"].ToString(),
                            montoTotal = Math.Round(Convert.ToDecimal(drD["monto_total"]), 2),
                            estadoSunat = drD["estado_sunat"].ToString()
                        });
                    }
                }

                return JsonConvert.SerializeObject(new
                {
                    filtroAplicado = new
                    {
                        anio = anioSel,
                        mes = mes,
                        rangoFechas = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : null,
                        sede = ObtenerNombreSedeFiltro(sedeId)
                    },
                    anio = anioSel,
                    mes = mes,
                    totalComprobantesElectronicos = totalEmitidos,
                    documentosConAlerta = alertasCriticas,
                    enVerificacionSunat = enVerificacion,
                    resumenPorEstado = resumenEstados,
                    detallePendientesORechazados = docsAlerta
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ConsultarPlanillaYVacacionesRhEnBD(int? sedeId)
        {
            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                // 1. Procesos de planilla recientes
                var procesos = new List<object>();
                using (var cmdP = new SqlCommand(@"
                    SELECT TOP 10
                        pp.plan_proce_id,
                        RTRIM(pl.nombre) AS planilla,
                        ISNULL(RTRIM(m.nombre), '-') AS mes,
                        pp.proc_anual AS numeroProceso,
                        ISNULL(RTRIM(ep.nombre), '-') AS estado,
                        ISNULL(CONVERT(varchar(10), pp.fecha_desde, 103), '-') AS desde,
                        ISNULL(CONVERT(varchar(10), pp.fecha_hasta, 103), '-') AS hasta
                    FROM dbo.plan_proce pp
                    INNER JOIN dbo.planilla pl ON pl.planilla_id = pp.planilla_id
                    LEFT JOIN dbo.mes m ON m.mes_id = pp.mes_id
                    LEFT JOIN dbo.estado_plan_pro ep ON ep.estado_plan_pro_id = pp.estado_plan_pro_id
                    WHERE pp.estado = 'A'
                    ORDER BY pp.plan_proce_id DESC;", conn))
                using (var drP = cmdP.ExecuteReader())
                {
                    while (drP.Read())
                    {
                        procesos.Add(new
                        {
                            planilla = drP["planilla"].ToString(),
                            mes = drP["mes"].ToString(),
                            procesoNumero = Convert.ToInt32(drP["numeroProceso"]),
                            estado = drP["estado"].ToString(),
                            rango = $"{drP["desde"]} - {drP["hasta"]}"
                        });
                    }
                }

                // 2. Prestamos al personal y cuotas vencidas
                var prestamosPorEstado = new List<object>();
                int cuotasVencidasPendientes = 0;
                using (var cmdPr = new SqlCommand(@"
                    SELECT ISNULL(RTRIM(ep.nombre), 'Pendiente') AS estado, COUNT(*) AS cantidad, ISNULL(SUM(pp.monto), 0) AS monto_total
                    FROM dbo.presta_perso pp
                    LEFT JOIN dbo.estado_presta ep ON ep.estado_presta_id = pp.estado_presta_id
                    WHERE pp.estado = 'A'
                    GROUP BY ep.nombre;", conn))
                using (var drPr = cmdPr.ExecuteReader())
                {
                    while (drPr.Read())
                    {
                        prestamosPorEstado.Add(new
                        {
                            estado = drPr["estado"].ToString(),
                            cantidad = Convert.ToInt32(drPr["cantidad"]),
                            montoTotal = Math.Round(Convert.ToDecimal(drPr["monto_total"]), 2)
                        });
                    }
                }
                using (var cmdCta = new SqlCommand(@"
                    SELECT COUNT(*)
                    FROM dbo.presta_cuota pc
                    INNER JOIN dbo.presta_perso pp ON pp.presta_perso_id = pc.presta_perso_id
                    WHERE pc.estado = 'A' AND pp.estado = 'A'
                      AND pp.estado_presta_id = 1
                      AND pc.fecha_cancela IS NULL
                      AND pc.fecha_vcto < CAST(GETDATE() AS DATE);", conn))
                {
                    cuotasVencidasPendientes = Convert.ToInt32(cmdCta.ExecuteScalar() ?? 0);
                }

                // 3. Control de EPPs / Uniformes y renovaciones
                int eppVigentes = 0, eppVencidos = 0, eppPorVencer30d = 0;
                var alertasEpp = new List<object>();
                string filtroSedeEpp = sedeId.HasValue && sedeId.Value > 0 ? " AND u.empresa_sede_id = @sedeId" : "";
                using (var cmdEpp = new SqlCommand($@"
                    SELECT
                        u.codigo,
                        u.colaborador_nombre,
                        ISNULL(RTRIM(es.nombre), 'SEDE CENTRAL') AS sede,
                        u.tipo_articulo,
                        u.descripcion_articulo,
                        CONVERT(varchar(10), u.fecha_renovacion, 103) AS fecha_renov,
                        DATEDIFF(DAY, CAST(GETDATE() AS DATE), u.fecha_renovacion) AS dias_restantes
                    FROM dbo.entrega_uniforme_epp u
                    LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = u.empresa_sede_id
                    WHERE u.estado_entrega_id = 1 {filtroSedeEpp}
                    ORDER BY u.fecha_renovacion ASC;", conn))
                {
                    if (sedeId.HasValue && sedeId.Value > 0) cmdEpp.Parameters.AddWithValue("@sedeId", sedeId.Value);
                    using var drE = cmdEpp.ExecuteReader();
                    while (drE.Read())
                    {
                        eppVigentes++;
                        int dias = drE["dias_restantes"] != DBNull.Value ? Convert.ToInt32(drE["dias_restantes"]) : 999;
                        if (dias < 0) eppVencidos++;
                        else if (dias <= 30) eppPorVencer30d++;
                        if (dias <= 30 && alertasEpp.Count < 10)
                        {
                            alertasEpp.Add(new
                            {
                                codigo = drE["codigo"].ToString(),
                                colaborador = drE["colaborador_nombre"].ToString(),
                                sede = drE["sede"].ToString(),
                                articulo = $"{drE["tipo_articulo"]} - {drE["descripcion_articulo"]}",
                                fechaRenovacion = drE["fecha_renov"].ToString(),
                                diasRestantes = dias
                            });
                        }
                    }
                }

                // 4. Vacaciones activas registradas
                int totalVacaciones = 0;
                using (var cmdVac = new SqlCommand("SELECT COUNT(*) FROM dbo.personal_vaca WHERE estado = 'A';", conn))
                {
                    totalVacaciones = Convert.ToInt32(cmdVac.ExecuteScalar() ?? 0);
                }

                return JsonConvert.SerializeObject(new
                {
                    procesosPlanilla = procesos,
                    prestamos = new { resumenPorEstado = prestamosPorEstado, cuotasVencidasSinCancelar = cuotasVencidasPendientes },
                    controlEppsYUniformes = new
                    {
                        entregasActivas = eppVigentes,
                        renovacionVencida = eppVencidos,
                        porVencer30Dias = eppPorVencer30d,
                        alertasRenovacion = alertasEpp
                    },
                    vacacionesRegistradasActivas = totalVacaciones
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = ex.Message });
            }
        }

        private string ExportarReporteSqlCompletoEnBD(string tipoReporte, string tipoFormato, int? anio, int? mes, int? sedeId, int top, AgentQueryRequest req, out CopilotArchivoDescarga archivoGenerado, string fechaDesdeStr = null, string fechaHastaStr = null)
        {
            archivoGenerado = null;
            NormalizarRangoFechas(fechaDesdeStr, fechaHastaStr, out var fDesde, out var fHasta);
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : (fDesde.HasValue ? fDesde.Value.Year : (req.PeriodoAnio > 2000 ? req.PeriodoAnio : DateTime.Today.Year));
            int topClamp = Math.Clamp(top, 50, 2000);
            string fmt = string.Equals(tipoFormato, "PDF", StringComparison.OrdinalIgnoreCase) ? "PDF" : "EXCEL";

            var columnas = new List<string>();
            var filas = new List<List<string>>();
            string titulo;
            string subtitulo;
            string nombreSugerido;

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                string filtroSedePes = sedeId.HasValue && sedeId.Value > 0 ? " AND pes.empresa_sede_id = @sedeId" : "";
                string filtroFechaComp = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(c.fecha) = @anio AND MONTH(c.fecha) = @mes " : " AND YEAR(c.fecha) = @anio ");
                string filtroFechaNc = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(nc.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(nc.fecha) = @anio AND MONTH(nc.fecha) = @mes " : " AND YEAR(nc.fecha) = @anio ");
                string filtroMesComp = (fDesde.HasValue && fHasta.HasValue)
                    ? " AND CAST(c.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                    : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND MONTH(c.fecha) = @mes" : "");

                void BindPeriodoArgs(SqlCommand cmdP)
                {
                    if (fDesde.HasValue && fHasta.HasValue)
                    {
                        cmdP.Parameters.Add("@fDesde", SqlDbType.Date).Value = fDesde.Value;
                        cmdP.Parameters.Add("@fHasta", SqlDbType.Date).Value = fHasta.Value;
                    }
                    else
                    {
                        cmdP.Parameters.AddWithValue("@anio", anioSel);
                        if (mes.HasValue && mes.Value >= 1 && mes.Value <= 12) cmdP.Parameters.AddWithValue("@mes", mes.Value);
                    }
                    if (sedeId.HasValue && sedeId.Value > 0) cmdP.Parameters.AddWithValue("@sedeId", sedeId.Value);
                }

                switch (tipoReporte)
                {
                    case "COBRANZAS_PENDIENTES":
                        titulo = "Reporte Completo de Cuentas por Cobrar a Crédito";
                        subtitulo = $"Generado directo desde BD | {ObtenerNombreSedeFiltro(sedeId)} | Tope {topClamp} registros";
                        nombreSugerido = $"Cobranzas_Pendientes_{anioSel}";
                        columnas.AddRange(new[] { "Tipo Doc", "Serie-Numero", "Fecha", "Dias", "RUC/DNI", "Cliente", "Sede", "Vendedor", "Moneda", "Total Doc", "Pagado", "Saldo Pendiente PEN" });
                        string sqlCob = $@"
                            SELECT TOP (@top)
                                ISNULL(RTRIM(tdc.nombre), 'Comp') AS tipo_doc,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS numero_doc,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha,
                                DATEDIFF(DAY, c.fecha, CAST(GETDATE() AS DATE)) AS dias,
                                RTRIM(ISNULL(NULLIF(prv.numero_ruc, ''), ISNULL(prv.num_doc_iden, ''))) AS doc_cli,
                                ISNULL(RTRIM(prv.razon_social), 'No especificado') AS cliente,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                ISNULL(RTRIM(vprv.razon_social), '-') AS vendedor,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                c.monto_total,
                                (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0)) AS pagado,
                                ROUND((c.monto_total - (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0))) * {ExprTasaDoc("c", "tc", "monto_tc")}, 2) AS saldo_pen
                            FROM dbo.comprobante c
                            OUTER APPLY (SELECT ISNULL(SUM(cc.monto), 0) AS cobrado FROM dbo.compro_cobra cc WHERE cc.comprobante_id = c.comprobante_id AND cc.estado = 'A') x
                            {SqlTipoCambioApply}
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                            LEFT JOIN dbo.proveedor vprv ON vprv.proveedor_id = v.proveedor_id
                            WHERE c.estado = 'A' AND c.estado_compro_id <> 4 AND c.tipo_c_pago_id = 2
                              AND c.monto_total > (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0) + 0.01)
                              {filtroSedePes}
                            ORDER BY saldo_pen DESC;";
                        using (var cmd = new SqlCommand(sqlCob, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["tipo_doc"].ToString(),
                                    dr["numero_doc"].ToString(),
                                    dr["fecha"].ToString(),
                                    dr["dias"].ToString(),
                                    dr["doc_cli"].ToString(),
                                    dr["cliente"].ToString(),
                                    dr["sede"].ToString(),
                                    dr["vendedor"].ToString(),
                                    dr["moneda"].ToString(),
                                    Convert.ToDecimal(dr["monto_total"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["pagado"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["saldo_pen"]).ToString("0.00", CultureInfo.InvariantCulture)
                                });
                            }
                        }
                        break;

                    case "STOCK_CRITICO":
                        titulo = "Listado Completo de Productos con Stock Crítico / Agotado";
                        subtitulo = $"Saldos <= 0 consolidados | {ObtenerNombreSedeFiltro(sedeId)}";
                        nombreSugerido = $"Stock_Critico_{DateTime.Today:yyyyMMdd}";
                        columnas.AddRange(new[] { "Codigo", "Cod Referencial", "Descripcion", "Familia", "UM", "Valor Reposicion", "Stock Actual" });
                        string fSedeCritExp = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId" : "";
                        string sqlCrit = $@"
                            ;WITH UltimoSaldo AS (
                                SELECT s.producto_id, s.almacen_id,
                                    (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo_alm,
                                    ROW_NUMBER() OVER (PARTITION BY s.producto_id, s.almacen_id ORDER BY pes.periodo_id DESC, s.mes_contable_id DESC) AS rn
                                FROM dbo.mov_alm_saldo s
                                INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                                INNER JOIN dbo.almacen a ON a.almacen_id = s.almacen_id
                                WHERE a.estado = 'A' AND a.es_venta IN ('S', 'N') {fSedeCritExp}
                            ),
                            StockConsolidado AS (
                                SELECT producto_id, SUM(saldo_alm) AS stock_total FROM UltimoSaldo WHERE rn = 1 GROUP BY producto_id
                            )
                            SELECT TOP (@top)
                                RTRIM(p.producto) AS codigo,
                                RTRIM(ISNULL(p.cod_referencial, '')) AS cod_ref,
                                RTRIM(p.descripcion) AS descripcion,
                                ISNULL(RTRIM(fp.nombre), 'Sin familia') AS familia,
                                ISNULL(RTRIM(COALESCE(NULLIF(um.abrev, ''), um.nombre)), 'UND') AS um,
                                ISNULL(p.valor_repo, 0) AS valor_repo,
                                sc.stock_total
                            FROM dbo.producto p
                            INNER JOIN StockConsolidado sc ON sc.producto_id = p.producto_id
                            LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                            LEFT JOIN dbo.unidad_medida um ON um.unidad_medida_id = p.unidad_medida_id
                            WHERE p.estado = 'A' AND p.producto NOT LIKE 'INT%' AND sc.stock_total <= 0
                            ORDER BY sc.stock_total ASC, p.descripcion ASC;";
                        using (var cmd = new SqlCommand(sqlCrit, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["codigo"].ToString(),
                                    dr["cod_ref"].ToString(),
                                    dr["descripcion"].ToString(),
                                    dr["familia"].ToString(),
                                    dr["um"].ToString(),
                                    Convert.ToDecimal(dr["valor_repo"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["stock_total"]).ToString("0.00", CultureInfo.InvariantCulture)
                                });
                            }
                        }
                        break;

                    case "BAJA_ROTACION":
                        titulo = "Inventario Inmovilizado / Sin Salidas en Mes Corte";
                        subtitulo = "Productos con stock positivo y cero salidas en su último mes contable activo";
                        nombreSugerido = $"Baja_Rotacion_{DateTime.Today:yyyyMMdd}";
                        columnas.AddRange(new[] { "Codigo", "Descripcion", "Familia", "Almacen", "Mes Corte", "Stock", "Costo Unit PEN", "Capital Inmovilizado PEN" });
                        string fSedeInv = sedeId.HasValue && sedeId.Value > 0 ? " AND a.empresa_sede_id = @sedeId" : "";
                        string sqlRot = ConstruirCteInventarioValorizado(fSedeInv, "") + @"
                            SELECT TOP (@top)
                                RTRIM(p.producto) AS codigo,
                                RTRIM(p.descripcion) AS descripcion,
                                ISNULL(RTRIM(fp.nombre), 'Sin familia') AS familia,
                                u.almacen_nombre AS almacen,
                                u.mes_nombre AS mes_corte,
                                u.saldo_alm,
                                u.valor_unit_est AS costo_u,
                                ROUND(u.saldo_alm * u.valor_unit_est, 2) AS cap_inmov
                            FROM StockActivo u
                            INNER JOIN dbo.producto p ON p.producto_id = u.producto_id
                            LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                            WHERE u.cant_sal_mes = 0
                            ORDER BY cap_inmov DESC, u.saldo_alm DESC;";
                        using (var cmd = new SqlCommand(sqlRot, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["codigo"].ToString(),
                                    dr["descripcion"].ToString(),
                                    dr["familia"].ToString(),
                                    dr["almacen"].ToString(),
                                    dr["mes_corte"].ToString(),
                                    Convert.ToDecimal(dr["saldo_alm"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["costo_u"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["cap_inmov"]).ToString("0.00", CultureInfo.InvariantCulture)
                                });
                            }
                        }
                        break;

                    case "FE_OBSERVADOS":
                        string rangoEtiquetaFe = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : (mes.HasValue ? $"{anioSel} - Mes {mes.Value}" : anioSel.ToString());
                        titulo = $"Comprobantes Electrónicos con Alerta SUNAT ({rangoEtiquetaFe})";
                        subtitulo = $"Documentos pendientes de envío, por generar, observados o rechazados | {ObtenerNombreSedeFiltro(sedeId)}";
                        nombreSugerido = $"SUNAT_Alertas_{anioSel}";
                        columnas.AddRange(new[] { "Tipo Doc", "Serie-Numero", "Fecha", "Sede", "Cliente", "Moneda", "Monto Total", "Estado SUNAT" });
                        string sqlFe = $@"
                            SELECT TOP (@top)
                                ISNULL(RTRIM(tdc.nombre), 'Comp') AS tipo_doc,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS num_doc,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha,
                                ISNULL(RTRIM(esd.nombre), 'Sede Central') AS sede,
                                ISNULL(RTRIM(prv.razon_social), 'No especificado') AS cliente,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                c.monto_total,
                                ISNULL(RTRIM(es.nombre), 'SIN ESTADO / POR GENERAR') AS est_sunat
                            FROM dbo.comprobante c
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede esd ON esd.empresa_sede_id = pes.empresa_sede_id
                            WHERE c.estado = 'A' AND c.estado_compro_id <> 4 AND c.tipo_doc_com_id IN (1, 3, 7, 8)
                              AND ISNULL(c.estado_sunat_id, 0) IN (0, 1, 2, 5, 6, 9)
                              {filtroFechaComp} {filtroSedePes}
                            ORDER BY c.fecha DESC, c.comprobante_id DESC;";
                        using (var cmd = new SqlCommand(sqlFe, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            BindPeriodoArgs(cmd);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["tipo_doc"].ToString(),
                                    dr["num_doc"].ToString(),
                                    dr["fecha"].ToString(),
                                    dr["sede"].ToString(),
                                    dr["cliente"].ToString(),
                                    dr["moneda"].ToString(),
                                    Convert.ToDecimal(dr["monto_total"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    dr["est_sunat"].ToString()
                                });
                            }
                        }
                        break;

                    case "RANKING_CLIENTES":
                        titulo = $"Ranking Completo de Clientes Neto ({(fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : anioSel.ToString())})";
                        subtitulo = $"Top {topClamp} clientes NETO (Comprobantes menos NC) en PEN | {ObtenerNombreSedeFiltro(sedeId)}";
                        nombreSugerido = $"Ranking_Clientes_{anioSel}";
                        columnas.AddRange(new[] { "Pos", "RUC/DNI", "Cliente", "Comprobantes", "Monto Neto PEN", "Ticket Promedio PEN", "Ultima Compra" });
                        string sqlRc = $@"
                            ;WITH MovsCli AS (
                                SELECT
                                    c.proveedor_id,
                                    1 AS es_doc,
                                    {SqlMontoEnSoles} AS neto_pen,
                                    c.fecha AS fecha_doc
                                FROM dbo.comprobante c
                                INNER JOIN dbo.estado_compro ec ON ec.estado_compro_id = c.estado_compro_id
                                LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                                {SqlTipoCambioApply}
                                WHERE c.estado = 'A' AND (ec.estado_compro = '3' OR UPPER(ec.nombre) LIKE '%EMITID%' OR c.estado_compro_id = 3)
                                  {filtroFechaComp} {filtroSedePes}
                                UNION ALL
                                SELECT
                                    c.proveedor_id,
                                    0 AS es_doc,
                                    -1.0 * (CASE WHEN c.moneda_id = 2 THEN nc.monto_total * {SqlTasaNcEnSoles} ELSE nc.monto_total END) AS neto_pen,
                                    nc.fecha AS fecha_doc
                                FROM dbo.nota_credito nc
                                LEFT JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                                LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                                {SqlApplyTcNc}
                                WHERE nc.estado = 'A' {filtroFechaNc} {filtroSedePes}
                            )
                            SELECT TOP (@top)
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_cli,
                                ISNULL(RTRIM(prv.razon_social), 'No especificado') AS cliente,
                                ISNULL(SUM(m.es_doc), 0) AS docs,
                                ISNULL(SUM(m.neto_pen), 0) AS total_pen,
                                ISNULL(CONVERT(varchar(10), MAX(CASE WHEN m.es_doc = 1 THEN m.fecha_doc END), 103), '-') AS ult_comp
                            FROM MovsCli m
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = m.proveedor_id
                            GROUP BY ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')), ISNULL(RTRIM(prv.razon_social), 'No especificado')
                            HAVING ISNULL(SUM(m.es_doc), 0) > 0 OR ISNULL(SUM(m.neto_pen), 0) <> 0
                            ORDER BY total_pen DESC;";
                        using (var cmd = new SqlCommand(sqlRc, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            BindPeriodoArgs(cmd);
                            using var dr = cmd.ExecuteReader();
                            int pos = 0;
                            while (dr.Read())
                            {
                                pos++;
                                int docs = Convert.ToInt32(dr["docs"]);
                                decimal tot = Math.Round(Convert.ToDecimal(dr["total_pen"]), 2);
                                decimal tick = docs > 0 ? Math.Round(tot / docs, 2) : 0m;
                                filas.Add(new List<string>
                                {
                                    pos.ToString(),
                                    dr["doc_cli"].ToString(),
                                    dr["cliente"].ToString(),
                                    docs.ToString(),
                                    tot.ToString("0.00", CultureInfo.InvariantCulture),
                                    tick.ToString("0.00", CultureInfo.InvariantCulture),
                                    dr["ult_comp"].ToString()
                                });
                            }
                        }
                        break;

                    case "ORDENES_PRODUCCION":
                        string rangoEtiquetaOp = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : (mes.HasValue ? $"Año {anioSel} - Mes {mes.Value}" : $"Año {anioSel}");
                        titulo = $"Órdenes de Producción ({rangoEtiquetaOp})";
                        subtitulo = $"{rangoEtiquetaOp} | {ObtenerNombreSedeFiltro(sedeId)}";
                        nombreSugerido = $"Ordenes_Produccion_{anioSel}";
                        columnas.AddRange(new[] { "Orden Prod", "Fecha", "Fecha Entrega", "Estado", "Sede", "Cliente", "Observacion" });
                        string filtroFechaOpExp = (fDesde.HasValue && fHasta.HasValue)
                            ? " AND CAST(op.fecha AS DATE) BETWEEN @fDesde AND @fHasta "
                            : (mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? " AND YEAR(op.fecha) = @anio AND MONTH(op.fecha) = @mes " : " AND YEAR(op.fecha) = @anio ");
                        string sqlOpExp = $@"
                            SELECT TOP (@top)
                                RTRIM(op.orden_pro) AS numero,
                                CONVERT(varchar(10), op.fecha, 103) AS fecha,
                                ISNULL(CONVERT(varchar(10), op.fecha_ent, 103), '-') AS fecha_ent,
                                ISNULL(RTRIM(ep.nombre), '-') AS estado,
                                ISNULL(RTRIM(es.nombre), 'Sede Central') AS sede,
                                ISNULL(RTRIM(prv.razon_social), '-') AS cliente,
                                ISNULL(RTRIM(op.observa), '') AS obs
                            FROM dbo.orden_pro op
                            LEFT JOIN dbo.estado_orden_p ep ON ep.estado_orden_p_id = op.estado_orden_p_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = op.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = op.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = pes.empresa_sede_id
                            WHERE op.estado = 'A' {filtroFechaOpExp} {filtroSedePes}
                            ORDER BY op.fecha DESC, op.orden_pro_id DESC;";
                        using (var cmd = new SqlCommand(sqlOpExp, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            BindPeriodoArgs(cmd);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["numero"].ToString(),
                                    dr["fecha"].ToString(),
                                    dr["fecha_ent"].ToString(),
                                    dr["estado"].ToString(),
                                    dr["sede"].ToString(),
                                    dr["cliente"].ToString(),
                                    dr["obs"].ToString()
                                });
                            }
                        }
                        break;

                    case "MARGEN_PRODUCTOS":
                        int mesMar = mes.HasValue && mes.Value >= 1 && mes.Value <= 12 ? mes.Value : (fDesde.HasValue ? fDesde.Value.Month : DateTime.Today.Month);
                        // Re-ejecutar directo con @top grande usando mismo calculo neto (menos NC) vs costo mensual mov_alm_s_con
                        titulo = $"Rentabilidad y Márgenes por Producto ({mesMar:00}/{anioSel})";
                        subtitulo = $"Cruce Venta Neta sin IGV menos NC vs Costo Mensual Real (mov_alm_s_con) | {ObtenerNombreSedeFiltro(sedeId)}";
                        nombreSugerido = $"Margenes_Productos_{anioSel}_{mesMar:00}";
                        columnas.AddRange(new[] { "Codigo", "Producto", "Grupo", "Familia", "Cant Neta", "Venta Neta PEN", "Costo Unit PEN", "Utilidad PEN", "Margen %" });
                        int perIdMar = 0, mcIdMar = 0;
                        using (var cmdP = new SqlCommand("SELECT TOP 1 periodo_id FROM dbo.periodo WHERE estado='A' AND LTRIM(RTRIM(periodo))=@a", conn))
                        {
                            cmdP.Parameters.AddWithValue("@a", anioSel.ToString());
                            var r = cmdP.ExecuteScalar();
                            if (r != null && r != DBNull.Value) perIdMar = Convert.ToInt32(r);
                        }
                        using (var cmdM = new SqlCommand("SELECT TOP 1 mes_contable_id FROM dbo.mes_contable WHERE LTRIM(RTRIM(mes_contable))=@m", conn))
                        {
                            cmdM.Parameters.AddWithValue("@m", mesMar.ToString("00"));
                            var r = cmdM.ExecuteScalar();
                            if (r != null && r != DBNull.Value) mcIdMar = Convert.ToInt32(r);
                        }
                        string sqlMarExp = $@"
                            ;WITH VentasNetas AS (
                                SELECT v.producto_id, SUM(v.cantidad) AS cant_neta, SUM(v.monto_neto_pen) AS venta_neta_pen
                                FROM (
                                    SELECT cp.producto_id, ISNULL(cp.cantidad, 0) AS cantidad,
                                        CASE WHEN m.es_local='S' THEN ISNULL(cp.monto_neto,0) ELSE ROUND(ISNULL(cp.monto_neto,0)*COALESCE(NULLIF(tcm.monto_c,0),NULLIF(c.monto_tc,0),1),2) END AS monto_neto_pen
                                    FROM dbo.comprob_prod cp
                                    INNER JOIN dbo.comprobante c ON c.comprobante_id = cp.comprobante_id
                                    INNER JOIN dbo.moneda m ON m.moneda_id = c.moneda_id
                                    INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                                    LEFT JOIN (SELECT tcd.fecha, tcd.moneda_id, tcd.monto_c FROM dbo.tipo_camb_dia tcd INNER JOIN dbo.tipo_cambio tc ON tc.tipo_cambio_id=tcd.tipo_cambio_id WHERE tc.tipo_cambio='02') tcm ON tcm.fecha=c.fecha AND tcm.moneda_id=c.moneda_id
                                    WHERE c.estado='A' AND cp.estado='A' AND c.estado_compro_id=3 AND c.emitido='S' AND c.tipo_c_pago_id<>3 AND YEAR(c.fecha)=@anio AND MONTH(c.fecha)=@mes {filtroSedePes}
                                    UNION ALL
                                    SELECT cp.producto_id, (CASE WHEN nc.tipo_nota_c_id=5 THEN 0 ELSE ISNULL(ncp.cantidad,0) END)*-1 AS cantidad,
                                        (CASE WHEN m.es_local='S' THEN ISNULL(ncp.monto_neto,0) ELSE ROUND(ISNULL(ncp.monto_neto,0)*COALESCE(NULLIF(tcm.monto_c,0),NULLIF(c.monto_tc,0),1),2) END)*-1 AS monto_neto_pen
                                    FROM dbo.nota_c_prod ncp
                                    INNER JOIN dbo.nota_credito nc ON nc.nota_credito_id = ncp.nota_credito_id
                                    INNER JOIN dbo.comprob_prod cp ON cp.comprob_prod_id = ncp.comprob_prod_id
                                    INNER JOIN dbo.comprobante c ON c.comprobante_id = nc.comprobante_id
                                    INNER JOIN dbo.moneda m ON m.moneda_id = c.moneda_id
                                    INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = nc.periodo_emp_sede_id
                                    LEFT JOIN (SELECT tcd.fecha, tcd.moneda_id, tcd.monto_c FROM dbo.tipo_camb_dia tcd INNER JOIN dbo.tipo_cambio tc ON tc.tipo_cambio_id=tcd.tipo_cambio_id WHERE tc.tipo_cambio='02') tcm ON tcm.fecha=nc.fecha AND tcm.moneda_id=c.moneda_id
                                    WHERE nc.estado='A' AND ncp.estado='A' AND nc.emitido='S' AND YEAR(nc.fecha)=@anio AND MONTH(nc.fecha)=@mes {filtroSedePes}
                                ) v GROUP BY v.producto_id HAVING SUM(v.cantidad)>0 AND SUM(v.monto_neto_pen)>0
                            ),
                            CostoMensual AS (
                                SELECT s.producto_id,
                                    COALESCE(SUM(CASE WHEN ISNULL(s.cant_ant,0)>0 AND ISNULL(s.valor_unit,0)>0 THEN s.cant_ant*s.valor_unit ELSE 0 END)/NULLIF(SUM(CASE WHEN ISNULL(s.cant_ant,0)>0 AND ISNULL(s.valor_unit,0)>0 THEN s.cant_ant ELSE 0 END),0), AVG(NULLIF(s.valor_unit,0)), 0) AS costo_u
                                FROM dbo.mov_alm_s_con s INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id=s.periodo_emp_sede_id
                                WHERE pes.periodo_id=@periodoId AND s.mes_contable_id=@mesContableId {filtroSedePes}
                                GROUP BY s.producto_id
                            )
                            SELECT TOP (@top)
                                RTRIM(p.producto) AS codigo, RTRIM(p.descripcion) AS descripcion,
                                ISNULL(RTRIM(gp.nombre),'-') AS grupo, ISNULL(RTRIM(fp.nombre),'-') AS familia,
                                vn.cant_neta, ROUND(vn.venta_neta_pen,2) AS venta_neta, ROUND(ISNULL(cm.costo_u,0),4) AS costo_u,
                                ROUND(vn.venta_neta_pen - (vn.cant_neta * ISNULL(cm.costo_u,0)),2) AS utilidad_pen,
                                CASE WHEN ISNULL(cm.costo_u,0)>0 AND vn.venta_neta_pen>0 THEN ROUND(((vn.venta_neta_pen - (vn.cant_neta * cm.costo_u))/vn.venta_neta_pen)*100.0,2) ELSE 0 END AS margen_pct
                            FROM VentasNetas vn
                            INNER JOIN dbo.producto p ON p.producto_id = vn.producto_id
                            LEFT JOIN dbo.familia_producto fp ON fp.familia_producto_id = p.familia_producto_id
                            LEFT JOIN dbo.clase_producto cp2 ON cp2.clase_producto_id = fp.clase_producto_id
                            LEFT JOIN dbo.grupo_producto gp ON gp.grupo_producto_id = cp2.grupo_producto_id
                            LEFT JOIN CostoMensual cm ON cm.producto_id = vn.producto_id
                            WHERE ISNULL(cm.costo_u,0) > 0
                            ORDER BY utilidad_pen DESC;";
                        using (var cmd = new SqlCommand(sqlMarExp, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            cmd.Parameters.AddWithValue("@anio", anioSel);
                            cmd.Parameters.AddWithValue("@mes", mesMar);
                            cmd.Parameters.AddWithValue("@periodoId", perIdMar);
                            cmd.Parameters.AddWithValue("@mesContableId", mcIdMar);
                            if (sedeId.HasValue && sedeId.Value > 0) cmd.Parameters.AddWithValue("@sedeId", sedeId.Value);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["codigo"].ToString(),
                                    dr["descripcion"].ToString(),
                                    dr["grupo"].ToString(),
                                    dr["familia"].ToString(),
                                    Convert.ToDecimal(dr["cant_neta"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["venta_neta"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["costo_u"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["utilidad_pen"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["margen_pct"]).ToString("0.00", CultureInfo.InvariantCulture)
                                });
                            }
                        }
                        break;

                    case "VENTAS_DETALLE":
                    default:
                        string rangoEtiquetaVd = fDesde.HasValue ? $"{fDesde:dd/MM/yyyy} - {fHasta:dd/MM/yyyy}" : (mes.HasValue ? $"Año {anioSel} - Mes {mes.Value}" : $"Año {anioSel}");
                        titulo = $"Detalle de Comprobantes Emitidos ({rangoEtiquetaVd})";
                        subtitulo = $"{rangoEtiquetaVd} | {ObtenerNombreSedeFiltro(sedeId)} | Tope {topClamp} filas";
                        nombreSugerido = $"Comprobantes_Ventas_{anioSel}";
                        columnas.AddRange(new[] { "Tipo Doc", "Serie-Numero", "Fecha", "Sede", "RUC/DNI", "Cliente", "Vendedor", "Moneda", "Total Doc", "Total PEN", "Estado SUNAT" });
                        string sqlVd = $@"
                            SELECT TOP (@top)
                                ISNULL(RTRIM(tdc.nombre), 'Comp') AS tipo_doc,
                                RTRIM(ISNULL(c.serie, '')) + '-' + RTRIM(ISNULL(c.numero, '')) AS num_doc,
                                CONVERT(varchar(10), c.fecha, 103) AS fecha,
                                ISNULL(RTRIM(esd.nombre), 'Sede Central') AS sede,
                                ISNULL(RTRIM(NULLIF(prv.numero_ruc, '')), ISNULL(RTRIM(prv.num_doc_iden), '-')) AS doc_cli,
                                ISNULL(RTRIM(prv.razon_social), 'Varios') AS cliente,
                                ISNULL(RTRIM(vprv.razon_social), '-') AS vendedor,
                                CASE WHEN c.moneda_id = 2 THEN 'USD' ELSE 'PEN' END AS moneda,
                                c.monto_total,
                                ROUND({SqlMontoEnSoles}, 2) AS total_pen,
                                ISNULL(RTRIM(es.nombre), '-') AS est_sunat
                            FROM dbo.comprobante c
                            {SqlTipoCambioApply}
                            LEFT JOIN dbo.tipo_doc_com tdc ON tdc.tipo_doc_com_id = c.tipo_doc_com_id
                            LEFT JOIN dbo.estado_sunat es ON es.estado_sunat_id = c.estado_sunat_id
                            LEFT JOIN dbo.proveedor prv ON prv.proveedor_id = c.proveedor_id
                            LEFT JOIN dbo.vendedor v ON v.vendedor_id = c.vendedor_id
                            LEFT JOIN dbo.proveedor vprv ON vprv.proveedor_id = v.proveedor_id
                            LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                            LEFT JOIN dbo.empresa_sede esd ON esd.empresa_sede_id = pes.empresa_sede_id
                            WHERE c.estado = 'A' AND c.estado_compro_id = 3
                              {filtroFechaComp} {filtroSedePes}
                            ORDER BY c.fecha DESC, c.comprobante_id DESC;";
                        using (var cmd = new SqlCommand(sqlVd, conn))
                        {
                            cmd.Parameters.AddWithValue("@top", topClamp);
                            BindPeriodoArgs(cmd);
                            using var dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                filas.Add(new List<string>
                                {
                                    dr["tipo_doc"].ToString(),
                                    dr["num_doc"].ToString(),
                                    dr["fecha"].ToString(),
                                    dr["sede"].ToString(),
                                    dr["doc_cli"].ToString(),
                                    dr["cliente"].ToString(),
                                    dr["vendedor"].ToString(),
                                    dr["moneda"].ToString(),
                                    Convert.ToDecimal(dr["monto_total"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    Convert.ToDecimal(dr["total_pen"]).ToString("0.00", CultureInfo.InvariantCulture),
                                    dr["est_sunat"].ToString()
                                });
                            }
                        }
                        break;
                }

                if (filas.Count == 0)
                {
                    return JsonConvert.SerializeObject(new
                    {
                        archivoGenerado = false,
                        sinDatos = true,
                        tipoReporte = tipoReporte,
                        mensaje = $"No se encontraron registros activos para exportar en '{tipoReporte}' con los filtros indicados."
                    });
                }

                archivoGenerado = CopilotFileService.GenerarYGuardarArchivo(
                    fmt,
                    nombreSugerido,
                    titulo,
                    subtitulo,
                    columnas,
                    filas,
                    "",
                    req.UsuarioNombre,
                    req.UsuarioId);

                return JsonConvert.SerializeObject(new
                {
                    archivoGenerado = true,
                    tipoReporte = tipoReporte,
                    formato = fmt,
                    totalFilasExportadas = filas.Count,
                    nombreArchivo = archivoGenerado.Nombre,
                    tamano = archivoGenerado.TamanoFormateado,
                    urlDescarga = archivoGenerado.UrlDescarga
                });
            }
            catch (Exception ex)
            {
                return JsonConvert.SerializeObject(new { error = $"Error al exportar reporte '{tipoReporte}': {ex.Message}" });
            }
        }

        public async Task<List<CopilotAlertaProactivaItem>> ObtenerAlertasProactivasAsync(int empresaSedeId = 0, int? anio = null)
        {
            var alertas = new List<CopilotAlertaProactivaItem>();
            int anioSel = anio.HasValue && anio.Value > 2000 ? anio.Value : DateTime.Today.Year;

            try
            {
                await Task.Run(() =>
                {
                    using var conn = new SqlConnection(GetConnectionString());
                    conn.Open();

                    string fSede = empresaSedeId > 0 ? " AND pes.empresa_sede_id = @sedeId" : "";

                    // 1. SUNAT pendientes o con error/rechazo
                    using (var cmd = new SqlCommand($@"
                        SELECT COUNT(*)
                        FROM dbo.comprobante c
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        WHERE c.estado = 'A' AND c.estado_compro_id <> 4
                          AND c.tipo_doc_com_id IN (1, 3, 7, 8)
                          AND YEAR(c.fecha) = @anio
                          AND ISNULL(c.estado_sunat_id, 0) IN (0, 1, 2, 5, 6, 9)
                          {fSede};", conn))
                    {
                        cmd.Parameters.AddWithValue("@anio", anioSel);
                        if (empresaSedeId > 0) cmd.Parameters.AddWithValue("@sedeId", empresaSedeId);
                        int cnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                        if (cnt > 0)
                        {
                            alertas.Add(new CopilotAlertaProactivaItem
                            {
                                Codigo = "SUNAT",
                                Icono = "fa-file-invoice",
                                Severidad = "danger",
                                Titulo = "SUNAT por revisar",
                                Valor = $"{cnt} docs",
                                PromptSugerido = $"Analiza en detalle el estado SUNAT de los comprobantes del año {anioSel} y dime cuáles están pendientes, observados o rechazados."
                            });
                        }
                    }

                    // 2. Creditos vencidos > 30 dias (con TC real para USD)
                    using (var cmd = new SqlCommand($@"
                        SELECT COUNT(*), ISNULL(SUM(ROUND((c.monto_total - (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0))) * {ExprTasaDoc("c", "tc", "monto_tc")}, 2)), 0)
                        FROM dbo.comprobante c
                        OUTER APPLY (SELECT ISNULL(SUM(cc.monto), 0) AS cobrado FROM dbo.compro_cobra cc WHERE cc.comprobante_id = c.comprobante_id AND cc.estado = 'A') x
                        {SqlTipoCambioApply}
                        LEFT JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = c.periodo_emp_sede_id
                        WHERE c.estado = 'A' AND c.estado_compro_id <> 4 AND c.tipo_c_pago_id = 2
                          AND c.monto_total > (ISNULL(c.monto_pago, 0) + ISNULL(x.cobrado, 0) + 0.01)
                          AND DATEDIFF(DAY, c.fecha, CAST(GETDATE() AS DATE)) > 30
                          {fSede};", conn))
                    {
                        if (empresaSedeId > 0) cmd.Parameters.AddWithValue("@sedeId", empresaSedeId);
                        using var dr = cmd.ExecuteReader();
                        if (dr.Read())
                        {
                            int cnt = Convert.ToInt32(dr[0]);
                            decimal monto = Convert.ToDecimal(dr[1]);
                            if (cnt > 0)
                            {
                                alertas.Add(new CopilotAlertaProactivaItem
                                {
                                    Codigo = "COBRANZAS",
                                    Icono = "fa-hand-holding-usd",
                                    Severidad = "warning",
                                    Titulo = "Créditos > 30 días",
                                    Valor = $"{cnt} (S/ {monto:N0})",
                                    PromptSugerido = "Analiza nuestras cuentas por cobrar a crédito con antigüedad mayor a 30 días y muéstrame los principales clientes deudores en tabla."
                                });
                            }
                        }
                    }

                    // 3. EPPs por renovar en <= 30 dias
                    using (var cmd = new SqlCommand(@"
                        SELECT COUNT(*)
                        FROM dbo.entrega_uniforme_epp
                        WHERE estado_entrega_id = 1
                          AND fecha_renovacion IS NOT NULL
                          AND fecha_renovacion <= DATEADD(DAY, 30, CAST(GETDATE() AS DATE));", conn))
                    {
                        int cnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                        if (cnt > 0)
                        {
                            alertas.Add(new CopilotAlertaProactivaItem
                            {
                                Codigo = "EPP",
                                Icono = "fa-hard-hat",
                                Severidad = "info",
                                Titulo = "EPPs por renovar",
                                Valor = $"{cnt}",
                                PromptSugerido = "Muéstrame el resumen de EPPs y uniformes vencidos o próximos a renovar, además de préstamos y procesos de planilla."
                            });
                        }
                    }

                    // 4. Stock critico rapido
                    using (var cmd = new SqlCommand(@"
                        ;WITH UltSaldo AS (
                            SELECT s.producto_id, s.almacen_id,
                                (ISNULL(s.cant_ant, 0) + ISNULL(s.cant_ing, 0) - ISNULL(s.cant_sal, 0)) AS saldo_alm,
                                ROW_NUMBER() OVER (PARTITION BY s.producto_id, s.almacen_id ORDER BY pes.periodo_id DESC, s.mes_contable_id DESC) AS rn
                            FROM dbo.mov_alm_saldo s
                            INNER JOIN dbo.periodo_emp_sede pes ON pes.periodo_emp_sede_id = s.periodo_emp_sede_id
                            INNER JOIN dbo.almacen a ON a.almacen_id = s.almacen_id
                            WHERE a.estado = 'A' AND a.es_venta IN ('S', 'N')
                        ),
                        Stk AS (SELECT producto_id, SUM(saldo_alm) AS tot FROM UltSaldo WHERE rn = 1 GROUP BY producto_id)
                        SELECT COUNT(*) FROM dbo.producto p INNER JOIN Stk ON Stk.producto_id = p.producto_id WHERE p.estado = 'A' AND p.producto NOT LIKE 'INT%' AND Stk.tot <= 0;", conn))
                    {
                        int cnt = Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
                        if (cnt > 0)
                        {
                            alertas.Add(new CopilotAlertaProactivaItem
                            {
                                Codigo = "STOCK",
                                Icono = "fa-boxes",
                                Severidad = "warning",
                                Titulo = "Stock agotado/crítico",
                                Valor = $"{cnt} SKUs",
                                PromptSugerido = "Detalla los productos comerciales con stock crítico o agotado y también analiza los artículos de baja rotación e inventario valorizado."
                            });
                        }
                    }
                });
            }
            catch { }

            return alertas;
        }

        #endregion

        #region Fallback Motor Local Inteligente (Cero Costo y Funciona sin API Key)

        private async Task<AgentQueryResponse> ProcesarConMotorLocalAsync(AgentQueryRequest req)
        {
            await Task.Yield();
            string msg = (req.Mensaje ?? "").Trim().ToLower();
            var resp = new AgentQueryResponse
            {
                EsGeminiActivo = false,
                ModeloUsado = "Motor Local (contingencia)"
            };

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
                bool esCompra = msg.Contains("compra");
                if (!TienePermisoVentasOPedidos(req, esCompra))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo solicitado.";
                    return resp;
                }

                bool esCotizacion = msg.Contains("cotiz");
                string tipo = esCompra ? "PEDIDOS_COMPRA" : (esCotizacion ? "COTIZACIONES" : "PEDIDOS_ACTIVOS");
                int anioActual = DateTime.Today.Year;
                int? anioFiltro = null;
                if (msg.Contains("este año") || msg.Contains("del año"))
                    anioFiltro = anioActual;
                else
                {
                    var matchAnio = System.Text.RegularExpressions.Regex.Match(msg, @"\b(20[2-3][0-9])\b");
                    if (matchAnio.Success && int.TryParse(matchAnio.Groups[1].Value, out int aParsed))
                        anioFiltro = aParsed;
                }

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
                if (!TienePermisoModulo(req, "Client", "Venta", "Factur", "Comprob"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para consultar el **Ranking de Clientes**.";
                    return resp;
                }

                int anioConsulta = DateTime.Today.Year;
                var matchAnioCli = System.Text.RegularExpressions.Regex.Match(msg, @"\b(20[2-3][0-9])\b");
                if (matchAnioCli.Success && int.TryParse(matchAnioCli.Groups[1].Value, out int aCli)) anioConsulta = aCli;

                string rawJson = ConsultarRankingClientesEnBD(anioConsulta, 5);
                var jData = JObject.Parse(rawJson);
                var clientesArr = jData["topClientes"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine($"### 🏆 Ranking de Clientes con Mayor Facturación ({anioConsulta})");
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
                if (!TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Vended"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para consultar el **Ranking de Vendedores**.";
                    return resp;
                }

                int anioConsulta = DateTime.Today.Year;
                var matchAnioVend = System.Text.RegularExpressions.Regex.Match(msg, @"\b(20[2-3][0-9])\b");
                if (matchAnioVend.Success && int.TryParse(matchAnioVend.Groups[1].Value, out int aVend)) anioConsulta = aVend;

                string rawJson = ConsultarRankingVendedoresEnBD(anioConsulta, 5);
                var jData = JObject.Parse(rawJson);
                var vendArr = jData["topVendedores"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine($"### 🥇 Ranking de Asesores Comerciales con Mayor Facturación ({anioConsulta})");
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
                if (!TienePermisoModulo(req, "Venta", "Factur", "Comprob", "Cotiz"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Ventas y Facturación**.";
                    return resp;
                }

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

                int anioFiltro = DateTime.Today.Year;
                var matchAnioVenta = System.Text.RegularExpressions.Regex.Match(msg, @"\b(20[2-3][0-9])\b");
                if (matchAnioVenta.Success && int.TryParse(matchAnioVenta.Groups[1].Value, out int aVenta)) anioFiltro = aVenta;

                string rawJson = ConsultarVentasYFacturacionEnBD(mesFiltro, anioFiltro, out var chartData);
                var jData = JObject.Parse(rawJson);

                string mesNombre = jData["mesNombre"]?.ToString() ?? CultureInfo.GetCultureInfo("es-PE").TextInfo.ToTitleCase(new DateTime(anioFiltro, mesFiltro ?? DateTime.Today.Month, 1).ToString("MMMM", new CultureInfo("es-PE")));
                decimal totalMes = jData["totalMesPEN"]?.Value<decimal>() ?? 0;
                int docsMes = jData["comprobantesMes"]?.Value<int>() ?? 0;
                decimal totalAnio = jData["totalAnioPEN"]?.Value<decimal>() ?? 0;
                int docsAnio = jData["comprobantesAnio"]?.Value<int>() ?? 0;
                var sedesArr = jData["ventasPorSede"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine($"### 💼 Consolidado Ejecutivo de Ventas y Facturación ({anioFiltro})");
                sb.AppendLine($"- **Facturación Neta de {mesNombre}:** **S/ {totalMes:N2}** en **{docsMes:N0} comprobantes** emitidos.");
                sb.AppendLine($"- **Facturación Neta Acumulada ({anioFiltro}):** **S/ {totalAnio:N2}** en **{docsAnio:N0} comprobantes** emitidos.");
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
                if (!TienePermisoModulo(req, "Compra"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Compras y Proveedores**.";
                    return resp;
                }

                int anioCompra = DateTime.Today.Year;
                var matchAnioCo = System.Text.RegularExpressions.Regex.Match(msg, @"\b(20[2-3][0-9])\b");
                if (matchAnioCo.Success && int.TryParse(matchAnioCo.Groups[1].Value, out int aCo)) anioCompra = aCo;

                string rawJson = ConsultarComprasYProveedoresEnBD(anioCompra, 5);
                var jData = JObject.Parse(rawJson);
                int totalOC = jData["totalOrdenesCompra"]?.Value<int>() ?? 0;
                decimal montoOC = jData["montoTotalComprasPEN"]?.Value<decimal>() ?? 0;
                var prvArr = jData["topProveedores"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine($"### 📦 Compras y Principales Proveedores ({anioCompra})");
                sb.AppendLine($"En el periodo {anioCompra} se han emitido **{totalOC:N0} Órdenes de Compra (OC)** por un valor equivalente total de **S/ {montoOC:N2}**.");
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
                if (!TienePermisoModulo(req, "Inventar", "Almac", "Product", "Saldo", "Stock", "Artic"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Inventarios y Saldos**.";
                    return resp;
                }

                string rawJson = ConsultarStockCriticoEnBD(8);
                var jData = JObject.Parse(rawJson);
                var artsArr = jData["articulosCriticos"] as JArray;

                var sb = new StringBuilder();
                sb.AppendLine("### ⚠️ Artículos con Stock Agotado o Crítico (≤ 0)");
                sb.AppendLine("Los siguientes productos comerciales del catálogo se encuentran sin stock vigente y requieren reposición:");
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
                if (!TienePermisoModulo(req, "Inventar", "Almac", "Product", "Artic", "Saldo"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el **Catálogo de Productos**.";
                    return resp;
                }

                int totalProductosActivos = 0;
                try
                {
                    using var connProd = new SqlConnection(GetConnectionString());
                    connProd.Open();
                    using var cmdProd = new SqlCommand("SELECT COUNT(*) FROM dbo.producto WHERE estado = 'A';", connProd);
                    totalProductosActivos = Convert.ToInt32(cmdProd.ExecuteScalar() ?? 0);
                }
                catch { }

                resp.RespuestaMarkdown = $@"### 🏷️ Catálogo Maestro de Productos
En el sistema ERP-Arco se encuentran registrados actualmente **{totalProductosActivos:N0} artículos activos** (incluyendo melaminas Pelíkano, Vesto, Hispanos, tapacantos, herrajes, bisagras y perfiles).

👉 [Abrir Catálogo de Productos](producto/index) | [Consulta de Saldos](consultaSaldo/index)";
                resp.UrlSugerida = "producto/index";
                resp.NombreModuloSugerido = "Productos";
                return resp;
            }

            // 7. Búsqueda de Productos Específicos por término con stock en tiempo real
            if (msg.Contains("producto") || msg.Contains("articulo") || msg.Contains("stock") || msg.Contains("inventario") || msg.Contains("saldo"))
            {
                if (!TienePermisoModulo(req, "Inventar", "Almac", "Product", "Artic", "Saldo", "Kardex"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para consultar **Stock e Inventarios**.";
                    return resp;
                }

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
                            string detAlm = art["detalleAlmacenes"]?.ToString();
                            string extraRef = !string.IsNullOrWhiteSpace(codRef) ? $" *(Ref: {codRef})*" : "";
                            string extraAlm = !string.IsNullOrWhiteSpace(detAlm) ? $" — *{detAlm}*" : "";
                            sb.AppendLine($"- **[{cod}]** {desc}{extraRef} ➔ **Stock Total: {stock:N2}**{extraAlm}");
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
                if (!TienePermisoModulo(req, "Marcaci", "Asistenc", "Personal", "Planilla", "Humano"))
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para **Capital Humano y Asistencias**.";
                    return resp;
                }

                string rawJson = ConsultarResumenPersonalYAsistenciasEnBD();
                var jData = JObject.Parse(rawJson);
                int totalColab = jData["totalColaboradoresActivos"]?.Value<int>() ?? 0;
                string fechaSync = jData["fechaUltimaSincronizacion"]?.ToString() ?? "-";
                int conMarca = jData["colaboradoresConMarcacion"]?.Value<int>() ?? 0;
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

                    int sinRegistro = Math.Max(0, totalColab - conMarca - faltasTot);
                    var chartData = new CopilotGraficoData
                    {
                        Tipo = "doughnut",
                        Titulo = $"Control Biométrico ({fechaSync})",
                        Etiquetas = new List<string> { "Asistencias Conformes", "Faltas", "Sin Marcación / Otros" },
                        Valores = new List<double> { conMarca, faltasTot, sinRegistro },
                        Colores = new List<string> { "#10b981", "#ef4444", "#6c757d" },
                        Nota = $"Total colaboradores activos: {totalColab}"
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

            // 4. Fidelización y Catálogos de Regalo (reglas vigentes desde BD dbo.entrega_catalogo_regla)
            if (msg.Contains("fideliz") || msg.Contains("catalogo") || msg.Contains("regalo") || msg.Contains("tier") || msg.Contains("muestrario"))
            {
                bool tieneAcceso = req.EsAdministrador || (req.ModulosPermitidos != null && req.ModulosPermitidos.Any(m => m.IndexOf("Catalog", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Catálog", StringComparison.OrdinalIgnoreCase) >= 0 || m.IndexOf("Client", StringComparison.OrdinalIgnoreCase) >= 0));
                if (!tieneAcceso)
                {
                    resp.RespuestaMarkdown = "Tu perfil de usuario no cuenta con permisos de lectura para el módulo de **Entrega de Catálogos y Fidelización**.";
                    return resp;
                }

                var sbFid = new StringBuilder();
                sbFid.AppendLine("### 🎁 Reglas Vigentes de Fidelización y Entrega de Catálogos");
                sbFid.AppendLine("El ERP clasifica automáticamente a cada cliente evaluando sus compras de los últimos 12 meses y recurrencia contra `dbo.entrega_catalogo_regla`:");
                sbFid.AppendLine();

                try
                {
                    using var connReg = new SqlConnection(GetConnectionString());
                    connReg.Open();
                    using var cmdReg = new SqlCommand(@"
                        SELECT tier_codigo, nombre_regla, monto_minimo_anual, meses_recurrencia_minima, cantidad_max_bonificada, descripcion
                        FROM dbo.entrega_catalogo_regla
                        WHERE estado = 'A'
                        ORDER BY monto_minimo_anual DESC;", connReg);
                    using var drReg = cmdReg.ExecuteReader();
                    while (drReg.Read())
                    {
                        string nom = drReg["nombre_regla"]?.ToString()?.Trim();
                        decimal minMonto = Convert.ToDecimal(drReg["monto_minimo_anual"]);
                        int minMeses = Convert.ToInt32(drReg["meses_recurrencia_minima"]);
                        int cupo = Convert.ToInt32(drReg["cantidad_max_bonificada"]);
                        string desc = drReg["descripcion"]?.ToString()?.Trim();
                        sbFid.AppendLine($"* **{nom}** *(Mínimo: S/ {minMonto:N2}, {minMeses} meses, cupo: {cupo})* — {desc}");
                    }
                }
                catch
                {
                    sbFid.AppendLine("* Consulta en tiempo real el detalle vigente dentro del módulo oficial.");
                }

                sbFid.AppendLine();
                sbFid.AppendLine("Al hacer clic en **Nuevo** dentro de **Entrega de Catálogos**, el sistema evalúa el nivel automáticamente al digitar el RUC o DNI.");
                sbFid.AppendLine();
                sbFid.AppendLine("👉 [Ir a Entrega de Catálogos](entregaCatalogo/index)");

                resp.RespuestaMarkdown = sbFid.ToString();
                resp.FuentesConsultadas = new List<string> { "Reglas de Fidelización BD" };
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

            // Respuesta por defecto con sugerencias ejecutivas
            resp.RespuestaMarkdown = @"No encontré un patrón directo en modo contingencia local para esa consulta específica, pero puedes consultarme directamente por:
* 📊 **Ventas y Facturación** neta mensual/anual y por sede.
* 🏆 **Ranking de Clientes y Vendedores** con participación y tickets promedio.
* 📦 **Inventario, Stock Crítico y Compras** a proveedores.
* 🏭 **Producción, Guías de Remisión y Mermas**, o el detalle de un documento específico.
* ⏰ **Asistencias, Marcaciones y Reglas de Fidelización**.

*Intenta reformular con palabras clave concretas o verifica si la conexión a Gemini API está disponible.*";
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
            { "reposaldointerno", "repoSaldo/index" }, // Marketing > Saldo Unidades se retiró (25-11-2026); ahora es Inventarios > Reportes > Saldo Unidades
            { "repokardexinterno", "repoKardexInterno/index" },
            { "reporteinterno", "reporteInterno/index" },

            // Ventas
            { "comprobante", "comprobante/index" },
            { "comprobantes", "comprobante/index" },
            { "factura", "comprobante/index" },
            { "facturas", "comprobante/index" },
            { "facturacion", "comprobante/index" },
            { "docemitido", "docEmitido/index" },
            { "documentosemitidos", "docEmitido/index" },
            { "sunat", "docEmitido/index" },
            { "resumendiario", "resumenDiario/index" },
            { "margen", "repoMargenUnitario/index" },
            { "margenes", "repoMargenUnitario/index" },
            { "repomargenunitario", "repoMargenUnitario/index" },
            { "cuentabanco", "cuentaBanco/index" },
            { "bancos", "cuentaBanco/index" },
            { "bancariza", "bancariza/index" },
            { "detraccion", "detraccion/index" },
            { "detracciones", "detraccion/index" },
            { "entregaepp", "entregaEpp/index" },
            { "epp", "entregaEpp/index" },
            { "epps", "entregaEpp/index" },
            { "calendario", "calendario/index" },
            { "reposaldoval", "repoSaldoVal/index" },
            { "saldovalorizado", "repoSaldoVal/index" },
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
