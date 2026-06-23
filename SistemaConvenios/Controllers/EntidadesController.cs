using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaConvenios.Data;
using SistemaConvenios.Models;

namespace SistemaConvenios.Controllers
{
    [Authorize]
    public class EntidadesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public EntidadesController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index(string? busqueda)
        {
            var query = _db.Entidades.AsQueryable();

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                busqueda = busqueda.Trim();

                query = query.Where(e =>
                    e.Nombre.Contains(busqueda) ||
                    (e.Ciudad != null && e.Ciudad.Contains(busqueda)) ||
                    e.Ruc.Contains(busqueda) ||
                    e.TipoEntidad.Contains(busqueda));
            }

            ViewBag.Busqueda = busqueda;

            return View(await query
                .OrderBy(e => e.Nombre)
                .ToListAsync());
        }

        public IActionResult Crear() => View(new Entidad());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(Entidad entidad)
        {
            NormalizarIdentificaciones(entidad);

            await ValidarRucUnico(entidad.Ruc, null);

            if (!ModelState.IsValid)
                return View(entidad);

            entidad.FechaCreacion = DateTime.UtcNow;

            _db.Entidades.Add(entidad);
            await _db.SaveChangesAsync();

            TempData["Exito"] = $"Entidad '{entidad.Nombre}' creada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, Entidad entidad)
        {
            if (id != entidad.Id) return BadRequest();

            NormalizarIdentificaciones(entidad);
            await ValidarRucUnico(entidad.Ruc, id);

            if (!ModelState.IsValid)
                return View(entidad);

            var entidadDb = await _db.Entidades.FindAsync(id);
            if (entidadDb == null) return NotFound();

            entidadDb.Nombre = entidad.Nombre;
            entidadDb.TipoEntidad = entidad.TipoEntidad;
            entidadDb.Ruc = entidad.Ruc;
            entidadDb.Direccion = entidad.Direccion;
            entidadDb.Ciudad = entidad.Ciudad;
            entidadDb.Pais = entidad.Pais;
            entidadDb.RepresentanteLegal = entidad.RepresentanteLegal;
            entidadDb.CedulaRepresentante = entidad.CedulaRepresentante;
            entidadDb.CargoRepresentante = entidad.CargoRepresentante;
            entidadDb.Email = entidad.Email;
            entidadDb.Telefono = entidad.Telefono;
            entidadDb.Activo = entidad.Activo;

            await _db.SaveChangesAsync();

            TempData["Exito"] = "Entidad actualizada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private void NormalizarIdentificaciones(Entidad entidad)
        {
            entidad.Nombre = entidad.Nombre?.Trim() ?? "";
            entidad.TipoEntidad = entidad.TipoEntidad?.Trim() ?? "";
            entidad.Ruc = entidad.Ruc?.Trim() ?? "";
            entidad.CedulaRepresentante = entidad.CedulaRepresentante?.Trim();
            entidad.CargoRepresentante = entidad.CargoRepresentante?.Trim();
            entidad.RepresentanteLegal = entidad.RepresentanteLegal?.Trim();
        }
        private async Task ValidarRucUnico(string ruc, int? entidadId)
        {
            if (string.IsNullOrWhiteSpace(ruc)) return;

            var existe = await _db.Entidades
                .AnyAsync(e => e.Ruc == ruc && (!entidadId.HasValue || e.Id != entidadId.Value));

            if (existe)
            {
                ModelState.AddModelError(nameof(Entidad.Ruc), "Ya existe una entidad registrada con este RUC o cédula.");
            }
        }
    }
}