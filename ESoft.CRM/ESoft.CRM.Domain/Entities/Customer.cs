namespace ESoft.CRM.Domain.Entities
{
    public class Customer : BaseEntity
    {
        private readonly List<CustomerAddress> _addresses = new();
        public Customer() { }
        public Customer(Guid id, string name, string email) { Id = id; UpdateProfile(name, email); }
        public override Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Address { get; set; }
        public string Locale { get; private set; } = "en";
        public bool MarketingEmailsEnabled { get; private set; }
        public bool WishlistPriceDropEmailsEnabled { get; private set; }
        public bool WishlistBackInStockEmailsEnabled { get; private set; }
        public ICollection<CustomerAddress> Addresses => _addresses;
        public DateTimeOffset UpdatedAtUtc { get; private set; }
        public long Version { get; private set; }
        public void UpdateProfile(string name, string email)
        {
            if (Id == Guid.Empty) throw new ArgumentException("Customer id is required.", nameof(Id));
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100) throw new ArgumentException("A valid name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(email) || email.Length > 254 || !email.Contains('@')) throw new ArgumentException("A valid email is required.", nameof(email));
            Name = name.Trim(); Email = email.Trim().ToLowerInvariant(); Touch();
        }
        public CustomerAddress AddAddress(string label, string recipient, string line1, string city, string postalCode, string countryCode, bool shipping, bool billing)
        {
            var address = CustomerAddress.Create(Id, label, recipient, line1, city, postalCode, countryCode, shipping, billing); _addresses.Add(address);
            if (shipping && !_addresses.Any(x => x.Id != address.Id && x.IsDefaultShipping)) address.SetDefaultShipping();
            if (billing && !_addresses.Any(x => x.Id != address.Id && x.IsDefaultBilling)) address.SetDefaultBilling();
            Touch(); return address;
        }
        public void SetDefaultShipping(Guid addressId) { var address = Find(addressId); if (!address.CanShip) throw new InvalidOperationException("Address is not eligible for shipping."); foreach (var item in _addresses) item.ClearDefaultShipping(); address.SetDefaultShipping(); Touch(); }
        public void SetDefaultBilling(Guid addressId) { var address = Find(addressId); if (!address.CanBill) throw new InvalidOperationException("Address is not eligible for billing."); foreach (var item in _addresses) item.ClearDefaultBilling(); address.SetDefaultBilling(); Touch(); }
        public void UpdatePreferences(string locale, bool marketingEmailsEnabled, bool wishlistPriceDropEmailsEnabled = false, bool wishlistBackInStockEmailsEnabled = false)
        {
            if (string.IsNullOrWhiteSpace(locale) || locale.Trim().Length > 16) throw new ArgumentException("A valid locale is required.", nameof(locale));
            Locale = locale.Trim(); MarketingEmailsEnabled = marketingEmailsEnabled; WishlistPriceDropEmailsEnabled = wishlistPriceDropEmailsEnabled; WishlistBackInStockEmailsEnabled = wishlistBackInStockEmailsEnabled; Touch();
        }
        public void UpdateAddress(Guid addressId, string label, string recipient, string line1, string city, string postalCode, string countryCode, bool canShip, bool canBill)
        {
            var address = Find(addressId); address.Update(label, recipient, line1, city, postalCode, countryCode, canShip, canBill); Touch();
        }
        public void DeleteAddress(Guid addressId)
        {
            var address = Find(addressId); _addresses.Remove(address); Touch();
        }
        public AddressSnapshot Snapshot(Guid addressId) => Find(addressId).ToSnapshot();
        private CustomerAddress Find(Guid id) => _addresses.Single(x => x.Id == id);
        private void Touch() { UpdatedAtUtc = DateTimeOffset.UtcNow; Version++; }
    }
}
