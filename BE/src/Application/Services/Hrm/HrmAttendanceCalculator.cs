namespace OnePortal.Application.Services.Hrm;

public static class HrmAttendanceCalculator
{
    public static double DistanceMeters(double latitude, double longitude, double zoneLatitude, double zoneLongitude)
    {
        const double earthRadius = 6_371_008.8;
        const double radians = Math.PI / 180;
        var latitudeDelta = (zoneLatitude - latitude) * radians;
        var longitudeDelta = (zoneLongitude - longitude) * radians;
        var a = Math.Pow(Math.Sin(latitudeDelta / 2), 2)
            + Math.Cos(latitude * radians) * Math.Cos(zoneLatitude * radians) * Math.Pow(Math.Sin(longitudeDelta / 2), 2);
        return 2 * earthRadius * Math.Asin(Math.Sqrt(Math.Clamp(a, 0, 1)));
    }

    public static (DateTime Start, DateTime End) ShiftWindow(DateOnly date, TimeOnly start, TimeOnly end) =>
        (date.ToDateTime(start), (end <= start ? date.AddDays(1) : date).ToDateTime(end));

    public static decimal PaidDays(DateTime firstIn, DateTime lastOut, DateTime start, DateTime end, int breakMinutes, int graceMinutes)
    {
        var from = firstIn <= start.AddMinutes(graceMinutes) ? start : firstIn;
        var through = lastOut >= end.AddMinutes(-graceMinutes) ? end : lastOut;
        var standard = (decimal)(end - start).TotalMinutes - breakMinutes;
        var worked = Math.Max(0, (decimal)(through - from).TotalMinutes - breakMinutes);
        return standard > 0 ? Math.Round(Math.Clamp(worked / standard, 0, 1), 2, MidpointRounding.AwayFromZero) : 0;
    }

    public static bool IsWithinOvertimeLimit(decimal requested, decimal month, decimal year) =>
        requested > 0 && requested + month <= 40 && requested + year <= 200;
}
