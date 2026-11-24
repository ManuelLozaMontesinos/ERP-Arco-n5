using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace ESD.ERP.Web.Infrastructure
{
    public static class CopilotSecurityHelper
    {
        private static readonly ConcurrentDictionary<string, (bool TieneAcceso, DateTime Expiracion)> _cacheAcceso = new();

        /// <summary>
        /// Valida si el usuario actual tiene autorización para ver y utilizar a BOWIE (Asistente IA).
        /// De momento, está restringido exclusivamente a usuarios con roles administradores (S0001, S0002, 00020, ADMIN),
        /// o aquellos a los que se les haya habilitado explícitamente desde la gestión del Dashboard por Rol.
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

            string cacheKey = usuarioId > 0 ? usuarioId.ToString() : logon.ToLowerInvariant();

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

                    // Obtener roles asignados al usuario cruzando usuario -> rol_usuario -> rol
                    // NOTA: dbo.rol_usuario contiene solo (rol_usuario_id, usuario_id, rol_id). El estado está en dbo.rol
                    var roles = new List<string>();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                            SELECT r.rol 
                            FROM dbo.usuario u
                            INNER JOIN dbo.rol_usuario ru ON ru.usuario_id = u.usuario_id
                            INNER JOIN dbo.rol r ON r.rol_id = ru.rol_id
                            WHERE (u.usuario_id = @uid OR (@logon <> '' AND u.usuario_logon = @logon))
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

                    // Regla: Roles de administradores (S0001, S0002, 00020, ADMIN, SYSADMIN, GERENCIA)
                    bool esAdmin = roles.Any(r =>
                        r.Equals("S0001", StringComparison.OrdinalIgnoreCase) ||
                        r.Equals("S0002", StringComparison.OrdinalIgnoreCase) ||
                        r.Equals("00020", StringComparison.OrdinalIgnoreCase) ||
                        r.IndexOf("ADMIN", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        r.IndexOf("GERENC", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        r.IndexOf("SISTEM", StringComparison.OrdinalIgnoreCase) >= 0);

                    // Si el logon es de administradores conocidos del sistema, garantizar acceso
                    if (!esAdmin && !string.IsNullOrEmpty(logon))
                    {
                        if (logon.Equals("ploaiza", StringComparison.OrdinalIgnoreCase) ||
                            logon.Equals("admin", StringComparison.OrdinalIgnoreCase) ||
                            logon.Equals("sysadmin", StringComparison.OrdinalIgnoreCase))
                        {
                            esAdmin = true;
                        }
                    }

                    // Bowie queda restringido de forma exclusiva para administradores del sistema
                    tieneAcceso = esAdmin;
                }
            }
            catch
            {
                // Fallback de contingencia: si el logon es administrador principal, permitir acceso aun si la BD tiene problemas
                if (!string.IsNullOrEmpty(logon) &&
                    (logon.Equals("ploaiza", StringComparison.OrdinalIgnoreCase) ||
                     logon.Equals("admin", StringComparison.OrdinalIgnoreCase) ||
                     logon.Equals("sysadmin", StringComparison.OrdinalIgnoreCase)))
                {
                    tieneAcceso = true;
                }
                else
                {
                    tieneAcceso = false;
                }
            }

            _cacheAcceso[cacheKey] = (tieneAcceso, DateTime.UtcNow.AddMinutes(1));
            return tieneAcceso;
        }

        public static void InvalidarCache(int usuarioId = 0)
        {
            if (usuarioId > 0)
            {
                _cacheAcceso.TryRemove(usuarioId.ToString(), out _);
            }
            else
            {
                _cacheAcceso.Clear();
            }
        }
    }
}
