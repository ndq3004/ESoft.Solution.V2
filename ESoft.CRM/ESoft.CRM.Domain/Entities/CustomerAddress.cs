namespace ESoft.CRM.Domain.Entities;

public sealed class CustomerAddress : BaseEntity
{
    private CustomerAddress() { }
    private CustomerAddress(Guid id, Guid customerId, string label, string recipient, string line1, string city, string postalCode, string countryCode, bool canShip, bool canBill)
    { Id = id; CustomerId = customerId; Label = label.Trim(); Recipient = recipient.Trim(); Line1 = line1.Trim(); City = city.Trim(); PostalCode = postalCode.Trim(); CountryCode = countryCode.Trim().ToUpperInvariant(); CanShip = canShip; CanBill = canBill; }
    public override Guid Id { get; set; }
    public Guid CustomerId { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string Recipient { get; private set; } = string.Empty;
    public string Line1 { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string CountryCode { get; private set; } = string.Empty;
    public bool CanShip { get; private set; }
    public bool CanBill { get; private set; }
    public bool IsDefaultShipping { get; private set; }
    public bool IsDefaultBilling { get; private set; }
    public long Version { get; private set; } = 1;
    public static CustomerAddress Create(Guid customerId, string label, string recipient, string line1, string city, string postalCode, string countryCode, bool canShip, bool canBill)
    { if (customerId == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(customerId)); if (string.IsNullOrWhiteSpace(line1) || string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(postalCode) || countryCode.Trim().Length != 2) throw new ArgumentException("A complete address is required."); return new CustomerAddress(Guid.NewGuid(), customerId, label, recipient, line1, city, postalCode, countryCode, canShip, canBill); }
    internal void SetDefaultShipping() { if (!IsDefaultShipping) { IsDefaultShipping = true; Version++; } }
    internal void ClearDefaultShipping() { if (IsDefaultShipping) { IsDefaultShipping = false; Version++; } }
    internal void SetDefaultBilling() { if (!IsDefaultBilling) { IsDefaultBilling = true; Version++; } }
    internal void ClearDefaultBilling() { if (IsDefaultBilling) { IsDefaultBilling = false; Version++; } }
    public void Update(string label, string recipient, string line1, string city, string postalCode, string countryCode, bool canShip, bool canBill)
    {
        if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(recipient) || string.IsNullOrWhiteSpace(line1) ||
            string.IsNullOrWhiteSpace(city) || string.IsNullOrWhiteSpace(postalCode) || countryCode.Trim().Length != 2)
            throw new ArgumentException("A complete address is required.");
        Label = label.Trim(); Recipient = recipient.Trim(); Line1 = line1.Trim(); City = city.Trim();
        PostalCode = postalCode.Trim(); CountryCode = countryCode.Trim().ToUpperInvariant(); CanShip = canShip; CanBill = canBill;
        if (!canShip) IsDefaultShipping = false;
        if (!canBill) IsDefaultBilling = false;
        Version++;
    }
    public AddressSnapshot ToSnapshot() => new(Id, Recipient, Line1, City, PostalCode, CountryCode);
}

public sealed record AddressSnapshot(Guid AddressId, string Recipient, string Line1, string City, string PostalCode, string CountryCode);
