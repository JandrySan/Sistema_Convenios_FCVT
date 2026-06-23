using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SistemaConvenios.Models;

namespace SistemaConvenios.Data
{
    public class ApplicationDbContext : IdentityDbContext<Usuario>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<TipoConvenio> TiposConvenio { get; set; }
        public DbSet<Facultad> Facultades { get; set; }
        public DbSet<Carrera> Carreras { get; set; }
        public DbSet<Entidad> Entidades { get; set; }
        public DbSet<Convenio> Convenios { get; set; }
        public DbSet<ConvenioFacultad> ConvenioFacultades { get; set; }
        public DbSet<ConvenioCarrera> ConvenioCarreras { get; set; }
        public DbSet<HistorialEstado> HistorialEstados { get; set; }
        public DbSet<ArchivoConvenio> ArchivosConvenio { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Usuario>().ToTable("Usuarios");
            builder.Entity<IdentityRole>().ToTable("Roles");
            builder.Entity<IdentityUserRole<string>>().ToTable("UsuarioRoles");
            builder.Entity<IdentityUserClaim<string>>().ToTable("UsuarioClaims");
            builder.Entity<IdentityUserLogin<string>>().ToTable("UsuarioLogins");
            builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
            builder.Entity<IdentityUserToken<string>>().ToTable("UsuarioTokens");

            // Llaves compuestas
            builder.Entity<ConvenioFacultad>()
                .HasKey(cf => new { cf.ConvenioId, cf.FacultadId });

            builder.Entity<ConvenioCarrera>()
                .HasKey(cc => new { cc.ConvenioId, cc.CarreraId });

            // Relaciones ConvenioFacultad
            builder.Entity<ConvenioFacultad>()
                .HasOne(cf => cf.Convenio)
                .WithMany(c => c.ConvenioFacultades)
                .HasForeignKey(cf => cf.ConvenioId);

            builder.Entity<ConvenioFacultad>()
                .HasOne(cf => cf.Facultad)
                .WithMany(f => f.ConvenioFacultades)
                .HasForeignKey(cf => cf.FacultadId);

            // Relaciones ConvenioCarrera
            builder.Entity<ConvenioCarrera>()
                .HasOne(cc => cc.Convenio)
                .WithMany(c => c.ConvenioCarreras)
                .HasForeignKey(cc => cc.ConvenioId);

            builder.Entity<ConvenioCarrera>()
                .HasOne(cc => cc.Carrera)
                .WithMany(c => c.ConvenioCarreras)
                .HasForeignKey(cc => cc.CarreraId);

            // Seed
            builder.Entity<TipoConvenio>().HasData(
                new TipoConvenio { Id = 1, Nombre = "Marco", Descripcion = "Convenio marco general" },
                new TipoConvenio { Id = 2, Nombre = "Específico", Descripcion = "Convenio para actividades específicas" },
                new TipoConvenio { Id = 3, Nombre = "Internacional", Descripcion = "Convenio con instituciones extranjeras" },
                new TipoConvenio { Id = 4, Nombre = "Otro", Descripcion = "Otros tipos de convenio" }
            );

            builder.Entity<Facultad>().HasData(
                new Facultad { Id = 1, Nombre = "Facultad de Ciencias de la Vida y Tecnologías", Siglas = "FCVT", Activo = true }
            );

            builder.Entity<Carrera>().HasData(
                new Carrera { Id = 1, Nombre = "Ingeniería de Software", Siglas = "IS", FacultadId = 1, Activo = true },
                new Carrera { Id = 2, Nombre = "Ingeniería Ambiental", Siglas = "IA", FacultadId = 1, Activo = true },
                new Carrera { Id = 3, Nombre = "Medicina Veterinaria", Siglas = "MV", FacultadId = 1, Activo = true }
            );
        }
    }
}