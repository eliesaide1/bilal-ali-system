namespace Salon.Domain;

public enum UserRole
{
    Admin,
    Staff,
}

public enum ReservationStatus
{
    Booked,
    Done,
    Cancelled,
    NoShow,
}

public enum PaymentMethod
{
    Cash,
    Card,
    Other,
}

public enum ItemKind
{
    Service,
    Product,
}

public enum FeedbackKind
{
    Feedback,
    Complaint,
}
