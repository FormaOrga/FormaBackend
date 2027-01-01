namespace Forma.Application.DTOs.Hydration;

public class WaterIntakeResponse
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public double AmountMl { get; set; }
    public DateTime LoggedAt { get; set; }
}
