namespace Compositional.Scenarios.Museum;

public record Request(
    Guid Visitor, 
    Guid Session, 
    bool Decline = false)
{
    public static readonly Request Sample = new(
        Guid.Parse("00000000-0000-0000-0000-000000000001"),
        Guid.Parse("00000000-0000-0000-0000-000000000004"));
}

public record Visit(
    Request Request, 
    string Title, 
    decimal Price, 
    string Visitor);

public record Offer(
    Visit Visit, 
    int Seats, 
    decimal Amount);

public record Order(
    Guid Id, 
    Offer Offer);

public record Payment(
    Order Order, 
    bool Approved);

public record Receipt(
    Order Order, 
    string Status);


public readonly record struct Sales(
    decimal Gross, 
    decimal Peak);

public readonly record struct Funds(
    decimal Restoration, 
    decimal Operations);
