using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ESD.ERP.Web.Areas.MK.Models;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace ESD.ERP.Web.Infrastructure
{
    #region DTOs y Modelos de Datos

    public class LeadItemDTO
    {
        public int LeadId { get; set; }
        public string Codigo { get; set; }
        public int TipoDocumentoId { get; set; }
        public string TipoDocumentoNombre { get; set; }
        public string NumDocumento { get; set; }
        public string Nombres { get; set; }
        public string Apellidos { get; set; }
        public string RazonSocial { get; set; }
        public string NombreComercial { get; set; }
        public string ContactoPrincipal => !string.IsNullOrWhiteSpace(RazonSocial) ? RazonSocial : $"{Nombres} {Apellidos}".Trim();
        public string Celular { get; set; }
        public string TelefonoFijo { get; set; }
        public string Correo { get; set; }
        public string LineaNegocio { get; set; } // DISTRIBUCIÓN B2B | PROYECTOS / VENTA DIRECTA
        public string RubroPerfil { get; set; } // Distribuidor / Ferretería | Arquitecto / Diseñador | Constructor / Contratista | Cliente Final
        public string CanalOrigen { get; set; } // Formulario Capacitación | WhatsApp Web / Redes | Visita Moodboard | Showroom / Tienda | Prospección
        public string CodigoCampana { get; set; }
        public int? DepartamentoId { get; set; }
        public int? ProvinciaId { get; set; }
        public int? DistritoId { get; set; }
        public string Ubigeo { get; set; }
        public string UbicacionTexto { get; set; }
        public string Direccion { get; set; }
        public string Ciiu { get; set; }
        public int? AsesorUsuarioId { get; set; }
        public string AsesorNombre { get; set; }
        public int EmpresaSedeId { get; set; }
        public string EstadoLead { get; set; } // NUEVO, CONTACTADO, CALIFICADO, COTIZANDO, CONVERTIDO_CLIENTE, DESCARTADO
        public int? ClienteId { get; set; }
        public decimal TotalCotizado { get; set; }
        public decimal TotalFacturado { get; set; }
        public DateTime? FechaPrimeraCompra { get; set; }
        public DateTime? FechaUltimaCompra { get; set; }
        public string Notas { get; set; }
        public DateTime FechaCreacion { get; set; }
    }

    public class LeadMetricasDTO
    {
        public int TotalLeads { get; set; }
        public int TotalNuevos { get; set; }
        public int TotalCalificados { get; set; }
        public int TotalCotizando { get; set; }
        public int TotalConvertidos { get; set; }
        public decimal MontoTotalFacturado { get; set; }
        public double TasaConversionPorcentaje { get; set; }
    }

    public class VisitaItemDTO
    {
        public int VisitaId { get; set; }
        public string Codigo { get; set; }
        public int EmpresaSedeId { get; set; }
        public int? LeadId { get; set; }
        public int? ClienteId { get; set; }
        public string NombreContacto { get; set; }
        public int TipoDocumentoId { get; set; }
        public string NumDocumento { get; set; }
        public string Celular { get; set; }
        public string Correo { get; set; }
        public DateTime FechaHoraVisita { get; set; }
        public string TipoRecorrido { get; set; } // Espacios de Materiales / Moodboard | Asesoría Técnica de Producto | Taller / Capacitación
        public int AsesorUsuarioId { get; set; }
        public string AsesorNombre { get; set; }
        public string EstadoOperativo { get; set; } // AGENDADA, REALIZADA, NO_ASISTIO, REPROGRAMADA
        public string EstadoComercial { get; set; } // SIN_COTIZAR, COTIZACION_ENVIADA, GANADA_FACTURADA, PERDIDA
        public string MotivoPerdida { get; set; }
        public int? CotizacionId { get; set; }
        public int? ComprobanteId { get; set; }
        public decimal MontoFacturado { get; set; }
        public string Notas { get; set; }
        public DateTime? RecordatorioEnviadoFecha { get; set; }
        public bool RecordatorioEnviado => RecordatorioEnviadoFecha.HasValue;
        public DateTime FechaCreacion { get; set; }
    }

    public class VisitaMetricasDTO
    {
        public int TotalAgendadas { get; set; }
        public int TotalRealizadas { get; set; }
        public int TotalCotizadas { get; set; }
        public int TotalGanadasFacturadas { get; set; }
        public int TotalPerdidas { get; set; }
        public decimal MontoTotalFacturado { get; set; }
        public double TasaConversionMoodboard { get; set; }
    }

    public class ImportacionExcelResultDTO
    {
        public bool Success { get; set; }
        public int TotalFilas { get; set; }
        public int Insertados { get; set; }
        public int DuplicadosOmitidos { get; set; }
        public int Errores { get; set; }
        public List<string> MensajesDetalle { get; set; } = new List<string>();
    }

    public class SegmentacionFiltroDTO
    {
        // Dimensión 1: Comportamiento
        public string ComportamientoCompra { get; set; } // "TODOS", "CON_COMPRAS", "SIN_COMPRAS", "INACTIVOS_60_DIAS", "INACTIVOS_90_DIAS"
        public decimal? MontoMinimoCompra { get; set; }

        // Dimensión 2: Perfil y Zona
        public string LineaNegocio { get; set; }
        public string RubroPerfil { get; set; }
        public string Departamento { get; set; }
        public string Distrito { get; set; }

        // Dimensión 3: Interacción y Embudo
        public string InteraccionMoodboard { get; set; } // "TODOS", "VISITO_MOODBOARD", "SIN_COTIZAR", "COTIZACION_PENDIENTE", "CAPACITACION"
        public string CanalOrigen { get; set; }
        public string CodigoCampana { get; set; }
    }

    public class SegmentacionItemDTO
    {
        public string TipoRegistro { get; set; } // "LEAD" o "CLIENTE"
        public int RegistroId { get; set; }
        public string Documento { get; set; }
        public string NombreOContacto { get; set; }
        public string Celular { get; set; }
        public string Correo { get; set; }
        public string LineaNegocio { get; set; }
        public string RubroPerfil { get; set; }
        public string CanalOrigen { get; set; }
        public string Campana { get; set; }
        public string Ubicacion { get; set; }
        public int TotalVisitasMoodboard { get; set; }
        public decimal TotalFacturado { get; set; }
        public DateTime? UltimaCompra { get; set; }
        public string EstadoInteraccion { get; set; }
    }

    public class AsesorVentaDTO
    {
        public int UsuarioId { get; set; }
        public string NombreCompleto { get; set; }
        public string UsuarioLogon { get; set; }
    }

    #endregion

    public static class MarketingLeadsHelper
    {
        private static string GetConnectionString() => DatabaseConnectionHelper.GetConnectionString();

        #region Normalización y Validación Anti-Duplicados

        public static string NormalizarCelular(string celular)
        {
            if (string.IsNullOrWhiteSpace(celular)) return string.Empty;
            string soloDigitos = Regex.Replace(celular, @"[^\d]", "");

            // Si tiene 9 dígitos y empieza en 9 (celular peruano estándar)
            if (soloDigitos.Length == 9 && soloDigitos.StartsWith("9"))
            {
                return "51" + soloDigitos;
            }
            // Si ya viene con código de país 519XXXXXXXX (11 dígitos)
            if (soloDigitos.Length == 11 && soloDigitos.StartsWith("519"))
            {
                return soloDigitos;
            }
            return soloDigitos;
        }

        public static (bool EsDuplicado, string Motivo) ValidarDuplicadoLead(string connStr, string numDoc, string celular, string correo, int excluirLeadId = 0)
        {
            using var conn = new SqlConnection(connStr);
            conn.Open();

            string cleanDoc = (numDoc ?? "").Trim();
            string cleanCel = NormalizarCelular(celular);
            string cleanMail = (correo ?? "").Trim().ToLower();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT TOP 1 lead_id, codigo, num_documento, celular, correo, 
                       ISNULL(razon_social, ISNULL(nombres + ' ' + apellidos, 'Lead')) AS contacto
                FROM dbo.mk_lead
                WHERE estado = 'A'
                  AND lead_id <> @excluirId
                  AND (
                      (@doc <> '' AND num_documento = @doc)
                      OR (@cel <> '' AND (celular = @cel OR RIGHT(celular, 9) = RIGHT(@cel, 9)))
                      OR (@mail <> '' AND LOWER(correo) = @mail)
                  )";
            cmd.Parameters.AddWithValue("@excluirId", excluirLeadId);
            cmd.Parameters.AddWithValue("@doc", cleanDoc);
            cmd.Parameters.AddWithValue("@cel", cleanCel);
            cmd.Parameters.AddWithValue("@mail", cleanMail);

            using var dr = cmd.ExecuteReader();
            if (dr.Read())
            {
                string cod = dr["codigo"]?.ToString();
                string cont = dr["contacto"]?.ToString();
                string existingDoc = dr["num_documento"]?.ToString();
                string existingCel = dr["celular"]?.ToString();
                string existingMail = dr["correo"]?.ToString()?.ToLower();

                if (!string.IsNullOrEmpty(cleanDoc) && existingDoc == cleanDoc)
                    return (true, $"Ya existe un lead registrado ({cod} - {cont}) con el Documento {cleanDoc}.");

                if (!string.IsNullOrEmpty(cleanCel) && existingCel.EndsWith(cleanCel.Substring(Math.Max(0, cleanCel.Length - 9))))
                    return (true, $"Ya existe un lead registrado ({cod} - {cont}) con el Celular {cleanCel}.");

                if (!string.IsNullOrEmpty(cleanMail) && existingMail == cleanMail)
                    return (true, $"Ya existe un lead registrado ({cod} - {cont}) con el Correo {cleanMail}.");

                return (true, $"Ya existe un registro coincidente ({cod} - {cont}).");
            }

            return (false, string.Empty);
        }

        public static string GenerarSiguienteCodigo(SqlConnection conn, SqlTransaction trans, string tabla, string prefijo)
        {
            int year = DateTime.Today.Year;
            using var cmd = conn.CreateCommand();
            if (trans != null) cmd.Transaction = trans;
            cmd.CommandText = $"SELECT COUNT(*) FROM {tabla} WHERE codigo LIKE '{prefijo}-{year}-%'";
            int count = Convert.ToInt32(cmd.ExecuteScalar()) + 1;
            return $"{prefijo}-{year}-{count:D4}";
        }

        #endregion

        #region Gestión de Leads (Bandeja, KPIs, Guardado)

        public static (List<LeadItemDTO> Items, LeadMetricasDTO Metricas, int TotalRegistros) ObtenerBandejaLeads(
            int empresaSedeId,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            string filtroTexto,
            string lineaNegocio,
            string rubroPerfil,
            string canalOrigen,
            string estadoLead,
            int page = 1,
            int pageSize = 20)
        {
            var items = new List<LeadItemDTO>();
            var metricas = new LeadMetricasDTO();
            int totalRegistros = 0;

            using var conn = new SqlConnection(GetConnectionString());
            conn.Open();

            // 1. Métricas Globales
            using (var cmdM = conn.CreateCommand())
            {
                cmdM.CommandText = @"
                    SELECT 
                        COUNT(*) AS TotalLeads,
                        ISNULL(SUM(CASE WHEN estado_lead = 'NUEVO' THEN 1 ELSE 0 END), 0) AS TotalNuevos,
                        ISNULL(SUM(CASE WHEN estado_lead = 'CALIFICADO' THEN 1 ELSE 0 END), 0) AS TotalCalificados,
                        ISNULL(SUM(CASE WHEN estado_lead = 'COTIZANDO' THEN 1 ELSE 0 END), 0) AS TotalCotizando,
                        ISNULL(SUM(CASE WHEN estado_lead = 'CONVERTIDO_CLIENTE' THEN 1 ELSE 0 END), 0) AS TotalConvertidos,
                        ISNULL(SUM(total_facturado), 0) AS MontoTotalFacturado
                    FROM dbo.mk_lead
                    WHERE estado = 'A'";
                if (empresaSedeId > 0)
                {
                    cmdM.CommandText += " AND empresa_sede_id = @sedeId";
                    cmdM.Parameters.AddWithValue("@sedeId", empresaSedeId);
                }

                using var drM = cmdM.ExecuteReader();
                if (drM.Read())
                {
                    metricas.TotalLeads = Convert.ToInt32(drM["TotalLeads"]);
                    metricas.TotalNuevos = Convert.ToInt32(drM["TotalNuevos"]);
                    metricas.TotalCalificados = Convert.ToInt32(drM["TotalCalificados"]);
                    metricas.TotalCotizando = Convert.ToInt32(drM["TotalCotizando"]);
                    metricas.TotalConvertidos = Convert.ToInt32(drM["TotalConvertidos"]);
                    metricas.MontoTotalFacturado = Convert.ToDecimal(drM["MontoTotalFacturado"]);
                    metricas.TasaConversionPorcentaje = metricas.TotalLeads > 0 
                        ? Math.Round(((double)metricas.TotalConvertidos / metricas.TotalLeads) * 100.0, 1) 
                        : 0.0;
                }
            }

            // 2. Consulta Filtrada y Paginada
            string where = "WHERE l.estado = 'A'";
            var pars = new List<SqlParameter>();

            if (empresaSedeId > 0)
            {
                where += " AND l.empresa_sede_id = @sedeId";
                pars.Add(new SqlParameter("@sedeId", empresaSedeId));
            }
            if (fechaDesde.HasValue)
            {
                where += " AND l.fecha_creacion >= @fecDesde";
                pars.Add(new SqlParameter("@fecDesde", fechaDesde.Value.Date));
            }
            if (fechaHasta.HasValue)
            {
                where += " AND l.fecha_creacion < @fecHasta";
                pars.Add(new SqlParameter("@fecHasta", fechaHasta.Value.Date.AddDays(1)));
            }
            if (!string.IsNullOrWhiteSpace(filtroTexto))
            {
                where += @" AND (l.codigo LIKE @q 
                                 OR l.num_documento LIKE @q 
                                 OR l.razon_social LIKE @q 
                                 OR l.nombres LIKE @q 
                                 OR l.apellidos LIKE @q 
                                 OR l.celular LIKE @q 
                                 OR l.correo LIKE @q)";
                pars.Add(new SqlParameter("@q", "%" + filtroTexto.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(lineaNegocio) && lineaNegocio != "TODOS")
            {
                where += " AND l.linea_negocio = @linea";
                pars.Add(new SqlParameter("@linea", lineaNegocio));
            }
            if (!string.IsNullOrWhiteSpace(rubroPerfil) && rubroPerfil != "TODOS")
            {
                where += " AND l.rubro_perfil = @rubro";
                pars.Add(new SqlParameter("@rubro", rubroPerfil));
            }
            if (!string.IsNullOrWhiteSpace(canalOrigen) && canalOrigen != "TODOS")
            {
                where += " AND l.canal_origen = @canal";
                pars.Add(new SqlParameter("@canal", canalOrigen));
            }
            if (!string.IsNullOrWhiteSpace(estadoLead) && estadoLead != "TODOS")
            {
                where += " AND l.estado_lead = @estado";
                pars.Add(new SqlParameter("@estado", estadoLead));
            }

            // Conteo total
            using (var cmdCount = conn.CreateCommand())
            {
                cmdCount.CommandText = $"SELECT COUNT(*) FROM dbo.mk_lead l {where}";
                cmdCount.Parameters.AddRange(pars.Select(p => ((ICloneable)p).Clone() as SqlParameter).ToArray());
                totalRegistros = Convert.ToInt32(cmdCount.ExecuteScalar());
            }

            // Consulta paginada
            int offset = (page - 1) * pageSize;
            using (var cmdList = conn.CreateCommand())
            {
                cmdList.CommandText = $@"
                    SELECT 
                        l.lead_id, l.codigo, l.tipo_documento_id, l.num_documento,
                        l.nombres, l.apellidos, l.razon_social, l.nombre_comercial,
                        l.celular, l.telefono_fijo, l.correo,
                        l.linea_negocio, l.rubro_perfil, l.canal_origen, l.codigo_campana,
                        l.direccion, l.ciiu, l.asesor_usuario_id,
                        u.nombre_completo AS asesor_nombre,
                        l.empresa_sede_id, l.estado_lead, l.cliente_id,
                        l.total_cotizado, l.total_facturado,
                        l.fecha_primera_compra, l.fecha_ultima_compra,
                        l.notas, l.fecha_creacion,
                        ISNULL(td.abrev, td.nombre) AS tipo_doc_nombre
                    FROM dbo.mk_lead l
                    LEFT JOIN dbo.usuario u ON u.usuario_id = l.asesor_usuario_id
                    LEFT JOIN dbo.tipo_doc_iden td ON td.tipo_doc_iden_id = l.tipo_documento_id
                    {where}
                    ORDER BY l.lead_id DESC
                    OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";

                cmdList.Parameters.AddRange(pars.Select(p => ((ICloneable)p).Clone() as SqlParameter).ToArray());
                cmdList.Parameters.AddWithValue("@offset", offset);
                cmdList.Parameters.AddWithValue("@pageSize", pageSize);

                using var dr = cmdList.ExecuteReader();
                while (dr.Read())
                {
                    items.Add(new LeadItemDTO
                    {
                        LeadId = Convert.ToInt32(dr["lead_id"]),
                        Codigo = dr["codigo"]?.ToString(),
                        TipoDocumentoId = Convert.ToInt32(dr["tipo_documento_id"]),
                        TipoDocumentoNombre = dr["tipo_doc_nombre"]?.ToString() ?? "DNI",
                        NumDocumento = dr["num_documento"]?.ToString(),
                        Nombres = dr["nombres"]?.ToString(),
                        Apellidos = dr["apellidos"]?.ToString(),
                        RazonSocial = dr["razon_social"]?.ToString(),
                        NombreComercial = dr["nombre_comercial"]?.ToString(),
                        Celular = dr["celular"]?.ToString(),
                        TelefonoFijo = dr["telefono_fijo"]?.ToString(),
                        Correo = dr["correo"]?.ToString(),
                        LineaNegocio = dr["linea_negocio"]?.ToString(),
                        RubroPerfil = dr["rubro_perfil"]?.ToString(),
                        CanalOrigen = dr["canal_origen"]?.ToString(),
                        CodigoCampana = dr["codigo_campana"]?.ToString(),
                        Direccion = dr["direccion"]?.ToString(),
                        Ciiu = dr["ciiu"]?.ToString(),
                        AsesorUsuarioId = dr["asesor_usuario_id"] != DBNull.Value ? Convert.ToInt32(dr["asesor_usuario_id"]) : (int?)null,
                        AsesorNombre = dr["asesor_nombre"]?.ToString() ?? "Sin asignar",
                        EmpresaSedeId = Convert.ToInt32(dr["empresa_sede_id"]),
                        EstadoLead = dr["estado_lead"]?.ToString(),
                        ClienteId = dr["cliente_id"] != DBNull.Value ? Convert.ToInt32(dr["cliente_id"]) : (int?)null,
                        TotalCotizado = Convert.ToDecimal(dr["total_cotizado"]),
                        TotalFacturado = Convert.ToDecimal(dr["total_facturado"]),
                        FechaPrimeraCompra = dr["fecha_primera_compra"] != DBNull.Value ? Convert.ToDateTime(dr["fecha_primera_compra"]) : (DateTime?)null,
                        FechaUltimaCompra = dr["fecha_ultima_compra"] != DBNull.Value ? Convert.ToDateTime(dr["fecha_ultima_compra"]) : (DateTime?)null,
                        Notas = dr["notas"]?.ToString(),
                        FechaCreacion = Convert.ToDateTime(dr["fecha_creacion"])
                    });
                }
            }

            return (items, metricas, totalRegistros);
        }

        public static (bool Success, string Mensaje, int LeadId) GuardarLead(LeadItemDTO item, int usuarioActualId)
        {
            if (item == null) return (false, "Datos del prospecto inválidos.", 0);

            string cleanDoc = (item.NumDocumento ?? "").Trim();
            string cleanCel = NormalizarCelular(item.Celular);

            if (string.IsNullOrWhiteSpace(cleanDoc))
                return (false, "El número de documento (DNI/RUC) es obligatorio.", 0);

            if (string.IsNullOrWhiteSpace(cleanCel))
                return (false, "El número de celular es obligatorio para la prospección.", 0);

            // Validación anti-duplicados por llave tripartita
            var validacion = ValidarDuplicadoLead(GetConnectionString(), cleanDoc, cleanCel, item.Correo, item.LeadId);
            if (validacion.EsDuplicado)
            {
                return (false, validacion.Motivo, 0);
            }

            using var conn = new SqlConnection(GetConnectionString());
            conn.Open();

            if (item.LeadId <= 0)
            {
                // INSERT
                using var trans = conn.BeginTransaction();
                try
                {
                    string nuevoCodigo = GenerarSiguienteCodigo(conn, trans, "dbo.mk_lead", "LEAD");

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = trans;
                    cmd.CommandText = @"
                        INSERT INTO dbo.mk_lead (
                            codigo, tipo_documento_id, num_documento, nombres, apellidos, 
                            razon_social, nombre_comercial, celular, telefono_fijo, correo, 
                            linea_negocio, rubro_perfil, canal_origen, codigo_campana, 
                            direccion, ciiu, asesor_usuario_id, empresa_sede_id, estado_lead, 
                            total_cotizado, total_facturado, notas, estado, usuario_creacion_id, fecha_creacion
                        ) VALUES (
                            @codigo, @tipoDoc, @numDoc, @nombres, @apellidos, 
                            @razonSocial, @nomComercial, @celular, @telFijo, @correo, 
                            @linea, @rubro, @canal, @campana, 
                            @direccion, @ciiu, @asesorId, @sedeId, @estadoLead, 
                            @totCot, 0, @notas, 'A', @usrId, GETDATE()
                        );
                        SELECT SCOPE_IDENTITY();";

                    cmd.Parameters.AddWithValue("@codigo", nuevoCodigo);
                    cmd.Parameters.AddWithValue("@tipoDoc", item.TipoDocumentoId > 0 ? item.TipoDocumentoId : (cleanDoc.Length == 11 ? 2 : 1));
                    cmd.Parameters.AddWithValue("@numDoc", cleanDoc);
                    cmd.Parameters.AddWithValue("@nombres", (object)item.Nombres ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@apellidos", (object)item.Apellidos ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@razonSocial", (object)item.RazonSocial ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@nomComercial", (object)item.NombreComercial ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@celular", cleanCel);
                    cmd.Parameters.AddWithValue("@telFijo", (object)item.TelefonoFijo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@correo", (object)item.Correo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@linea", string.IsNullOrWhiteSpace(item.LineaNegocio) ? "DISTRIBUCIÓN B2B" : item.LineaNegocio);
                    cmd.Parameters.AddWithValue("@rubro", string.IsNullOrWhiteSpace(item.RubroPerfil) ? "Arquitecto / Diseñador" : item.RubroPerfil);
                    cmd.Parameters.AddWithValue("@canal", string.IsNullOrWhiteSpace(item.CanalOrigen) ? "WhatsApp Web / Redes" : item.CanalOrigen);
                    cmd.Parameters.AddWithValue("@campana", (object)item.CodigoCampana ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@direccion", (object)item.Direccion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ciiu", (object)item.Ciiu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@asesorId", item.AsesorUsuarioId.HasValue && item.AsesorUsuarioId > 0 ? (object)item.AsesorUsuarioId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@sedeId", item.EmpresaSedeId > 0 ? item.EmpresaSedeId : 1);
                    cmd.Parameters.AddWithValue("@estadoLead", string.IsNullOrWhiteSpace(item.EstadoLead) ? "NUEVO" : item.EstadoLead);
                    cmd.Parameters.AddWithValue("@totCot", item.TotalCotizado);
                    cmd.Parameters.AddWithValue("@notas", (object)item.Notas ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                    int nuevoId = Convert.ToInt32(cmd.ExecuteScalar());
                    trans.Commit();
                    return (true, $"Prospecto registrado con éxito ({nuevoCodigo}).", nuevoId);
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    return (false, $"Error al guardar prospecto: {ex.Message}", 0);
                }
            }
            else
            {
                // UPDATE
                try
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        UPDATE dbo.mk_lead SET
                            tipo_documento_id = @tipoDoc,
                            num_documento = @numDoc,
                            nombres = @nombres,
                            apellidos = @apellidos,
                            razon_social = @razonSocial,
                            nombre_comercial = @nomComercial,
                            celular = @celular,
                            telefono_fijo = @telFijo,
                            correo = @correo,
                            linea_negocio = @linea,
                            rubro_perfil = @rubro,
                            canal_origen = @canal,
                            codigo_campana = @campana,
                            direccion = @direccion,
                            ciiu = @ciiu,
                            asesor_usuario_id = @asesorId,
                            estado_lead = @estadoLead,
                            total_cotizado = @totCot,
                            notas = @notas,
                            usuario_modifica_id = @usrId,
                            fecha_modifica = GETDATE()
                        WHERE lead_id = @leadId";

                    cmd.Parameters.AddWithValue("@leadId", item.LeadId);
                    cmd.Parameters.AddWithValue("@tipoDoc", item.TipoDocumentoId > 0 ? item.TipoDocumentoId : 1);
                    cmd.Parameters.AddWithValue("@numDoc", cleanDoc);
                    cmd.Parameters.AddWithValue("@nombres", (object)item.Nombres ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@apellidos", (object)item.Apellidos ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@razonSocial", (object)item.RazonSocial ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@nomComercial", (object)item.NombreComercial ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@celular", cleanCel);
                    cmd.Parameters.AddWithValue("@telFijo", (object)item.TelefonoFijo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@correo", (object)item.Correo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@linea", item.LineaNegocio ?? "DISTRIBUCIÓN B2B");
                    cmd.Parameters.AddWithValue("@rubro", item.RubroPerfil ?? "Arquitecto / Diseñador");
                    cmd.Parameters.AddWithValue("@canal", item.CanalOrigen ?? "WhatsApp Web / Redes");
                    cmd.Parameters.AddWithValue("@campana", (object)item.CodigoCampana ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@direccion", (object)item.Direccion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ciiu", (object)item.Ciiu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@asesorId", item.AsesorUsuarioId.HasValue && item.AsesorUsuarioId > 0 ? (object)item.AsesorUsuarioId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@estadoLead", item.EstadoLead ?? "NUEVO");
                    cmd.Parameters.AddWithValue("@totCot", item.TotalCotizado);
                    cmd.Parameters.AddWithValue("@notas", (object)item.Notas ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                    cmd.ExecuteNonQuery();
                    return (true, "Prospecto actualizado con éxito.", item.LeadId);
                }
                catch (Exception ex)
                {
                    return (false, $"Error al actualizar prospecto: {ex.Message}", item.LeadId);
                }
            }
        }

        #endregion

        #region Gestión de Visitas Guiadas / Moodboard (Bandeja, Agendamiento, Embudo)

        public static (List<VisitaItemDTO> Items, VisitaMetricasDTO Metricas, int TotalRegistros) ObtenerBandejaVisitas(
            int empresaSedeId,
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            string filtroTexto,
            string tipoRecorrido,
            string estadoOperativo,
            string estadoComercial,
            int? asesorId,
            int page = 1,
            int pageSize = 20)
        {
            var items = new List<VisitaItemDTO>();
            var metricas = new VisitaMetricasDTO();
            int totalRegistros = 0;

            using var conn = new SqlConnection(GetConnectionString());
            conn.Open();

            // 1. Métricas de Embudo
            using (var cmdM = conn.CreateCommand())
            {
                cmdM.CommandText = @"
                    SELECT 
                        COUNT(*) AS TotalAgendadas,
                        ISNULL(SUM(CASE WHEN estado_operativo = 'REALIZADA' THEN 1 ELSE 0 END), 0) AS TotalRealizadas,
                        ISNULL(SUM(CASE WHEN estado_comercial IN ('COTIZACION_ENVIADA', 'GANADA_FACTURADA') THEN 1 ELSE 0 END), 0) AS TotalCotizadas,
                        ISNULL(SUM(CASE WHEN estado_comercial = 'GANADA_FACTURADA' THEN 1 ELSE 0 END), 0) AS TotalGanadasFacturadas,
                        ISNULL(SUM(CASE WHEN estado_comercial = 'PERDIDA' THEN 1 ELSE 0 END), 0) AS TotalPerdidas,
                        ISNULL(SUM(monto_facturado), 0) AS MontoTotalFacturado
                    FROM dbo.mk_visita_guiada
                    WHERE estado = 'A'";
                if (empresaSedeId > 0)
                {
                    cmdM.CommandText += " AND empresa_sede_id = @sedeId";
                    cmdM.Parameters.AddWithValue("@sedeId", empresaSedeId);
                }

                using var drM = cmdM.ExecuteReader();
                if (drM.Read())
                {
                    metricas.TotalAgendadas = Convert.ToInt32(drM["TotalAgendadas"]);
                    metricas.TotalRealizadas = Convert.ToInt32(drM["TotalRealizadas"]);
                    metricas.TotalCotizadas = Convert.ToInt32(drM["TotalCotizadas"]);
                    metricas.TotalGanadasFacturadas = Convert.ToInt32(drM["TotalGanadasFacturadas"]);
                    metricas.TotalPerdidas = Convert.ToInt32(drM["TotalPerdidas"]);
                    metricas.MontoTotalFacturado = Convert.ToDecimal(drM["MontoTotalFacturado"]);
                    metricas.TasaConversionMoodboard = metricas.TotalRealizadas > 0
                        ? Math.Round(((double)metricas.TotalGanadasFacturadas / metricas.TotalRealizadas) * 100.0, 1)
                        : 0.0;
                }
            }

            // 2. Consulta Filtrada y Paginada
            string where = "WHERE v.estado = 'A'";
            var pars = new List<SqlParameter>();

            if (empresaSedeId > 0)
            {
                where += " AND v.empresa_sede_id = @sedeId";
                pars.Add(new SqlParameter("@sedeId", empresaSedeId));
            }
            if (fechaDesde.HasValue)
            {
                where += " AND v.fecha_hora_visita >= @fecDesde";
                pars.Add(new SqlParameter("@fecDesde", fechaDesde.Value.Date));
            }
            if (fechaHasta.HasValue)
            {
                where += " AND v.fecha_hora_visita < @fecHasta";
                pars.Add(new SqlParameter("@fecHasta", fechaHasta.Value.Date.AddDays(1)));
            }
            if (!string.IsNullOrWhiteSpace(filtroTexto))
            {
                where += @" AND (v.codigo LIKE @q 
                                 OR v.nombre_contacto LIKE @q 
                                 OR v.num_documento LIKE @q 
                                 OR v.celular LIKE @q 
                                 OR v.correo LIKE @q)";
                pars.Add(new SqlParameter("@q", "%" + filtroTexto.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(tipoRecorrido) && tipoRecorrido != "TODOS")
            {
                where += " AND v.tipo_recorrido = @tipoRec";
                pars.Add(new SqlParameter("@tipoRec", tipoRecorrido));
            }
            if (!string.IsNullOrWhiteSpace(estadoOperativo) && estadoOperativo != "TODOS")
            {
                where += " AND v.estado_operativo = @estOp";
                pars.Add(new SqlParameter("@estOp", estadoOperativo));
            }
            if (!string.IsNullOrWhiteSpace(estadoComercial) && estadoComercial != "TODOS")
            {
                where += " AND v.estado_comercial = @estCom";
                pars.Add(new SqlParameter("@estCom", estadoComercial));
            }
            if (asesorId.HasValue && asesorId.Value > 0)
            {
                where += " AND v.asesor_usuario_id = @asesorId";
                pars.Add(new SqlParameter("@asesorId", asesorId.Value));
            }

            using (var cmdCount = conn.CreateCommand())
            {
                cmdCount.CommandText = $"SELECT COUNT(*) FROM dbo.mk_visita_guiada v {where}";
                cmdCount.Parameters.AddRange(pars.Select(p => ((ICloneable)p).Clone() as SqlParameter).ToArray());
                totalRegistros = Convert.ToInt32(cmdCount.ExecuteScalar());
            }

            int offset = (page - 1) * pageSize;
            using (var cmdList = conn.CreateCommand())
            {
                cmdList.CommandText = $@"
                    SELECT 
                        v.visita_id, v.codigo, v.empresa_sede_id, v.lead_id, v.cliente_id,
                        v.nombre_contacto, v.tipo_documento_id, v.num_documento,
                        v.celular, v.correo, v.fecha_hora_visita, v.tipo_recorrido,
                        v.asesor_usuario_id, u.nombre_completo AS asesor_nombre,
                        v.estado_operativo, v.estado_comercial, v.motivo_perdida,
                        v.cotizacion_id, v.comprobante_id, v.monto_facturado,
                        v.notas, v.recordatorio_enviado_fecha, v.fecha_creacion
                    FROM dbo.mk_visita_guiada v
                    LEFT JOIN dbo.usuario u ON u.usuario_id = v.asesor_usuario_id
                    {where}
                    ORDER BY v.fecha_hora_visita DESC
                    OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";

                cmdList.Parameters.AddRange(pars.Select(p => ((ICloneable)p).Clone() as SqlParameter).ToArray());
                cmdList.Parameters.AddWithValue("@offset", offset);
                cmdList.Parameters.AddWithValue("@pageSize", pageSize);

                using var dr = cmdList.ExecuteReader();
                while (dr.Read())
                {
                    items.Add(new VisitaItemDTO
                    {
                        VisitaId = Convert.ToInt32(dr["visita_id"]),
                        Codigo = dr["codigo"]?.ToString(),
                        EmpresaSedeId = Convert.ToInt32(dr["empresa_sede_id"]),
                        LeadId = dr["lead_id"] != DBNull.Value ? Convert.ToInt32(dr["lead_id"]) : (int?)null,
                        ClienteId = dr["cliente_id"] != DBNull.Value ? Convert.ToInt32(dr["cliente_id"]) : (int?)null,
                        NombreContacto = dr["nombre_contacto"]?.ToString(),
                        TipoDocumentoId = dr["tipo_documento_id"] != DBNull.Value ? Convert.ToInt32(dr["tipo_documento_id"]) : 1,
                        NumDocumento = dr["num_documento"]?.ToString(),
                        Celular = dr["celular"]?.ToString(),
                        Correo = dr["correo"]?.ToString(),
                        FechaHoraVisita = dr["fecha_hora_visita"] != DBNull.Value ? Convert.ToDateTime(dr["fecha_hora_visita"]) : DateTime.Now,
                        TipoRecorrido = dr["tipo_recorrido"]?.ToString() ?? "Espacios de Materiales / Moodboard",
                        AsesorUsuarioId = dr["asesor_usuario_id"] != DBNull.Value ? Convert.ToInt32(dr["asesor_usuario_id"]) : 0,
                        AsesorNombre = dr["asesor_nombre"]?.ToString() ?? "Sin asignar",
                        EstadoOperativo = dr["estado_operativo"]?.ToString() ?? "AGENDADA",
                        EstadoComercial = dr["estado_comercial"]?.ToString() ?? "SIN_COTIZAR",
                        MotivoPerdida = dr["motivo_perdida"]?.ToString(),
                        CotizacionId = dr["cotizacion_id"] != DBNull.Value ? Convert.ToInt32(dr["cotizacion_id"]) : (int?)null,
                        ComprobanteId = dr["comprobante_id"] != DBNull.Value ? Convert.ToInt32(dr["comprobante_id"]) : (int?)null,
                        MontoFacturado = dr["monto_facturado"] != DBNull.Value ? Convert.ToDecimal(dr["monto_facturado"]) : 0m,
                        Notas = dr["notas"]?.ToString(),
                        RecordatorioEnviadoFecha = dr["recordatorio_enviado_fecha"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["recordatorio_enviado_fecha"]) : null,
                        FechaCreacion = Convert.ToDateTime(dr["fecha_creacion"])
                    });
                }
            }

            return (items, metricas, totalRegistros);
        }

        public static (bool Success, string Mensaje, int VisitaId) GuardarVisita(VisitaItemDTO item, int usuarioActualId)
        {
            if (item == null) return (false, "Datos de la visita inválidos.", 0);
            if (string.IsNullOrWhiteSpace(item.NombreContacto))
                return (false, "El nombre del contacto o cliente es obligatorio.", 0);
            if (item.AsesorUsuarioId <= 0)
                item.AsesorUsuarioId = usuarioActualId > 0 ? usuarioActualId : 26;

            using var conn = new SqlConnection(GetConnectionString());
            conn.Open();

            if (item.VisitaId <= 0)
            {
                using var trans = conn.BeginTransaction();
                try
                {
                    string nuevoCodigo = GenerarSiguienteCodigo(conn, trans, "dbo.mk_visita_guiada", "VIS");

                    using var cmd = conn.CreateCommand();
                    cmd.Transaction = trans;
                    cmd.CommandText = @"
                        INSERT INTO dbo.mk_visita_guiada (
                            codigo, empresa_sede_id, lead_id, cliente_id, nombre_contacto,
                            tipo_documento_id, num_documento, celular, correo,
                            fecha_hora_visita, tipo_recorrido, asesor_usuario_id,
                            estado_operativo, estado_comercial, motivo_perdida,
                            cotizacion_id, comprobante_id, monto_facturado, notas,
                            estado, usuario_creacion_id, fecha_creacion
                        ) VALUES (
                            @codigo, @sedeId, @leadId, @clienteId, @contacto,
                            @tipoDoc, @numDoc, @cel, @mail,
                            @fechaHora, @tipoRec, @asesorId,
                            @estOp, @estCom, @motivoPerdida,
                            @cotId, @compId, @montoFac, @notas,
                            'A', @usrId, GETDATE()
                        );
                        SELECT SCOPE_IDENTITY();";

                    cmd.Parameters.AddWithValue("@codigo", nuevoCodigo);
                    cmd.Parameters.AddWithValue("@sedeId", item.EmpresaSedeId > 0 ? item.EmpresaSedeId : 1);
                    cmd.Parameters.AddWithValue("@leadId", item.LeadId.HasValue && item.LeadId > 0 ? (object)item.LeadId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@clienteId", item.ClienteId.HasValue && item.ClienteId > 0 ? (object)item.ClienteId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@contacto", item.NombreContacto.Trim());
                    cmd.Parameters.AddWithValue("@tipoDoc", item.TipoDocumentoId > 0 ? item.TipoDocumentoId : 1);
                    cmd.Parameters.AddWithValue("@numDoc", (object)item.NumDocumento ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@cel", (object)NormalizarCelular(item.Celular) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@mail", (object)item.Correo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@fechaHora", item.FechaHoraVisita != DateTime.MinValue ? item.FechaHoraVisita : DateTime.Now);
                    cmd.Parameters.AddWithValue("@tipoRec", string.IsNullOrWhiteSpace(item.TipoRecorrido) ? "Espacios de Materiales / Moodboard" : item.TipoRecorrido);
                    cmd.Parameters.AddWithValue("@asesorId", item.AsesorUsuarioId);
                    cmd.Parameters.AddWithValue("@estOp", string.IsNullOrWhiteSpace(item.EstadoOperativo) ? "AGENDADA" : item.EstadoOperativo);
                    cmd.Parameters.AddWithValue("@estCom", string.IsNullOrWhiteSpace(item.EstadoComercial) ? "SIN_COTIZAR" : item.EstadoComercial);
                    cmd.Parameters.AddWithValue("@motivoPerdida", (object)item.MotivoPerdida ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@cotId", item.CotizacionId.HasValue && item.CotizacionId > 0 ? (object)item.CotizacionId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@compId", item.ComprobanteId.HasValue && item.ComprobanteId > 0 ? (object)item.ComprobanteId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@montoFac", item.MontoFacturado);
                    cmd.Parameters.AddWithValue("@notas", (object)item.Notas ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                    int nuevoId = Convert.ToInt32(cmd.ExecuteScalar());
                    trans.Commit();
                    return (true, $"Visita agendada exitosamente ({nuevoCodigo}).", nuevoId);
                }
                catch (Exception ex)
                {
                    trans.Rollback();
                    return (false, $"Error al registrar visita: {ex.Message}", 0);
                }
            }
            else
            {
                try
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
                        UPDATE dbo.mk_visita_guiada SET
                            lead_id = @leadId,
                            cliente_id = @clienteId,
                            nombre_contacto = @contacto,
                            tipo_documento_id = @tipoDoc,
                            num_documento = @numDoc,
                            celular = @cel,
                            correo = @mail,
                            fecha_hora_visita = @fechaHora,
                            tipo_recorrido = @tipoRec,
                            asesor_usuario_id = @asesorId,
                            estado_operativo = @estOp,
                            estado_comercial = @estCom,
                            motivo_perdida = @motivoPerdida,
                            cotizacion_id = @cotId,
                            comprobante_id = @compId,
                            monto_facturado = @montoFac,
                            notas = @notas,
                            usuario_modifica_id = @usrId,
                            fecha_modifica = GETDATE()
                        WHERE visita_id = @visitaId";

                    cmd.Parameters.AddWithValue("@visitaId", item.VisitaId);
                    cmd.Parameters.AddWithValue("@leadId", item.LeadId.HasValue && item.LeadId > 0 ? (object)item.LeadId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@clienteId", item.ClienteId.HasValue && item.ClienteId > 0 ? (object)item.ClienteId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@contacto", item.NombreContacto.Trim());
                    cmd.Parameters.AddWithValue("@tipoDoc", item.TipoDocumentoId > 0 ? item.TipoDocumentoId : 1);
                    cmd.Parameters.AddWithValue("@numDoc", (object)item.NumDocumento ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@cel", (object)NormalizarCelular(item.Celular) ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@mail", (object)item.Correo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@fechaHora", item.FechaHoraVisita);
                    cmd.Parameters.AddWithValue("@tipoRec", item.TipoRecorrido ?? "Espacios de Materiales / Moodboard");
                    cmd.Parameters.AddWithValue("@asesorId", item.AsesorUsuarioId);
                    cmd.Parameters.AddWithValue("@estOp", item.EstadoOperativo ?? "AGENDADA");
                    cmd.Parameters.AddWithValue("@estCom", item.EstadoComercial ?? "SIN_COTIZAR");
                    cmd.Parameters.AddWithValue("@motivoPerdida", (object)item.MotivoPerdida ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@cotId", item.CotizacionId.HasValue && item.CotizacionId > 0 ? (object)item.CotizacionId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@compId", item.ComprobanteId.HasValue && item.ComprobanteId > 0 ? (object)item.ComprobanteId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@montoFac", item.MontoFacturado);
                    cmd.Parameters.AddWithValue("@notas", (object)item.Notas ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                    cmd.ExecuteNonQuery();

                    // Sincronización automática de ciclo de vida con mk_lead si la visita tiene un LeadId vinculado
                    if (item.LeadId.HasValue && item.LeadId.Value > 0)
                    {
                        using var cmdSyncLead = conn.CreateCommand();
                        cmdSyncLead.CommandText = @"
                            IF @estCom = 'GANADA_FACTURADA'
                            BEGIN
                                UPDATE dbo.mk_lead
                                SET estado_lead = 'CONVERTIDO_CLIENTE',
                                    total_facturado = CASE WHEN total_facturado <= 0 THEN @montoFac ELSE total_facturado END,
                                    fecha_primera_compra = ISNULL(fecha_primera_compra, GETDATE()),
                                    fecha_ultima_compra = GETDATE(),
                                    fecha_modifica = GETDATE()
                                WHERE lead_id = @leadId;
                            END
                            ELSE IF @estCom = 'COTIZACION_ENVIADA'
                            BEGIN
                                UPDATE dbo.mk_lead
                                SET estado_lead = CASE WHEN estado_lead IN ('NUEVO', 'CONTACTADO', 'CALIFICADO') THEN 'COTIZANDO' ELSE estado_lead END,
                                    fecha_modifica = GETDATE()
                                WHERE lead_id = @leadId;
                            END";
                        cmdSyncLead.Parameters.AddWithValue("@leadId", item.LeadId.Value);
                        cmdSyncLead.Parameters.AddWithValue("@estCom", item.EstadoComercial ?? "SIN_COTIZAR");
                        cmdSyncLead.Parameters.AddWithValue("@montoFac", item.MontoFacturado);
                        cmdSyncLead.ExecuteNonQuery();
                    }

                    return (true, "Visita actualizada con éxito.", item.VisitaId);
                }
                catch (Exception ex)
                {
                    return (false, $"Error al actualizar visita: {ex.Message}", item.VisitaId);
                }
            }
        }

        public static (bool Success, string Mensaje) ActualizarEstadoRapidoVisita(int visitaId, string estadoOperativo, string estadoComercial, string motivoPerdida, int usuarioActualId)
        {
            if (visitaId <= 0) return (false, "ID de visita inválido.");

            try
            {
                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    UPDATE dbo.mk_visita_guiada SET
                        estado_operativo = ISNULL(@estOp, estado_operativo),
                        estado_comercial = ISNULL(@estCom, estado_comercial),
                        motivo_perdida = CASE WHEN @estCom = 'PERDIDA' THEN @motivoPerdida ELSE motivo_perdida END,
                        usuario_modifica_id = @usrId,
                        fecha_modifica = GETDATE()
                    WHERE visita_id = @visitaId";
                cmd.Parameters.AddWithValue("@visitaId", visitaId);
                cmd.Parameters.AddWithValue("@estOp", (object)estadoOperativo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@estCom", (object)estadoComercial ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@motivoPerdida", (object)motivoPerdida ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                cmd.ExecuteNonQuery();

                // Sincronización automática de ciclo de vida con mk_lead si la visita tiene un LeadId vinculado
                if (!string.IsNullOrWhiteSpace(estadoComercial))
                {
                    using var cmdSyncLead = conn.CreateCommand();
                    cmdSyncLead.CommandText = @"
                        DECLARE @leadId INT, @montoFac DECIMAL(12,2);
                        SELECT @leadId = lead_id, @montoFac = ISNULL(monto_facturado, 0) FROM dbo.mk_visita_guiada WHERE visita_id = @visitaId;
                        IF @leadId IS NOT NULL AND @leadId > 0
                        BEGIN
                            IF @estCom = 'GANADA_FACTURADA'
                            BEGIN
                                UPDATE dbo.mk_lead
                                SET estado_lead = 'CONVERTIDO_CLIENTE',
                                    total_facturado = CASE WHEN total_facturado <= 0 THEN @montoFac ELSE total_facturado END,
                                    fecha_primera_compra = ISNULL(fecha_primera_compra, GETDATE()),
                                    fecha_ultima_compra = GETDATE(),
                                    fecha_modifica = GETDATE()
                                WHERE lead_id = @leadId;
                            END
                            ELSE IF @estCom = 'COTIZACION_ENVIADA'
                            BEGIN
                                UPDATE dbo.mk_lead
                                SET estado_lead = CASE WHEN estado_lead IN ('NUEVO', 'CONTACTADO', 'CALIFICADO') THEN 'COTIZANDO' ELSE estado_lead END,
                                    fecha_modifica = GETDATE()
                                WHERE lead_id = @leadId;
                            END
                        END";
                    cmdSyncLead.Parameters.AddWithValue("@visitaId", visitaId);
                    cmdSyncLead.Parameters.AddWithValue("@estCom", estadoComercial);
                    cmdSyncLead.ExecuteNonQuery();
                }

                return (true, "Estado de visita actualizado correctamente.");
            }
            catch (Exception ex)
            {
                return (false, $"Error al actualizar estado: {ex.Message}");
            }
        }

        #endregion

        #region Importación Masiva Excel (EPPlus) y Plantilla

        public static byte[] GenerarPlantillaExcelImportacion()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Plantilla_Leads");

            // Encabezados
            string[] headers = new[]
            {
                "Tipo Documento (DNI/RUC)",
                "Número Documento (*)",
                "Razón Social / Empresa",
                "Nombres",
                "Apellidos",
                "Celular (*)",
                "Correo Electrónico",
                "Línea de Negocio (B2B / Proyectos)",
                "Perfil / Rubro (*)",
                "Canal de Origen (*)",
                "Código de Campaña (Opcional)",
                "Dirección / Ubicación",
                "Notas / Requerimiento"
            };

            for (int col = 1; col <= headers.Length; col++)
            {
                ws.Cells[1, col].Value = headers[col - 1];
                ws.Cells[1, col].Style.Font.Bold = true;
                ws.Cells[1, col].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[1, col].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
                ws.Cells[1, col].Style.Font.Color.SetColor(System.Drawing.Color.White);
                ws.Cells[1, col].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            }

            // Filas de ejemplo instructivo
            var ejemplos = new List<object[]>
            {
                new object[] { "RUC", "20601234567", "ESTUDIO ARQ DISEÑO SAC", "Valeria", "Rios", "987654321", "vrios@estudio.pe", "PROYECTOS / VENTA DIRECTA", "Arquitecto / Diseñador", "Visita Moodboard", "MOOD-NOV-26", "Av. Benavides 1450, Miraflores", "Interesada en tableros Pelíkano" },
                new object[] { "DNI", "45678901", "MUEBLERIA SAN JOSE", "Carlos", "Guerrero", "976543210", "carlos@gmail.com", "DISTRIBUCIÓN B2B", "Constructor / Contratista", "Formulario Capacitación", "CAP-2026-11", "Surco, Lima", "Asistió a taller de optimización de cortes" }
            };

            for (int r = 0; r < ejemplos.Count; r++)
            {
                for (int c = 0; c < ejemplos[r].Length; c++)
                {
                    ws.Cells[r + 2, c + 1].Value = ejemplos[r][c];
                }
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();
            return package.GetAsByteArray();
        }

        public static ImportacionExcelResultDTO ProcesarImportacionMasivaExcel(Stream fileStream, int empresaSedeId, int usuarioActualId)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            var result = new ImportacionExcelResultDTO();

            try
            {
                using var package = new ExcelPackage(fileStream);
                var ws = package.Workbook.Worksheets.FirstOrDefault();
                if (ws == null || ws.Dimension == null)
                {
                    result.Success = false;
                    result.MensajesDetalle.Add("La hoja de cálculo está vacía o no tiene formato válido.");
                    return result;
                }

                int rowCount = ws.Dimension.Rows;
                result.TotalFilas = Math.Max(0, rowCount - 1); // Descontar encabezado

                using var conn = new SqlConnection(GetConnectionString());
                conn.Open();

                for (int row = 2; row <= rowCount; row++)
                {
                    string tipoDocStr = ws.Cells[row, 1].Text?.Trim();
                    string numDoc = ws.Cells[row, 2].Text?.Trim();
                    string razonSocial = ws.Cells[row, 3].Text?.Trim();
                    string nombres = ws.Cells[row, 4].Text?.Trim();
                    string apellidos = ws.Cells[row, 5].Text?.Trim();
                    string celular = ws.Cells[row, 6].Text?.Trim();
                    string correo = ws.Cells[row, 7].Text?.Trim();
                    string linea = ws.Cells[row, 8].Text?.Trim();
                    string rubro = ws.Cells[row, 9].Text?.Trim();
                    string canal = ws.Cells[row, 10].Text?.Trim();
                    string campana = ws.Cells[row, 11].Text?.Trim();
                    string direccion = ws.Cells[row, 12].Text?.Trim();
                    string notas = ws.Cells[row, 13].Text?.Trim();

                    if (string.IsNullOrWhiteSpace(numDoc) && string.IsNullOrWhiteSpace(celular))
                    {
                        // Fila vacía al final del archivo
                        continue;
                    }

                    string celNorm = NormalizarCelular(celular);
                    if (string.IsNullOrWhiteSpace(numDoc) || string.IsNullOrWhiteSpace(celNorm))
                    {
                        result.Errores++;
                        result.MensajesDetalle.Add($"Fila {row}: Documento o celular inválidos ({numDoc} / {celular}).");
                        continue;
                    }

                    // Chequear duplicado
                    var checkDup = ValidarDuplicadoLead(GetConnectionString(), numDoc, celNorm, correo);
                    if (checkDup.EsDuplicado)
                    {
                        result.DuplicadosOmitidos++;
                        result.MensajesDetalle.Add($"Fila {row}: Omitido por duplicidad ({checkDup.Motivo}).");
                        continue;
                    }

                    // Determinar Tipo Documento
                    int tipoDocId = (numDoc.Length == 11) ? 2 : 1;
                    if (tipoDocStr.Equals("RUC", StringComparison.OrdinalIgnoreCase)) tipoDocId = 2;
                    else if (tipoDocStr.Equals("DNI", StringComparison.OrdinalIgnoreCase)) tipoDocId = 1;
                    else if (tipoDocStr.Equals("CE", StringComparison.OrdinalIgnoreCase)) tipoDocId = 3;

                    // Insertar
                    using var trans = conn.BeginTransaction();
                    try
                    {
                        string codigo = GenerarSiguienteCodigo(conn, trans, "dbo.mk_lead", "LEAD");
                        using var cmd = conn.CreateCommand();
                        cmd.Transaction = trans;
                        cmd.CommandText = @"
                            INSERT INTO dbo.mk_lead (
                                codigo, tipo_documento_id, num_documento, nombres, apellidos,
                                razon_social, celular, correo, linea_negocio, rubro_perfil,
                                canal_origen, codigo_campana, direccion, empresa_sede_id, estado_lead,
                                notas, estado, usuario_creacion_id, fecha_creacion
                            ) VALUES (
                                @codigo, @tipoDoc, @numDoc, @nombres, @apellidos,
                                @razonSocial, @cel, @mail, @linea, @rubro,
                                @canal, @campana, @dir, @sedeId, 'CALIFICADO',
                                @notas, 'A', @usrId, GETDATE()
                            )";

                        cmd.Parameters.AddWithValue("@codigo", codigo);
                        cmd.Parameters.AddWithValue("@tipoDoc", tipoDocId);
                        cmd.Parameters.AddWithValue("@numDoc", numDoc);
                        cmd.Parameters.AddWithValue("@nombres", (object)nombres ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@apellidos", (object)apellidos ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@razonSocial", (object)razonSocial ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@cel", celNorm);
                        cmd.Parameters.AddWithValue("@mail", (object)correo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@linea", string.IsNullOrWhiteSpace(linea) ? "DISTRIBUCIÓN B2B" : linea);
                        cmd.Parameters.AddWithValue("@rubro", string.IsNullOrWhiteSpace(rubro) ? "Constructor / Contratista" : rubro);
                        cmd.Parameters.AddWithValue("@canal", string.IsNullOrWhiteSpace(canal) ? "Formulario Capacitación" : canal);
                        cmd.Parameters.AddWithValue("@campana", (object)campana ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@dir", (object)direccion ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@sedeId", empresaSedeId > 0 ? empresaSedeId : 1);
                        cmd.Parameters.AddWithValue("@notas", (object)notas ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@usrId", usuarioActualId > 0 ? (object)usuarioActualId : DBNull.Value);

                        cmd.ExecuteNonQuery();
                        trans.Commit();
                        result.Insertados++;
                    }
                    catch (Exception exRow)
                    {
                        trans.Rollback();
                        result.Errores++;
                        result.MensajesDetalle.Add($"Fila {row}: Error de base de datos ({exRow.Message}).");
                    }
                }

                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.MensajesDetalle.Add($"Error general al procesar archivo Excel: {ex.Message}");
                return result;
            }
        }

        #endregion

        #region Motor de Segmentación Comercial Dinámica (Filtros 3D)

        public static List<SegmentacionItemDTO> EjecutarSegmentacion3D(SegmentacionFiltroDTO filtro)
        {
            var list = new List<SegmentacionItemDTO>();
            filtro ??= new SegmentacionFiltroDTO();

            using var conn = new SqlConnection(GetConnectionString());
            conn.Open();

            // Combinar Leads calificados y Clientes comerciales con su historial de visitas Moodboard y facturación
            string sql = @"
                SELECT 
                    'LEAD' AS tipo_registro,
                    l.lead_id AS registro_id,
                    l.num_documento,
                    ISNULL(l.razon_social, ISNULL(l.nombres + ' ' + l.apellidos, 'Sin Nombre')) AS contacto,
                    l.celular,
                    l.correo,
                    l.linea_negocio,
                    l.rubro_perfil,
                    l.canal_origen,
                    l.codigo_campana,
                    ISNULL(l.direccion, '') AS ubicacion,
                    (SELECT COUNT(*) FROM dbo.mk_visita_guiada v WHERE v.lead_id = l.lead_id AND v.estado = 'A') AS total_visitas,
                    l.total_facturado,
                    l.fecha_ultima_compra,
                    l.estado_lead AS estado_interaccion
                FROM dbo.mk_lead l
                WHERE l.estado = 'A'";

            var pars = new List<SqlParameter>();

            // Dimensión 2: Perfil y Rubro
            if (!string.IsNullOrWhiteSpace(filtro.LineaNegocio) && filtro.LineaNegocio != "TODOS")
            {
                sql += " AND l.linea_negocio = @linea";
                pars.Add(new SqlParameter("@linea", filtro.LineaNegocio));
            }
            if (!string.IsNullOrWhiteSpace(filtro.RubroPerfil) && filtro.RubroPerfil != "TODOS")
            {
                sql += " AND l.rubro_perfil = @rubro";
                pars.Add(new SqlParameter("@rubro", filtro.RubroPerfil));
            }
            if (!string.IsNullOrWhiteSpace(filtro.Distrito) && filtro.Distrito != "TODOS")
            {
                sql += " AND l.direccion LIKE @distrito";
                pars.Add(new SqlParameter("@distrito", "%" + filtro.Distrito.Trim() + "%"));
            }

            // Dimensión 1: Comportamiento de Compra
            if (filtro.ComportamientoCompra == "CON_COMPRAS")
            {
                sql += " AND l.total_facturado > 0";
            }
            else if (filtro.ComportamientoCompra == "SIN_COMPRAS")
            {
                sql += " AND l.total_facturado = 0";
            }
            else if (filtro.ComportamientoCompra == "INACTIVOS_60_DIAS")
            {
                sql += " AND (l.fecha_ultima_compra IS NULL OR l.fecha_ultima_compra < DATEADD(DAY, -60, GETDATE()))";
            }
            else if (filtro.ComportamientoCompra == "INACTIVOS_90_DIAS")
            {
                sql += " AND (l.fecha_ultima_compra IS NULL OR l.fecha_ultima_compra < DATEADD(DAY, -90, GETDATE()))";
            }

            if (filtro.MontoMinimoCompra.HasValue && filtro.MontoMinimoCompra.Value > 0)
            {
                sql += " AND l.total_facturado >= @montoMin";
                pars.Add(new SqlParameter("@montoMin", filtro.MontoMinimoCompra.Value));
            }

            // Dimensión 3: Interacción y Embudo Moodboard
            if (filtro.InteraccionMoodboard == "VISITO_MOODBOARD")
            {
                sql += " AND EXISTS (SELECT 1 FROM dbo.mk_visita_guiada v WHERE v.lead_id = l.lead_id AND v.estado_operativo = 'REALIZADA')";
            }
            else if (filtro.InteraccionMoodboard == "SIN_COTIZAR")
            {
                sql += " AND EXISTS (SELECT 1 FROM dbo.mk_visita_guiada v WHERE v.lead_id = l.lead_id AND v.estado_comercial = 'SIN_COTIZAR')";
            }
            else if (filtro.InteraccionMoodboard == "COTIZACION_PENDIENTE")
            {
                sql += " AND EXISTS (SELECT 1 FROM dbo.mk_visita_guiada v WHERE v.lead_id = l.lead_id AND v.estado_comercial = 'COTIZACION_ENVIADA')";
            }

            if (!string.IsNullOrWhiteSpace(filtro.CanalOrigen) && filtro.CanalOrigen != "TODOS")
            {
                sql += " AND l.canal_origen = @canal";
                pars.Add(new SqlParameter("@canal", filtro.CanalOrigen));
            }

            if (!string.IsNullOrWhiteSpace(filtro.CodigoCampana))
            {
                sql += " AND l.codigo_campana LIKE @campana";
                pars.Add(new SqlParameter("@campana", "%" + filtro.CodigoCampana.Trim() + "%"));
            }

            sql += " ORDER BY l.total_facturado DESC, l.lead_id DESC";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddRange(pars.ToArray());

            using var dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                list.Add(new SegmentacionItemDTO
                {
                    TipoRegistro = dr["tipo_registro"]?.ToString(),
                    RegistroId = Convert.ToInt32(dr["registro_id"]),
                    Documento = dr["num_documento"]?.ToString(),
                    NombreOContacto = dr["contacto"]?.ToString(),
                    Celular = dr["celular"]?.ToString(),
                    Correo = dr["correo"]?.ToString(),
                    LineaNegocio = dr["linea_negocio"]?.ToString(),
                    RubroPerfil = dr["rubro_perfil"]?.ToString(),
                    CanalOrigen = dr["canal_origen"]?.ToString(),
                    Campana = dr["codigo_campana"]?.ToString(),
                    Ubicacion = dr["ubicacion"]?.ToString(),
                    TotalVisitasMoodboard = Convert.ToInt32(dr["total_visitas"]),
                    TotalFacturado = Convert.ToDecimal(dr["total_facturado"]),
                    UltimaCompra = dr["fecha_ultima_compra"] != DBNull.Value ? Convert.ToDateTime(dr["fecha_ultima_compra"]) : (DateTime?)null,
                    EstadoInteraccion = dr["estado_interaccion"]?.ToString()
                });
            }

            return list;
        }

        public static byte[] ExportarSegmentacionAExcel(List<SegmentacionItemDTO> items, string tituloSegmento)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("Audiencia_Segmentada");

            // Título
            ws.Cells["A1:L1"].Merge = true;
            ws.Cells["A1"].Value = "ERP-ARCO · REPORTE DE SEGMENTACIÓN COMERCIAL Y CAMPAÑAS";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells["A1"].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(13, 110, 253));
            ws.Cells["A1"].Style.Font.Color.SetColor(System.Drawing.Color.White);
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells["A2:L2"].Merge = true;
            ws.Cells["A2"].Value = $"Filtro aplicado: {tituloSegmento} | Fecha de generación: {DateTime.Now:dd/MM/yyyy HH:mm} | Total Contactos: {items?.Count ?? 0}";
            ws.Cells["A2"].Style.Font.Italic = true;
            ws.Cells["A2"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Encabezados
            string[] headers = new[]
            {
                "N°", "Tipo", "RUC / DNI", "Razón Social / Contacto",
                "Celular (WhatsApp)", "Correo Electrónico", "Línea de Negocio",
                "Perfil / Rubro", "Canal de Captación", "Campaña",
                "Visitas Moodboard", "Facturación Acumulada (S/)", "Última Compra", "Estado"
            };

            for (int col = 1; col <= headers.Length; col++)
            {
                ws.Cells[4, col].Value = headers[col - 1];
                ws.Cells[4, col].Style.Font.Bold = true;
                ws.Cells[4, col].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[4, col].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(240, 244, 248));
                ws.Cells[4, col].Style.Border.BorderAround(ExcelBorderStyle.Thin, System.Drawing.Color.LightGray);
            }

            int row = 5;
            if (items != null)
            {
                int nro = 1;
                foreach (var it in items)
                {
                    ws.Cells[row, 1].Value = nro++;
                    ws.Cells[row, 2].Value = it.TipoRegistro;
                    ws.Cells[row, 3].Value = it.Documento;
                    ws.Cells[row, 4].Value = it.NombreOContacto;
                    ws.Cells[row, 5].Value = it.Celular;
                    ws.Cells[row, 6].Value = it.Correo;
                    ws.Cells[row, 7].Value = it.LineaNegocio;
                    ws.Cells[row, 8].Value = it.RubroPerfil;
                    ws.Cells[row, 9].Value = it.CanalOrigen;
                    ws.Cells[row, 10].Value = it.Campana;
                    ws.Cells[row, 11].Value = it.TotalVisitasMoodboard;
                    ws.Cells[row, 12].Value = it.TotalFacturado;
                    ws.Cells[row, 12].Style.Numberformat.Format = "S/ #,##0.00";
                    ws.Cells[row, 13].Value = it.UltimaCompra.HasValue ? it.UltimaCompra.Value.ToString("dd/MM/yyyy") : "Sin compra";
                    ws.Cells[row, 14].Value = it.EstadoInteraccion;

                    row++;
                }
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();
            return package.GetAsByteArray();
        }

        #endregion

        #region Helpers de Búsqueda y Autocompletado

        public static List<object> BuscarLeadsOClientes(string connStr, string term)
        {
            var list = new List<object>();
            if (string.IsNullOrWhiteSpace(term)) return list;

            using var conn = new SqlConnection(connStr);
            conn.Open();

            // Buscar en Leads y en Proveedores
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT TOP 10 
                    'LEAD' AS origen,
                    lead_id AS id,
                    num_documento AS documento,
                    ISNULL(razon_social, ISNULL(nombres + ' ' + apellidos, 'Lead')) AS nombre,
                    celular,
                    correo
                FROM dbo.mk_lead
                WHERE estado = 'A'
                  AND (num_documento LIKE @q OR razon_social LIKE @q OR nombres LIKE @q OR apellidos LIKE @q OR celular LIKE @q)
                UNION ALL
                SELECT TOP 10
                    'CLIENTE' AS origen,
                    proveedor_id AS id,
                    num_doc_iden AS documento,
                    razon_social AS nombre,
                    telefono AS celular,
                    email AS correo
                FROM dbo.proveedor
                WHERE estado = 'A'
                  AND (num_doc_iden LIKE @q OR razon_social LIKE @q OR telefono LIKE @q)
                ORDER BY nombre";
            cmd.Parameters.AddWithValue("@q", "%" + term.Trim() + "%");

            using var dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                list.Add(new
                {
                    origen = dr["origen"]?.ToString(),
                    id = Convert.ToInt32(dr["id"]),
                    documento = dr["documento"]?.ToString(),
                    nombre = dr["nombre"]?.ToString(),
                    celular = dr["celular"]?.ToString(),
                    correo = dr["correo"]?.ToString()
                });
            }

            return list;
        }

        public static List<AsesorVentaDTO> ObtenerAsesoresVenta(string connStr)
        {
            var list = new List<AsesorVentaDTO>();
            using var conn = new SqlConnection(connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT u.usuario_id, u.nombre_completo, u.usuario_logon
                FROM dbo.usuario u
                WHERE u.estado = 'A'
                ORDER BY u.nombre_completo";

            using var dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                list.Add(new AsesorVentaDTO
                {
                    UsuarioId = Convert.ToInt32(dr["usuario_id"]),
                    NombreCompleto = dr["nombre_completo"]?.ToString() ?? dr["usuario_logon"]?.ToString(),
                    UsuarioLogon = dr["usuario_logon"]?.ToString()
                });
            }
            return list;
        }

        public static (bool Success, string Mensaje) MarcarRecordatorioEnviado(string connStr, int visitaId, int usuarioId)
        {
            try
            {
                using var conn = new SqlConnection(connStr ?? GetConnectionString());
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    UPDATE dbo.mk_visita_guiada
                    SET recordatorio_enviado_fecha = GETDATE(),
                        recordatorio_enviado_por = @usuarioId
                    WHERE visita_id = @visitaId";
                cmd.Parameters.AddWithValue("@visitaId", visitaId);
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                int rows = cmd.ExecuteNonQuery();
                return (rows > 0, rows > 0 ? "Recordatorio registrado con éxito." : "Visita no encontrada.");
            }
            catch (Exception ex)
            {
                return (false, "Error al registrar recordatorio: " + ex.Message);
            }
        }

        public static (bool Success, string Mensaje, object Datos) ObtenerDatosRecordatorio(string connStr, int visitaId)
        {
            try
            {
                using var conn = new SqlConnection(connStr ?? GetConnectionString());
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
                    SELECT 
                        v.visita_id, v.codigo, v.nombre_contacto, v.celular, v.fecha_hora_visita,
                        v.tipo_recorrido, ISNULL(u.nombre_completo, 'Asesor Comercial') AS asesor_nombre,
                        ISNULL(es.nombre, 'Sede Central Arco') AS sede_nombre,
                        v.recordatorio_enviado_fecha
                    FROM dbo.mk_visita_guiada v
                    LEFT JOIN dbo.usuario u ON u.usuario_id = v.asesor_usuario_id
                    LEFT JOIN dbo.empresa_sede es ON es.empresa_sede_id = v.empresa_sede_id
                    WHERE v.visita_id = @visitaId";
                cmd.Parameters.AddWithValue("@visitaId", visitaId);

                using var dr = cmd.ExecuteReader();
                if (!dr.Read()) return (false, "Visita no encontrada.", null);

                string nombre = dr["nombre_contacto"]?.ToString()?.Trim() ?? "Estimado(a) Cliente";
                string celRaw = dr["celular"]?.ToString() ?? "";
                string cleanNum = Regex.Replace(celRaw, @"[^\d]", "");
                string waPhone = cleanNum.StartsWith("51") ? cleanNum : (cleanNum.Length == 9 ? "51" + cleanNum : cleanNum);
                DateTime fechaHora = dr["fecha_hora_visita"] != DBNull.Value ? Convert.ToDateTime(dr["fecha_hora_visita"]) : DateTime.Now;
                string fechaStr = fechaHora.ToString("dd/MM/yyyy");
                string horaStr = fechaHora.ToString("hh:mm tt");
                string asesor = dr["asesor_nombre"]?.ToString() ?? "Asesor Comercial";
                string sede = dr["sede_nombre"]?.ToString() ?? "Sede Central Arco";
                string tipoRec = dr["tipo_recorrido"]?.ToString() ?? "Moodboard & Showroom";

                string mensaje = $"¡Hola {nombre}! Te saludamos de *ARCO - Centro de Experiencia y Diseño* 🎨.\n\n" +
                                 $"Te recordamos tu cita de *Visita Guiada al Showroom Moodboard* programada para:\n" +
                                 $"📅 *Fecha:* {fechaStr}\n" +
                                 $"⏰ *Hora:* {horaStr}\n" +
                                 $"📍 *Sede:* {sede}\n" +
                                 $"👤 *Asesor Anfitrión:* {asesor}\n" +
                                 $"✨ *Recorrido:* {tipoRec}\n\n" +
                                 $"Podrás combinar en vivo tableros de melamina Pelíkano, Vesto y Masisa, tapacantos y perfiles. " +
                                 $"Si deseas confirmar o necesitas reprogramar, responde a este mensaje. ¡Te esperamos!";

                string urlWa = $"https://wa.me/{waPhone}?text={Uri.EscapeDataString(mensaje)}";

                var datos = new
                {
                    visitaId = Convert.ToInt32(dr["visita_id"]),
                    codigo = dr["codigo"]?.ToString(),
                    nombreContacto = nombre,
                    celular = celRaw,
                    waPhone = waPhone,
                    fechaStr = fechaStr,
                    horaStr = horaStr,
                    asesor = asesor,
                    sede = sede,
                    mensaje = mensaje,
                    whatsappUrl = urlWa,
                    yaEnviado = dr["recordatorio_enviado_fecha"] != DBNull.Value,
                    fechaEnviado = dr["recordatorio_enviado_fecha"] != DBNull.Value ? Convert.ToDateTime(dr["recordatorio_enviado_fecha"]).ToString("dd/MM/yyyy HH:mm") : null
                };

                return (true, "OK", datos);
            }
            catch (Exception ex)
            {
                return (false, "Error: " + ex.Message, null);
            }
        }

        public static DashboardMarketingViewModel ObtenerDashboardMarketingData(string connStr, int anio, int? sedeId)
        {
            var model = new DashboardMarketingViewModel
            {
                Anio = anio <= 0 ? DateTime.Today.Year : anio,
                SedeId = sedeId
            };

            using var conn = new SqlConnection(connStr ?? GetConnectionString());
            conn.Open();

            // Sedes disponibles
            using (var cmdS = conn.CreateCommand())
            {
                cmdS.CommandText = "SELECT empresa_sede_id, nombre FROM dbo.empresa_sede WHERE estado = 'A' ORDER BY nombre";
                using var r = cmdS.ExecuteReader();
                while (r.Read())
                {
                    model.SedesDisponibles.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value = r["empresa_sede_id"].ToString(),
                        Text = r["nombre"].ToString(),
                        Selected = (sedeId.HasValue && sedeId.Value == Convert.ToInt32(r["empresa_sede_id"]))
                    });
                }
            }
            if (sedeId.HasValue && sedeId.Value > 0)
            {
                var match = model.SedesDisponibles.FirstOrDefault(s => s.Value == sedeId.Value.ToString());
                if (match != null) model.SedeNombre = match.Text;
            }

            // Años disponibles
            int currentYear = DateTime.Today.Year;
            for (int y = currentYear; y >= 2024; y--) model.AniosDisponibles.Add(y);

            // 1. KPIs de Leads
            using (var cmdLeads = conn.CreateCommand())
            {
                string whereLeads = "WHERE estado = 'A' AND YEAR(fecha_creacion) = @anio";
                if (sedeId.HasValue && sedeId.Value > 0) whereLeads += " AND empresa_sede_id = @sedeId";

                cmdLeads.CommandText = $@"
                    SELECT 
                        COUNT(*) AS TotalLeads,
                        SUM(CASE WHEN estado_lead = 'NUEVO' THEN 1 ELSE 0 END) AS Nuevos,
                        SUM(CASE WHEN estado_lead IN ('CALIFICADO', 'COTIZANDO', 'CONVERTIDO_CLIENTE') THEN 1 ELSE 0 END) AS Calificados
                    FROM dbo.mk_lead {whereLeads}";
                cmdLeads.Parameters.AddWithValue("@anio", model.Anio);
                if (sedeId.HasValue && sedeId.Value > 0) cmdLeads.Parameters.AddWithValue("@sedeId", sedeId.Value);

                using var dr = cmdLeads.ExecuteReader();
                if (dr.Read())
                {
                    model.TotalLeads = dr["TotalLeads"] != DBNull.Value ? Convert.ToInt32(dr["TotalLeads"]) : 0;
                    model.TotalLeadsNuevos = dr["Nuevos"] != DBNull.Value ? Convert.ToInt32(dr["Nuevos"]) : 0;
                    model.TotalLeadsCalificados = dr["Calificados"] != DBNull.Value ? Convert.ToInt32(dr["Calificados"]) : 0;
                    model.TasaCalificacionLeads = model.TotalLeads > 0 ? Math.Round((double)model.TotalLeadsCalificados / model.TotalLeads * 100, 1) : 0;
                }
            }

            // 2. KPIs y Funnel de Visitas Moodboard
            using (var cmdVis = conn.CreateCommand())
            {
                string whereVis = "WHERE estado = 'A' AND YEAR(fecha_hora_visita) = @anio";
                if (sedeId.HasValue && sedeId.Value > 0) whereVis += " AND empresa_sede_id = @sedeId";

                cmdVis.CommandText = $@"
                    SELECT 
                        COUNT(*) AS TotalVisitas,
                        SUM(CASE WHEN estado_operativo = 'AGENDADA' THEN 1 ELSE 0 END) AS Agendadas,
                        SUM(CASE WHEN estado_operativo = 'REALIZADA' THEN 1 ELSE 0 END) AS Realizadas,
                        SUM(CASE WHEN estado_comercial IN ('COTIZACION_ENVIADA', 'GANADA_FACTURADA') THEN 1 ELSE 0 END) AS Cotizadas,
                        SUM(CASE WHEN estado_comercial = 'GANADA_FACTURADA' THEN 1 ELSE 0 END) AS Ganadas,
                        ISNULL(SUM(monto_facturado), 0) AS FacturadoTotal
                    FROM dbo.mk_visita_guiada {whereVis}";
                cmdVis.Parameters.AddWithValue("@anio", model.Anio);
                if (sedeId.HasValue && sedeId.Value > 0) cmdVis.Parameters.AddWithValue("@sedeId", sedeId.Value);

                using var dr = cmdVis.ExecuteReader();
                if (dr.Read())
                {
                    model.TotalVisitasAgendadas = dr["Agendadas"] != DBNull.Value ? Convert.ToInt32(dr["Agendadas"]) : 0;
                    model.TotalVisitasRealizadas = dr["Realizadas"] != DBNull.Value ? Convert.ToInt32(dr["Realizadas"]) : 0;
                    model.TotalVisitasGanadas = dr["Ganadas"] != DBNull.Value ? Convert.ToInt32(dr["Ganadas"]) : 0;
                    model.MontoTotalFacturado = dr["FacturadoTotal"] != DBNull.Value ? Convert.ToDecimal(dr["FacturadoTotal"]) : 0;
                    model.TasaConversionMoodboard = model.TotalVisitasRealizadas > 0 
                        ? Math.Round((double)model.TotalVisitasGanadas / model.TotalVisitasRealizadas * 100, 1) : 0;

                    model.FunnelAgendadas = model.TotalVisitasAgendadas + model.TotalVisitasRealizadas;
                    model.FunnelRealizadas = model.TotalVisitasRealizadas;
                    model.FunnelCotizadas = dr["Cotizadas"] != DBNull.Value ? Convert.ToInt32(dr["Cotizadas"]) : 0;
                    model.FunnelGanadas = model.TotalVisitasGanadas;
                }
            }

            // 3. Inversión en Catálogos y Fidelización
            using (var cmdCat = conn.CreateCommand())
            {
                string whereCat = "WHERE ec.estado = 'A' AND ec.estado_entrega_id = 1 AND YEAR(ec.fecha_entrega) = @anio";
                if (sedeId.HasValue && sedeId.Value > 0) whereCat += " AND ec.empresa_sede_id = @sedeId";

                cmdCat.CommandText = $@"
                    SELECT 
                        ISNULL(SUM(CASE WHEN MONTH(ec.fecha_entrega) = MONTH(GETDATE()) THEN ecd.cantidad * 35.00 ELSE 0 END), 0) AS InversionMes,
                        ISNULL(SUM(ecd.cantidad * 35.00), 0) AS InversionAnual,
                        ISNULL(SUM(ecd.cantidad), 0) AS TotalCatalogos
                    FROM dbo.entrega_catalogo ec
                    INNER JOIN dbo.entrega_catalogo_detalle ecd ON ecd.entrega_catalogo_id = ec.entrega_catalogo_id AND ecd.estado = 'A'
                    {whereCat}";
                cmdCat.Parameters.AddWithValue("@anio", model.Anio);
                if (sedeId.HasValue && sedeId.Value > 0) cmdCat.Parameters.AddWithValue("@sedeId", sedeId.Value);

                using var dr = cmdCat.ExecuteReader();
                if (dr.Read())
                {
                    model.InversionCatalogosMes = dr["InversionMes"] != DBNull.Value ? Convert.ToDecimal(dr["InversionMes"]) : 0;
                    model.InversionCatalogosAnual = dr["InversionAnual"] != DBNull.Value ? Convert.ToDecimal(dr["InversionAnual"]) : 0;
                    model.TotalCatalogosEntregadosAnual = dr["TotalCatalogos"] != DBNull.Value ? Convert.ToInt32(dr["TotalCatalogos"]) : 0;
                }
            }

            // 4. Gráfico 2: Evolución Mensual de Leads por Canal
            var mesesNombres = new[] { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Set", "Oct", "Nov", "Dic" };
            model.MesesLabelsJson = System.Text.Json.JsonSerializer.Serialize(mesesNombres);

            var canalesLista = new[] { "Visita Moodboard", "WhatsApp Web / Redes", "Formulario Capacitación", "Prospección", "Showroom / Tienda" };
            var seriesDict = new Dictionary<string, int[]>();
            foreach (var canal in canalesLista) seriesDict[canal] = new int[12];

            using (var cmdMes = conn.CreateCommand())
            {
                string whereMes = "WHERE estado = 'A' AND YEAR(fecha_creacion) = @anio";
                if (sedeId.HasValue && sedeId.Value > 0) whereMes += " AND empresa_sede_id = @sedeId";

                cmdMes.CommandText = $@"
                    SELECT MONTH(fecha_creacion) AS Mes, ISNULL(canal_origen, 'Otros') AS Canal, COUNT(*) AS Cantidad
                    FROM dbo.mk_lead {whereMes}
                    GROUP BY MONTH(fecha_creacion), canal_origen";
                cmdMes.Parameters.AddWithValue("@anio", model.Anio);
                if (sedeId.HasValue && sedeId.Value > 0) cmdMes.Parameters.AddWithValue("@sedeId", sedeId.Value);

                using var dr = cmdMes.ExecuteReader();
                while (dr.Read())
                {
                    int m = Convert.ToInt32(dr["Mes"]);
                    string c = dr["Canal"]?.ToString() ?? "Otros";
                    int qty = Convert.ToInt32(dr["Cantidad"]);
                    if (m >= 1 && m <= 12)
                    {
                        if (!seriesDict.ContainsKey(c)) seriesDict[c] = new int[12];
                        seriesDict[c][m - 1] = qty;
                    }
                }
            }

            var colors = new[] { "#3c8dbc", "#28a745", "#ffc107", "#17a2b8", "#6f42c1", "#fd7e14" };
            int colIdx = 0;
            var datasets = new List<object>();
            foreach (var kvp in seriesDict)
            {
                if (kvp.Value.All(v => v == 0)) continue;
                string col = colors[colIdx % colors.Length];
                colIdx++;
                datasets.Add(new
                {
                    label = kvp.Key,
                    data = kvp.Value,
                    backgroundColor = col,
                    borderColor = col,
                    borderWidth = 1
                });
            }
            model.LeadsCanalesSeriesJson = System.Text.Json.JsonSerializer.Serialize(datasets);

            // 5. Gráfico 3: Distribución por Marca de Catálogos
            var marcasLabels = new List<string>();
            var marcasValores = new List<int>();
            using (var cmdMarcas = conn.CreateCommand())
            {
                cmdMarcas.CommandText = @"
                    SELECT 
                        CASE 
                            WHEN p.descripcion LIKE '%PELIKANO%' OR p.descripcion LIKE '%PELÍKANO%' THEN 'Pelíkano'
                            WHEN p.descripcion LIKE '%VESTO%' THEN 'Vesto'
                            WHEN p.descripcion LIKE '%MASISA%' THEN 'Masisa'
                            ELSE 'Otros'
                        END AS Marca,
                        ISNULL(SUM(ecd.cantidad), 0) AS TotalEntregado
                    FROM dbo.entrega_catalogo_detalle ecd
                    INNER JOIN dbo.entrega_catalogo ec ON ec.entrega_catalogo_id = ecd.entrega_catalogo_id
                    INNER JOIN dbo.producto p ON p.producto_id = ecd.producto_id
                    WHERE ec.estado = 'A' AND ec.estado_entrega_id = 1
                    GROUP BY CASE 
                            WHEN p.descripcion LIKE '%PELIKANO%' OR p.descripcion LIKE '%PELÍKANO%' THEN 'Pelíkano'
                            WHEN p.descripcion LIKE '%VESTO%' THEN 'Vesto'
                            WHEN p.descripcion LIKE '%MASISA%' THEN 'Masisa'
                            ELSE 'Otros'
                        END";
                using var dr = cmdMarcas.ExecuteReader();
                while (dr.Read())
                {
                    marcasLabels.Add(dr["Marca"].ToString());
                    marcasValores.Add(Convert.ToInt32(dr["TotalEntregado"]));
                }
            }
            if (marcasLabels.Count == 0)
            {
                marcasLabels.AddRange(new[] { "Pelíkano", "Vesto", "Masisa" });
                marcasValores.AddRange(new[] { 0, 0, 0 });
            }
            model.MarcasLabelsJson = System.Text.Json.JsonSerializer.Serialize(marcasLabels);
            model.MarcasValoresJson = System.Text.Json.JsonSerializer.Serialize(marcasValores);

            // 6. Gráfico 4: Top Asesores Showroom
            using (var cmdTop = conn.CreateCommand())
            {
                cmdTop.CommandText = @"
                    SELECT TOP 8
                        v.asesor_usuario_id,
                        ISNULL(u.nombre_completo, 'Asesor Sin Asignar') AS AsesorNombre,
                        COUNT(*) AS VisitasAtendidas,
                        SUM(CASE WHEN v.estado_comercial IN ('COTIZACION_ENVIADA', 'GANADA_FACTURADA') THEN 1 ELSE 0 END) AS Cotizaciones,
                        SUM(CASE WHEN v.estado_comercial = 'GANADA_FACTURADA' THEN 1 ELSE 0 END) AS VentasCerradas,
                        ISNULL(SUM(v.monto_facturado), 0) AS MontoFacturado
                    FROM dbo.mk_visita_guiada v
                    LEFT JOIN dbo.usuario u ON u.usuario_id = v.asesor_usuario_id
                    WHERE v.estado = 'A' AND v.estado_operativo = 'REALIZADA'
                    GROUP BY v.asesor_usuario_id, u.nombre_completo
                    ORDER BY VisitasAtendidas DESC";

                using var dr = cmdTop.ExecuteReader();
                while (dr.Read())
                {
                    model.TopAsesores.Add(new DashboardAsesorRendimientoDTO
                    {
                        AsesorId = dr["asesor_usuario_id"] != DBNull.Value ? Convert.ToInt32(dr["asesor_usuario_id"]) : 0,
                        AsesorNombre = dr["AsesorNombre"]?.ToString() ?? "Sin asignar",
                        VisitasAtendidas = Convert.ToInt32(dr["VisitasAtendidas"]),
                        Cotizaciones = Convert.ToInt32(dr["Cotizaciones"]),
                        VentasCerradas = Convert.ToInt32(dr["VentasCerradas"]),
                        MontoFacturado = Convert.ToDecimal(dr["MontoFacturado"])
                    });
                }
            }

            return model;
        }

        #endregion
    }
}
