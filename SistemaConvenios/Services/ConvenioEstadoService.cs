using Microsoft.EntityFrameworkCore;
using SistemaConvenios.Data;
using SistemaConvenios.Helpers;
using SistemaConvenios.Models;

namespace SistemaConvenios.Services
{
    public class ConvenioEstadoService
    {
        private readonly ApplicationDbContext _db;

        public ConvenioEstadoService(ApplicationDbContext db)
        {
            _db = db;
        }

        /// <summary>
        /// Actualiza estados según fechas reales (uso diario).
        /// - Vigente/Por vencer vencido → Terminado
        /// - Vigente que vence en ≤30 días → Por vencer
        /// </summary>
        public async Task ActualizarEstadosPorFechaAsync()
        {
            var hoy = DateTime.UtcNow.Date;
            var cambios = false;

            var vencidos = await _db.Convenios
                .Where(c => ConvenioEstados.Activos.Contains(c.Estado) && c.FechaVencimiento.Date < hoy)
                .ToListAsync();

            foreach (var c in vencidos)
            {
                var anterior = c.Estado;
                c.Estado = ConvenioEstados.Terminado;
                c.FechaModificacion = DateTime.UtcNow;
                _db.HistorialEstados.Add(new HistorialEstado
                {
                    ConvenioId = c.Id,
                    EstadoAnterior = anterior,
                    EstadoNuevo = ConvenioEstados.Terminado,
                    Observacion = "Cambio automático por fecha de vencimiento",
                    FechaCambio = DateTime.UtcNow,
                    CambiadoPor = "Sistema"
                });
                cambios = true;
            }

            var proximosAVencer = await _db.Convenios
                .Where(c =>
                    c.Estado == ConvenioEstados.Vigente &&
                    c.FechaVencimiento.Date >= hoy &&
                    c.FechaVencimiento.Date <= hoy.AddDays(30))
                .ToListAsync();

            foreach (var c in proximosAVencer)
            {
                var anterior = c.Estado;
                c.Estado = ConvenioEstados.PorVencer;
                c.FechaModificacion = DateTime.UtcNow;
                _db.HistorialEstados.Add(new HistorialEstado
                {
                    ConvenioId = c.Id,
                    EstadoAnterior = anterior,
                    EstadoNuevo = ConvenioEstados.PorVencer,
                    Observacion = "Cambio automático: vence en 30 días o menos",
                    FechaCambio = DateTime.UtcNow,
                    CambiadoPor = "Sistema"
                });
                cambios = true;
            }

            if (cambios)
                await _db.SaveChangesAsync();
        }

        public async Task<DashboardMetricas> ObtenerMetricasAsync()
        {
            var hoy = DateTime.UtcNow.Date;
            var limite30 = hoy.AddDays(30);

            var query = _db.Convenios.AsQueryable();

            var vigentes = await query.CountAsync(c =>
                ConvenioEstados.Activos.Contains(c.Estado) &&
                c.FechaInicio.Date <= hoy &&
                c.FechaVencimiento.Date >= hoy);

            var porVencer30 = await query.CountAsync(c =>
                ConvenioEstados.Activos.Contains(c.Estado) &&
                c.FechaVencimiento.Date >= hoy &&
                c.FechaVencimiento.Date <= limite30);

            var enTramite = await query.CountAsync(c =>
                ConvenioEstados.EnTramite.Contains(c.Estado));

            var internacionales = await query.CountAsync(c =>
                c.TipoConvenio!.Nombre == "Internacional" &&
                ConvenioEstados.Activos.Contains(c.Estado) &&
                c.FechaInicio.Date <= hoy &&
                c.FechaVencimiento.Date >= hoy);

            return new DashboardMetricas
            {
                Vigentes = vigentes,
                PorVencer30 = porVencer30,
                EnTramite = enTramite,
                Internacionales = internacionales
            };
        }
    }

    public class DashboardMetricas
    {
        public int Vigentes { get; set; }
        public int PorVencer30 { get; set; }
        public int EnTramite { get; set; }
        public int Internacionales { get; set; }
    }
}
