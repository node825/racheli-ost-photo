namespace RacheliOstPhoto.Application.Auth;

/// <summary>The bearer token and its UTC expiry. The client stores both and simply discards them on logout.</summary>
public sealed record LoginResponseDto(string AccessToken, DateTime ExpiresAt);
