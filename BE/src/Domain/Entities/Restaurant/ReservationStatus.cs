namespace OnePortal.Domain.Entities.Restaurant;

public enum ReservationStatus
{
    Pending = 0,
    Confirmed = 1,
    Seated = 2,
    Completed = 3,
    Rejected = 4,
    Cancelled = 5,
    NoShow = 6
}
