using ESD.Core;
using ESD.Core.Logging;
using ESD.Core.Service.DTO;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.RH.Models;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.RH.Controllers
{
   [Area("RH")]
   [Route("[controller]")]
   [CheckAndHandleFileResult]
   public class MarcacionController : AuthorizedController
   {
      /// <summary>Código (var_calc) del concepto "Marc. HE": cantidad de marcaciones de horas extra (0, 1 o 2).</summary>
      public const string CodigoMarcacionesHe = "MARCHE";
      private readonly IPersonalMarcacionProxy personalMarcacionProxy;
      private readonly IHoraRemunerativaProxy horaRemunerativaProxy;
      private readonly IRelojMarcacionProxy relojMarcacionProxy;
      private readonly IRelojProxy relojProxy;
      private readonly IJornadaLaboralProxy jornadaLaboralProxy;
      private readonly AppHelper appHelper;
      public MarcacionController(
         IPersonalMarcacionProxy personalMarcacionProxy,
         IHoraRemunerativaProxy horaRemunerativaProxy,
         IRelojMarcacionProxy relojMarcacionProxy,
         IRelojProxy relojProxy,
         IJornadaLaboralProxy jornadaLaboralProxy,
         AppHelper appHelper
         )
      {
         this.personalMarcacionProxy = personalMarcacionProxy;
         this.horaRemunerativaProxy = horaRemunerativaProxy;
         this.relojMarcacionProxy = relojMarcacionProxy;
         this.relojProxy = relojProxy;
         this.jornadaLaboralProxy = jornadaLaboralProxy;
         this.appHelper = appHelper;
      }
      [Route("[action]")]
      public IActionResult Index()
      {
         DateTime fechaDesde = DateTime.Today.AddDays(-7);
         if(fechaDesde.Month != DateTime.Today.Month)
            fechaDesde = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

         MarcacionViewModel marcacionViewModel = new()
         {
            MenuItemList = new List<MenuItem>() {
               new MenuItem(){ Key = "sincronizarMdb", Content="Sincronizar Reloj (MDB)"},
               new MenuItem(){ Key = "sincronizar", Content="Recalcular Horas"},
               new MenuItem(){ Key = "importar", Content="Importar Excel (.xls)"},
               new MenuItem(){ MenuItemType = MenuItemType.ExportDataXLS}
            },
            PersonalMarcacionDTO = new PersonalMarcacionDTO()
            {
               FechaDesde = fechaDesde,
               FechaHasta = DateTime.Today
            }
         };
         cargarGridModel(marcacionViewModel);
         marcacionViewModel.SedeList = SedeLaboralHelper.Listar(DatabaseConnectionHelper.GetConnectionString());


         return PartialView(marcacionViewModel);
      }
      /// <summary>Fecha tal como llega en las filas de la grilla (dd/mm/aaaa), solo para ordenar.</summary>
      private static DateTime ParseFechaGrilla(string fecha)
      {
         if (DateTime.TryParseExact(fecha, new[] { "dd/MM/yyyy", "d/M/yyyy", "d/MM/yyyy", "dd/M/yyyy" },
               CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)) return f;
         return DateTime.TryParse(fecha, CultureInfo.GetCultureInfo("es-PE"), DateTimeStyles.None, out f) ? f : DateTime.MinValue;
      }
      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel, string filtroIncidencia = "", string filtroSede = "")
      {

         Logger.InfoStart();

         MarcacionViewModel model = JsonSerializer.Deserialize<MarcacionViewModel>(jsonModel);

         try
         {
            if (model.PersonalMarcacionDTO.PersonalDTO == null)
               model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO();

            int empresaId = ObtenerEmpresaId(model.ViewModelState.CID);
            model.PersonalMarcacionDTO.PersonalDTO.EmpresaSedeDTO = new EmpresaSedeDTO()
            {
               EmpresaId = empresaId
            };

            string result = personalMarcacionProxy.ListarMarcacionHoraGrid(model.PersonalMarcacionDTO);

            string filtro = (filtroIncidencia ?? "").Trim().ToUpperInvariant();

            // Filtro por sede del empleado: se aplica antes de contar, así los totales son de la sede elegida.
            int sedeId = SedeLaboralHelper.ParseFiltro(filtroSede);
            var sedes = sedeId == SedeLaboralHelper.Todas ? null
               : SedeLaboralHelper.ObtenerPorPersonal(DatabaseConnectionHelper.GetConnectionString());
            using var doc = JsonDocument.Parse(result);
            var root = doc.RootElement;

            var filas = new List<Dictionary<string, object>>();
            var minutosPorCol = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var empleadosUnicos = new HashSet<string>();
            int totalIncompletas = 0;
            int totalSinVerif = 0;
            int totalTardanzas = 0;
            int globalIncompletas = 0;
            int globalSinVerif = 0;
            int globalTardanzas = 0;
            int globalSinMarcas = 0;

            static int ParseHoraAMinutos(string val)
            {
               if (string.IsNullOrWhiteSpace(val)) return 0;
               val = val.Trim().Replace(":", ".").Replace(",", "."); // el servidor puede devolver "00,06"
               var parts = val.Split('.');
               if (!int.TryParse(parts[0], out int h)) return 0;
               int m = 0;
               if (parts.Length > 1)
               {
                  string mStr = parts[1].Length == 1 ? parts[1] + "0" : parts[1].Substring(0, Math.Min(2, parts[1].Length));
                  int.TryParse(mStr, out m);
               }
               return (h * 60) + m;
            }

            static string FormatMinutosAHora(int totalMin)
            {
               if (totalMin <= 0) return "00.00";
               int h = totalMin / 60;
               int m = totalMin % 60;
               return $"{h:D2}.{m:D2}";
            }

            static string GetStr(JsonElement cell, string prop)
            {
               if (cell.TryGetProperty(prop, out var el))
               {
                  if (el.ValueKind == JsonValueKind.String) return el.GetString() ?? "";
                  if (el.ValueKind == JsonValueKind.Number || el.ValueKind == JsonValueKind.True || el.ValueKind == JsonValueKind.False) return el.ToString();
               }
               return "";
            }

            static bool EsFlagActivo(string v) => v == "1" || v.Equals("S", StringComparison.OrdinalIgnoreCase) || v.Equals("true", StringComparison.OrdinalIgnoreCase);

            var columnasNoHora = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
               "PersonalMarcacionId", "PersonalId", "RazonSocial", "Fecha", "HoraMinuto",
               "IgnorarTolerancia", "EsFalta", "EsRemunerado", "Verificado", "Estado", "_selM"
            };

            if (root.TryGetProperty("rows", out var rowsEl) && rowsEl.ValueKind == JsonValueKind.Array)
            {
               foreach (var row in rowsEl.EnumerateArray())
               {
                  if (!row.TryGetProperty("cell", out var cell) || cell.ValueKind != JsonValueKind.Object)
                     continue;

                  if (sedes != null)
                  {
                     int.TryParse(GetStr(cell, "PersonalId"), out int pidSede);
                     int sedeEmpleado = sedes.TryGetValue(pidSede, out var sedeFila) ? sedeFila.SedeLaboralId : SedeLaboralHelper.SinAsignar;
                     if (sedeEmpleado != sedeId) continue;
                  }

                  string horaMinuto = GetStr(cell, "HoraMinuto").Trim();
                  int cantMarcas = string.IsNullOrWhiteSpace(horaMinuto)
                     ? 0
                     : horaMinuto.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;

                  bool esFalta = EsFlagActivo(GetStr(cell, "EsFalta"));
                  bool esVerif = EsFlagActivo(GetStr(cell, "Verificado"));
                  bool esIncompleta = !esFalta && !esVerif && (cantMarcas == 1 || (cantMarcas > 0 && cantMarcas % 2 != 0));
                  int minTard = ParseHoraAMinutos(GetStr(cell, "HTARDA"));
                  int minHe = ParseHoraAMinutos(GetStr(cell, "HEN")) + ParseHoraAMinutos(GetStr(cell, "HE15")) + ParseHoraAMinutos(GetStr(cell, "HE20"));

                  if (esIncompleta) globalIncompletas++;
                  if (!esVerif) globalSinVerif++;
                  if (minTard > 0) globalTardanzas++;
                  if (cantMarcas == 0) globalSinMarcas++;

                  bool pasaFiltro = filtro switch
                  {
                     "INCOMPLETA" => esIncompleta,
                     "TARDANZA" => minTard > 0,
                     "HEXTRAS" => minHe > 0,
                     "SIN_VERIF" => !esVerif,
                     "FALTA" => esFalta,
                     "SIN_MARCAS" => cantMarcas == 0,
                     _ => true
                  };

                  if (!pasaFiltro) continue;

                  if (esIncompleta) totalIncompletas++;
                  if (!esVerif) totalSinVerif++;
                  if (minTard > 0) totalTardanzas++;

                  string pidStr = GetStr(cell, "PersonalId");
                  if (!string.IsNullOrEmpty(pidStr)) empleadosUnicos.Add(pidStr);

                  var cellDict = new Dictionary<string, object>();
                  foreach (var prop in cell.EnumerateObject())
                  {
                     object val = prop.Value.ValueKind switch
                     {
                        JsonValueKind.String => prop.Value.GetString(),
                        JsonValueKind.Number => prop.Value.TryGetInt64(out var l) ? (object)l : prop.Value.GetDecimal(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => null
                     };
                     cellDict[prop.Name] = val;

                     if (!columnasNoHora.Contains(prop.Name) && val != null)
                     {
                        int mins = ParseHoraAMinutos(val.ToString());
                        minutosPorCol[prop.Name] = (minutosPorCol.TryGetValue(prop.Name, out var acc) ? acc : 0) + mins;
                     }
                  }

                  filas.Add(cellDict);
               }
            }

            // Empleados que NO marcaron en algún día del rango: filas "Sin marcaciones" (solo de consulta, Id = 0).
            var ausencias = MarcacionAusenciaHelper.Listar(DatabaseConnectionHelper.GetConnectionString(), empresaId,
               model.PersonalMarcacionDTO.FechaDesde, model.PersonalMarcacionDTO.FechaHasta,
               model.PersonalMarcacionDTO.PersonalDTO.ProveedorDTO?.RazonSocial, sedeId);

            if (filtro == "" || filtro == "SIN_MARCAS")
            {
               if (ausencias.Count > 0)
               {
                  var codigosHora = horaRemunerativaProxy.Search(new HoraRemunerativaDTO() { EmpresaId = empresaId })
                     .Select(x => x.VariableCalculoDTO.Codigo).ToList();

                  foreach (var aus in ausencias)
                  {
                     var cellDict = new Dictionary<string, object>
                     {
                        ["PersonalMarcacionId"] = 0,
                        ["PersonalId"] = aus.PersonalId,
                        ["RazonSocial"] = aus.RazonSocial,
                        ["Fecha"] = aus.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                        ["HoraMinuto"] = "",
                        ["IgnorarTolerancia"] = "0",
                        ["EsFalta"] = "0",
                        ["EsRemunerado"] = "0",
                        ["Verificado"] = "0",
                        ["Estado"] = EstadoConstante.ACTIVO
                     };
                     foreach (string codigo in codigosHora)
                     {
                        // No asistió: HFALTA 08.30; el resto de conceptos en cero.
                        bool esHFalta = string.Equals(codigo, "HFALTA", StringComparison.OrdinalIgnoreCase);
                        cellDict[codigo] = esHFalta ? "08.30" : "00.00";
                        minutosPorCol[codigo] = (minutosPorCol.TryGetValue(codigo, out var suma) ? suma : 0) + (esHFalta ? 510 : 0);
                     }

                     empleadosUnicos.Add(aus.PersonalId.ToString());
                     filas.Add(cellDict);
                  }

                  // Intercalar en el mismo orden de la grilla: apellidos y nombres, luego fecha.
                  filas = filas
                     .OrderBy(c => Convert.ToString(c["RazonSocial"]), StringComparer.Create(CultureInfo.GetCultureInfo("es-PE"), true))
                     .ThenBy(c => ParseFechaGrilla(Convert.ToString(c["Fecha"])))
                     .ToList();
               }
            }

            var filteredRows = filas.Select((c, i) => (object)new { id = i + 1, cell = c }).ToList();

            var userdata = new Dictionary<string, object>
            {
               ["RazonSocial"] = $"TOTALES ({filteredRows.Count} reg. | {empleadosUnicos.Count} emp.)",
               ["Fecha"] = "",
               ["HoraMinuto"] = filtro == "SIN_MARCAS" ? "" : (totalIncompletas > 0 ? $"Incompletas: {totalIncompletas}" : "Completo")
            };
            foreach (var kv in minutosPorCol)
            {
               // Marc. HE es una cantidad (01.00 = 1 marcación), no horas: el total va como número entero.
               userdata[kv.Key] = string.Equals(kv.Key, CodigoMarcacionesHe, StringComparison.OrdinalIgnoreCase)
                  ? (kv.Value / 60).ToString()
                  : FormatMinutosAHora(kv.Value);
            }

            var payload = new
            {
               total = 1,
               page = 1,
               records = filteredRows.Count,
               rows = filteredRows,
               userdata,
               resumen = new
               {
                  totalRegistros = filteredRows.Count,
                  totalEmpleados = empleadosUnicos.Count,
                  totalIncompletas = globalIncompletas,
                  totalTardanzas = globalTardanzas,
                  totalSinVerif = globalSinVerif,
                  totalSinMarcas = globalSinMarcas + ausencias.Count
               }
            };

            Logger.InfoFinish();
            return Json(payload, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }
      [HttpPost("Editar")]
      public ActionResult Editar([FromBody] MarcacionViewModel model)
      {

         Logger.InfoStart();

         MarcacionViewModel marcacionViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit
         };

         try
         {
            cargarDataParaEditar(marcacionViewModel, model.PersonalMarcacionDTO.Id);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         Logger.InfoFinish();

         return PartialView(PartialViewNameConstant.CRUD, marcacionViewModel);
      }
      private void cargarDataParaEditar(MarcacionViewModel model, int id)
      {

         PersonalMarcacionDTO personalMarcacionDTO = null;
         if (model.EditAction == ViewModelEditAction.New)
         {
            personalMarcacionDTO = new PersonalMarcacionDTO
            {
               FechaDesde = DateTime.Today,
               FechaHasta = DateTime.Today
            };
         }
         else
         {
            personalMarcacionDTO = personalMarcacionProxy.GetById(new PersonalMarcacionDTO() { PersonalMarcacionId = id });
         }

         model.PersonalMarcacionDTO = personalMarcacionDTO;
         cargarGridModel(model);

         model.MenuItemList = new List<MenuItem>() {
            new MenuItem() { MenuItemType = MenuItemType.New },
            new MenuItem() { MenuItemType = MenuItemType.Delete },
            new MenuItem() { Key="importar", Content="Importar Horas"},
         };
      }
      private void cargarGridModel(MarcacionViewModel model) {
         List<HoraRemunerativaDTO> horaRemunerativaDTOList = horaRemunerativaProxy.Search(new HoraRemunerativaDTO()
         {
            EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID)
         });

         string colName = ",,Apellidos y Nombres,Fecha,Marcacion,Sin Tol.,Falta,Rem.,Verif.";

         // MARCHE = cantidad de marcaciones de horas extra (0, 1 o 2): se titula "Marc. HE" en la grilla.
         foreach (HoraRemunerativaDTO horaRemunerativaDTO in horaRemunerativaDTOList)
            colName += string.Concat(SeparadorConstante.COMA,
               horaRemunerativaDTO.VariableCalculoDTO.Codigo == CodigoMarcacionesHe ? "Marc. HE" : horaRemunerativaDTO.VariableCalculoDTO.Codigo);

         colName+=",,";

         string colModel = "["
            + "{\"name\":\"PersonalMarcacionId\",\"hidden\":true},"
            + "{\"name\":\"PersonalId\",\"hidden\":true},"
            + "{\"name\":\"RazonSocial\",\"width\":\"250\",\"align\":\"left\"},"
            + "{\"name\":\"Fecha\",\"width\":\"88\",\"align\":\"center\",\"datefmt\":\"" + JavaScriptConstant.GRID_DATE_FORMAT + "\"},"
            + "{\"name\":\"HoraMinuto\",\"width\":\"235\",\"align\":\"left\"},"
            + "{\"name\":\"IgnorarTolerancia\",\"width\":\"56\",\"align\":\"center\",\"editable\":true,\"edittype\":\"checkbox\","
            + "\"formatoptions\":{\"disabled\":true},\"editoptions\":{\"value\":\"1:0\"},\"formatter\":\"checkbox\"},"
            + "{\"name\":\"EsFalta\",\"width\":\"52\",\"align\":\"center\",\"editable\":true,\"edittype\":\"checkbox\","
            + "\"formatoptions\":{\"disabled\":true},\"editoptions\":{\"value\":\"1:0\"},\"formatter\":\"checkbox\"},"
            + "{\"name\":\"EsRemunerado\",\"width\":\"52\",\"align\":\"center\",\"editable\":true,\"edittype\":\"checkbox\","
            + "\"formatoptions\":{\"disabled\":true},\"editoptions\":{\"value\":\"1:0\"},\"formatter\":\"checkbox\"},"
            + "{\"name\":\"Verificado\",\"width\":\"52\",\"align\":\"center\",\"editable\":true,\"edittype\":\"checkbox\","
            + "\"formatoptions\":{\"disabled\":true},\"editoptions\":{\"value\":\"1:0\"},\"formatter\":\"checkbox\"}";
         foreach (HoraRemunerativaDTO horaRemunerativaDTO in horaRemunerativaDTOList) {
            if (horaRemunerativaDTO.VariableCalculoDTO.Codigo == CodigoMarcacionesHe)
            {
               colModel += ",{\"name\":\"" + CodigoMarcacionesHe
                  + "\",\"width\":\"60\",\"align\":\"center\",\"editable\":true,"
                  + "\"editoptions\":{\"maxlength\":1,\"class\":\"form-control-sm\"}"
                  + "}";
               continue;
            }
            colModel += ",{\"name\":\"" + horaRemunerativaDTO.VariableCalculoDTO.Codigo
               + "\",\"width\":\"66\",\"align\":\"right\",\"editable\":true,"
               + "\"editoptions\":{\"maxlength\":6,\"class\":\"form-control-sm\"}"
               + "}";
         }

         model.HoraList = string.Join(SeparadorConstante.COMA, horaRemunerativaDTOList
            .Select(x => x.VariableCalculoDTO.Codigo + SeparadorConstante.DOS_PUNTOS + x.HoraRemunerativaId.ToString()));

         colModel += ",{\"name\":\"_selM\",\"width\":44,\"align\":\"center\"},";
         colModel += "{\"name\":\"Estado\",\"hidden\":true}";
         colModel += "]";

         model.GridColNames = colName;
         model.GridColModel = colModel;
      }
      [HttpPost("ImportarEditPopup")]
      public ActionResult ImportarEditPopup([FromBody] MarcacionViewModel model)
      {
         MarcacionViewModel marcacionViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit
         };

         return PartialView(marcacionViewModel);
      }
      [HttpPost("ImportarMarcaciones")]
      public ActionResult ImportarMarcaciones([FromForm] IFormFile archivo, [FromForm] string cid)
      {
         Logger.InfoStart();

         try
         {
            if (archivo == null || archivo.Length == 0)
            {
               return Json(new { success = false, message = "No se ha seleccionado ningún archivo para importar." });
            }

            int empresaId = ObtenerEmpresaId(cid);
            int usuarioId = ObtenerUsuarioId();
            string connStr = DatabaseConnectionHelper.GetConnectionString();

            using (var stream = archivo.OpenReadStream())
            {
               MarcacionImportResult res = MarcacionImportHelper.ProcesarArchivo(stream, archivo.FileName, empresaId, usuarioId, connStr);

               Logger.InfoFinish();
               return Json(new
               {
                  success = res.Success,
                  message = res.Message,
                  totalFilas = res.TotalFilasLeidas,
                  totalEmpleados = res.TotalEmpleadosProcesados,
                  totalMarcaciones = res.TotalMarcacionesInsertadas,
                  fechaDesde = res.FechaDesde?.ToString("dd/MM/yyyy"),
                  fechaHasta = res.FechaHasta?.ToString("dd/MM/yyyy"),
                  noEncontrados = res.NoEncontrados
               });
            }
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = "Error al procesar el archivo: " + ex.Message });
         }
      }
      [HttpPost("SincronizarMdbEditPopup")]
      public ActionResult SincronizarMdbEditPopup([FromBody] MarcacionViewModel model)
      {
         MarcacionViewModel marcacionViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit,
            PersonalMarcacionDTO = new PersonalMarcacionDTO()
            {
               FechaDesde = DateTime.Today.AddDays(-7),
               FechaHasta = DateTime.Today
            }
         };

         try
         {
            int empresaId = ObtenerEmpresaId(model?.ViewModelState?.CID);
            string connStr = DatabaseConnectionHelper.GetConnectionString();
            ViewBag.Relojes = RelojMdbSyncHelper.ObtenerRelojesActivos(connStr, empresaId);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            ViewBag.ErrorRelojes = "Error leyendo la configuración de relojes: " + e.Message;
         }

         return PartialView(marcacionViewModel);
      }

      [HttpPost("EjecutarSincronizacionMdb")]
      public ActionResult EjecutarSincronizacionMdb([FromBody] JsonElement body)
      {
         Logger.InfoStart();
         try
         {
            string cid = body.TryGetProperty("cid", out var pCid) ? pCid.GetString() : "";
            string strDesde = body.TryGetProperty("fechaDesde", out var pDesde) ? pDesde.GetString() : "";
            string strHasta = body.TryGetProperty("fechaHasta", out var pHasta) ? pHasta.GetString() : "";

            string[] fmts = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
            DateTime fechaDesde = DateTime.Today.AddDays(-7);
            DateTime fechaHasta = DateTime.Today;

            if (!string.IsNullOrWhiteSpace(strDesde))
            {
               if (!DateTime.TryParseExact(strDesde.Trim(), fmts, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fechaDesde))
                  DateTime.TryParse(strDesde.Trim(), new System.Globalization.CultureInfo("es-PE"), System.Globalization.DateTimeStyles.None, out fechaDesde);
            }
            if (!string.IsNullOrWhiteSpace(strHasta))
            {
               if (!DateTime.TryParseExact(strHasta.Trim(), fmts, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fechaHasta))
                  DateTime.TryParse(strHasta.Trim(), new System.Globalization.CultureInfo("es-PE"), System.Globalization.DateTimeStyles.None, out fechaHasta);
            }

            int empresaId = ObtenerEmpresaId(cid);
            int usuarioId = ObtenerUsuarioId();
            string connStr = DatabaseConnectionHelper.GetConnectionString();

            RelojMdbSyncResult res = RelojMdbSyncHelper.SincronizarDesdeMdb(connStr, empresaId, usuarioId, fechaDesde, fechaHasta);

            Logger.InfoFinish();
            return Json(new
            {
               success = res.Success,
               message = res.Message,
               rutaArchivo = res.RutaArchivo,
               fechaDesde = res.FechaDesde.ToString("dd/MM/yyyy"),
               fechaHasta = res.FechaHasta.ToString("dd/MM/yyyy"),
               totalLeidasMdb = res.TotalLeidasMdb,
               totalInsertadas = res.TotalInsertadas,
               totalYaExistian = res.TotalYaExistian,
               totalEmpleados = res.TotalEmpleadosProcesados,
               relojes = res.Relojes,
               equipos = res.EquiposDetectados,
               noEncontrados = res.NoEncontrados
            });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = "Error al sincronizar desde ATT2000.MDB: " + ex.Message });
         }
      }

      [HttpGet("ObtenerEstadoSyncReloj")]
      public ActionResult ObtenerEstadoSyncReloj(string cid)
      {
         try
         {
            int empresaId = ObtenerEmpresaId(cid);
            string connStr = DatabaseConnectionHelper.GetConnectionString();
            var estado = RelojMdbSyncHelper.ObtenerEstadoSync(connStr, empresaId);
            return Json(new { success = true, data = estado });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpGet("ConsultarDnisSinEmparejar")]
      public ActionResult ConsultarDnisSinEmparejar(string cid, int diasAtras = 30)
      {
         try
         {
            int empresaId = ObtenerEmpresaId(cid);
            string connStr = DatabaseConnectionHelper.GetConnectionString();
            var (success, message, items) = RelojMdbSyncHelper.ConsultarDnisSinEmparejar(connStr, empresaId, diasAtras);
            return Json(new { success, message, data = items });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("VerificarEnLote")]
      public ActionResult VerificarEnLote([FromBody] JsonElement body)
      {
         try
         {
            var ids = new List<int>();
            if (body.TryGetProperty("ids", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
               foreach (var el in arr.EnumerateArray())
               {
                  if (el.TryGetInt32(out int v) && v > 0) ids.Add(v);
               }
            }
            bool verificado = !body.TryGetProperty("verificado", out var pVer) || pVer.GetBoolean();
            string connStr = DatabaseConnectionHelper.GetConnectionString();
            var (success, message, actualizados) = RelojMdbSyncHelper.VerificarMarcacionesEnLote(connStr, ids, verificado, ObtenerUsuarioId());
            return Json(new { success, message, actualizados });
         }
         catch (Exception ex)
         {
            Logger.Error(ex);
            return Json(new { success = false, message = ex.Message });
         }
      }

      [HttpPost("SincronizarEditPopup")]
      public ActionResult SincronizarEditPopup([FromBody] MarcacionViewModel model)
      {
         MarcacionViewModel marcacionViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit
         };

         try
         {
            DateTime fechaDesde = DateTime.Today.AddDays(-7);
            marcacionViewModel.PersonalMarcacionDTO = new PersonalMarcacionDTO()
            {
               FechaDesde = fechaDesde,
               FechaHasta = DateTime.Today
            };

         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         return PartialView(marcacionViewModel);
      }
      [HttpPost("SincronizarMarcacion")]
      public ActionResult SincronizarMarcacion([FromBody] MarcacionViewModel model)
      {
         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            int usuarioId = ObtenerUsuarioId();

            if (model.PersonalMarcacionDTO.PersonalDTO == null)
               model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO();

            model.PersonalMarcacionDTO.PersonalDTO.EmpresaSedeDTO = new EmpresaSedeDTO()
            {
               EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID)
            };

            model.PersonalMarcacionDTO.UsuarioCreacionId = usuarioId;
            model.PersonalMarcacionDTO.FechaHasta = model.PersonalMarcacionDTO.FechaHasta.AddHours(23).AddMinutes(59).AddSeconds(59);

            personalMarcacionProxy.SincronizarMarcacion(model.PersonalMarcacionDTO);

            resultResponse.Message = SR.GetString("RH_sincronizar_marca_actualizada");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }
      [HttpPost("ExportarEditPopup")]
      public ActionResult ExportarEditPopup([FromBody] MarcacionViewModel model)
      {
         MarcacionViewModel marcacionViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit
         };

         try
         {
            DateTime fechaDesde = DateTime.Today.AddDays(-7);
            marcacionViewModel.PersonalMarcacionDTO = new PersonalMarcacionDTO()
            {
               FechaDesde = fechaDesde,
               FechaHasta = DateTime.Today
            };

         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         return PartialView(marcacionViewModel);
      }
      [HttpGet("ReportToExcel")]
      public IActionResult ReportToExcel(string cid, string fechaDesde, string fechaHasta, string formato = "DETALLADO", string sede = "")
      {
         int empresaId = ObtenerEmpresaId(cid);
         DateTime dateFrom = Convert.ToDateTime(fechaDesde);
         DateTime dateTo = Convert.ToDateTime(fechaHasta);

         string prefix = (formato == "RESUMEN_HORAS") ? "ResumenHoras_" : "Marcaciones_";
         string downloadFileName = string.Concat(prefix, string.Format(ReportExportNameConstant.DDMMYYY_FORMAT, dateFrom),
            "_", string.Format(ReportExportNameConstant.DDMMYYY_FORMAT, dateTo), ".xlsx");

         string connStr = DatabaseConnectionHelper.GetConnectionString();
         byte[] excelBytes = (formato == "RESUMEN_HORAS")
            ? MarcacionExcelExporter.GenerarResumenHorasEmpleadoExcel(connStr, empresaId, dateFrom, dateTo, SedeLaboralHelper.ParseFiltro(sede))
            : MarcacionExcelExporter.GenerarReporteExcel(connStr, empresaId, dateFrom, dateTo, SedeLaboralHelper.ParseFiltro(sede));

         return new FileContentResult(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
         {
            FileDownloadName = downloadFileName
         };
      }
      [HttpPost("GrabarMarcacion")]
      public ActionResult GrabarMarcacion([FromBody] MarcacionViewModel model)
      {
         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            if (model.PersonalMarcacionDTO == null)
            {
               throw new ArgumentNullException(nameof(model.PersonalMarcacionDTO), "Datos de marcación no especificados.");
            }

            model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO() { 
               EmpresaSedeDTO = new EmpresaSedeDTO() { EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID) }
            };

            AuditDTO(model.PersonalMarcacionDTO);

            if (model.PersonalMarcacionHoraDTOList != null && model.PersonalMarcacionHoraDTOList.Count > 0)
            {
               foreach (PersonalMarcacionHoraDTO personalMarcacionHoraDTO in model.PersonalMarcacionHoraDTOList)
               {
                  if (personalMarcacionHoraDTO.PersonalMarcacionId == 0)
                     personalMarcacionHoraDTO.PersonalMarcacionId = model.PersonalMarcacionDTO.PersonalMarcacionId;

                  if (string.IsNullOrEmpty(personalMarcacionHoraDTO.Estado))
                     personalMarcacionHoraDTO.Estado = EstadoConstante.ACTIVO;

                  AuditDTO(personalMarcacionHoraDTO);
               }

               model.PersonalMarcacionDTO.PersonalMarcacionHoraDTOList = model.PersonalMarcacionHoraDTOList;
            }

            personalMarcacionProxy.ActualizarHoraLote(model.PersonalMarcacionDTO);

            resultResponse.Message = SR.GetString("RH_personal_marcacion_actualizada");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }
      [HttpPost("AgregarPersonalEditPopup")]
      public IActionResult AgregarPersonalEditPopup([FromBody] MarcacionViewModel model)
      {
         model.PersonalMarcacionDTO.EsFalta = EstadoConstante.INACTIVO;
         model.PersonalMarcacionDTO.EsRemunerado = EstadoConstante.ACTIVO;
         return PartialView(model);
      }
      [HttpPost("AgregarPersonal")]
      public ActionResult AgregarPersonal([FromBody] MarcacionViewModel model)
      {
         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            AuditDTO(model.PersonalMarcacionDTO);

            model.PersonalMarcacionDTO.HoraMinuto = string.Empty;
            model.PersonalMarcacionDTO.IgnorarTolerancia = SiNoConstante.N;

            if (model.PersonalMarcacionDTO.EsFalta != SiNoConstante.S)
            {
               RelojDTO relojDTO = relojProxy.SingleSearch(new RelojDTO() {
                  EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID),
                  EsCentral = SiNoConstante.S
               });

               DateTime fecha = model.PersonalMarcacionDTO.Fecha;

               model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO()
               {
                  EmpresaSedeDTO = new EmpresaSedeDTO()
                  {
                     EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID)
                  }
               };
               model.PersonalMarcacionDTO.FechaDesde = fecha;
               model.PersonalMarcacionDTO.FechaHasta = fecha;

               JornadaLaboralDTO jornadaLaboralDTO = jornadaLaboralProxy.SingleSearch(new JornadaLaboralDTO()
               {
                  EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID),
                  DiaDTO = new DiaDTO() { Codigo = ((int) fecha.DayOfWeek).ToString()}
               });

               decimal horaIngreso = Convert.ToDecimal(jornadaLaboralDTO.HoraIngreso.Replace(SeparadorConstante.DOS_PUNTOS, SeparadorConstante.PUNTO));

               int horas = Convert.ToInt32(Math.Floor(horaIngreso));
               int minutos = (horas * 60) + Convert.ToInt32((horaIngreso - horas) * 100);

               fecha = fecha.AddMinutes(minutos);

               model.PersonalMarcacionDTO.RelojMarcacionDTOList = new List<RelojMarcacionDTO>();
               RelojMarcacionDTO relojMarcacionDTO = new()
               {
                  RelojId = relojDTO.Id,
                  PersonalId = model.PersonalMarcacionDTO.PersonalId,
                  Fecha = model.PersonalMarcacionDTO.Fecha,
                  FechaFinal = fecha,
                  Observacion = string.Empty
               };
               AuditDTO(relojMarcacionDTO);
               model.PersonalMarcacionDTO.RelojMarcacionDTOList.Add(relojMarcacionDTO);

               decimal horaSalida = jornadaLaboralDTO.CantidadHoras;

               horas = Convert.ToInt32(Math.Floor(horaSalida));
               minutos = (horas * 60) + Convert.ToInt32((horaSalida - horas)*100);

               fecha = fecha.AddMinutes(minutos);

               relojMarcacionDTO = new RelojMarcacionDTO
               {
                  RelojId = relojDTO.Id,
                  PersonalId = model.PersonalMarcacionDTO.PersonalId,
                  Fecha = model.PersonalMarcacionDTO.Fecha,
                  FechaFinal = fecha,
                  Observacion = string.Empty
               };

               AuditDTO(relojMarcacionDTO);
               model.PersonalMarcacionDTO.RelojMarcacionDTOList.Add(relojMarcacionDTO);
            }

            personalMarcacionProxy.Insert(model.PersonalMarcacionDTO);

            resultResponse.Message = SR.GetString("RH_personal_marcacion_agregada");
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }
      [HttpPost("EditPopup")]
      public IActionResult EditPopup([FromBody] MarcacionViewModel model)
      {
         List<RelojDTO> relojDTOList = relojProxy.Search(new RelojDTO() { 
            EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID),
            Estado = EstadoConstante.ACTIVO 
         });
         model.RelojString = string.Join(SeparadorConstante.PUNTO_COMA, relojDTOList.Select(x => x.Id.ToString() + SeparadorConstante.DOS_PUNTOS + x.Nombre));

         return PartialView(model);
      }
      [HttpPost("ListarRelojMarcacion")]
      public ActionResult ListarRelojMarcacion(string jsonModel)
      {

         Logger.InfoStart();

         MarcacionViewModel model = JsonSerializer.Deserialize<MarcacionViewModel>(jsonModel);

         try
         {
            model.RelojMarcacionDTO.OrderBy = "rm.fecha_final";
            List<RelojMarcacionDTO> relojMarcacionDTOList = relojMarcacionProxy.Search(model.RelojMarcacionDTO);

            int index = 1;
            var jsonData = new
            {
               total = 1,
               page = 1,
               records = relojMarcacionDTOList.Count,
               rows = from f in relojMarcacionDTOList.AsEnumerable()
                      select new
                      {
                         id = index++,
                         cell = new
                         {
                            f.RelojMarcacionId,
                            f.RelojId,
                            FechaOriginal = string.Format(StringFormatConstant.DATE_TIME, f.FechaOriginal),
                            FechaFinal = string.Format(StringFormatConstant.DATE_TIME, f.FechaFinal),
                            f.Observacion,
                            Modificada = f.FechaOriginal != f.FechaFinal ? SiNoConstante.S: SiNoConstante.N,
                            f.Estado,
                            DTOState = DTOState.Unchanged
                         }
                      }
            };

            Logger.InfoFinish();
            return Json(jsonData, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }
      }
      [HttpPost("GrabarRelojMarcacion")]
      public ActionResult GrabarRelojMarcacion([FromBody] MarcacionViewModel model)
      {
         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            RelojMarcacionDTO relojMarcacionDTO = model.RelojMarcacionDTO;

            switch (relojMarcacionDTO.DTOState)
            {
               case DTOState.Added:
                  relojMarcacionProxy.Insert(relojMarcacionDTO);
                  break;

               case DTOState.Modified:
                  relojMarcacionProxy.Update(relojMarcacionDTO);
                  break;
            }

            if (model.PersonalMarcacionDTO.PersonalDTO == null)
               model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO();

            model.PersonalMarcacionDTO.PersonalDTO.EmpresaSedeDTO = new EmpresaSedeDTO()
            {
               EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID)
            };

            model.PersonalMarcacionDTO.UsuarioCreacionId = ObtenerUsuarioId();
            personalMarcacionProxy.SincronizarMarcacion(model.PersonalMarcacionDTO);

            string result = personalMarcacionProxy.ListarMarcacionHoraGrid(model.PersonalMarcacionDTO);

            object jsonData = JsonSerializer.Deserialize(result, typeof(object));

            resultResponse.Message = SR.GetString("RH_personal_marcacion_actualizada");

            resultResponse.Data = jsonData;
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }
      [HttpPost("EliminarRelojMarcacion")]
      public ActionResult EliminarRelojMarcacion([FromBody] MarcacionViewModel model)
      {

         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            model.RelojMarcacionDTO.DTOState = DTOState.Deleted;

            relojMarcacionProxy.Delete(model.RelojMarcacionDTO);

            resultResponse.Message = SR.GetString("RH_personal_marcacion_anulada");

            if (model.PersonalMarcacionDTO.PersonalDTO == null)
               model.PersonalMarcacionDTO.PersonalDTO = new PersonalDTO();

            model.PersonalMarcacionDTO.PersonalDTO.EmpresaSedeDTO = new EmpresaSedeDTO()
            {
               EmpresaId = ObtenerEmpresaId(model.ViewModelState.CID)
            };

            model.PersonalMarcacionDTO.UsuarioCreacionId = ObtenerUsuarioId();
            personalMarcacionProxy.SincronizarMarcacion(model.PersonalMarcacionDTO);

            string result = personalMarcacionProxy.ListarMarcacionHoraGrid(model.PersonalMarcacionDTO);

            object jsonData = JsonSerializer.Deserialize(result, typeof(object));

            resultResponse.Data = jsonData;
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse, new JsonSerializerOptions() { PropertyNameCaseInsensitive = true });
      }
   }
}
