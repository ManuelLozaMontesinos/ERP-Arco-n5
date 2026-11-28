using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace ESD.ERP.Web.Infrastructure
{
   // Acceso a datos de Áreas (Capital Humano). Tabla dbo.area; estado: A = activa, I = anulada.
   // La relación con los cargos es dbo.cargo_perso.area_id.
   public static class AreaHelper
   {
      public class AreaItem
      {
         public int AreaId { get; set; }
         public string Codigo { get; set; }
         public string Nombre { get; set; }
         public string Sigla { get; set; }
         public string Descripcion { get; set; }
         public string Estado { get; set; }
         public int CargosActivos { get; set; }
         public int CargosTotal { get; set; }
      }

      private const string SELECT_AREA = @"
         SELECT
            a.area_id,
            a.codigo,
            a.nombre,
            ISNULL(a.sigla, '') AS sigla,
            ISNULL(a.descripcion, '') AS descripcion,
            a.estado,
            (SELECT COUNT(*) FROM dbo.cargo_perso c WHERE c.area_id = a.area_id AND c.estado = 'A') AS cargos_activos,
            (SELECT COUNT(*) FROM dbo.cargo_perso c WHERE c.area_id = a.area_id) AS cargos_total
         FROM dbo.area a";

      public static List<AreaItem> Listar(string connStr)
      {
         var list = new List<AreaItem>();

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = SELECT_AREA + " ORDER BY a.nombre";

         using var r = cmd.ExecuteReader();
         while (r.Read())
            list.Add(Leer(r));

         return list;
      }

      public static AreaItem ObtenerPorId(string connStr, int areaId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = SELECT_AREA + " WHERE a.area_id = @id";
         cmd.Parameters.AddWithValue("@id", areaId);

         using var r = cmd.ExecuteReader();
         return r.Read() ? Leer(r) : null;
      }

      private static AreaItem Leer(SqlDataReader r)
      {
         return new AreaItem
         {
            AreaId = Convert.ToInt32(r["area_id"]),
            Codigo = r["codigo"].ToString(),
            Nombre = r["nombre"].ToString(),
            Sigla = r["sigla"].ToString(),
            Descripcion = r["descripcion"].ToString(),
            Estado = r["estado"].ToString(),
            CargosActivos = Convert.ToInt32(r["cargos_activos"]),
            CargosTotal = Convert.ToInt32(r["cargos_total"])
         };
      }

      public static (bool Success, string Message, int Id, string Codigo) Guardar(string connStr, int areaId,
         string nombre, string sigla, string descripcion, int usuarioId)
      {
         nombre = (nombre ?? "").Trim().ToUpperInvariant();
         sigla = (sigla ?? "").Trim().ToUpperInvariant();
         descripcion = (descripcion ?? "").Trim();

         if (nombre.Length == 0)
            return (false, "Ingrese el nombre del Área.", 0, null);
         if (nombre.Length > 100)
            return (false, "El nombre del Área no puede superar los 100 caracteres.", 0, null);
         if (sigla.Length > 20)
            return (false, "La sigla del Área no puede superar los 20 caracteres.", 0, null);
         if (descripcion.Length > 250)
            return (false, "La descripción del Área no puede superar los 250 caracteres.", 0, null);

         using var conn = new SqlConnection(connStr);
         conn.Open();
         // La transacción se revierte sola si se sale sin Commit.
         using var tx = conn.BeginTransaction();

         using (var cmdDup = conn.CreateCommand())
         {
            cmdDup.Transaction = tx;
            cmdDup.CommandText = @"
               SELECT TOP 1 1 FROM dbo.area WITH (UPDLOCK, HOLDLOCK)
               WHERE nombre = @nombre AND area_id <> @id";
            cmdDup.Parameters.AddWithValue("@nombre", nombre);
            cmdDup.Parameters.AddWithValue("@id", areaId);
            if (cmdDup.ExecuteScalar() != null)
               return (false, $"Ya existe un Área con el nombre {nombre}.", 0, null);
         }

         using var cmd = conn.CreateCommand();
         cmd.Transaction = tx;
         if (areaId <= 0)
         {
            string codigo;
            using (var cmdCode = conn.CreateCommand())
            {
               cmdCode.Transaction = tx;
               // UPDLOCK + HOLDLOCK dentro de la transacción: dos registros simultáneos no repiten el correlativo.
               cmdCode.CommandText = @"
                  SELECT ISNULL(MAX(TRY_CAST(SUBSTRING(codigo, 5, 10) AS INT)), 0) + 1
                  FROM dbo.area WITH (UPDLOCK, HOLDLOCK)
                  WHERE codigo LIKE 'ARE-%'";
               int n = Convert.ToInt32(cmdCode.ExecuteScalar());
               codigo = "ARE-" + n.ToString("D2");
            }

            cmd.CommandText = @"
               INSERT INTO dbo.area (codigo, nombre, sigla, descripcion, estado, usuario_creacion_id, fecha_creacion)
               OUTPUT INSERTED.area_id, INSERTED.codigo
               VALUES (@codigo, @nombre, NULLIF(@sigla, ''), NULLIF(@descripcion, ''), 'A', @usr, GETDATE())";
            cmd.Parameters.AddWithValue("@codigo", codigo);
         }
         else
         {
            cmd.CommandText = @"
               UPDATE dbo.area
               SET nombre = @nombre,
                   sigla = NULLIF(@sigla, ''),
                   descripcion = NULLIF(@descripcion, ''),
                   estado = 'A',
                   usuario_modifica_id = @usr,
                   fecha_modifica = GETDATE()
               OUTPUT INSERTED.area_id, INSERTED.codigo
               WHERE area_id = @id";
            cmd.Parameters.AddWithValue("@id", areaId);
         }
         cmd.Parameters.AddWithValue("@nombre", nombre);
         cmd.Parameters.AddWithValue("@sigla", sigla);
         cmd.Parameters.AddWithValue("@descripcion", descripcion);
         cmd.Parameters.AddWithValue("@usr", usuarioId);

         int id = 0;
         string codigoGrabado = null;
         using (var r = cmd.ExecuteReader())
         {
            if (r.Read())
            {
               id = Convert.ToInt32(r["area_id"]);
               codigoGrabado = r["codigo"].ToString();
            }
         }

         if (id == 0)
            return (false, "El Área no existe.", 0, null);

         tx.Commit();
         return (true, nombre, id, codigoGrabado);
      }

      public static (bool Success, string Message) Anular(string connStr, int areaId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var tx = conn.BeginTransaction();

         string nombre;
         using (var cmdNombre = conn.CreateCommand())
         {
            cmdNombre.Transaction = tx;
            cmdNombre.CommandText = "SELECT nombre FROM dbo.area WITH (UPDLOCK, HOLDLOCK) WHERE area_id = @id";
            cmdNombre.Parameters.AddWithValue("@id", areaId);
            nombre = cmdNombre.ExecuteScalar() as string;
         }
         if (nombre == null)
            return (false, "El Área no existe.");

         int cargos;
         using (var cmdCargos = conn.CreateCommand())
         {
            cmdCargos.Transaction = tx;
            cmdCargos.CommandText = "SELECT COUNT(*) FROM dbo.cargo_perso WHERE area_id = @id AND estado = 'A'";
            cmdCargos.Parameters.AddWithValue("@id", areaId);
            cargos = Convert.ToInt32(cmdCargos.ExecuteScalar());
         }
         if (cargos > 0)
            return (false, $"No se puede anular el Área {nombre}: tiene {cargos} cargo(s) activo(s). Reasigne o anule esos cargos primero.");

         using (var cmd = conn.CreateCommand())
         {
            cmd.Transaction = tx;
            cmd.CommandText = @"
               UPDATE dbo.area
               SET estado = 'I', usuario_modifica_id = @usr, fecha_modifica = GETDATE()
               WHERE area_id = @id";
            cmd.Parameters.AddWithValue("@id", areaId);
            cmd.Parameters.AddWithValue("@usr", usuarioId);
            cmd.ExecuteNonQuery();
         }
         tx.Commit();

         return (true, $"El Área {nombre} ha sido anulada satisfactoriamente.");
      }

      // Áreas activas, más la asignada actualmente aunque esté anulada.
      public static List<SelectListItem> ListarParaCombo(string connStr, int? areaActualId)
      {
         var list = new List<SelectListItem> { new SelectListItem("(SELECCIONE)", "") };

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = "SELECT area_id, nombre FROM dbo.area WHERE estado = 'A' OR area_id = @actual ORDER BY nombre";
         cmd.Parameters.AddWithValue("@actual", areaActualId ?? 0);

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            int id = Convert.ToInt32(r["area_id"]);
            list.Add(new SelectListItem(r["nombre"].ToString(), id.ToString(), id == areaActualId));
         }

         return list;
      }

      public static Dictionary<int, (int? AreaId, string AreaNombre)> MapaCargoArea(string connStr)
      {
         var mapa = new Dictionary<int, (int? AreaId, string AreaNombre)>();

         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            SELECT c.cargo_perso_id, c.area_id, ISNULL(a.nombre, '') AS area_nombre
            FROM dbo.cargo_perso c
            LEFT JOIN dbo.area a ON a.area_id = c.area_id";

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            int? areaId = r["area_id"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["area_id"]);
            mapa[Convert.ToInt32(r["cargo_perso_id"])] = (areaId, r["area_nombre"].ToString());
         }

         return mapa;
      }

      public static bool AreaActivaExiste(string connStr, int areaId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = "SELECT TOP 1 1 FROM dbo.area WHERE area_id = @id AND estado = 'A'";
         cmd.Parameters.AddWithValue("@id", areaId);
         return cmd.ExecuteScalar() != null;
      }

      public static void AsignarAreaACargo(string connStr, int cargoId, int areaId, int usuarioId)
      {
         using var conn = new SqlConnection(connStr);
         conn.Open();
         using var cmd = conn.CreateCommand();
         cmd.CommandText = @"
            UPDATE dbo.cargo_perso
            SET area_id = @areaId, usuario_modifica_id = @usr, fecha_modifica = GETDATE()
            WHERE cargo_perso_id = @cargoId";
         cmd.Parameters.AddWithValue("@areaId", areaId);
         cmd.Parameters.AddWithValue("@usr", usuarioId);
         cmd.Parameters.AddWithValue("@cargoId", cargoId);
         cmd.ExecuteNonQuery();
      }
   }
}
