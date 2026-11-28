using ESD.Core;
using ESD.Core.Logging;
using ESD.Core.Web;
using ESD.ERP.Common;
using ESD.ERP.DTO;
using ESD.ERP.Web.Areas.RH.Models;
using ESD.ERP.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ESD.ERP.Web.Areas.RH.Controllers
{
   // Capital Humano > Áreas (menú url: areaRh/index).
   [Area("RH")]
   [Route("[controller]")]
   public class AreaRhController : AuthorizedController
   {
      private const string MENSAJE_SOLO_LECTURA = "Su perfil solo tiene permiso de lectura en esta opción.";

      private readonly IConfiguration configuration;

      public AreaRhController(IConfiguration configuration)
      {
         this.configuration = configuration;
      }

      private string ConnStr => DatabaseConnectionHelper.GetConnectionString(configuration);

      [Route("[action]")]
      public IActionResult Index()
      {
         AreaViewModel areaViewModel = new();

         return PartialView(areaViewModel);
      }
      [HttpPost("ListarBandeja")]
      public ActionResult ListarBandeja(string jsonModel)
      {

         Logger.InfoStart();

         try
         {
            List<AreaHelper.AreaItem> areaList = AreaHelper.Listar(ConnStr);

            int index = 1;
            var jsonData = new
            {
               total = 1,
               page = 1,
               records = areaList.Count,
               rows = from f in areaList.AsEnumerable()
                      select new
                      {
                         id = index++,
                         cell = new
                         {
                            f.AreaId,
                            f.Codigo,
                            f.Nombre,
                            f.Sigla,
                            f.CargosActivos,
                            f.Estado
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
      [HttpPost("Crear")]
      public ActionResult Crear([FromBody] AreaViewModel model)
      {
         Logger.InfoStart();

         AreaViewModel areaViewModel = new()
         {
            EditAction = ViewModelEditAction.New,
            IsNew = true,
            AreaDTO = new AreaDTO()
         };

         Logger.InfoFinish();

         return PartialView(PartialViewNameConstant.CRUD, areaViewModel);
      }
      [HttpPost("Editar")]
      public ActionResult Editar([FromBody] AreaViewModel model)
      {

         Logger.InfoStart();

         AreaViewModel areaViewModel = new()
         {
            EditAction = ViewModelEditAction.Edit
         };

         try
         {
            cargarDataParaEditar(areaViewModel, model.AreaDTO.AreaId);
         }
         catch (Exception e)
         {
            Logger.Error(e);
            throw;
         }

         Logger.InfoFinish();

         return PartialView(PartialViewNameConstant.CRUD, areaViewModel);
      }
      private void cargarDataParaEditar(AreaViewModel model, int id)
      {
         AreaHelper.AreaItem area = AreaHelper.ObtenerPorId(ConnStr, id)
            ?? throw new InvalidOperationException("El Área no existe.");

         model.AreaDTO = new AreaDTO()
         {
            AreaId = area.AreaId,
            Codigo = area.Codigo,
            Nombre = area.Nombre,
            Sigla = area.Sigla,
            Descripcion = area.Descripcion,
            Estado = area.Estado
         };
         model.CargosActivos = area.CargosActivos;
      }
      [HttpPost("Grabar")]
      public ActionResult Grabar([FromBody] AreaViewModel model)
      {
         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            if (!TienePermisoEscritura())
            {
               resultResponse.Message = MENSAJE_SOLO_LECTURA;
               resultResponse.Success = false;
            }
            else
            {
               bool esNuevo = model.EditAction == ViewModelEditAction.New;
               var res = AreaHelper.Guardar(ConnStr, esNuevo ? 0 : model.AreaDTO.AreaId,
                  model.AreaDTO.Nombre, model.AreaDTO.Sigla, model.AreaDTO.Descripcion, ObtenerUsuarioId());

               if (res.Success)
               {
                  // En un grabado exitoso, Message trae el nombre ya normalizado.
                  resultResponse.Message = $"El Área {res.Message}ha sido {(esNuevo ? "agregada" : "actualizada")} satisfactoriamente.";
                  resultResponse.Data = new
                  {
                     res.Id,
                     res.Codigo
                  };
               }
               else
               {
                  resultResponse.Message = res.Message;
                  resultResponse.Success = false;
               }
            }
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
      [HttpGet("Eliminar")]
      public JsonResult Eliminar(int id)
      {

         Logger.InfoStart();

         ResultResponse resultResponse = new();

         try
         {
            if (!TienePermisoEscritura())
            {
               resultResponse.Message = MENSAJE_SOLO_LECTURA;
               resultResponse.Success = false;
            }
            else
            {
               var (success, message) = AreaHelper.Anular(ConnStr, id, ObtenerUsuarioId());
               resultResponse.Message = message;
               resultResponse.Success = success;
            }
         }
         catch (Exception e)
         {
            Logger.Error(e);
            resultResponse.Message = e.Message;
            resultResponse.Success = false;
         }

         Logger.InfoFinish();

         return Json(resultResponse);
      }
   }
}
