using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ESD.ERP.Web.Infrastructure
{
   /// <summary>
   /// Sede donde trabaja / marca cada empleado: Asesor (Central), Surge o Ilo
   /// (tabla dbo.sede_laboral y columna dbo.personal.sede_laboral_id).
   /// No es dbo.empresa_sede (establecimientos SUNAT usados en ventas, almacenes y cajas).
   /// </summary>
   public static class SedeLaboralHelper
   {
      /// <summary>Valor del combo y del filtro para "sin sede asignada".</summary>
      public const int SinAsignar = 0;
      public const string NombreSinAsignar = "Sin asignar";
      /// <summary>Valor de filtro "todas las sedes".</summary>
      public const int Todas = -1;

      /// <summary>Convierte el valor del filtro ("" = todas, "0" = sin asignar, id de sede).</summary>
      public static int ParseFiltro(string valor) => int.TryParse(valor, out int id) && id >= 0 ? id : Todas;

      public class Sede
      {
         public int SedeLaboralId { get; set; }
         public string Nombre { get; set; } = "";
      }

      public static List<Sede> Listar(string connStr)
      {
         var lista = new List<Sede>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = new SqlCommand(
            "SELECT sede_laboral_id, nombre FROM dbo.sede_laboral WHERE estado = 'A' ORDER BY orden, nombre", conn);
         using var r = cmd.ExecuteReader();
         while (r.Read())
            lista.Add(new Sede { SedeLaboralId = r.GetInt32(0), Nombre = r.GetString(1).Trim() });
         return lista;
      }

      /// <summary>Opciones "Sin asignar" + sedes activas, para el combo del formulario de Personal.</summary>
      public static List<SelectListItem> ListarOpciones(string connStr, int seleccionada)
      {
         var items = new List<SelectListItem>
         {
            new SelectListItem { Value = SinAsignar.ToString(), Text = "-- " + NombreSinAsignar + " --", Selected = seleccionada == SinAsignar }
         };
         foreach (var s in Listar(connStr))
            items.Add(new SelectListItem { Value = s.SedeLaboralId.ToString(), Text = s.Nombre, Selected = s.SedeLaboralId == seleccionada });
         return items;
      }

      /// <summary>personal_id → sede, solo para los empleados que tienen sede asignada.</summary>
      public static Dictionary<int, Sede> ObtenerPorPersonal(string connStr)
      {
         var mapa = new Dictionary<int, Sede>();
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = new SqlCommand(@"
            SELECT p.personal_id, s.sede_laboral_id, s.nombre
            FROM dbo.personal p
            INNER JOIN dbo.sede_laboral s ON s.sede_laboral_id = p.sede_laboral_id", conn);
         using var r = cmd.ExecuteReader();
         while (r.Read())
            mapa[r.GetInt32(0)] = new Sede { SedeLaboralId = r.GetInt32(1), Nombre = r.GetString(2).Trim() };
         return mapa;
      }

      /// <summary>Sede del empleado, o SinAsignar (0).</summary>
      public static int ObtenerSedeId(string connStr, int personalId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = new SqlCommand("SELECT ISNULL(sede_laboral_id, 0) FROM dbo.personal WHERE personal_id = @id", conn);
         cmd.Parameters.Add("@id", SqlDbType.Int).Value = personalId;
         return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
      }

      /// <summary>Graba la sede del empleado (0 = sin asignar).</summary>
      public static void Guardar(string connStr, int personalId, int sedeLaboralId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = new SqlCommand(@"
            UPDATE dbo.personal
               SET sede_laboral_id = NULLIF(@sede, 0), usuario_modifica_id = @usuario, fecha_modifica = GETDATE()
             WHERE personal_id = @id AND ISNULL(sede_laboral_id, 0) <> @sede", conn);
         cmd.Parameters.Add("@id", SqlDbType.Int).Value = personalId;
         cmd.Parameters.Add("@sede", SqlDbType.Int).Value = sedeLaboralId;
         cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
         cmd.ExecuteNonQuery();
      }
   }
}
