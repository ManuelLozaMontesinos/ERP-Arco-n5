using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace ESD.ERP.Web.Infrastructure
{
   /// <summary>
   /// Empleados que NO marcaron en un día: se agregan al listado y al Excel de Marcaciones como filas
   /// "Sin marcaciones". Solo se calculan al consultar; no se graban en perso_marca.
   ///
   /// Reglas:
   ///  - Días: solo los del rango en que al menos un empleado de la empresa tiene marcación (así quedan
   ///    fuera feriados, días no laborados y días aún no sincronizados). Domingos y fechas futuras no cuentan.
   ///  - Empleado: activo en personal, ya ingresado (fecha_ing) y sin cese a esa fecha; además debe usar el
   ///    reloj (alguna marcación entre 90 días antes del "Desde" y el "Hasta") o haber ingresado en ese lapso.
   ///  - Si el empleado ya tiene registro en perso_marca ese día (p. ej. una falta registrada), no se duplica.
   /// </summary>
   public static class MarcacionAusenciaHelper
   {
      public const int DiasActividadReciente = 90;

      public class Ausencia
      {
         public int PersonalId { get; set; }
         public string TipoDoc { get; set; } = "";
         public string NumDocIden { get; set; } = "";
         public string RazonSocial { get; set; } = "";
         public string Sede { get; set; } = "";
         public string Cargo { get; set; } = "";
         public DateTime Fecha { get; set; }
      }

      private const string Sql = @"
         WITH dias AS (
            SELECT DISTINCT pm.fecha
            FROM dbo.perso_marca pm
            INNER JOIN dbo.personal p ON p.personal_id = pm.personal_id
            INNER JOIN dbo.empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
            WHERE es.empresa_id = @empresaId
              AND pm.fecha BETWEEN @desde AND @hasta
              AND pm.fecha <= CAST(GETDATE() AS DATE)
              AND ISNULL(pm.hora_minuto, '') <> ''
              AND DATEDIFF(DAY, '19000107', pm.fecha) % 7 <> 0   -- sin domingos (07/01/1900 fue domingo)
         ),
         empleados AS (
            SELECT p.personal_id, p.fecha_ing, p.fecha_cese,
                   ISNULL(td.abrev, 'DNI') AS tipo_doc,
                   ISNULL(pr.num_doc_iden, '') AS num_doc_iden,
                   ISNULL(pr.razon_social, '') AS razon_social,
                   ISNULL(sl.nombre, 'Sin asignar') AS sede,
                   ISNULL(cp.nombre, '-') AS cargo
            FROM dbo.personal p
            INNER JOIN dbo.proveedor pr ON pr.proveedor_id = p.proveedor_id
            INNER JOIN dbo.empresa_sede es ON es.empresa_sede_id = p.empresa_sede_id
            LEFT JOIN dbo.tipo_doc_iden td ON td.tipo_doc_iden_id = pr.tipo_doc_iden_id
            LEFT JOIN dbo.cargo_perso cp ON cp.cargo_perso_id = p.cargo_perso_id
            LEFT JOIN dbo.sede_laboral sl ON sl.sede_laboral_id = p.sede_laboral_id
            WHERE es.empresa_id = @empresaId
              AND p.estado = 'A'
              AND (@sedeId < 0 OR ISNULL(p.sede_laboral_id, 0) = @sedeId)
              AND (@nombre = '' OR pr.razon_social LIKE '%' + @nombre + '%')
              AND (
                    EXISTS (SELECT 1 FROM dbo.perso_marca m
                            WHERE m.personal_id = p.personal_id
                              AND m.fecha BETWEEN DATEADD(DAY, -@diasActividad, @desde) AND @hasta
                              AND ISNULL(m.hora_minuto, '') <> '')
                 OR p.fecha_ing BETWEEN DATEADD(DAY, -@diasActividad, @desde) AND @hasta
              )
         )
         SELECT e.personal_id, e.tipo_doc, e.num_doc_iden, e.razon_social, e.sede, e.cargo, d.fecha
         FROM empleados e
         CROSS JOIN dias d
         WHERE (e.fecha_ing IS NULL OR e.fecha_ing < DATEADD(DAY, 1, d.fecha))
           AND (e.fecha_cese IS NULL OR e.fecha_cese <= '19010101' OR e.fecha_cese >= d.fecha)
           AND NOT EXISTS (SELECT 1 FROM dbo.perso_marca x WHERE x.personal_id = e.personal_id AND x.fecha = d.fecha)
         ORDER BY e.razon_social, d.fecha;";

      public static List<Ausencia> Listar(string connStr, int empresaId, DateTime fechaDesde, DateTime fechaHasta, string nombre = null,
         int sedeId = SedeLaboralHelper.Todas)
      {
         var lista = new List<Ausencia>();

         using var conn = new SqlConnection(connStr);
         conn.Open();

         using var cmd = new SqlCommand(Sql, conn);
         cmd.Parameters.Add("@empresaId", SqlDbType.Int).Value = empresaId > 0 ? empresaId : 1;
         cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = fechaDesde.Date;
         cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = fechaHasta.Date;
         cmd.Parameters.Add("@nombre", SqlDbType.VarChar, 150).Value = (nombre ?? "").Trim();
         cmd.Parameters.Add("@diasActividad", SqlDbType.Int).Value = DiasActividadReciente;
         cmd.Parameters.Add("@sedeId", SqlDbType.Int).Value = sedeId;
         cmd.CommandTimeout = 90;

         using var r = cmd.ExecuteReader();
         while (r.Read())
         {
            lista.Add(new Ausencia
            {
               PersonalId = r.GetInt32(0),
               TipoDoc = r.GetString(1).Trim(),
               NumDocIden = r.GetString(2).Trim(),
               RazonSocial = r.GetString(3).Trim(),
               Sede = r.GetString(4).Trim(),
               Cargo = r.GetString(5).Trim(),
               Fecha = r.GetDateTime(6)
            });
         }

         return lista;
      }
   }
}
