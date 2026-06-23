using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaConvenios.Data;
using SistemaConvenios.Models;
using System.Text;

namespace SistemaConvenios.Controllers
{
    [Authorize]
    public class ConveniosController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ConveniosController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // GET /Convenios
        public async Task<IActionResult> Index(string? busqueda, string? estado, int? tipoId, int? facultadId, int? carreraId, string? tipoEntidad)
        {
            await ActualizarEstadosVencidos();

            var query = ConstruirConsultaConvenios(busqueda, estado, tipoId, facultadId, carreraId, tipoEntidad);

            CargarFiltrosIndex(busqueda, estado, tipoId, facultadId, carreraId, tipoEntidad);

            return View(await query.OrderByDescending(c => c.FechaCreacion).ToListAsync());
        }

        // GET /Convenios/ExportarCsv
        public async Task<IActionResult> ExportarCsv(string? busqueda, string? estado, int? tipoId, int? facultadId, int? carreraId, string? tipoEntidad)
        {
            await ActualizarEstadosVencidos();

            var convenios = await ConstruirConsultaConvenios(busqueda, estado, tipoId, facultadId, carreraId, tipoEntidad)
                .OrderBy(c => c.FechaVencimiento)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Numero,Entidad,RUC,TipoEntidad,TipoConvenio,Ambito,Facultades,Carreras,FechaInicio,FechaVencimiento,Estado,NumeroResolucion,Supervisor");

            foreach (var c in convenios)
            {
                var facultades = string.Join(" | ", c.ConvenioFacultades.Select(cf => cf.Facultad != null ? cf.Facultad.Siglas ?? cf.Facultad.Nombre : ""));
                var carreras = string.Join(" | ", c.ConvenioCarreras.Select(cc => cc.Carrera != null ? cc.Carrera.Nombre : ""));
                sb.AppendLine(string.Join(',', new[]
                {
                    Csv(c.Numero),
                    Csv(c.Entidad?.Nombre),
                    Csv(c.Entidad?.Ruc),
                    Csv(c.Entidad?.TipoEntidad),
                    Csv(c.TipoConvenio?.Nombre),
                    Csv(c.Ambito),
                    Csv(facultades),
                    Csv(carreras),
                    Csv(c.FechaInicio.ToString("yyyy-MM-dd")),
                    Csv(c.FechaVencimiento.ToString("yyyy-MM-dd")),
                    Csv(c.Estado),
                    Csv(c.NumeroResolucion),
                    Csv(c.Supervisor)
                }));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"convenios_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // GET /Convenios/Detalle/5
        public async Task<IActionResult> Detalle(int id)
        {
            var convenio = await _db.Convenios
                .Include(c => c.TipoConvenio)
                .Include(c => c.Entidad)
                .Include(c => c.Archivos)
                .Include(c => c.UsuarioCreador)
                .Include(c => c.ConvenioFacultades).ThenInclude(cf => cf.Facultad)
                .Include(c => c.ConvenioCarreras).ThenInclude(cc => cc.Carrera)
                .Include(c => c.Historial.OrderByDescending(h => h.FechaCambio))
                .FirstOrDefaultAsync(c => c.Id == id);

            if (convenio == null) return NotFound();
            return View(convenio);
        }

        // GET /Convenios/Crear
        public IActionResult Crear()
        {
            CargarSelectLists();
            return View(new Convenio
            {
                Numero = GenerarNumeroConvenio(),
                FechaInicio = DateTime.Today,
                FechaVencimiento = DateTime.Today.AddYears(2)
            });
        }

        // POST /Convenios/Crear
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Convenio convenio, int[]? FacultadIds, int[]? CarreraIds)
        {
            if (!ModelState.IsValid)
            {
                CargarSelectLists(convenio);
                ViewBag.FacultadesSeleccionadas = FacultadIds?.ToList() ?? new List<int>();
                ViewBag.CarrerasSeleccionadas = CarreraIds?.ToList() ?? new List<int>();
                return View(convenio);
            }

            convenio.FechaInicio = DateTime.SpecifyKind(convenio.FechaInicio, DateTimeKind.Utc);
            convenio.FechaVencimiento = DateTime.SpecifyKind(convenio.FechaVencimiento, DateTimeKind.Utc);
            convenio.FechaCreacion = DateTime.UtcNow;
            convenio.UsuarioCreadorId = _db.Users
                .FirstOrDefault(u => u.UserName == User.Identity!.Name)?.Id;

            _db.Convenios.Add(convenio);
            await _db.SaveChangesAsync();

            // Guardar facultades y carreras
            if (FacultadIds != null)
            {
                foreach (var fid in FacultadIds.Distinct())
                {
                    _db.ConvenioFacultades.Add(new ConvenioFacultad
                    {
                        ConvenioId = convenio.Id,
                        FacultadId = fid
                    });
                }
            }

            if (CarreraIds != null)
            {
                foreach (var cid in CarreraIds.Distinct())
                {
                    _db.ConvenioCarreras.Add(new ConvenioCarrera
                    {
                        ConvenioId = convenio.Id,
                        CarreraId = cid
                    });
                }
            }

            // Registrar en historial
            _db.HistorialEstados.Add(new HistorialEstado
            {
                ConvenioId = convenio.Id,
                EstadoAnterior = "",
                EstadoNuevo = convenio.Estado,
                Observacion = "Convenio creado",
                FechaCambio = DateTime.UtcNow,
                CambiadoPor = User.Identity?.Name
            });

            await _db.SaveChangesAsync();

            TempData["Exito"] = $"Convenio {convenio.Numero} creado correctamente.";
            return RedirectToAction(nameof(Detalle), new { id = convenio.Id });
        }

        // GET /Convenios/Editar/5
        public async Task<IActionResult> Editar(int id)
        {
            var convenio = await _db.Convenios
                .Include(c => c.ConvenioFacultades)
                .Include(c => c.ConvenioCarreras)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (convenio == null) return NotFound();

            CargarSelectLists(convenio);
            ViewBag.FacultadesSeleccionadas = convenio.ConvenioFacultades.Select(cf => cf.FacultadId).ToList();
            ViewBag.CarrerasSeleccionadas = convenio.ConvenioCarreras.Select(cc => cc.CarreraId).ToList();

            return View(convenio);
        }

        // POST /Convenios/Editar/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, Convenio convenio, int[]? FacultadIds, int[]? CarreraIds)
        {
            if (id != convenio.Id) return BadRequest();

            if (!ModelState.IsValid)
            {
                CargarSelectLists(convenio);
                ViewBag.FacultadesSeleccionadas = FacultadIds?.ToList() ?? new List<int>();
                ViewBag.CarrerasSeleccionadas = CarreraIds?.ToList() ?? new List<int>();
                return View(convenio);
            }

            var original = await _db.Convenios
                .Include(c => c.ConvenioFacultades)
                .Include(c => c.ConvenioCarreras)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (original == null) return NotFound();

            // Registrar cambio de estado en historial si cambió
            if (original.Estado != convenio.Estado)
            {
                _db.HistorialEstados.Add(new HistorialEstado
                {
                    ConvenioId = id,
                    EstadoAnterior = original.Estado,
                    EstadoNuevo = convenio.Estado,
                    FechaCambio = DateTime.UtcNow,
                    CambiadoPor = User.Identity?.Name
                });
            }

            // Actualizar campos
            original.TipoConvenioId = convenio.TipoConvenioId;
            original.EntidadId = convenio.EntidadId;
            original.Ambito = convenio.Ambito;
            original.Objeto = convenio.Objeto;
            original.FechaInicio = DateTime.SpecifyKind(convenio.FechaInicio, DateTimeKind.Utc);
            original.FechaVencimiento = DateTime.SpecifyKind(convenio.FechaVencimiento, DateTimeKind.Utc);
            original.Estado = convenio.Estado;
            original.NumeroResolucion = convenio.NumeroResolucion;
            original.Supervisor = convenio.Supervisor;
            original.RenovacionAutomatica = convenio.RenovacionAutomatica;
            original.Observaciones = convenio.Observaciones;
            original.FechaModificacion = DateTime.UtcNow;

            // Actualizar facultades
            _db.ConvenioFacultades.RemoveRange(original.ConvenioFacultades);
            if (FacultadIds != null)
{
                foreach (var fid in FacultadIds.Distinct())
                {
                    _db.ConvenioFacultades.Add(new ConvenioFacultad
                    {
                        ConvenioId = id,
                        FacultadId = fid
                    });
                }
            }
            // Actualizar carreras
            _db.ConvenioCarreras.RemoveRange(original.ConvenioCarreras);
            if (CarreraIds != null)
{
                foreach (var cid in CarreraIds.Distinct())
                {
                    _db.ConvenioCarreras.Add(new ConvenioCarrera
                    {
                        ConvenioId = id,
                        CarreraId = cid
                    });
                }
            }
            await _db.SaveChangesAsync();

            TempData["Exito"] = "Convenio actualizado correctamente.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        // POST /Convenios/CambiarEstado
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado, string? observacion)
        {
            var convenio = await _db.Convenios.FindAsync(id);
            if (convenio == null) return NotFound();

            var estadoAnterior = convenio.Estado;
            convenio.Estado = nuevoEstado;
            convenio.FechaModificacion = DateTime.UtcNow;

            _db.HistorialEstados.Add(new HistorialEstado
            {
                ConvenioId = id,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = nuevoEstado,
                Observacion = observacion,
                FechaCambio = DateTime.UtcNow,
                CambiadoPor = User.Identity?.Name
            });

            await _db.SaveChangesAsync();

            TempData["Exito"] = $"Estado cambiado a: {nuevoEstado}";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        // POST /Convenios/SubirArchivo
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SubirArchivo(SubirArchivoViewModel model)
        {
            if (model.Archivo == null || model.Archivo.Length == 0)
            {
                TempData["Error"] = "Selecciona un archivo PDF válido.";
                return RedirectToAction(nameof(Detalle), new { id = model.ConvenioId });
            }

            var extension = Path.GetExtension(model.Archivo.FileName).ToLowerInvariant();
            if (extension != ".pdf")
            {
                TempData["Error"] = "Solo se permiten archivos PDF.";
                return RedirectToAction(nameof(Detalle), new { id = model.ConvenioId });
            }

            if (model.Archivo.Length > 10 * 1024 * 1024)
            {
                TempData["Error"] = "El archivo no puede superar 10 MB.";
                return RedirectToAction(nameof(Detalle), new { id = model.ConvenioId });
            }

            var carpeta = Path.Combine(_env.WebRootPath, "archivos", "convenios", model.ConvenioId.ToString());
            Directory.CreateDirectory(carpeta);

            var nombreArchivo = $"{DateTime.Now:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}{extension}";
            var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                await model.Archivo.CopyToAsync(stream);

            _db.ArchivosConvenio.Add(new ArchivoConvenio
            {
                ConvenioId = model.ConvenioId,
                NombreOriginal = model.Archivo.FileName,
                RutaFisica = $"archivos/convenios/{model.ConvenioId}/{nombreArchivo}",
                TipoDocumento = model.TipoDocumento,
                Descripcion = model.Descripcion,
                TamanioBytes = model.Archivo.Length,
                FechaSubida = DateTime.UtcNow,
                SubidoPor = User.Identity?.Name
            });

            await _db.SaveChangesAsync();

            TempData["Exito"] = $"Archivo '{model.Archivo.FileName}' subido correctamente.";
            return RedirectToAction(nameof(Detalle), new { id = model.ConvenioId });
        }

        // GET /Convenios/DescargarArchivo/5
        public async Task<IActionResult> DescargarArchivo(int id)
        {
            var archivo = await _db.ArchivosConvenio.FindAsync(id);
            if (archivo == null) return NotFound();

            var rutaCompleta = Path.Combine(_env.WebRootPath, archivo.RutaFisica.Replace("/", Path.DirectorySeparatorChar.ToString()));
            if (!System.IO.File.Exists(rutaCompleta))
                return NotFound("Archivo no encontrado en el servidor.");

            var bytes = await System.IO.File.ReadAllBytesAsync(rutaCompleta);
            return File(bytes, "application/pdf", archivo.NombreOriginal);
        }

        // POST /Convenios/EliminarArchivo
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarArchivo(int id, int convenioId)
        {
            var archivo = await _db.ArchivosConvenio.FindAsync(id);
            if (archivo != null)
            {
                var rutaCompleta = Path.Combine(_env.WebRootPath, archivo.RutaFisica.Replace("/", Path.DirectorySeparatorChar.ToString()));
                if (System.IO.File.Exists(rutaCompleta))
                    System.IO.File.Delete(rutaCompleta);

                _db.ArchivosConvenio.Remove(archivo);
                await _db.SaveChangesAsync();
                TempData["Exito"] = "Archivo eliminado.";
            }
            return RedirectToAction(nameof(Detalle), new { id = convenioId });
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private IQueryable<Convenio> ConstruirConsultaConvenios(string? busqueda, string? estado, int? tipoId, int? facultadId, int? carreraId, string? tipoEntidad)
        {
            var query = _db.Convenios
                .Include(c => c.TipoConvenio)
                .Include(c => c.Entidad)
                .Include(c => c.ConvenioFacultades).ThenInclude(cf => cf.Facultad)
                .Include(c => c.ConvenioCarreras).ThenInclude(cc => cc.Carrera)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
                query = query.Where(c =>
                    c.Numero.Contains(busqueda) ||
                    c.Entidad!.Nombre.Contains(busqueda) ||
                    c.Objeto.Contains(busqueda));

            if (!string.IsNullOrWhiteSpace(estado))
                query = query.Where(c => c.Estado == estado);

            if (tipoId.HasValue)
                query = query.Where(c => c.TipoConvenioId == tipoId.Value);

            if (facultadId.HasValue)
                query = query.Where(c => c.ConvenioFacultades.Any(cf => cf.FacultadId == facultadId.Value));

            if (carreraId.HasValue)
                query = query.Where(c => c.ConvenioCarreras.Any(cc => cc.CarreraId == carreraId.Value));

            if (!string.IsNullOrWhiteSpace(tipoEntidad))
                query = query.Where(c => c.Entidad!.TipoEntidad == tipoEntidad);

            return query;
        }

        private void CargarFiltrosIndex(string? busqueda, string? estado, int? tipoId, int? facultadId, int? carreraId, string? tipoEntidad)
        {
            ViewBag.Busqueda = busqueda;
            ViewBag.EstadoFiltro = estado;
            ViewBag.TipoFiltro = tipoId;
            ViewBag.FacultadFiltro = facultadId;
            ViewBag.CarreraFiltro = carreraId;
            ViewBag.TipoEntidadFiltro = tipoEntidad;
            ViewBag.TiposConvenio = new SelectList(_db.TiposConvenio, "Id", "Nombre", tipoId);
            ViewBag.Facultades = new SelectList(_db.Facultades.Where(f => f.Activo).OrderBy(f => f.Nombre), "Id", "Nombre", facultadId);
            ViewBag.Carreras = new SelectList(_db.Carreras.Where(c => c.Activo).OrderBy(c => c.Nombre), "Id", "Nombre", carreraId);
        }

        private string Csv(string? value)
        {
            value ??= string.Empty;
            value = value.Replace("\"", "\"\"");
            return $"\"{value}\"";
        }

        private void CargarSelectLists(Convenio? convenio = null)
        {
            ViewBag.TiposConvenio = new SelectList(
                _db.TiposConvenio.OrderBy(t => t.Nombre),
                "Id",
                "Nombre",
                convenio?.TipoConvenioId
            );

            ViewBag.Entidades = new SelectList(
                _db.Entidades.Where(e => e.Activo).OrderBy(e => e.Nombre),
                "Id",
                "Nombre",
                convenio?.EntidadId
            );

            ViewBag.Facultades = _db.Facultades
                .Where(f => f.Activo)
                .OrderBy(f => f.Nombre)
                .ToList();

            ViewBag.Carreras = _db.Carreras
                .Where(c => c.Activo)
                .Include(c => c.Facultad)
                .OrderBy(c => c.Nombre)
                .ToList();

            ViewBag.Ambitos = new SelectList(new[]
            {
                "Vinculación", "Prácticas", "Académico",
                "Investigativo", "Ayuda/Posgrado", "Congresos", "Otro"
            }, convenio?.Ambito);

            ViewBag.Estados = new SelectList(new[]
            {
                "Borrador", "En revisión", "Aprobado",
                "Vigente", "Por vencer", "Terminado"
            }, convenio?.Estado);
        }

        private string GenerarNumeroConvenio()
        {
            var año = DateTime.Now.Year;
            var ultimo = _db.Convenios
                .Where(c => c.Numero.StartsWith($"CV-{año}-"))
                .OrderByDescending(c => c.Numero)
                .FirstOrDefault();

            int siguiente = 1;
            if (ultimo != null)
            {
                var partes = ultimo.Numero.Split('-');
                if (partes.Length == 3 && int.TryParse(partes[2], out int num))
                    siguiente = num + 1;
            }
            return $"CV-{año}-{siguiente:D3}";
        }

        private async Task ActualizarEstadosVencidos()
        {
            var hoy = DateTime.UtcNow.Date;
            var vencidos = await _db.Convenios
                .Where(c => c.FechaVencimiento.Date < hoy &&
                            c.Estado != "Terminado" &&
                            c.Estado != "Borrador")
                .ToListAsync();

            foreach (var c in vencidos)
            {
                var estadoAnterior = c.Estado;
                c.Estado = "Terminado";
                c.FechaModificacion = DateTime.UtcNow;

                _db.HistorialEstados.Add(new HistorialEstado
                {
                    ConvenioId = c.Id,
                    EstadoAnterior = estadoAnterior,
                    EstadoNuevo = "Terminado",
                    Observacion = "Cambio automático por vencimiento de fecha",
                    FechaCambio = DateTime.UtcNow,
                    CambiadoPor = "Sistema"
                });
            }

            if (vencidos.Any())
                await _db.SaveChangesAsync();
        }
    }
}