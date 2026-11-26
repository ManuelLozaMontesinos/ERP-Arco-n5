using ESD.Core;
using ESD.ERP.DTO;
using ESD.ERP.Web.Infrastructure;
using ESD.ERP.WebApiProxy;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace ESD.ERP.Web.Services
{
   public interface INotifyService
   {
      void SendNotification(NotificacionPushDTO notificacionPushDTO, bool mostrarAviso = true);
      Task SendCalendarReminderAsync(int usuarioId, string tituloEvento, DateTime fechaInicio, string areaNombre = null, int? eventoId = null, int? areaId = null);
      Task SendCalendarReminderToUsersAsync(IEnumerable<int> usuarioIds, string tituloEvento, DateTime fechaInicio, string areaNombre = null, int? eventoId = null, int? areaId = null);
   }
   public class NotifyService: INotifyService
   {
      private readonly IHubContext<NotifyHub> hubContext;
      private readonly INotificacionPushProxy notificacionPushProxy;
      private readonly ILogger<NotifyService> logger;
      private readonly IConfiguration configuration;

      public NotifyService(
         IHubContext<NotifyHub> hubContext,
         INotificacionPushProxy notificacionPushProxy,
         ILogger<NotifyService> logger,
         IConfiguration configuration
         )
      {
         this.hubContext = hubContext;
         this.notificacionPushProxy = notificacionPushProxy;
         this.logger = logger;
         this.configuration = configuration;
      }

      // mostrarAviso = false: solo actualiza la campana (sin aviso emergente ni sonido), p.ej. cobranzas.
      public void SendNotification(NotificacionPushDTO notificacionPushDTO, bool mostrarAviso = true)
      {
         if (notificacionPushDTO == null || notificacionPushDTO.UsuarioId <= 0) return;

         try
         {
            notificacionPushProxy.Insert(notificacionPushDTO);
         }
         catch (Exception ex)
         {
            logger.LogError(ex, "No se pudo registrar la notificación push para el usuario {UserId}.", notificacionPushDTO.UsuarioId);
            return;
         }

         try
         {
            string uid = notificacionPushDTO.UsuarioId.ToString();
            if (mostrarAviso)
            {
               hubContext.Clients.User(uid).SendAsync("notificationAlert", notificacionPushDTO.Titulo, notificacionPushDTO.Descripcion);
            }
            hubContext.Clients.User(uid).SendAsync("refreshNotificationList");
         }
         catch (Exception ex)
         {
            logger.LogError(ex, "La notificación se guardó, pero no se pudo avisar en tiempo real al usuario {UserId}.", notificacionPushDTO.UsuarioId);
         }
      }

      public async Task SendCalendarReminderAsync(int usuarioId, string tituloEvento, DateTime fechaInicio, string areaNombre = null, int? eventoId = null, int? areaId = null)
      {
         await SendCalendarReminderToUsersAsync(new[] { usuarioId }, tituloEvento, fechaInicio, areaNombre, eventoId, areaId);
      }

      public async Task SendCalendarReminderToUsersAsync(IEnumerable<int> usuarioIds, string tituloEvento, DateTime fechaInicio, string areaNombre = null, int? eventoId = null, int? areaId = null)
      {
         if (usuarioIds == null) return;
         var ids = usuarioIds.Distinct().Where(id => id > 0).ToList();
         if (ids.Count == 0) return;

         string tituloNotificacion = string.IsNullOrWhiteSpace(areaNombre)
            ? ("Próximo evento: " + tituloEvento)
            : ($"[{areaNombre}] " + tituloEvento);

         if (tituloNotificacion.Length > 100)
         {
            tituloNotificacion = tituloNotificacion.Substring(0, 100);
         }

         string descripcionNotificacion = string.IsNullOrWhiteSpace(areaNombre)
            ? ("El evento inicia el " + fechaInicio.ToString("dd/MM/yyyy HH:mm") + ".")
            : ($"Evento de {areaNombre} inicia el " + fechaInicio.ToString("dd/MM/yyyy HH:mm") + ".");

         if (eventoId.HasValue && eventoId.Value > 0)
         {
            descripcionNotificacion += $"<!--CAL:{eventoId.Value}:{(areaId ?? 0)}-->";
         }

         string alertMessage = string.IsNullOrWhiteSpace(areaNombre)
            ? "Tienes un evento próximo que inicia en 15 minutos o menos. Revisa tus notificaciones."
            : $"Tienes un evento próximo del área de {areaNombre} que inicia en 15 minutos o menos. Revisa tus notificaciones.";

         using (var connection = new SqlConnection(CalendarDatabase.GetConnectionString(configuration)))
         {
            connection.Open();
            foreach (int uid in ids)
            {
               try
               {
                  using (var command = connection.CreateCommand())
                  {
                     command.CommandText = "sp_notifi_push_insertar";
                     command.CommandType = CommandType.StoredProcedure;
                     command.Parameters.Add("@titulo", SqlDbType.VarChar, 100).Value = tituloNotificacion;
                     command.Parameters.Add("@descripcion", SqlDbType.VarChar, 400).Value = descripcionNotificacion;
                     command.Parameters.Add("@usuarioId", SqlDbType.Int).Value = uid;
                     SqlParameter newId = command.Parameters.Add("@newID", SqlDbType.Int);
                     newId.Direction = ParameterDirection.Output;
                     command.ExecuteNonQuery();
                  }
               }
               catch (Exception ex)
               {
                  logger.LogError(ex, "Error al registrar la notificación push de calendario para el usuario {UserId}.", uid);
               }
            }
         }

         foreach (int uid in ids)
         {
            try
            {
               await hubContext.Clients.User(uid.ToString()).SendAsync("calendarReminder", alertMessage);
               await hubContext.Clients.User(uid.ToString()).SendAsync("refreshNotificationList");
            }
            catch (Exception ex)
            {
               logger.LogError(ex, "El recordatorio del calendario se guardó, pero no se pudo solicitar la actualización en tiempo real para el usuario {UserId}.", uid);
            }
         }
      }
   }
}
