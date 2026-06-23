namespace SistemaConvenios.Helpers
{
    public static class DateTimeHelper
    {
        /// <summary>
        /// PostgreSQL (Npgsql) requiere Kind=Utc para timestamp with time zone.
        /// Los inputs type="date" del formulario llegan como Unspecified.
        /// </summary>
        public static DateTime ToUtc(DateTime value) =>
            value.Kind == DateTimeKind.Utc
                ? value
                : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        public static DateTime ToUtcDate(DateTime value) =>
            DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
    }
}
