using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Claims;
using ESD.ERP.Common;
using Microsoft.AspNetCore.Http;

namespace ESD.ERP.Web.Infrastructure
{
    public static class CopilotSecurityHelper
    {
        private static readonly ConcurrentDictionary<string, (bool TieneAcceso, DateTime Expiracion)> _cacheAcceso = new();

        /// <summary>
        /// Valida si el usuario actual tiene autorización para ver y utilizar a BOWIE (Asistente IA).
        /// Acceso exclusivo para usuarios activos con rol de Administrador activo (S0001, S0002 o 00020).
        /// </summary>
        public static bool UsuarioTieneAccesoBowie(int usuarioId, HttpContext context = null)
        {
            // Si usuarioId no viene informado, intentar resolverlo desde los claims del HttpContext
            if (usuarioId <= 0 && context?.User != null)
            {
                var idClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(idClaim) && int.TryParse(idClaim, out int uid))
                {
                    usuarioId = uid;
                }
            }

            string logon = context?.User?.Identity?.Name?.Trim() ?? string.Empty;

            // Si no hay ID ni logon y el usuario no está autenticado, no tiene acceso
            if (usuarioId <= 0 && string.IsNullOrEmpty(logon))
            {
                return false;
            }

            string cacheKey = usuarioId > 0 ? $"uid:{usuarioId}" : $"logon:{logon.ToLowerInvariant()}";

            // 1. Revisar cache en memoria (1 minuto de TTL para alto rendimiento)
            if (_cacheAcceso.TryGetValue(cacheKey, out var cached) && cached.Expiracion > DateTime.UtcNow)
            {
                return cached.TieneAcceso;
            }

            bool tieneAcceso = false;
            try
            {
                using (var conn = new SqlConnection(DatabaseConnectionHelper.GetConnectionString()))
                {
                    conn.Open();

                    // Obtener roles activos asignados al usuario activo cruzando usuario -> rol_usuario -> rol
                    // NOTA: dbo.rol_usuario contiene solo (rol_usuario_id, usuario_id, rol_id). El estado está en dbo.usuario y dbo.rol
                    var roles = new List<string>();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                            SELECT r.rol
                            FROM dbo.usuario u
                            INNER JOIN dbo.rol_usuario ru ON ru.usuario_id = u.usuario_id
                            INNER JOIN dbo.rol r ON r.rol_id = ru.rol_id
                            WHERE ((@uid > 0 AND u.usuario_id = @uid) OR (@uid <= 0 AND @logon <> '' AND u.usuario_logon = @logon))
                              AND (u.estado IS NULL OR u.estado = 'A')
                              AND (r.estado IS NULL OR r.estado = 'A')";
                        cmd.Parameters.AddWithValue("@uid", usuarioId);
                        cmd.Parameters.AddWithValue("@logon", logon ?? string.Empty);

                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string cod = dr["rol"]?.ToString()?.Trim();
                                if (!string.IsNullOrEmpty(cod)) roles.Add(cod);
                            }
                        }
                    }

                    // Regla estricta: solo roles oficiales de Administrador (SYS_ADMIN=S0001, LOCAL_ADMIN=S0002, TI=00020)
                    tieneAcceso = roles.Any(r =>
                        r.Equals(RolConstante.SYS_ADMIN, StringComparison.OrdinalIgnoreCase) ||
                        r.Equals(RolConstante.LOCAL_ADMIN, StringComparison.OrdinalIgnoreCase) ||
                        r.Equals(RolConstante.TI, StringComparison.OrdinalIgnoreCase));
                }
            }
            catch
            {
                // Fail-closed: ante cualquier error de conexión/consulta no otorgar acceso
                tieneAcceso = false;
            }

            _cacheAcceso[cacheKey] = (tieneAcceso, DateTime.UtcNow.AddMinutes(1));
            return tieneAcceso;
        }

        public static void InvalidarCache(int usuarioId = 0)
        {
            if (usuarioId > 0)
            {
                _cacheAcceso.TryRemove($"uid:{usuarioId}", out _);
                _cacheAcceso.TryRemove(usuarioId.ToString(), out _);
            }
            else
            {
                _cacheAcceso.Clear();
            }
        }
    }
}
