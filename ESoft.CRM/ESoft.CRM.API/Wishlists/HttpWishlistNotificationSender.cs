using System.Net.Http.Headers;
using System.Net.Http.Json;
using ESoft.CRM.Application.Wishlists;
namespace ESoft.CRM.API.Wishlists;
public sealed class HttpWishlistNotificationSender(HttpClient client,IConfiguration configuration):IWishlistNotificationSender
{
 public async Task SendAsync(Guid id,string recipient,string subject,string body,CancellationToken ct)
 {
  using var request=new HttpRequestMessage(HttpMethod.Post,"api/v1/notifications"){Content=JsonContent.Create(new{recipient,subject,body,channel="Email"})};
  request.Headers.TryAddWithoutValidation("Idempotency-Key",id.ToString("N"));
  var token=configuration["Services:NotificationsToken"];if(!string.IsNullOrWhiteSpace(token))request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
  try{using var response=await client.SendAsync(request,ct);if(!response.IsSuccessStatusCode)throw new WishlistNotificationUnavailableException($"Notifications returned {(int)response.StatusCode}.");}
  catch(HttpRequestException ex){throw new WishlistNotificationUnavailableException("Notifications request failed.",ex);}
 }
}
