using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace ESD.ERP.Web.Infrastructure
{
   public class CalendarioAreaInfo
   {
      public int AreaId { get; set; }
      public string Nombre { get; set; }
      public string Descripcion { get; set; }
      public string Color { get; set; }
   }

   // Áreas de calendario a las que tiene acceso un usuario. Lo usan el módulo Calendario y el widget
   // "Agenda de Eventos" del Dashboard, para que ambos elijan igual el área inicial.
   public static class CalendarioAreaHelper
   {
      // La primera área de la lista es la que se abre por defecto: la marcada como Principal del usuario.
      //  - Administrador: ve todas las áreas activas; la Principal va primera (si tiene una), luego el orden normal.
      //  - Resto: solo las áreas asignadas, Principal primero. Si tiene asignaciones y ninguna Principal, marca una.
      //  - Sin asignaciones (y no administrador): lista vacía, no hay calendario por defecto.
      public static List<CalendarioAreaInfo> ObtenerAreasUsuario(string connStr, int usuarioId, bool esAdmin)
      {
         var areas = new List<CalendarioAreaInfo>();
         if (usuarioId <= 0) return areas;

         using (var conn = new SqlConnection(connStr))
         {
            conn.Open();
            using (var cmd = conn.CreateCommand())
            {
               if (esAdmin)
               {
                  cmd.CommandText = @"
                     SELECT a.area_id, a.nombre, a.descripcion, a.color
                     FROM dbo.calendario_area a
                     LEFT JOIN dbo.calendario_usuario_area cua
                            ON cua.area_id = a.area_id AND cua.usuario_id = @usuarioId
                     WHERE a.estado = 'A'
                     ORDER BY ISNULL(cua.es_principal, 0) DESC, a.orden ASC, a.nombre ASC";
               }
               else
               {
                  cmd.CommandText = @"
                     IF EXISTS (SELECT 1 FROM dbo.calendario_usuario_area WHERE usuario_id = @usuarioId)
                        AND NOT EXISTS (SELECT 1 FROM dbo.calendario_usuario_area WHERE usuario_id = @usuarioId AND es_principal = 1)
                     BEGIN
                         UPDATE TOP (1) dbo.calendario_usuario_area
                         SET es_principal = 1
                         WHERE usuario_id = @usuarioId;
                     END

                     SELECT a.area_id, a.nombre, a.descripcion, a.color
                     FROM dbo.calendario_area a
                     INNER JOIN dbo.calendario_usuario_area cua ON a.area_id = cua.area_id
                     WHERE cua.usuario_id = @usuarioId AND a.estado = 'A'
                     ORDER BY cua.es_principal DESC, a.orden ASC, a.nombre ASC";
               }
               cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

               using (var reader = cmd.ExecuteReader())
               {
                  while (reader.Read())
                  {
                     areas.Add(new CalendarioAreaInfo
                     {
                        AreaId = Convert.ToInt32(reader["area_id"]),
                        Nombre = reader["nombre"].ToString(),
                        Descripcion = reader["descripcion"] != DBNull.Value ? reader["descripcion"].ToString() : "",
                        Color = reader["color"] != DBNull.Value ? reader["color"].ToString() : "#0d6efd"
                     });
                  }
               }
            }
         }

         return areas;
      }
   }
}
