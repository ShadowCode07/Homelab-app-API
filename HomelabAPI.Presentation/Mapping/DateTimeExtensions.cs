namespace HomelabAPI.Presentation.Mapping
{
    // SQL Server's datetime2 does not store a time zone, so EF reads every DateTime back
    // with Kind = Unspecified and the JSON goes out without a "Z". Everything in this API
    // is stored in UTC, so the mappers mark it as UTC before it leaves the API.
    public static class DateTimeExtensions
    {
        public static DateTime AsUtc(this DateTime value)
            => DateTime.SpecifyKind(value, DateTimeKind.Utc);

        public static DateTime? AsUtc(this DateTime? value)
            => value?.AsUtc();
    }
}
