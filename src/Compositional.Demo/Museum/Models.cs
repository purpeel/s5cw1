namespace Compositional.Demo.Museum;

internal record Request(
    Guid Visitor, 
    Guid Session, 
    bool Decline = false)
{
    public static readonly Request Sample = new(
        Guid.Parse("00000000-0000-0000-0000-000000000001"),
        Guid.Parse("00000000-0000-0000-0000-000000000004"));
}

internal record Visit( 
    Request Request, 
    string Title, 
    decimal Price, 
    string Visitor);

internal record Offer(
    Visit Visit, 
    int Seats, 
    decimal Amount);

internal record Order(
    Guid Id, 
    Offer Offer);

internal record Payment(
    Order Order, 
    bool Approved);

internal record Receipt(
    Order Order, 
    string Status);


internal readonly record struct Sales(
    decimal Gross, 
    decimal Peak);

internal readonly record struct Funds(
    decimal Restoration, 
    decimal Operations);
