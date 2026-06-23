namespace SistemaConvenios.Helpers
{
    /// <summary>
    /// Flujo real de un convenio en la FCVT:
    /// Borrador → En revisión → Aprobado → Vigente → Por vencer → Terminado
    /// </summary>
    public static class ConvenioEstados
    {
        public const string Borrador = "Borrador";
        public const string EnRevision = "En revisión";
        public const string Aprobado = "Aprobado";
        public const string Vigente = "Vigente";
        public const string PorVencer = "Por vencer";
        public const string Terminado = "Terminado";

        public static readonly string[] EnTramite = { Borrador, EnRevision, Aprobado };
        public static readonly string[] Activos = { Vigente, PorVencer };

        public static bool EsActivo(string estado) =>
            Activos.Contains(estado);

        public static bool EsEnTramite(string estado) =>
            EnTramite.Contains(estado);
    }
}
