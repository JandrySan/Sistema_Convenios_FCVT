using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;

using Microsoft.EntityFrameworkCore;

using SistemaConvenios.Data;

using SistemaConvenios.Services;



namespace SistemaConvenios.Controllers

{

    [Authorize]

    public class HomeController : Controller

    {

        private readonly ApplicationDbContext _db;

        private readonly ConvenioEstadoService _estadoService;



        public HomeController(ApplicationDbContext db, ConvenioEstadoService estadoService)

        {

            _db = db;

            _estadoService = estadoService;

        }



        public async Task<IActionResult> Index()
        
        {
            await _estadoService.ActualizarEstadosPorFechaAsync();

            var metricas = await _estadoService.ObtenerMetricasAsync();

            ViewBag.TotalActivos = metricas.Vigentes;
            ViewBag.PorVencer30 = metricas.PorVencer30;
            ViewBag.EnTramite = metricas.EnTramite;
            ViewBag.Internacionales = metricas.Internacionales;

            var porTipo = await _db.Convenios
                .Include(c => c.TipoConvenio)
                .GroupBy(c => c.TipoConvenio!.Nombre)
                .Select(g => new
                {
                    Label = g.Key,
                    Total = g.Count()
                })
                .OrderByDescending(x => x.Total)
                .ToListAsync();

            ViewBag.ConveniosPorTipoLabels = porTipo.Select(x => x.Label).ToList();
            ViewBag.ConveniosPorTipoData = porTipo.Select(x => x.Total).ToList();

            var porCarrera = await _db.ConvenioCarreras
                .Include(cc => cc.Carrera)
                .GroupBy(cc => cc.Carrera!.Nombre)
                .Select(g => new
                {
                    Label = g.Key,
                    Total = g.Count()
                })
                .OrderByDescending(x => x.Total)
                .Take(6)
                .ToListAsync();

            ViewBag.ConveniosPorCarreraLabels = porCarrera.Select(x => x.Label).ToList();
            ViewBag.ConveniosPorCarreraData = porCarrera.Select(x => x.Total).ToList();

            var porEstado = await _db.Convenios
                .GroupBy(c => c.Estado)
                .Select(g => new
                {
                    Label = g.Key,
                    Total = g.Count()
                })
                .OrderByDescending(x => x.Total)
                .ToListAsync();

            ViewBag.ConveniosPorEstadoLabels = porEstado.Select(x => x.Label).ToList();
            ViewBag.ConveniosPorEstadoData = porEstado.Select(x => x.Total).ToList();

            var recientes = await _db.Convenios
                .Include(c => c.TipoConvenio)
                .Include(c => c.Entidad)
                .OrderByDescending(c => c.FechaCreacion)
                .Take(10)
                .ToListAsync();

            return View(recientes);
        }




        public IActionResult Privacy() => View();

    }

}