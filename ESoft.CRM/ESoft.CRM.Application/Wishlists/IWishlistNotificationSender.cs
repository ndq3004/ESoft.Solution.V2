namespace ESoft.CRM.Application.Wishlists;
public interface IWishlistNotificationSender{Task SendAsync(Guid notificationId,string recipient,string subject,string body,CancellationToken cancellationToken);}
public sealed class WishlistNotificationUnavailableException(string message,Exception? inner=null):Exception(message,inner);
