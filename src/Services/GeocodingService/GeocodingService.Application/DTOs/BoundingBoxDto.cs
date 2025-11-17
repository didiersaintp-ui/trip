namespace GeocodingService.Application.DTOs;

public class BoundingBoxDto
{
    public double MinLongitude { get; set; }
    public double MinLatitude { get; set; }
    public double MaxLongitude { get; set; }
    public double MaxLatitude { get; set; }

    public double[] ToArray()
    {
        return new[] { MinLongitude, MinLatitude, MaxLongitude, MaxLatitude };
    }
}
