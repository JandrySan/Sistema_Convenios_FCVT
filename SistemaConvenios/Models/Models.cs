using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaConvenios.Models
{
    // ─── USUARIO (extiende Identity) ───────────────────────────────────────────
    public class Usuario : IdentityUser
    {
        [Required, StringLength(100)]
        [Display(Name = "Nombre completo")]
        public string NombreCompleto { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Cargo")]
        public string? Cargo { get; set; }

        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        // Relaciones
        public ICollection<Convenio> ConveniosAdministrados { get; set; } = new List<Convenio>();
    }

    // ─── TIPO DE CONVENIO ──────────────────────────────────────────────────────
    public class TipoConvenio
    {
        public int Id { get; set; }

        [Required, StringLength(80)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Descripcion { get; set; }

        // Relaciones
        public ICollection<Convenio> Convenios { get; set; } = new List<Convenio>();
    }

    // ─── FACULTAD ─────────────────────────────────────────────────────────────
    public class Facultad
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Siglas")]
        public string? Siglas { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<Carrera> Carreras { get; set; } = new List<Carrera>();
        public ICollection<ConvenioFacultad> ConvenioFacultades { get; set; } = new List<ConvenioFacultad>();
    }

    // ─── CARRERA ──────────────────────────────────────────────────────────────
    public class Carrera
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Siglas { get; set; }

        public int FacultadId { get; set; }
        public Facultad? Facultad { get; set; }

        public bool Activo { get; set; } = true;

        public ICollection<ConvenioCarrera> ConvenioCarreras { get; set; } = new List<ConvenioCarrera>();
    }

    // ─── ENTIDAD (institución contraparte) ─────────────────────────────────────
    public class Entidad
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "Nombre de la entidad")]
        public string Nombre { get; set; } = string.Empty;

        [Required, StringLength(50)]
        [Display(Name = "Tipo de entidad")]
        public string TipoEntidad { get; set; } = "Privada";
        // Valores: Pública, Privada, ONG, Persona Natural

        [Required(ErrorMessage = "El RUC o cédula es obligatorio")]
        [StringLength(13, MinimumLength = 10, ErrorMessage = "Debe tener 10 dígitos para cédula o 13 dígitos para RUC")]
        [RegularExpression(@"^(\d{10}|\d{13})$", ErrorMessage = "Ingrese solo números: 10 dígitos para cédula o 13 para RUC")]
        [Display(Name = "RUC / Cédula")]
        public string Ruc { get; set; } = string.Empty;

        [Required(ErrorMessage = "La dirección es obligatoria")]
        [StringLength(300)]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; } = string.Empty;

        [Required(ErrorMessage = "La ciudad es obligatoria")]
        [StringLength(100)]
        [Display(Name = "Ciudad")]
        public string Ciudad { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "País")]
        public string Pais { get; set; } = "Ecuador";

        [Required(ErrorMessage = "El representante legal es obligatorio")]
        [StringLength(150)]
        [Display(Name = "Representante legal")]
        public string RepresentanteLegal { get; set; } = string.Empty;

        [Required(ErrorMessage = "La cédula del representante es obligatoria")]
        [StringLength(10, MinimumLength = 10)]
        [RegularExpression(@"^\d{10}$",
            ErrorMessage = "La cédula debe tener exactamente 10 dígitos")]
        [Display(Name = "Cédula del representante")]
        public string CedulaRepresentante { get; set; } = string.Empty;

        [Required(ErrorMessage = "El cargo del representante es obligatorio")]
        [StringLength(100)]
        [Display(Name = "Cargo del representante")]
        public string CargoRepresentante { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio")]
        [StringLength(150)]
        [EmailAddress(ErrorMessage = "Ingrese un correo válido")]
        [Display(Name = "Correo de contacto")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio")]
        [StringLength(20)]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; } = string.Empty;

        public bool Activo { get; set; } = true;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

        // Relaciones
        public ICollection<Convenio> Convenios { get; set; } = new List<Convenio>();
    }

    // ─── CONVENIO ──────────────────────────────────────────────────────────────
    public class Convenio
    {
        public int Id { get; set; }

        [Required, StringLength(20)]
        [Display(Name = "Número de convenio")]
        public string Numero { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Tipo de convenio")]
        public int TipoConvenioId { get; set; }
        public TipoConvenio? TipoConvenio { get; set; }

        [Required]
        [Display(Name = "Entidad contraparte")]
        public int EntidadId { get; set; }
        public Entidad? Entidad { get; set; }

        [Required, StringLength(50)]
        [Display(Name = "Ámbito")]
        public string Ambito { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Objeto del convenio")]
        public string Objeto { get; set; } = string.Empty;

        [Required, DataType(DataType.Date)]
        [Display(Name = "Fecha de inicio")]
        public DateTime FechaInicio { get; set; }

        [Required, DataType(DataType.Date)]
        [Display(Name = "Fecha de vencimiento")]
        public DateTime FechaVencimiento { get; set; }

        [Required, StringLength(30)]
        [Display(Name = "Estado")]
        public string Estado { get; set; } = "Borrador";

        [Required(ErrorMessage = "El número de resolución es obligatorio")]
        [StringLength(100)]
        [Display(Name = "N° Resolución de aprobación")]
        public string NumeroResolucion { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Supervisor / Administrador")]
        public string? Supervisor { get; set; }

        public bool RenovacionAutomatica { get; set; } = false;

        [StringLength(500)]
        public string? Observaciones { get; set; }

        // Auditoría
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime? FechaModificacion { get; set; }

        [Display(Name = "Registrado por")]
        public string? UsuarioCreadorId { get; set; }
        public Usuario? UsuarioCreador { get; set; }

        // Relaciones
        public ICollection<ConvenioFacultad> ConvenioFacultades { get; set; } = new List<ConvenioFacultad>();
        public ICollection<ConvenioCarrera> ConvenioCarreras { get; set; } = new List<ConvenioCarrera>();
        public ICollection<HistorialEstado> Historial { get; set; } = new List<HistorialEstado>();
        public ICollection<ArchivoConvenio> Archivos { get; set; } = new List<ArchivoConvenio>();
    }

    // ─── CONVENIO-FACULTAD (muchos a muchos) ───────────────────────────────────
    public class ConvenioFacultad
    {
        public int ConvenioId { get; set; }
        public Convenio? Convenio { get; set; }

        public int FacultadId { get; set; }
        public Facultad? Facultad { get; set; }
    }

    // ─── CONVENIO-CARRERA (muchos a muchos) ────────────────────────────────────
    public class ConvenioCarrera
    {
        public int ConvenioId { get; set; }
        public Convenio? Convenio { get; set; }

        public int CarreraId { get; set; }
        public Carrera? Carrera { get; set; }
    }

    // ─── HISTORIAL DE ESTADOS ──────────────────────────────────────────────────
    public class HistorialEstado
    {
        public int Id { get; set; }

        public int ConvenioId { get; set; }
        public Convenio? Convenio { get; set; }

        [Required, StringLength(30)]
        public string EstadoAnterior { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string EstadoNuevo { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Observacion { get; set; }

        public DateTime FechaCambio { get; set; } = DateTime.UtcNow;

        [StringLength(200)]
        public string? CambiadoPor { get; set; }
    }

    // ─── ARCHIVO DEL CONVENIO (PDFs adjuntos) ──────────────────────────────────
    public class ArchivoConvenio
    {
        public int Id { get; set; }

        [Required]
        public int ConvenioId { get; set; }
        public Convenio? Convenio { get; set; }

        [Required, StringLength(200)]
        [Display(Name = "Nombre del archivo")]
        public string NombreOriginal { get; set; } = string.Empty;

        [Required, StringLength(300)]
        public string RutaFisica { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Tipo de documento")]
        public string TipoDocumento { get; set; } = "Convenio";

        [StringLength(300)]
        public string? Descripcion { get; set; }

        public long TamanioBytes { get; set; }
        public DateTime FechaSubida { get; set; } = DateTime.UtcNow;

        [StringLength(200)]
        public string? SubidoPor { get; set; }
    }

    // ─── VIEWMODELS ────────────────────────────────────────────────────────────

    public class LoginViewModel
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Correo inválido")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Recordarme")]
        public bool RememberMe { get; set; }
    }

    public class CambiarPasswordViewModel
    {
        [Required(ErrorMessage = "Campo obligatorio")]
        [DataType(DataType.Password)]
        [Display(Name = "Contraseña actual")]
        public string PasswordActual { get; set; } = string.Empty;

        [Required(ErrorMessage = "Campo obligatorio")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string NuevoPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Campo obligatorio")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar nueva contraseña")]
        [Compare("NuevoPassword", ErrorMessage = "Las contraseñas no coinciden")]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }

    public class SubirArchivoViewModel
    {
        [Required]
        public int ConvenioId { get; set; }

        [Required(ErrorMessage = "Selecciona un archivo PDF")]
        [Display(Name = "Archivo PDF")]
        public IFormFile? Archivo { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Tipo de documento")]
        public string TipoDocumento { get; set; } = "Convenio";

        [StringLength(300)]
        public string? Descripcion { get; set; }
    }

    public class OlvidePasswordViewModel
    
    {
        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress(ErrorMessage = "Correo inválido")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;
    }

    public class RestablecerPasswordViewModel
    {
        [Required]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio")]
        [EmailAddress]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Mínimo 8 caracteres")]
        [DataType(DataType.Password)]
        [Display(Name = "Nueva contraseña")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma la contraseña")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirmar contraseña")]
        [Compare("Password", ErrorMessage = "Las contraseñas no coinciden")]
        public string ConfirmarPassword { get; set; } = string.Empty;
    }
    public class ConvenioFormularioViewModel
    {
        public Convenio Convenio { get; set; } = new Convenio();

        [Display(Name = "Facultades beneficiarias")]
        public List<int> FacultadIds { get; set; } = new();

        [Display(Name = "Carreras beneficiarias")]
        public List<int> CarreraIds { get; set; } = new();

        public List<Facultad> Facultades { get; set; } = new();
        public List<Carrera> Carreras { get; set; } = new();
    }
}